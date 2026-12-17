// specs/017: a fraction of a number, and percent. Practice with each form, its visual help, the lessons' explorers, the
// notation, and the self-check. The service supplies every number and judges every answer; the app draws them.
import { cleanup, render, screen, waitFor, within } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { afterEach, describe, expect, it } from "vitest";
import type { CheckDto } from "../src/api/types";
import { App } from "../src/App";
import { ReturnBanner } from "../src/components/ReturnBanner";
import { fractionWords } from "../src/components/math/Fraction";
import { spokenQuestion, writtenQuestion } from "../src/components/math/MathExpr";
import { PercentBarExplorer, PercentExplorer } from "../src/components/math/PercentExplorers";
import { StepVisual } from "../src/components/math/StepVisual";
import { Notation } from "../src/lesson/MathNotation";
import { createFakeApi } from "./fakeApi";
import { percentSkill } from "./percentFake";

afterEach(() => {
  cleanup();
  window.localStorage.clear();
  window.history.replaceState(null, "", "/");
});

const SHARE = "numbers.fraction-of-a-number.several-parts"; // 3/4 of 12
const ONE_SHARE = "numbers.fraction-of-a-number.one-part"; // 1/3 of 12
const GRID = "numbers.percent.read-a-grid"; // 24
const CONVERT = "numbers.percent.fraction-as-percent"; // 2/5
const PERCENT = "numbers.percent-of-a-number.several-parts"; // 75 % of 28

/** Norwegian writes a no-break space before the sign. */
const nb = (text: string) => text.replaceAll(" %", " %");

async function practise(definition: string) {
  const skill = percentSkill(definition);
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

/** Every number the figure writes, and what it says to a screen reader. */
const drawn = (panel: HTMLElement) => [...panel.querySelectorAll("svg text")].map((text) => text.textContent);
const label = (panel: HTMLElement) => within(panel).getByRole("img").getAttribute("aria-label");

/** Opens visual help and returns what each step draws and says. */
async function helpSteps(user: ReturnType<typeof userEvent.setup>, count: number) {
  await user.click(screen.getByTestId("toggle-help"));
  const panel = await screen.findByTestId("help-panel");
  const steps: { text: string; drawn: (string | null)[]; label: string | null }[] = [];
  for (let i = 0; i < count; i++) {
    await user.click(within(panel).getByTestId("help-next"));
    const before = steps.at(-1)?.text;
    await waitFor(() => {
      const text = within(panel).getByTestId("help-step-text").textContent;
      expect(text).toBeTruthy();
      expect(text).not.toBe(before);
    });
    steps.push({ text: within(panel).getByTestId("help-step-text").textContent ?? "", drawn: drawn(panel), label: label(panel) });
  }
  return { panel, steps };
}

describe("a question in words", () => {
  it("is written with the sign, and heard without symbols", () => {
    expect(writtenQuestion("nb", "fraction-of", 3, 4, 12)).toBe("3/4 av 12");
    expect(writtenQuestion("nb", "percent-of", 75, 28)).toBe(nb("75 % av 28"));
    expect(writtenQuestion("en", "percent-of", 75, 28)).toBe("75% of 28");
    expect(writtenQuestion("nb", "fraction-percent", 2, 5)).toBe(nb("2/5 = ? %"));
    expect(spokenQuestion("nb", "fraction-of", 3, 4, 12)).toBe("3 firedeler av 12. Hva blir det?");
    expect(spokenQuestion("en", "percent-of", 75, 28)).toBe("75 percent of 28. What is the result?");
    expect(spokenQuestion("nb", "fraction-percent", 1, 2)).toBe("1 halv er lik hvor mange prosent?");
    expect([fractionWords("nb", 25, 100), fractionWords("en", 1, 100)]).toEqual(["25 hundredeler", "1 hundredth"]);
  });

  it("describes a grid as it looks, not by the number that is asked for", () => {
    for (const lang of ["nb", "en"] as const) {
      for (const text of [writtenQuestion(lang, "hundred-grid", 24, 100), spokenQuestion(lang, "hundred-grid", 24, 100)]) {
        expect(text).not.toContain("24");
        expect(text).toMatch(/2.*4/);
      }
    }
  });

  it("is shown again in the banner during a detour", () => {
    render(<ReturnBanner form="percent-of" a={75} b={28} href="/practice" lang="en" />);
    expect(screen.getByTestId("return-banner").querySelector("math")?.textContent).toBe("75% of 28=?");
  });
});

describe("practice", () => {
  it("asks for a fraction of a number and names the value of one part before the answer", async () => {
    const user = await practise(SHARE);
    expect(screen.getByTestId("prompt-spoken").textContent).toBe("3 firedeler av 12. Hva blir det?");
    expect(screen.getByTestId("answer").getAttribute("inputmode")).toBe("numeric");
    expect((await answer(user, "3")).textContent).toContain("3 er én av 4 like store deler.");
    const { steps } = await helpSteps(user, 3);
    expect(steps.map((s) => s.drawn)).toEqual([["12"], ["3", "3", "3", "3", "12"], ["3", "3", "3", "3", "9", "12"]]);
    expect(steps[1]?.label).toBe("Hele stripen står for 12. Den er delt i 4 like store deler. Farget: 3. Hver del er 3.");
    expect((await answer(user, "9")).dataset.status).toBe("correct");
  });

  it("does not draw the value of one part early when that is the answer", async () => {
    const user = await practise(ONE_SHARE);
    const { steps } = await helpSteps(user, 3);
    expect(steps[1]?.text).toContain("Regn ut 12 : 3.");
    expect(steps[1]?.drawn).toEqual(["12"]);
    expect(steps[1]?.label).not.toContain("Hver del");
    expect(steps[2]?.drawn).toContain("4");
  });

  it("shows a grid, and takes the percentage with or without the sign", async () => {
    const user = await practise(GRID);
    const prompt = screen.getByTestId("prompt");
    expect(within(prompt).getByTestId("hundred-grid").querySelectorAll(".mkx-fraction__part--coloured")).toHaveLength(24);
    expect(prompt.textContent).not.toContain("24");
    expect((await answer(user, "76")).textContent).toContain(nb("76 % er den delen som ikke er farget."));
    expect((await answer(user, "24 %")).dataset.status).toBe("correct");
    const { panel, steps } = await helpSteps(user, 3);
    expect(within(panel).getAllByTestId("grid-mark")).toHaveLength(2);
    expect(steps[1]?.label).not.toContain("24");
    expect(steps[2]?.label).toContain(nb("Det som er farget, er 24 %."));
  });

  it("writes a fraction as a percentage", async () => {
    const user = await practise(CONVERT);
    const prompt = screen.getByTestId("prompt");
    expect(prompt.querySelector("math")?.textContent).toBe(nb("25=? %"));
    const { steps } = await helpSteps(user, 3);
    expect(steps[0]?.drawn).toEqual([nb("100 %")]);
    expect(steps[1]?.drawn).toEqual([nb("100 %"), ...Array(5).fill(nb("20 %"))]);
    expect(steps[2]?.drawn).toContain(nb("40 %"));
    expect((await answer(user, "40")).dataset.status).toBe("correct");
  });

  it("finds a percentage of a number through one part of it", async () => {
    const user = await practise(PERCENT);
    expect((await answer(user, "75")).textContent).toContain("75 er tallet foran prosenttegnet.");
    expect((await answer(user, "7")).textContent).toContain(nb("7 er 25 % av 28."));
    const { steps } = await helpSteps(user, 4);
    const percents = Array(4).fill(nb("25 %"));
    expect(steps[0]?.drawn).toEqual([nb("100 %"), "28"]);
    expect(steps[1]?.drawn).toEqual([nb("100 %"), nb("75 %"), ...percents, "28"]);
    expect(steps[2]?.drawn.filter((text) => text === "7")).toHaveLength(4);
    expect(steps.slice(0, 3).every((s) => !s.drawn.includes("21") && !s.label?.includes("21") && !s.text.includes("21"))).toBe(true);
    expect(steps[3]?.drawn).toContain("21");
    expect(steps[3]?.text).toContain(nb("3 deler er 3 × 7 = 21, så 75 % av 28 er 21."));
    expect((await answer(user, "21")).dataset.status).toBe("correct");
  });

  it("keeps the question and the answer in My work", async () => {
    const user = await practise(PERCENT);
    await answer(user, "7");
    await answer(user, "21");
    await user.click(screen.getByRole("link", { name: "Mitt arbeid" }));
    await user.click(await screen.findByTestId("progress-questions"));
    const item = await screen.findByTestId("record-item");
    expect(within(item).getByTestId("record-question").textContent).toBe(nb("75 % av 28"));
    expect(item.textContent).toContain("21");
    await user.click(within(item).getByTestId("record-question"));
    const replayed = await screen.findAllByTestId("replay-submission");
    expect(replayed[0]?.textContent).toContain(nb("7 er 25 % av 28. Hvor mye er 75 %?")); // worked out again, not "{part}" (PR 98 review)
  });
});

describe("the lessons' figures", () => {
  it("colours squares one or ten at a time", async () => {
    render(<PercentExplorer coloured={25} lang="en" api={createFakeApi()} />);
    const user = userEvent.setup();
    const explorer = await screen.findByTestId("percent-explorer");
    expect(explorer.textContent).toContain("Coloured: 25 of 100 squares.");
    await user.click(screen.getByTestId("grid-row-more"));
    await user.click(screen.getByTestId("grid-fewer"));
    expect(explorer.dataset.coloured).toBe("34");
    expect(screen.getByTestId("percent-equation").textContent).toBe("34100=34%");
    for (let i = 0; i < 3; i++) await user.click(screen.getByTestId("grid-row-fewer"));
    expect(explorer.dataset.coloured).toBe("4");
    expect(screen.getByTestId("grid-row-fewer")).toHaveProperty("disabled", true);
    expect(screen.getByTestId("grid-fewer")).toHaveProperty("disabled", false);
  });

  it("colours a bar 10 % at a time, with the percentage above and the number below", async () => {
    render(<PercentBarExplorer whole={40} lang="nb" api={createFakeApi()} />);
    const user = userEvent.setup();
    const explorer = await screen.findByTestId("percent-bar-explorer");
    expect(drawn(explorer)).toEqual([nb("100 %"), nb("10 %"), "4", "40"]);
    await user.click(screen.getByTestId("percent-bar-more"));
    expect(explorer.textContent).toContain(nb("20 % av 40 er 8."));
    expect(label(explorer)).toContain(nb("Det som er farget, er 20 %. Det som er farget, er 8."));
    for (let i = 0; i < 8; i++) await user.click(screen.getByTestId("percent-bar-more"));
    expect(explorer.textContent).toContain(nb("100 % av 40 er 40."));
    expect(drawn(explorer)).toEqual([nb("100 %"), "40"]);
    expect(screen.getByTestId("percent-bar-more")).toHaveProperty("disabled", true);
  });

  it("offers to try again when a figure cannot be loaded", async () => {
    const api = createFakeApi();
    api.fail.add("getPercentExplorer");
    render(<PercentExplorer coloured={25} lang="nb" api={api} />);
    await screen.findByTestId("visual-failed");
    api.fail.clear();
    await userEvent.setup().click(screen.getByRole("button"));
    expect(await screen.findByTestId("percent-explorer")).toBeTruthy();
  });

  it("steps through authored values", async () => {
    const api = createFakeApi();
    const user = userEvent.setup();
    const { unmount } = render(<StepVisual type="fraction-of" a={3} b={4} c={20} lang="nb" api={api} />);
    await user.click(await screen.findByTestId("step-visual-next"));
    expect(screen.getByTestId("step-visual-text").textContent).toContain("Én del er 20 : 4 = 5.");
    expect(api.calls).toContain("getVisualSteps fraction-of 3 4 20");
    unmount();
    render(<StepVisual type="percent-of" a={30} b={50} lang="en" api={api} />);
    await user.click(await screen.findByTestId("step-visual-next"));
    expect(screen.getByTestId("step-visual-text").textContent).toContain("each part is 10%, and 30% is coloured.");
    expect(api.calls).toContain("getVisualSteps percent-of 30 50");
  });
});

describe("lesson notation", () => {
  it("writes the percent sign as the language does, and a minus after it as an operator", () => {
    const { container, rerender } = render(<Notation source="100 % − 30 % = 70 %" display={false} lang="nb" />);
    expect(container.querySelector("math")?.textContent).toBe(nb("100 %−30 %=70 %"));
    expect(container.querySelector('mo[form="prefix"]')).toBeNull();
    rerender(<Notation source="100% − 30% = 70%" display={false} lang="en" />);
    expect(container.querySelector("math")?.textContent).toBe("100%−30%=70%");
  });
});

describe("the self-check", () => {
  it("writes the questions and the correct answers", async () => {
    const skill = percentSkill(PERCENT);
    const check: CheckDto = {
      id: "numbers.percent-of-a-number.check",
      version: 1,
      skill: skill.id,
      title: { nb: "Prosent", en: "Percent" },
      scope: { nb: "Prosent.", en: "Percent." },
      questions: [{ definition: GRID, version: 1, seed: "1" }, { definition: PERCENT, version: 1, seed: "1" }],
    };
    render(<App api={createFakeApi({ skills: [skill], checks: [check] })} initialPath={`/checks/${check.id}`} />);
    const user = userEvent.setup();
    await user.click(await screen.findByTestId("check-start"));
    await screen.findByTestId("independent-question");
    await user.type(screen.getByTestId("answer"), "24 %");
    await user.click(screen.getByTestId("check-save"));
    await waitFor(() => expect(screen.getByTestId("prompt").dataset.form).toBe("percent-of"));
    await user.type(screen.getByTestId("answer"), "7");
    await user.click(screen.getByTestId("check-save"));
    await screen.findByTestId("check-summary");
    expect(screen.getAllByTestId("check-expression").map((e) => e.textContent).sort()).toEqual([nb("75 % av 28"), "Rutenett med 2 × 10 + 4 fargede ruter"].sort());
    await waitFor(() => expect(screen.getAllByTestId("check-correct-answer").map((e) => e.textContent)).toContain("Riktig svar: 21"));
  });
});
