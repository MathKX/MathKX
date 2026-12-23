// specs/078: a circle's diameter or radius from its circumference. Practice, the straightened circumference as help, the lesson's
// visual, and the self-check. The service supplies every number and judges every answer.
import { cleanup, render, screen, within } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { afterEach, describe, expect, it } from "vitest";
import { answerHint, answerLabel, spokenQuestion, writtenQuestion } from "../src/components/math/MathExpr";
import { StepVisual } from "../src/components/math/StepVisual";
import { circleMeasure } from "./circleMeasureFake";
import { createFakeApi } from "./fakeApi";
import { answer, helpSteps, practise, takeCheck, working } from "./topicPage";

afterEach(() => {
  cleanup();
  window.localStorage.clear();
  window.history.replaceState(null, "", "/");
});

const read = (panel: HTMLElement) => ({
  drawn: within(panel).getByTestId("circle-figure").dataset.values,
  label: within(panel).getByRole("img").getAttribute("aria-label"),
  working: working(panel),
});

describe("a question", () => {
  it("says the circumference and which length is asked for", () => {
    expect(spokenQuestion("nb", "circle-diameter", 3140, 1)).toBe("En sirkel har omkrets 31,4 cm. Hvor lang er diameteren i centimeter? Bruk 3,14 for pi.");
    expect(spokenQuestion("en", "circle-diameter", 2512, 2)).toBe("A circle has a circumference of 25.12 cm. How long is its radius in centimetres? Use 3.14 for pi.");
    expect(writtenQuestion("nb", "circle-diameter", 2512, 2)).toBe("Radien til en sirkel med omkrets 25,12 cm");
    expect(writtenQuestion("en", "circle-diameter", 3140, 1)).toBe("The diameter of a circle with a circumference of 31.4 cm");
    expect(answerLabel("nb", "circle-diameter")).toBe("Svar i cm");
    expect(answerHint("nb", "circle-diameter")).toBeUndefined(); // every answer is whole
  });
});

describe("practice", () => {
  it("shows how many times the diameter fits, and gives it only on the last step", async () => {
    const user = await practise(circleMeasure, "circle-diameter-small");
    const prompt = screen.getByTestId("prompt");
    expect(within(prompt).getByTestId("circle-figure").dataset).toMatchObject({ values: "diameter ?", around: "31,4 cm" });
    expect(prompt.textContent).toContain("Hvor lang er diameteren? Bruk 3,14 for π.");
    const steps = await helpSteps(user, 3, read);
    const around = "En sirkel med omkrets 31,4 cm. Under sirkelen er omkretsen rettet ut til en linje.";
    const fits = `${around} Langs linjen får diameteren plass 3 ganger, og det er litt igjen.`;
    expect(steps.map(({ drawn, label, working }) => ({ drawn, label, working }))).toEqual([
      { drawn: "diameter ?", label: `${around} Diameteren er merket med et spørsmålstegn.`, working: [] },
      { drawn: "diameter ? unrolled", label: `${fits} Diameteren er merket med et spørsmålstegn.`, working: ["3,14 · ? = 31,4"] },
      { drawn: "diameter 10 unrolled", label: `${fits} Diameteren er 10 cm.`, working: ["3,14 · 10 = 31,4", "31,4 : 3,14 = 10"] },
    ]);
    steps.slice(0, 2).forEach((step) => expect(step.all).not.toMatch(/\b10\b/));
    expect((await answer(user, "10 cm")).textContent).toContain("Riktig. Lengden er 10 cm.");
  });

  it("halves the diameter when the radius is asked for, in English", async () => {
    const user = await practise(circleMeasure, "circle-diameter-large", "en");
    expect(screen.getByTestId("prompt").textContent).toContain("How long is the radius? Use 3.14 for π.");
    const steps = await helpSteps(user, 4, read);
    expect(steps.map(({ drawn, working }) => ({ drawn, working }))).toEqual([
      { drawn: "radius ?", working: [] },
      { drawn: "diameter ? unrolled", working: ["3.14 · ? = 25.12"] },
      { drawn: "diameter 8 unrolled", working: ["3.14 · 8 = 25.12", "25.12 ÷ 3.14 = 8"] },
      { drawn: "diameter 8 unrolled", working: ["3.14 · 8 = 25.12", "25.12 ÷ 3.14 = 8", "8 ÷ 2 = 4"] },
    ]);
    expect(steps[0]?.label).toContain("The radius is marked with a question mark.");
    expect(steps[3]?.label).toContain("The radius is 4 cm.");
    expect((await answer(user, "4")).dataset.status).toBe("correct");
  });

  it("names the slips", async () => {
    const user = await practise(circleMeasure, "circle-diameter-small");
    for (const [text, feedback] of [
      ["5", "blandet diameteren og radien"],
      ["98,596", "Du har ganget med 3,14."],
      ["10,5", "Du har delt på 3 i stedet for 3,14."],
      ["28,26", "Du har trukket fra 3,14."],
      ["100", "kommaet står feil"],
      ["9,99", "Du er svært nær."],
      ["2", "Del omkretsen på 3,14"],
    ] as const)
      expect((await answer(user, text)).textContent).toContain(feedback);
  });
});

describe("the lesson and the self-check", () => {
  it("steps through an authored circumference", async () => {
    const api = createFakeApi();
    const user = userEvent.setup();
    render(<StepVisual type="circle-diameter" a={2512} b={2} lang="nb" api={api} />);
    const next = await screen.findByTestId("step-visual-next");
    for (let i = 0; i < 3; i++) await user.click(next);
    expect(screen.getByTestId("circle-measure-solved").textContent).toBe("8 : 2 = 4");
    expect(api.calls).toContain("getVisualSteps circle-diameter 2512 2");
  });

  it("writes the question and the answer in the summary", async () => {
    const summary = await takeCheck(circleMeasure, "circle-diameter-large", "8");
    expect(summary.textContent).toContain("Radien til en sirkel med omkrets 25,12 cm");
    expect(screen.getByTestId("check-correct-answer").textContent).toContain("4");
  });
});
