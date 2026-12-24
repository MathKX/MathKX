// specs/094: adding two-digit numbers. Practice, the tens and ones as help, the lesson's visual, and the self-check. The service
// supplies every number and judges every answer.
import { cleanup, render, screen, within } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { afterEach, describe, expect, it } from "vitest";
import { answerLabel, spokenQuestion, writtenQuestion } from "../src/components/math/MathExpr";
import { StepVisual } from "../src/components/math/StepVisual";
import { createFakeApi } from "./fakeApi";
import { twoDigitSum } from "./twoDigitSumFake";
import { answer, helpSteps, practise, takeCheck, working } from "./topicPage";

afterEach(() => {
  cleanup();
  window.localStorage.clear();
  window.history.replaceState(null, "", "/");
});

const read = (panel: HTMLElement) => ({
  tens: within(panel).queryAllByTestId("blocks-ten").length,
  ones: within(panel).queryAllByTestId("blocks-one").length,
  label: within(panel).getByRole("img").getAttribute("aria-label"),
  working: working(panel),
});

describe("a question", () => {
  it("is written as an addition, and said in words", () => {
    expect(writtenQuestion("nb", "two-digit-sum", 38, 45)).toBe("38 + 45");
    expect(spokenQuestion("nb", "two-digit-sum", 38, 45)).toBe("38 pluss 45. Hva er summen?");
    expect(answerLabel("nb", "two-digit-sum")).toBe("Svar");
  });
});

describe("practice", () => {
  it("adds the tens, then the ones, and gives the answer on the last step only", async () => {
    const user = await practise(twoDigitSum, "two-digit-sum-medium");
    const steps = await helpSteps(user, 3, read);
    const figure = { tens: 7, ones: 13, label: "38 er 3 tiere og 8 enere. 45 er 4 tiere og 5 enere." };
    expect(steps.map(({ all: _, ...step }) => step)).toEqual([
      { ...figure, working: ["30 + 40 = 70"] },
      { ...figure, working: ["30 + 40 = 70", "8 + 5 = 13"] },
      { ...figure, working: ["30 + 40 = 70", "8 + 5 = 13", "70 + 13 = 83"] },
    ]);
    expect((await answer(user, "83")).textContent).toContain("Riktig!");
  });

  it("goes above 100, in English", async () => {
    const user = await practise(twoDigitSum, "two-digit-sum-large", "en");
    const steps = await helpSteps(user, 3, read);
    expect(steps[2]?.working).toEqual(["60 + 50 = 110", "7 + 8 = 15", "110 + 15 = 125"]);
    expect(steps[2]?.label).toBe("67 is 6 tens and 7 ones. 58 is 5 tens and 8 ones.");
    expect((await answer(user, "125")).dataset.status).toBe("correct");
  });

  it.each([
    ["two-digit-sum-medium", [["73", "Du mangler én tier."], ["713", "ved siden av hverandre"], ["70", "Du har ikke fått med alt."], ["7", "Du har trukket fra."], ["84", "Du er én unna."], ["500", "Legg sammen tierne først"]]],
    ["two-digit-sum-small", [["49", "Legg sammen tierne først"], ["54", "Du har ikke fått med alt."]]],
  ] as const)("names the slips in %s", async (family, slips) => {
    const user = await practise(twoDigitSum, family);
    for (const [text, feedback] of slips) expect((await answer(user, text)).textContent).toContain(feedback);
  });
});

describe("the lesson and the self-check", () => {
  it.each([
    [12, 21, "12 er 1 tier og 2 enere. 21 er 2 tiere og 1 ener."],
    [11, 34, "11 er 1 tier og 1 ener. 34 er 3 tiere og 4 enere."],
  ])("steps through an authored addition, %i + %i", async (a, b, label) => {
    const api = createFakeApi();
    const user = userEvent.setup();
    render(<StepVisual type="two-digit-sum" a={a} b={b} lang="nb" api={api} />);
    const next = await screen.findByTestId("step-visual-next");
    for (let i = 0; i < 2; i++) await user.click(next);
    expect(screen.getByRole("img").getAttribute("aria-label")).toBe(label);
    expect(working(document.body)).toContain(a === 12 ? "30 + 3 = 33" : "40 + 5 = 45");
    expect(api.calls).toContain(`getVisualSteps two-digit-sum ${a} ${b}`);
  });

  it("writes the question and the answer in the summary", async () => {
    const summary = await takeCheck(twoDigitSum, "two-digit-sum-medium", "73");
    expect(summary.textContent).toContain("38 + 45");
    expect(screen.getByTestId("check-correct-answer").textContent).toContain("83");
  });
});
