// specs/098: dividing larger numbers. Practice, the split rectangle as help, the lesson's visual, and the self-check. The service
// supplies every number and judges every answer.
import { cleanup, render, screen, within } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { afterEach, describe, expect, it } from "vitest";
import { answerLabel, spokenQuestion, writtenQuestion } from "../src/components/math/MathExpr";
import { StepVisual } from "../src/components/math/StepVisual";
import { createFakeApi } from "./fakeApi";
import { twoDigitQuotient } from "./twoDigitQuotientFake";
import { answer, helpSteps, practise, takeCheck, working } from "./topicPage";

afterEach(() => {
  cleanup();
  window.localStorage.clear();
  window.history.replaceState(null, "", "/");
});

const read = (panel: HTMLElement) => ({
  held: within(panel).queryAllByTestId("split-part").map((n) => n.textContent),
  long: within(panel).queryAllByTestId("split-length").map((n) => n.textContent),
  label: within(panel).getByRole("img").getAttribute("aria-label"),
  working: working(panel).map((line) => line?.replaceAll("\u00a0", " ")),
});

describe("a question", () => {
  it("is written with the language's own division sign, and said in words", () => {
    expect(writtenQuestion("nb", "two-digit-quotient", 84, 6)).toBe("84 : 6");
    expect(writtenQuestion("en", "two-digit-quotient", 84, 6)).toBe("84 ÷ 6");
    expect(spokenQuestion("nb", "two-digit-quotient", 84, 6)).toBe("84 delt på 6. Hva blir det?");
    expect(answerLabel("nb", "two-digit-quotient")).toBe("Svar");
  });

  it("shows the language's own sign in practice", async () => {
    await practise(twoDigitQuotient, "two-digit-quotient-medium", "en");
    expect(screen.getByTestId("prompt").textContent).toContain("÷");
  });
});

describe("practice", () => {
  it("splits the number, divides each part, and gives the answer on the last step only", async () => {
    const user = await practise(twoDigitQuotient, "two-digit-quotient-large");
    const steps = await helpSteps(user, 4, read);
    const [split, first, second] = ["Rektangel med høyde 4. Det er delt i to deler på 120 og 36.", "Delen på 120 har lengde 30.", "Delen på 36 har lengde 9."];
    const held = ["120", "36"];
    expect(steps.map(({ all: _, ...step }) => step)).toEqual([
      { held, long: [], label: split, working: [] },
      { held, long: ["30"], label: `${split} ${first}`, working: ["120 : 4 = 30"] },
      { held, long: ["30", "9"], label: `${split} ${first} ${second}`, working: ["120 : 4 = 30", "36 : 4 = 9"] },
      { held, long: ["30", "9"], label: `${split} ${first} ${second}`, working: ["120 : 4 = 30", "36 : 4 = 9", "30 + 9 = 39"] },
    ]);
    expect((await answer(user, "39")).textContent).toContain("Riktig!");
  });

  it("works in English", async () => {
    const user = await practise(twoDigitQuotient, "two-digit-quotient-small", "en");
    const steps = await helpSteps(user, 4, read);
    expect(steps[0]?.all).toContain("Split 48 into 40 and 8. Both can be divided by 4.");
    expect(steps[3]?.working).toEqual(["40 ÷ 4 = 10", "8 ÷ 4 = 2", "10 + 2 = 12"]);
    expect((await answer(user, "12")).dataset.status).toBe("correct");
  });

  it("names the slips", async () => {
    const user = await practise(twoDigitQuotient, "two-digit-quotient-medium");
    for (const [text, feedback] of [
      ["384", "Du har ganget."],
      ["20", "Det er bare en del av svaret."],
      ["21", "Det blir tiere til overs når du deler tierne."],
      ["204", "ved siden av hverandre"],
      ["14", "10 for høyt eller for lavt"],
      ["25", "Gang svaret ditt med 4, og se om du får 96."],
      ["50", "Del 96 i to tall som 4 går opp i"],
    ] as const)
      expect((await answer(user, text)).textContent).toContain(feedback);
  });
});

describe("the lesson and the self-check", () => {
  it("steps through an authored division", async () => {
    const api = createFakeApi();
    const user = userEvent.setup();
    render(<StepVisual type="two-digit-quotient" a={84} b={6} lang="nb" api={api} />);
    const next = await screen.findByTestId("step-visual-next");
    for (let i = 0; i < 3; i++) await user.click(next);
    expect(read(document.body).working).toEqual(["60 : 6 = 10", "24 : 6 = 4", "10 + 4 = 14"]);
    expect(api.calls).toContain("getVisualSteps two-digit-quotient 84 6");
  });

  it("writes the question and the answer in the summary", async () => {
    const summary = await takeCheck(twoDigitQuotient, "two-digit-quotient-medium", "21");
    expect(summary.textContent).toContain("96 : 4");
    expect(screen.getByTestId("check-correct-answer").textContent).toContain("24");
  });
});
