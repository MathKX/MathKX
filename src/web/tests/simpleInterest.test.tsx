// specs/083: the interest on an amount. Practice, the bar as help, the lesson's visual, and the self-check. The service supplies
// every number and judges every answer.
import { cleanup, render, screen, within } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { afterEach, describe, expect, it } from "vitest";
import { accessibleQuestion, answerHint, answerLabel, writtenQuestion } from "../src/components/math/MathExpr";
import { StepVisual } from "../src/components/math/StepVisual";
import { createFakeApi } from "./fakeApi";
import { simpleInterest } from "./simpleInterestFake";
import { answer, helpSteps, practise, takeCheck, working } from "./topicPage";

afterEach(() => {
  cleanup();
  window.localStorage.clear();
  window.history.replaceState(null, "", "/");
});

const plain = (text: string | null | undefined) => text?.replace(/\u00a0/g, " ");
const read = (panel: HTMLElement) => ({
  above: within(panel).getByTestId("interest-above").textContent,
  under: within(panel).queryByTestId("interest-under")?.textContent,
  each: within(panel).queryAllByTestId("interest-each").map((e) => e.textContent),
  parts: [within(panel).queryAllByTestId("interest-marked").length, within(panel).queryAllByTestId("interest-rest").length],
  label: plain(within(panel).getByRole("img").getAttribute("aria-label")),
  working: working(panel),
});

describe("a question", () => {
  it("gives the amount, the rate, and the time in years or months", () => {
    expect(plain(writtenQuestion("nb", "simple-interest", 2000, 4, 36))).toBe("Du setter 2000 kr i banken til 4 % rente i året, og tar ut renten hvert år. Hvor mange kroner får du i rente til sammen på 3 år?");
    expect(plain(writtenQuestion("en", "simple-interest", 3000, 6, 8))).toBe("You put 3000 kr in the bank at 6% interest a year. How many kroner of interest do you get in 8 months?");
    expect(plain(accessibleQuestion("nb", "simple-interest", 3000, 6, 8))).toBe("Du setter 3000 kroner i banken til 6 prosent rente i året. Hvor mange kroner får du i rente på 8 måneder?");
    expect(answerLabel("nb", "simple-interest", 4, 36)).toBe("Svar i kr");
    expect(answerHint("nb", "simple-interest", 4, 36)).toBeUndefined();
  });
});

describe("practice", () => {
  it("finds the interest for one year first, and for all of them on the last step only", async () => {
    const user = await practise(simpleInterest, "simple-interest-medium");
    const steps = await helpSteps(user, 3, read);
    const given = "2000 kr i banken til 4 % rente i året. Stripen er delt i 3 år.";
    const asked = "Renten for hele tiden er merket med spørsmålstegn.";
    expect(steps.map(({ all: _, ...step }) => step)).toEqual([
      { above: "3 år: ? kr", under: undefined, each: ["?kr", "?kr", "?kr"], parts: [3, 0], label: `${given} Renten for ett år er merket med spørsmålstegn. ${asked}`, working: [] },
      { above: "3 år: ? kr", under: undefined, each: ["80kr", "80kr", "80kr"], parts: [3, 0], label: `${given} Renten for ett år er 80 kr. ${asked}`, working: ["2000 : 100 · 4 = 80"] },
      { above: "3 år: 240 kr", under: undefined, each: ["80kr", "80kr", "80kr"], parts: [3, 0], label: `${given} Renten for ett år er 80 kr. Renten for hele tiden er 240 kr.`, working: ["2000 : 100 · 4 = 80", "3 · 80 = 240"] },
    ]);
    expect((await answer(user, "240 kr")).textContent).toContain("Riktig. Renten er 240 kr.");
  });

  it("takes the months as equal parts of a year, in English", async () => {
    const user = await practise(simpleInterest, "simple-interest-large", "en");
    const steps = await helpSteps(user, 3, read);
    expect(steps.map(({ above, under, each, parts, working }) => ({ above, under, each, parts, working }))).toEqual([
      { above: "1 year: ? kr", under: "8 months: ? kr", each: [], parts: [2, 1], working: [] },
      { above: "1 year: 180 kr", under: "8 months: ? kr", each: [], parts: [2, 1], working: ["3000 ÷ 100 · 6 = 180"] },
      { above: "1 year: 180 kr", under: "8 months: 120 kr", each: ["60kr", "60kr"], parts: [2, 1], working: ["3000 ÷ 100 · 6 = 180", "180 ÷ 3 · 2 = 120"] },
    ]);
    expect(steps[0]?.label).toContain("The bar is one year, divided into 3 equal parts. 2 of them are marked. That is 8 months.");
    expect(steps[2]?.label).toContain("The interest for each marked part is 60 kr.");
    expect((await answer(user, "120")).dataset.status).toBe("correct");
  });

  it("shows the question's own numbers before the first step", async () => {
    const user = await practise(simpleInterest, "simple-interest-large");
    await user.click(screen.getByTestId("toggle-help"));
    expect((await screen.findByTestId("interest-under")).textContent).toBe("8 måneder: ? kr");
    expect([screen.getAllByTestId("interest-marked").length, screen.getAllByTestId("interest-rest").length]).toEqual([8, 4]); // the months of a year
  });

  it("names the slips for years", async () => {
    const user = await practise(simpleInterest, "simple-interest-medium");
    for (const [text, feedback] of [
      ["80", "Det er renten for ett år."],
      ["2240", "Det er renten og beløpet i banken til sammen."],
      ["249,73", "Du har regnet med rente av renten også."],
      ["12", "Det er hvor mange prosent det blir for hele tiden."],
      ["24000", "Del på 100."],
      ["24", "for stort eller for lite"],
      ["241", "Finn først renten for ett år."],
    ] as const)
      expect((await answer(user, text)).textContent).toContain(feedback);
  });

  it("names the slips for months", async () => {
    const user = await practise(simpleInterest, "simple-interest-large");
    for (const [text, feedback] of [
      ["1440", "Du har ganget årets rente med antall måneder."],
      ["144", "som om et år har 10 måneder"],
      ["180", "Det er renten for ett år."],
    ] as const)
      expect((await answer(user, text)).textContent).toContain(feedback);
  });
});

describe("the lesson and the self-check", () => {
  it("steps through an authored amount", async () => {
    const api = createFakeApi();
    const user = userEvent.setup();
    render(<StepVisual type="simple-interest" a={5000} b={3} c={6} lang="nb" api={api} />);
    const next = await screen.findByTestId("step-visual-next");
    for (let i = 0; i < 2; i++) await user.click(next);
    expect(screen.getByTestId("interest-solved").textContent).toBe("150 : 2 = 75");
    expect(screen.queryByTestId("interest-each")).toBeNull();
    expect(api.calls).toContain("getVisualSteps simple-interest 5000 3 6");
  });

  it("writes the question in the summary, and says it in words", async () => {
    const summary = await takeCheck(simpleInterest, "simple-interest-large", "180");
    expect(plain(summary.textContent)).toContain("Du setter 3000 kr i banken til 6 % rente i året.");
    expect(plain(summary.textContent)).toContain("Du setter 3000 kroner i banken til 6 prosent rente i året.");
    expect(screen.getByTestId("check-correct-answer").textContent).toContain("120");
  });
});
