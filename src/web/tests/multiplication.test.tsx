// specs/020: multiplication and division. Practice with equal groups, rows of squares, and divisions, their visual help,
// the times explorer, and the self-check. The service supplies every number, also the running totals, and judges every
// answer; the app draws them.
import { cleanup, render, screen, waitFor, within } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { afterEach, describe, expect, it } from "vitest";
import type { CheckDto } from "../src/api/types";
import { App } from "../src/App";
import { spokenQuestion, writtenQuestion } from "../src/components/math/MathExpr";
import { RectangleExplorer } from "../src/components/math/RectangleExplorer";
import { StepVisual } from "../src/components/math/StepVisual";
import { createFakeApi } from "./fakeApi";
import { multiplicationSkill } from "./multiplicationFake";

afterEach(() => {
  cleanup();
  window.localStorage.clear();
  window.history.replaceState(null, "", "/");
});

const GROUPS = "numbers.multiplication.equal-groups"; // 4 groups of 3
const TABLES = "numbers.multiplication-tables.times-tables"; // 7 · 8
const DIVIDE = "numbers.division.divide-small"; // 12 : 3

async function practise(definition: string, lang?: "en") {
  const skill = multiplicationSkill(definition);
  if (lang) window.localStorage.setItem("mathkx.language.v1", lang);
  render(<App api={createFakeApi({ skills: [skill] })} initialPath={`/practice/${skill.id}`} />);
  await screen.findByTestId("prompt");
  return userEvent.setup();
}

async function answer(user: ReturnType<typeof userEvent.setup>, text: string) {
  const field = screen.getByTestId("answer");
  await user.clear(field);
  await user.type(field, text);
  await user.click(screen.getByTestId("check"));
  return screen.findByTestId("result");
}

/** Opens visual help and returns what each step says, and what `look` sees in the panel then. */
async function helpSteps(user: ReturnType<typeof userEvent.setup>, count: number, look: (panel: HTMLElement) => unknown) {
  await user.click(screen.getByTestId("toggle-help"));
  const panel = await screen.findByTestId("help-panel");
  const steps: { text: string; seen: unknown }[] = [];
  for (let i = 0; i < count; i++) {
    await user.click(within(panel).getByTestId("help-next"));
    const before = steps.at(-1)?.text;
    await waitFor(() => {
      const text = within(panel).getByTestId("help-step-text").textContent;
      expect(text).toBeTruthy();
      expect(text).not.toBe(before);
    });
    steps.push({ text: within(panel).getByTestId("help-step-text").textContent ?? "", seen: look(panel) });
  }
  return { panel, steps };
}

const totals = (panel: HTMLElement) => [...panel.querySelectorAll('[data-testid="row-total"]')].map((t) => t.textContent);

describe("a question in words", () => {
  it("names the groups, the product, or the division, without the answer", () => {
    expect(spokenQuestion("nb", "groups-of", 4, 3)).toBe("4 grupper med 3 i hver. Hvor mange er det til sammen?");
    expect(spokenQuestion("en", "times", 7, 8)).toBe("7 times 8. What is it?");
    expect(spokenQuestion("nb", "quotient", 12, 3)).toBe("12 delt på 3. Hva blir det?");
    expect(writtenQuestion("nb", "quotient", 12, 3)).toBe("12 : 3");
    expect(writtenQuestion("en", "quotient", 12, 3)).toBe("12 ÷ 3");
    expect(writtenQuestion("en", "groups-of", 4, 3)).toBe("4 groups of 3");
    for (const lang of ["nb", "en"] as const) {
      expect(spokenQuestion(lang, "groups-of", 4, 3)).not.toContain("12");
      expect(spokenQuestion(lang, "times", 7, 8)).not.toContain("56");
    }
  });
});

describe("practice", () => {
  it("counts equal groups, names the slips, and numbers the groups before it writes the totals", async () => {
    const user = await practise(GROUPS);
    const prompt = screen.getByTestId("prompt");
    expect(within(prompt).getAllByTestId("equal-group")).toHaveLength(4);
    expect(prompt.textContent).toContain("Hvor mange er det til sammen?");
    expect(prompt.textContent).not.toContain("12");
    expect((await answer(user, "7")).textContent).toContain("7 er 4 + 3.");
    expect((await answer(user, "4")).textContent).toContain("4 er antall grupper.");
    expect((await answer(user, "3")).textContent).toContain("3 er antall i én gruppe.");
    expect((await answer(user, "15")).textContent).toContain("én gruppe for mye eller for lite");
    const tags = (panel: HTMLElement) =>
      within(panel)
        .queryAllByTestId("group-tag")
        .map((t) => t.textContent);
    const { panel, steps } = await helpSteps(user, 3, tags);
    expect(steps.map((s) => s.seen)).toEqual([[], ["1", "2", "3", "4"], ["3", "6", "9", "12"]]);
    expect(steps.slice(0, 2).every((s) => !s.text.includes("12"))).toBe(true);
    expect(steps[2]?.text).toContain("4 × 3 = 12");
    expect(within(panel).getAllByTestId("equal-group")[3]?.textContent).toContain("Gruppe 4 med 3. Til sammen 12.");
    expect((await answer(user, "12")).dataset.status).toBe("correct");
  });

  it("draws a product as rows of squares and writes the running totals on the last step only", async () => {
    const user = await practise(TABLES);
    const prompt = screen.getByTestId("prompt");
    expect(prompt.querySelector("math")?.textContent).toBe("7·8=?");
    expect((await answer(user, "15")).textContent).toContain("15 er 7 + 8.");
    expect((await answer(user, "48")).textContent).toContain("én rad eller én kolonne for mye eller for lite");
    expect((await answer(user, "49")).textContent).toContain("én rad eller én kolonne for mye eller for lite");
    const look = (panel: HTMLElement) => [
      panel.querySelectorAll(".mkx-shape__square").length,
      panel.querySelectorAll('[data-testid="row-list"] li').length,
      totals(panel),
    ];
    const { steps } = await helpSteps(user, 3, look);
    expect(steps.map((s) => s.seen)).toEqual([
      [56, 0, []],
      [56, 7, []],
      [56, 7, ["8", "16", "24", "32", "40", "48", "56"]],
    ]);
    expect(steps[2]?.text).toContain("7 × 8 = 56");
    expect((await answer(user, "56")).dataset.status).toBe("correct");
  });

  it("divides by laying the squares in rows and counting them, in English with ÷", async () => {
    const user = await practise(DIVIDE, "en");
    expect(screen.getByTestId("prompt").querySelector("math")?.textContent).toBe("12÷3=?");
    expect((await answer(user, "36")).textContent).toContain("36 is 12 × 3.");
    expect((await answer(user, "9")).textContent).toContain("That takes 3 away once.");
    expect((await answer(user, "3")).textContent).toContain("3 is how many there are in each row.");
    const label = (panel: HTMLElement) => panel.querySelector('[data-testid="grid-rectangle"]')?.getAttribute("aria-label") ?? "";
    const look = (panel: HTMLElement) => [panel.querySelectorAll('[data-testid="row-dot"]').length, totals(panel), label(panel)];
    const { steps } = await helpSteps(user, 3, look);
    expect(steps.map((s) => (s.seen as unknown[]).slice(0, 2))).toEqual([
      [0, []],
      [4, []],
      [4, ["3", "6", "9", "12"]],
    ]);
    // Neither the step text nor the figure's name says how many rows there are before the last step (PR 101 review).
    expect(steps.slice(0, 2).every((s) => !/\b4\b/.test(s.text) && !/\b4\b/.test((s.seen as string[])[2] ?? ""))).toBe(true);
    expect((steps[0]?.seen as string[])[2]).toBe("12 squares on a grid, in rows of 3.");
    expect((steps[1]?.seen as string[])[2]).toContain("the rows are in a list after the figure");
    expect((steps[2]?.seen as string[])[2]).toContain("By the rows stand 3, 6, 9, 12.");
    expect(steps[2]?.text).toContain("4 × 3 = 12, so 12 ÷ 3 = 4.");
    expect((await answer(user, "4")).dataset.status).toBe("correct");
  });

  it("shows the question itself before the first help step", async () => {
    for (const [definition, check] of [
      [GROUPS, (panel: HTMLElement) => expect(within(panel).getAllByTestId("equal-group")).toHaveLength(4)],
      [TABLES, (panel: HTMLElement) => expect(panel.querySelector('[data-testid="times-question"]')?.textContent).toBe("7·8")],
      [DIVIDE, (panel: HTMLElement) => expect(panel.querySelector('[data-testid="times-question"]')?.textContent).toBe("12:3")],
    ] as const) {
      const user = await practise(definition);
      await user.click(screen.getByTestId("toggle-help"));
      const panel = await screen.findByTestId("help-panel");
      check(panel);
      expect(within(panel).queryByTestId("grid-rectangle")).toBeNull();
      expect(within(panel).queryAllByTestId("group-tag")).toHaveLength(0);
      cleanup();
      window.localStorage.clear();
      window.history.replaceState(null, "", "/");
    }
  });
});

describe("the lessons", () => {
  it("add and take away rows and squares, and write the product both ways round", async () => {
    const api = createFakeApi();
    render(<RectangleExplorer measure="times" width={3} height={4} lang="nb" api={api} />);
    const user = userEvent.setup();
    const explorer = await screen.findByTestId("times-explorer");
    expect(explorer.textContent).toContain("4 rader med 3 i hver: 4 × 3 = 12. Snudd blir det 3 × 4 = 12.");
    expect(api.calls).toContain("getRectangleExplorer times 3 4");
    await user.click(screen.getByRole("button", { name: "Én rad til" }));
    expect(explorer.textContent).toContain("5 × 3 = 15");
    await user.click(screen.getByRole("button", { name: "Én til i hver rad" }));
    expect(explorer.textContent).toContain("5 rader med 4 i hver: 5 × 4 = 20. Snudd blir det 4 × 5 = 20.");
    expect(within(explorer).getAllByTestId("row-dot")).toHaveLength(5);
  });

  it("step through an authored division", async () => {
    const api = createFakeApi();
    const user = userEvent.setup();
    render(<StepVisual type="quotient" a={12} b={3} lang="nb" api={api} />);
    await user.click(await screen.findByTestId("step-visual-next"));
    expect(screen.getByTestId("step-visual-text").textContent).toContain("Hver rad er merket med en prikk. Tell radene.");
    expect(api.calls).toContain("getVisualSteps quotient 12 3");
  });
});

describe("the self-check", () => {
  it("writes the questions and the correct answers", async () => {
    const skill = multiplicationSkill(GROUPS);
    const check: CheckDto = {
      id: "numbers.multiplication.check",
      version: 1,
      skill: skill.id,
      title: { nb: "Ganging", en: "Multiplication" },
      scope: { nb: "Ganging.", en: "Multiplication." },
      questions: [
        { definition: GROUPS, version: 1, seed: "1" },
        { definition: DIVIDE, version: 1, seed: "1" },
      ],
    };
    render(<App api={createFakeApi({ skills: [skill], checks: [check] })} initialPath={`/checks/${check.id}`} />);
    const user = userEvent.setup();
    await user.click(await screen.findByTestId("check-start"));
    await screen.findByTestId("independent-question");
    await user.type(screen.getByTestId("answer"), "12");
    await user.click(screen.getByTestId("check-save"));
    await waitFor(() => expect(screen.getByTestId("prompt").dataset.form).toBe("quotient"));
    await user.type(screen.getByTestId("answer"), "4");
    await user.click(screen.getByTestId("check-save"));
    const summary = await screen.findByTestId("check-summary");
    expect(summary.textContent).toContain("4 grupper med 3");
    expect(summary.textContent).toContain("12 : 3");
  });
});
