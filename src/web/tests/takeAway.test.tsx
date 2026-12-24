// specs/093: subtraction within 20. Practice, the counters as help, the lesson's visual, and the self-check. The service supplies
// every number and judges every answer.
import { cleanup, render, screen, within } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { afterEach, describe, expect, it } from "vitest";
import { accessibleQuestion, answerLabel, spokenQuestion, writtenQuestion } from "../src/components/math/MathExpr";
import { StepVisual } from "../src/components/math/StepVisual";
import { createFakeApi } from "./fakeApi";
import { takeAway } from "./takeAwayFake";
import { answer, helpSteps, practise, takeCheck, working } from "./topicPage";

afterEach(() => {
  cleanup();
  window.localStorage.clear();
  window.history.replaceState(null, "", "/");
});

const read = (panel: HTMLElement) => ({
  left: within(panel).queryAllByTestId("counter-left").length,
  gone: within(panel).queryAllByTestId("counter-gone").length,
  label: within(panel).getByRole("img").getAttribute("aria-label"),
  working: working(panel),
});

describe("a question", () => {
  it("is written as a subtraction, and said in words to a screen reader", () => {
    expect(writtenQuestion("nb", "take-away", 13, 5)).toBe("13 − 5");
    expect(accessibleQuestion("nb", "take-away", 13, 5)).toBe("13 − 5");
    expect(spokenQuestion("nb", "take-away", 13, 5)).toBe("13 minus 5. Hva blir det?");
    expect(spokenQuestion("en", "take-away", 13, 5)).toBe("13 minus 5. What is the result?");
    expect(answerLabel("nb", "take-away")).toBe("Svar");
  });
});

describe("practice", () => {
  it("goes by way of ten across ten, and gives the answer on the last step only", async () => {
    const user = await practise(takeAway, "take-away-large");
    const steps = await helpSteps(user, 3, read);
    expect(steps.map(({ all: _, ...step }) => step)).toEqual([
      { left: 10, gone: 3, label: "13 brikker i tierrammer. 3 av dem er strøket.", working: [] },
      { left: 8, gone: 5, label: "13 brikker i tierrammer. 5 av dem er strøket.", working: [] },
      { left: 8, gone: 5, label: "13 brikker i tierrammer. 5 av dem er strøket.", working: ["13 − 5 = 8"] },
    ]);
    expect((await answer(user, "8")).textContent).toContain("Riktig!");
  });

  it("takes them away at once within ten, in English", async () => {
    const user = await practise(takeAway, "take-away-small", "en");
    const steps = await helpSteps(user, 3, read);
    expect(steps.map(({ all: _, ...step }) => step)).toEqual([
      { left: 7, gone: 0, label: "7 counters in ten-frames. None of them are crossed out.", working: [] },
      { left: 4, gone: 3, label: "7 counters in ten-frames. 3 of them are crossed out.", working: [] },
      { left: 4, gone: 3, label: "7 counters in ten-frames. 3 of them are crossed out.", working: ["7 − 3 = 4"] },
    ]);
    expect((await answer(user, "4")).dataset.status).toBe("correct");
  });

  it.each([
    ["take-away-large", [["18", "Du har lagt sammen."], ["12", "Start på 13, og ta bort 5. Gå først ned til 10."], ["7", "Du er én unna."], ["3", "Start på 13, og ta bort 5."]]],
    ["take-away-medium", [["21", "Du har lagt sammen."], ["14", "Du er én unna."], ["7", "Start på 17, og ta bort 4."]]],
  ] as const)("names the slips in %s", async (family, slips) => {
    const user = await practise(takeAway, family);
    for (const [text, feedback] of slips) expect((await answer(user, text)).textContent).toContain(feedback);
  });
});

describe("the lesson and the self-check", () => {
  it("steps through an authored subtraction", async () => {
    const api = createFakeApi();
    const user = userEvent.setup();
    render(<StepVisual type="take-away" a={16} b={9} lang="nb" api={api} />);
    const next = await screen.findByTestId("step-visual-next");
    for (let i = 0; i < 2; i++) await user.click(next);
    expect(screen.getByTestId("take-away-solved").textContent).toBe("16 − 9 = 7");
    expect(api.calls).toContain("getVisualSteps take-away 16 9");
  });

  it("writes the question and the answer in the summary", async () => {
    const summary = await takeCheck(takeAway, "take-away-large", "12");
    expect(summary.textContent).toContain("13 − 5");
    expect(screen.getByTestId("check-correct-answer").textContent).toContain("8");
  });
});
