// specs/095: subtracting two-digit numbers. Practice, the jumps as help, the lesson's visual, and the self-check. The service
// supplies every number and judges every answer.
import { cleanup, render, screen, within } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { afterEach, describe, expect, it } from "vitest";
import { answerLabel, spokenQuestion, writtenQuestion } from "../src/components/math/MathExpr";
import { StepVisual } from "../src/components/math/StepVisual";
import { createFakeApi } from "./fakeApi";
import { twoDigitDifference } from "./twoDigitDifferenceFake";
import { answer, helpSteps, practise, takeCheck, working } from "./topicPage";

afterEach(() => {
  cleanup();
  window.localStorage.clear();
  window.history.replaceState(null, "", "/");
});

const read = (panel: HTMLElement) => ({
  numbers: within(panel).getAllByTestId("jump-number").map((n) => n.textContent),
  jumps: within(panel).getAllByTestId("jump-by").map((n) => n.textContent),
  label: within(panel).getByRole("img").getAttribute("aria-label"),
  working: working(panel),
});

describe("a question", () => {
  it("is written as a subtraction, and said in words", () => {
    expect(writtenQuestion("nb", "two-digit-difference", 52, 28)).toBe("52 − 28");
    expect(spokenQuestion("nb", "two-digit-difference", 52, 28)).toBe("52 minus 28. Hva blir det?");
    expect(answerLabel("nb", "two-digit-difference")).toBe("Svar");
  });
});

describe("practice", () => {
  it("jumps back by way of whole tens, and gives the answer on the last step only", async () => {
    const user = await practise(twoDigitDifference, "two-digit-difference-medium");
    const steps = await helpSteps(user, 3, read);
    expect(steps.map(({ all: _, ...step }) => step)).toEqual([
      { numbers: ["52", "32"], jumps: ["−20"], label: "Tallinje. Start på 52. Hopp 20 tilbake til 32.", working: ["52 − 20 = 32"] },
      { numbers: ["52", "32", "30"], jumps: ["−20", "−2"], label: "Tallinje. Start på 52. Hopp 20 tilbake til 32. Hopp 2 tilbake til 30.", working: ["52 − 20 = 32", "32 − 2 = 30"] },
      { numbers: ["52", "32", "30", "24"], jumps: ["−20", "−2", "−6"], label: "Tallinje. Start på 52. Hopp 20 tilbake til 32. Hopp 2 tilbake til 30. Hopp 6 tilbake til 24.", working: ["52 − 20 = 32", "32 − 2 = 30", "30 − 6 = 24"] },
    ]);
    expect((await answer(user, "24")).textContent).toContain("Riktig!");
  });

  it("takes the ones away at once when there are enough, in English", async () => {
    const user = await practise(twoDigitDifference, "two-digit-difference-small", "en");
    const steps = await helpSteps(user, 2, read);
    expect(steps[1]?.working).toEqual(["57 − 20 = 37", "37 − 3 = 34"]);
    expect(steps[1]?.label).toBe("Number line. Start at 57. Jump back 20 to 37. Jump back 3 to 34.");
    expect((await answer(user, "34")).dataset.status).toBe("correct");
  });

  it.each([
    ["two-digit-difference-medium", [["80", "Du har lagt sammen."], ["34", "Du er 10 unna."], ["32", "Ta bort både tierne og enerne i 28."], ["36", "Det er enerne i 28 som skal bort"], ["25", "Du er én unna."], ["50", "Start på 52. Ta bort tierne i 28 først"]]],
    ["two-digit-difference-small", [["54", "Ta bort både tierne og enerne i 23."], ["42", "Start på 57."]]],
  ] as const)("names the slips in %s", async (family, slips) => {
    const user = await practise(twoDigitDifference, family);
    for (const [text, feedback] of slips) expect((await answer(user, text)).textContent).toContain(feedback);
  });
});

describe("the lesson and the self-check", () => {
  it("steps through an authored subtraction, from the number to start at", async () => {
    const api = createFakeApi();
    const user = userEvent.setup();
    render(<StepVisual type="two-digit-difference" a={114} b={36} lang="nb" api={api} />);
    const next = await screen.findByTestId("step-visual-next");
    for (let i = 0; i < 2; i++) await user.click(next);
    expect(working(document.body)).toEqual(["114 − 30 = 84", "84 − 4 = 80", "80 − 2 = 78"]);
    expect(api.calls).toContain("getVisualSteps two-digit-difference 114 36");
  });

  it("writes the question and the answer in the summary", async () => {
    const summary = await takeCheck(twoDigitDifference, "two-digit-difference-medium", "36");
    expect(summary.textContent).toContain("52 − 28");
    expect(screen.getByTestId("check-correct-answer").textContent).toContain("24");
  });
});
