// specs/084: in how many ways one thing of each kind can be chosen. Practice, the grid as help, the lesson's visual, and the
// self-check. The service supplies every number and judges every answer.
import { cleanup, render, screen, within } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { afterEach, describe, expect, it } from "vitest";
import { accessibleQuestion, answerLabel, writtenQuestion } from "../src/components/math/MathExpr";
import { StepVisual } from "../src/components/math/StepVisual";
import { createFakeApi } from "./fakeApi";
import { combinations } from "./combinationsFake";
import { answer, helpSteps, practise, takeCheck, working } from "./topicPage";

afterEach(() => {
  cleanup();
  window.localStorage.clear();
  window.history.replaceState(null, "", "/");
});

const read = (panel: HTMLElement) => ({
  grids: within(panel).getAllByTestId("choice-grid").length,
  marked: within(panel).queryAllByTestId("choice-marked").length,
  plain: within(panel).queryAllByTestId("choice-square").length,
  hats: within(panel).queryAllByTestId("choice-hat").map((e) => e.textContent),
  label: within(panel).getByRole("img").getAttribute("aria-label"),
  working: working(panel),
});

describe("a question", () => {
  it("gives the number of each kind, two or three of them", () => {
    expect(writtenQuestion("nb", "combinations", 4, 3, 1)).toBe("Du har 4 gensere og 3 bukser. På hvor mange måter kan du velge én genser og én bukse?");
    expect(writtenQuestion("en", "combinations", 4, 3, 2)).toBe("You have 4 sweaters, 3 pairs of trousers, and 2 hats. In how many ways can you choose one sweater, one pair of trousers, and one hat?");
    expect(accessibleQuestion("nb", "combinations", 4, 3, 2)).toBe("Du har 4 gensere, 3 bukser og 2 luer. På hvor mange måter kan du velge én genser, én bukse og én lue?");
    expect(answerLabel("nb", "combinations", 3, 1)).toBe("Svar");
  });
});

describe("practice", () => {
  it("marks one sweater's column, and counts them all on the last step only", async () => {
    const user = await practise(combinations, "combinations-small");
    expect(screen.getByTestId("prompt").textContent).toContain("Du har 4 gensere og 3 bukser.");
    const steps = await helpSteps(user, 3, read);
    const grid = "Et rutenett med 4 gensere bortover og 3 bukser nedover.";
    expect(steps.map(({ all: _, ...step }) => step)).toEqual([
      { grids: 1, marked: 0, plain: 12, hats: [], label: grid, working: [] },
      { grids: 1, marked: 3, plain: 9, hats: [], label: `${grid} Ruta for den første genseren sammen med hver bukse er merket. Det er 3 ruter.`, working: [] },
      { grids: 1, marked: 12, plain: 0, hats: [], label: `${grid} Det er 12 ruter i alt.`, working: ["4 · 3 = 12"] },
    ]);
    expect((await answer(user, "12")).textContent).toContain("Riktig. Du kan velge på 12 måter.");
  });

  it("draws one grid for each hat on the last step, in English", async () => {
    const user = await practise(combinations, "combinations-large", "en");
    const steps = await helpSteps(user, 3, read);
    const grid = "A grid with 4 sweaters across and 3 pairs of trousers down.";
    expect(steps.map(({ all: _, ...step }) => step)).toEqual([
      { grids: 1, marked: 0, plain: 12, hats: [], label: grid, working: [] },
      { grids: 1, marked: 12, plain: 0, hats: [], label: `${grid} The grid has 12 squares.`, working: ["4 · 3 = 12"] },
      { grids: 2, marked: 24, plain: 0, hats: ["Hat 1", "Hat 2"], label: `${grid} There is one such grid for each of the 2 hats. The grid has 12 squares. There are 24 squares in all.`, working: ["4 · 3 = 12", "12 · 2 = 24"] },
    ]);
    expect((await answer(user, "24")).dataset.status).toBe("correct");
  });

  it("shows the question's own numbers before the first step", async () => {
    const user = await practise(combinations, "combinations-large");
    await user.click(screen.getByTestId("toggle-help"));
    expect((await screen.findByTestId("choice-across")).textContent).toBe("4 gensere bortover");
    expect(screen.getByTestId("choice-down").textContent).toBe("3 bukser nedover");
    expect(screen.getAllByTestId("choice-grid")).toHaveLength(1);
  });

  it("names the slips", async () => {
    const user = await practise(combinations, "combinations-large");
    for (const [text, feedback] of [
      ["9", "Du har lagt sammen."],
      ["3", "Så mange har du av ett av plaggene."],
      ["12", "Du har bare regnet med to av de tre slagene."],
      ["14", "Du har ganget to av tallene, men lagt til det tredje."],
      ["48", "Du har telt hver måte to ganger."],
      ["23", "Velg én genser"],
    ] as const)
      expect((await answer(user, text)).textContent).toContain(feedback);
  });
});

describe("the lesson and the self-check", () => {
  it("steps through authored numbers", async () => {
    const api = createFakeApi();
    const user = userEvent.setup();
    render(<StepVisual type="combinations" a={5} b={2} c={1} lang="nb" api={api} />);
    const next = await screen.findByTestId("step-visual-next");
    for (let i = 0; i < 2; i++) await user.click(next);
    expect(screen.getByTestId("choice-solved").textContent).toBe("5 · 2 = 10");
    expect(api.calls).toContain("getVisualSteps combinations 5 2 1");
  });

  it("writes the question and the answer in the summary", async () => {
    const summary = await takeCheck(combinations, "combinations-large", "9");
    expect(summary.textContent).toContain("Du har 4 gensere, 3 bukser og 2 luer.");
    expect(screen.getByTestId("check-correct-answer").textContent).toContain("24");
  });
});
