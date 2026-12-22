// specs/054: the range of four numbers. Practice, the number line as help, the lesson's visual, and the self-check.
// The service supplies every value and judges every answer; the app draws the line from them.
import {
  cleanup,
  render,
  screen,
  waitFor,
  within,
} from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { afterEach, describe, expect, it } from "vitest";
import type { CheckDto } from "../src/api/types";
import { App } from "../src/App";
import {
  accessibleQuestion,
  answerLabel,
  spokenQuestion,
  writtenQuestion,
} from "../src/components/math/MathExpr";
import { DataRangeFigure } from "../src/components/math/RangeLine";
import { StepVisual } from "../src/components/math/StepVisual";
import { createFakeApi } from "./fakeApi";
import { rangeSkill } from "./rangeFake";

afterEach(() => {
  cleanup();
  window.localStorage.clear();
  window.history.replaceState(null, "", "/");
});

const SMALL = "statistics.range.range-small"; // 5, 2, 4, and 9: range 7
const MEDIUM = "statistics.range.range-medium"; // 50, 25, 20, and 35: range 30
const LARGE = "statistics.range.range-large"; // 2, 0, 8, and -4: range 12

async function practise(definition: string, lang?: "en") {
  if (lang) window.localStorage.setItem("mathkx.language.v1", lang);
  const skill = rangeSkill(definition);
  render(
    <App
      api={createFakeApi({ skills: [skill] })}
      initialPath={`/practice/${skill.id}`}
    />,
  );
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

const line = (root: HTMLElement) => ({
  values: within(root).getAllByTestId("range-value").map((n) => n.textContent),
  ends: within(root).queryAllByTestId("range-end").length,
  span: within(root).queryByTestId("range-span")?.textContent ?? null,
  working: within(root).queryByTestId("range-working")?.textContent ?? null,
});

async function helpSteps(user: ReturnType<typeof userEvent.setup>) {
  await user.click(screen.getByTestId("toggle-help"));
  const panel = await screen.findByTestId("help-panel");
  const steps: {
    line: ReturnType<typeof line>;
    text: string;
    description: string | null;
  }[] = [];
  for (let i = 0; i < 3; i++) {
    await user.click(within(panel).getByTestId("help-next"));
    const previous = steps.at(-1)?.text;
    await waitFor(() =>
      expect(within(panel).getByTestId("help-step-text").textContent).not.toBe(
        previous,
      ),
    );
    steps.push({
      line: line(panel),
      text: within(panel).getByTestId("help-step-text").textContent ?? "",
      description: within(panel)
        .getByTestId("range-line")
        .getAttribute("aria-label"),
    });
  }
  return steps;
}

describe("a question", () => {
  it("is said and written in words, and has no unit", () => {
    expect(spokenQuestion("nb", "range", 5, 2, 4, 9)).toBe(
      "Hva er variasjonsbredden til tallene 5, 2, 4 og 9?",
    );
    expect(spokenQuestion("en", "range", 5, 2, 4, 9)).toBe(
      "What is the range of the numbers 5, 2, 4, and 9?",
    );
    expect(writtenQuestion("nb", "range", 2, 0, 8, -4)).toBe(
      "Hva er variasjonsbredden til tallene 2, 0, 8 og −4?",
    );
    expect(accessibleQuestion("nb", "range", 5, 2, 4, 9)).toBe(
      "Hva er variasjonsbredden til tallene 5, 2, 4 og 9?",
    );
    expect(answerLabel("nb", "range")).toBe("Svar");
  });
});

describe("practice", () => {
  it("marks the numbers, then the smallest and the largest, and the range only on the last step", async () => {
    const user = await practise(SMALL);
    // The range is never below 0, so the field keeps the number keypad.
    expect(screen.getByTestId("answer").getAttribute("inputmode")).toBe("numeric");
    expect((await answer(user, "9")).textContent).toContain("Det er det største tallet.");
    const steps = await helpSteps(user);
    const values = ["5", "2", "4", "9"];
    expect(steps.map((s) => s.line)).toEqual([
      { values, ends: 0, span: null, working: null },
      { values, ends: 2, span: null, working: null },
      { values, ends: 2, span: "7", working: "9 − 2 = 7" },
    ]);
    steps.slice(0, 2).forEach((s) => {
      expect(s.text.replace(/^Steg \d av 3/, "")).not.toMatch(/\b7\b/);
      expect(s.description).not.toMatch(/\b7\b/);
    });
    expect(steps[0]?.description).toBe("En tallinje med tallene 5, 2, 4 og 9.");
    expect(steps[1]?.text).toContain("Det minste tallet er 2, og det største er 9.");
    expect(steps[1]?.description).toContain("Det minste tallet, 2, og det største, 9, er merket.");
    expect(steps[2]?.text).toContain("Variasjonsbredden er det største minus det minste: 9\u00a0−\u00a02 = 7.");
    expect(steps[2]?.description).toContain("Avstanden mellom dem, variasjonsbredden, er 7.");
    expect((await answer(user, "7")).dataset.status).toBe("correct");
  });

  it("names the sum, and the last number less the first", async () => {
    const user = await practise(MEDIUM);
    expect((await answer(user, "70")).textContent).toContain("Du har lagt sammen det største og det minste tallet.");
    expect((await answer(user, "-15")).textContent).toContain("Det er det siste tallet minus det første.");
    // 35 − 50 is −15: 15 is not what the learner did (Codex review).
    expect((await answer(user, "15")).textContent).toContain("Ikke riktig ennå.");
    expect((await answer(user, "25")).textContent).toContain("Ikke riktig ennå.");
    expect((await answer(user, "30")).dataset.status).toBe("correct");
  });

  it("takes a negative smallest away in brackets, in English", async () => {
    const user = await practise(LARGE, "en");
    expect((await answer(user, "4")).textContent).toContain("Mind the negative number.");
    const steps = await helpSteps(user);
    expect(steps[0]?.line.values).toEqual(["2", "0", "8", "−4"]);
    expect(steps[1]?.text).toContain("The smallest number is −4 and the largest is 8.");
    expect(steps[2]?.text).toContain("The range is the largest less the smallest: 8\u00a0−\u00a0(−4) = 12.");
    expect(steps[2]?.line.working).toBe("8 − (−4) = 12");
    expect((await answer(user, "12")).dataset.status).toBe("correct");
  });
});

describe("the number line", () => {
  const names = () =>
    screen.getAllByTestId("range-value").map((n) => ({
      text: n.textContent,
      x: Number(n.getAttribute("x")),
      y: Number(n.getAttribute("y")),
    }));

  it("puts crowded names in rows of their own", () => {
    // 97, 98, 99, and 100 lie 3 units apart on a line from 0 to 100: each needs a row (Codex review).
    render(<DataRangeFigure numbers={[97, 98, 99, 100]} />);
    const rows = names().map((n) => n.y);
    expect(new Set(rows).size).toBe(4);
  });

  it("keeps two names in one row only when they stand apart", () => {
    render(<DataRangeFigure numbers={[45, 50, 35, 10]} />);
    const all = names();
    for (const p of all)
      for (const q of all)
        if (p !== q && p.y === q.y) expect(Math.abs(p.x - q.x)).toBeGreaterThanOrEqual(46);
  });

  it("reaches 0 when every number is below it", () => {
    // -2, -8, -4, and -6: the line runs from -8 to 0, so the name of 0 stays inside the figure (Codex review).
    render(<DataRangeFigure numbers={[-2, -8, -4, -6]} />);
    const width = Number(screen.getByTestId("range-line").getAttribute("viewBox")?.split(" ")[2]);
    const zero = Number(screen.getByTestId("range-zero").getAttribute("x"));
    expect(zero).toBeGreaterThan(0);
    expect(zero).toBeLessThan(width);
  });
});

describe("the lesson", () => {
  it("steps through an authored question", async () => {
    const api = createFakeApi();
    const user = userEvent.setup();
    render(<StepVisual type="range" a={3} b={8} c={5} d={10} lang="nb" api={api} />);
    const next = await screen.findByTestId("step-visual-next");
    expect(screen.getByTestId("range-line").dataset.values).toBe("3 8 5 10");
    await user.click(next);
    await user.click(next);
    expect(screen.getAllByTestId("range-end")).toHaveLength(2);
    expect(api.calls).toContain("getVisualSteps range 3 8 5 10");
  });
});

describe("the self-check", () => {
  it("writes the questions in its summary, and says the numbers in words", async () => {
    const skill = rangeSkill(SMALL);
    const check: CheckDto = {
      id: "statistics.range.check",
      version: 1,
      skill: skill.id,
      title: { nb: "Variasjonsbredde", en: "Range" },
      scope: { nb: "Største minus minste.", en: "Largest less smallest." },
      questions: [
        { definition: SMALL, version: 1, seed: "1" },
        { definition: LARGE, version: 1, seed: "1" },
      ],
    };
    render(
      <App
        api={createFakeApi({ skills: [skill], checks: [check] })}
        initialPath={`/checks/${check.id}`}
      />,
    );
    const user = userEvent.setup();
    await user.click(await screen.findByTestId("check-start"));
    await screen.findByTestId("independent-question");
    await user.type(screen.getByTestId("answer"), "9");
    await user.click(screen.getByTestId("check-save"));
    await waitFor(() =>
      expect(screen.getByTestId("prompt").textContent).toContain("2, 0, 8 og −4"),
    );
    await user.type(screen.getByTestId("answer"), "12");
    await user.click(screen.getByTestId("check-save"));
    const summary = await screen.findByTestId("check-summary");
    expect(summary.textContent).toContain("Hva er variasjonsbredden til tallene 5, 2, 4 og 9?");
    expect(
      within(summary)
        .getAllByTestId("check-expression")
        .map((e) => e.querySelector(".mkx-visually-hidden")?.textContent),
    ).toEqual([
      // The summary groups its questions, the one answered right first.
      // A fourth number below 0 is said with its sign too.
      "Hva er variasjonsbredden til tallene 2, 0, 8 og minus 4?",
      "Hva er variasjonsbredden til tallene 5, 2, 4 og 9?",
    ]);
  });
});
