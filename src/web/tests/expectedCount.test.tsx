// specs/101: how many times something can be expected. Practice, the bar of draws as help, the lesson's visual, and the self-check. The
// service supplies every number and judges every answer.
import { cleanup, render, screen, within } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { afterEach, describe, expect, it } from "vitest";
import { accessibleQuestion, answerLabel, writtenQuestion } from "../src/components/math/MathExpr";
import { StepVisual } from "../src/components/math/StepVisual";
import { createFakeApi } from "./fakeApi";
import { expectedCount } from "./expectedCountFake";
import { answer, helpSteps, practise, takeCheck, working } from "./topicPage";

afterEach(() => {
  cleanup();
  window.localStorage.clear();
  window.history.replaceState(null, "", "/");
});

const read = (panel: HTMLElement) => ({
  marked: within(panel).queryAllByTestId("draws-marked").length,
  plain: within(panel).queryAllByTestId("draws-part").length,
  red: within(panel).getByTestId("draws-red").textContent,
  label: within(panel).getByRole("img").getAttribute("aria-label"),
  working: working(panel).map((line) => line?.replaceAll("\u00a0", " ")),
});

describe("a question", () => {
  it("says what is drawn, that it is put back, and how many times", () => {
    const nb = "I en pose er det 3 røde og 2 blå kuler. Du trekker en tilfeldig kule, ser på fargen og legger den tilbake. Dette gjør du 50 ganger. Omtrent hvor mange ganger kan du forvente å få en rød kule?";
    expect(writtenQuestion("nb", "expected-count", 3, 2, 50)).toBe(nb);
    expect(accessibleQuestion("nb", "expected-count", 3, 2, 50)).toBe(nb);
    expect(writtenQuestion("en", "expected-count", 3, 2, 50)).toContain("You do this 50 times. About how many times can you expect to get a red ball?");
    expect(answerLabel("nb", "expected-count")).toBe("Svar");
  });
});

describe("practice", () => {
  it("shares the draws among the balls, and gives the red ones on the last step only", async () => {
    const user = await practise(expectedCount, "expected-count-small");
    expect(screen.getByTestId("prompt").textContent).toContain("I en pose er det 3 røde og 2 blå kuler.");
    const steps = await helpSteps(user, 3, read);
    const bar = "En stripe for 50 trekninger, delt i 5 like store deler. 3 av delene er merket. De står for de røde kulene.";
    const asked = "Hvor mange trekninger de merkede delene er til sammen, er merket med spørsmålstegn.";
    expect(steps.map(({ all: _, ...step }) => step)).toEqual([
      { marked: 3, plain: 2, red: "røde: ?", label: `${bar} ${asked}`, working: [] },
      { marked: 3, plain: 2, red: "røde: ?", label: `${bar} Hver del er 10 trekninger. ${asked}`, working: ["50 : 5 = 10"] },
      { marked: 3, plain: 2, red: "røde: 30", label: `${bar} Hver del er 10 trekninger. De merkede delene er 30 trekninger til sammen.`, working: ["50 : 5 = 10", "10 · 3 = 30"] },
    ]);
    steps.slice(0, 2).forEach((step) => expect(step.all).not.toContain("30"));
    expect((await answer(user, "30")).textContent).toContain("Riktig! Du kan forvente en rød kule omtrent 30 ganger. Det behøver ikke bli nøyaktig så mange.");
  });

  it("works with more balls, in English", async () => {
    const user = await practise(expectedCount, "expected-count-large", "en");
    expect((await helpSteps(user, 3, read))[2]).toMatchObject({ marked: 8, plain: 12, working: ["100 ÷ 20 = 5", "5 · 8 = 40"] });
    expect((await answer(user, "40")).dataset.status).toBe("correct");
  });

  it("names the slips", async () => {
    const user = await practise(expectedCount, "expected-count-small");
    for (const [text, feedback] of [
      ["20", "Så mange ganger kan du forvente en blå kule."],
      ["10", "Det er bare én av de like store delene."],
      ["25", "Det er halvparten av trekningene."],
      ["150", "Det får du hvis du ganger antall trekninger med 3."],
      ["75", "Det får du hvis du deler på antall blå kuler."],
      ["3", "Det er antall røde kuler i posen."],
      ["28", "Finn hvor stor del av kulene som er røde"],
    ] as const)
      expect((await answer(user, text)).textContent).toContain(feedback);
  });
});

describe("the lesson and the self-check", () => {
  it("steps through an authored bag", async () => {
    const api = createFakeApi();
    const user = userEvent.setup();
    render(<StepVisual type="expected-count" a={8} b={12} c={100} lang="nb" api={api} />);
    const next = await screen.findByTestId("step-visual-next");
    for (let i = 0; i < 2; i++) await user.click(next);
    expect(read(document.body).working).toEqual(["100 : 20 = 5", "5 · 8 = 40"]);
    expect(api.calls).toContain("getVisualSteps expected-count 8 12 100");
  });

  it("writes the question and the answer in the summary", async () => {
    const summary = await takeCheck(expectedCount, "expected-count-large", "50");
    expect(summary.textContent).toContain("I en pose er det 8 røde og 12 blå kuler.");
    expect(screen.getByTestId("check-correct-answer").textContent).toContain("40");
  });
});
