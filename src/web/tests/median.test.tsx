// specs/056: the median of four numbers. Practice, the number line as help, the lesson's visual, and the self-check.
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
import { MedianFigure } from "../src/components/math/MedianLine";
import { StepVisual } from "../src/components/math/StepVisual";
import { createFakeApi } from "./fakeApi";
import { medianSkill } from "./medianFake";

afterEach(() => {
  cleanup();
  window.localStorage.clear();
  window.history.replaceState(null, "", "/");
});

const SMALL = "statistics.median.median-small"; // 4, 8, 2, and 9: median 6
const MEDIUM = "statistics.median.median-medium"; // 15, 10, 25, and 40: median 20
const LARGE = "statistics.median.median-large"; // 8, -8, -6, and 2: median -2

async function practise(definition: string, lang?: "en") {
  if (lang) window.localStorage.setItem("mathkx.language.v1", lang);
  const skill = medianSkill(definition);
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
  values: within(root).getAllByTestId("median-value").map((n) => n.textContent),
  middle: within(root).queryAllByTestId("median-middle").length,
  mark: within(root).queryAllByTestId("median-mark").length,
  span: within(root).queryByTestId("median-span")?.textContent ?? null,
  working: within(root).queryByTestId("median-working")?.textContent ?? null,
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
        .getByTestId("median-line")
        .getAttribute("aria-label"),
    });
  }
  return steps;
}

describe("a question", () => {
  it("is said and written in words, and has no unit", () => {
    expect(spokenQuestion("nb", "median", 4, 8, 2, 9)).toBe(
      "Hva er medianen til tallene 4, 8, 2 og 9?",
    );
    expect(spokenQuestion("en", "median", 4, 8, 2, 9)).toBe(
      "What is the median of the numbers 4, 8, 2, and 9?",
    );
    expect(writtenQuestion("nb", "median", 8, -8, -6, 2)).toBe(
      "Hva er medianen til tallene 8, −8, −6 og 2?",
    );
    expect(accessibleQuestion("nb", "median", 4, 8, 2, 9)).toBe(
      "Hva er medianen til tallene 4, 8, 2 og 9?",
    );
    expect(answerLabel("nb", "median")).toBe("Svar");
  });
});

describe("practice", () => {
  it("marks the numbers, then the two in the middle, and the median only on the last step", async () => {
    const user = await practise(SMALL);
    // A median can be below 0, so the field opens a keyboard with a minus sign.
    expect(screen.getByTestId("answer").getAttribute("inputmode")).toBe("text");
    expect((await answer(user, "8")).textContent).toContain("Det er et av de to tallene i midten.");
    const steps = await helpSteps(user);
    const values = ["4", "8", "2", "9"];
    expect(steps.map((s) => s.line)).toEqual([
      { values, middle: 0, mark: 0, span: null, working: null },
      { values, middle: 2, mark: 0, span: null, working: null },
      { values, middle: 2, mark: 1, span: "6", working: "(4 + 8) : 2 = 12 : 2 = 6" },
    ]);
    steps.slice(0, 2).forEach((s) => {
      expect(s.text.replace(/^Steg \d av 3/, "")).not.toMatch(/\b6\b/);
      expect(s.description).not.toMatch(/\b6\b/);
    });
    expect(steps[0]?.description).toBe("En tallinje med tallene 4, 8, 2 og 9.");
    expect(steps[1]?.text).toContain("I rekkefølge er tallene 2, 4, 8 og 9. De to i midten er 4 og 8.");
    expect(steps[1]?.description).toContain("De to tallene i midten, 4 og 8, er merket.");
    expect(steps[2]?.text).toContain("Midt mellom 4 og 8 ligger (4\u00a0+\u00a08)\u00a0:\u00a02 = 12\u00a0:\u00a02 = 6. Medianen er 6.");
    expect(steps[2]?.description).toContain("Medianen, 6, er merket midt mellom dem.");
    expect((await answer(user, "6")).dataset.status).toBe("correct");
  });

  it("names the sum, the numbers out of order, and the mean", async () => {
    const user = await practise(MEDIUM);
    expect((await answer(user, "40")).textContent).toContain("Du har lagt sammen de to tallene i midten.");
    // 10 and 25 stand in the middle of the question, but 15 and 25 are the two in the middle.
    expect((await answer(user, "35")).textContent).toContain("Ikke riktig ennå.");
    expect((await answer(user, "15")).textContent).toContain("Det er et av de to tallene i midten.");
    expect((await answer(user, "20")).dataset.status).toBe("correct");
  });

  it("finds a median below 0, in English", async () => {
    const user = await practise(LARGE, "en");
    expect((await answer(user, "-7")).textContent).toContain("Put the numbers in order first.");
    expect((await answer(user, "-1")).textContent).toContain("That is the mean of all four numbers.");
    const steps = await helpSteps(user);
    expect(steps[0]?.line.values).toEqual(["8", "−8", "−6", "2"]);
    expect(steps[1]?.text).toContain("In order, the numbers are −8, −6, 2, and 8. The two in the middle are −6 and 2.");
    expect(steps[2]?.text).toContain("Midway between −6 and 2 lies (−6\u00a0+\u00a02)\u00a0÷\u00a02 = −4\u00a0÷\u00a02 = −2. The median is −2.");
    expect(steps[2]?.line.working).toBe("(−6 + 2) ÷ 2 = −4 ÷ 2 = −2");
    expect((await answer(user, "−2")).dataset.status).toBe("correct");
  });
});

describe("the number line", () => {
  const names = () =>
    screen.getAllByTestId("median-value").map((n) => ({
      text: n.textContent,
      x: Number(n.getAttribute("x")),
      y: Number(n.getAttribute("y")),
    }));

  it("puts crowded names in rows of their own", () => {
    // 97, 98, 99, and 100 lie 3 units apart on a line from 0 to 100: each needs a row (Codex review).
    render(<MedianFigure numbers={[97, 98, 99, 100]} />);
    const rows = names().map((n) => n.y);
    expect(new Set(rows).size).toBe(4);
  });

  it("keeps two names in one row only when they stand apart", () => {
    render(<MedianFigure numbers={[45, 50, 35, 10]} />);
    const all = names();
    for (const p of all)
      for (const q of all)
        if (p !== q && p.y === q.y) expect(Math.abs(p.x - q.x)).toBeGreaterThanOrEqual(46);
  });

  it("marks the median below the line, where the two in the middle cannot hide it", () => {
    // 92, 94, 96, and 100: the median 95 lies 3 units from each of the two in the middle (Codex review).
    render(<MedianFigure numbers={[92, 94, 96, 100]} low={94} high={96} x={95} />);
    const point = screen.getAllByTestId("median-middle")[0];
    const mark = screen.getByTestId("median-mark").getAttribute("d") ?? "";
    const top = Number(mark.split(" ")[2]);
    expect(top).toBeGreaterThan(Number(point?.getAttribute("cy")) + Number(point?.getAttribute("r")));
  });

  it("reaches 0 when every number is below it", () => {
    // -2, -8, -4, and -6: the line runs from -8 to 0, so the name of 0 stays inside the figure (Codex review).
    render(<MedianFigure numbers={[-2, -8, -4, -6]} />);
    const width = Number(screen.getByTestId("median-line").getAttribute("viewBox")?.split(" ")[2]);
    const zero = Number(screen.getByTestId("median-zero").getAttribute("x"));
    expect(zero).toBeGreaterThan(0);
    expect(zero).toBeLessThan(width);
  });
});

describe("the lesson", () => {
  it("steps through an authored question", async () => {
    const api = createFakeApi();
    const user = userEvent.setup();
    render(<StepVisual type="median" a={9} b={2} c={5} d={10} lang="nb" api={api} />);
    const next = await screen.findByTestId("step-visual-next");
    expect(screen.getByTestId("median-line").dataset.values).toBe("9 2 5 10");
    await user.click(next);
    await user.click(next);
    expect(screen.getAllByTestId("median-middle")).toHaveLength(2);
    expect(screen.getByTestId("median-span").textContent).toBe("7");
    expect(api.calls).toContain("getVisualSteps median 9 2 5 10");
  });
});

describe("the self-check", () => {
  it("writes the questions in its summary, and says the numbers in words", async () => {
    const skill = medianSkill(SMALL);
    const check: CheckDto = {
      id: "statistics.median.check",
      version: 1,
      skill: skill.id,
      title: { nb: "Median", en: "Median" },
      scope: { nb: "Finn medianen til fire tall.", en: "Find the median of four numbers." },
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
    await user.type(screen.getByTestId("answer"), "8");
    await user.click(screen.getByTestId("check-save"));
    await waitFor(() =>
      expect(screen.getByTestId("prompt").textContent).toContain("8, −8, −6 og 2"),
    );
    await user.type(screen.getByTestId("answer"), "-2");
    await user.click(screen.getByTestId("check-save"));
    const summary = await screen.findByTestId("check-summary");
    expect(summary.textContent).toContain("Hva er medianen til tallene 4, 8, 2 og 9?");
    expect(
      within(summary)
        .getAllByTestId("check-expression")
        .map((e) => e.querySelector(".mkx-visually-hidden")?.textContent),
    ).toEqual([
      // The summary groups its questions, the one answered right first.
      // Each number below 0 is said with its sign, the third as well as the second.
      "Hva er medianen til tallene 8, minus 8, minus 6 og 2?",
      "Hva er medianen til tallene 4, 8, 2 og 9?",
    ]);
  });
});
