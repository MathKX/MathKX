// specs/077: the area of a circle. Practice, the pieces as help, the lesson's visual, and the self-check. The service supplies
// every number and judges every answer.
import { cleanup, render, screen, within } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { afterEach, describe, expect, it } from "vitest";
import { answerInputMode, answerLabel, spokenQuestion, writtenQuestion } from "../src/components/math/MathExpr";
import { StepVisual } from "../src/components/math/StepVisual";
import { circleArea } from "./circleAreaFake";
import { createFakeApi } from "./fakeApi";
import { answer, helpSteps, practise, takeCheck, working } from "./topicPage";

afterEach(() => {
  cleanup();
  window.localStorage.clear();
  window.history.replaceState(null, "", "/");
});

const read = (panel: HTMLElement) => ({
  drawn: (within(panel).queryByTestId("circle-pieces") ?? within(panel).getByTestId("circle-figure")).dataset.values,
  label: within(panel).getByRole("img").getAttribute("aria-label"),
  working: working(panel),
});

describe("a question", () => {
  it("says which length is given, and is answered in cm² with a decimal", () => {
    expect(spokenQuestion("nb", "circle-area", 8, 1)).toBe("En sirkel har diameter 8 cm. Hvor stort er arealet i kvadratcentimeter? Bruk 3,14 for pi.");
    expect(spokenQuestion("en", "circle-area", 3, 2)).toBe("A circle has a radius of 3 cm. How large is its area in square centimetres? Use 3.14 for pi.");
    expect(writtenQuestion("nb", "circle-area", 3, 2)).toBe("Arealet av en sirkel med radius 3 cm");
    expect(writtenQuestion("en", "circle-area", 8, 1)).toBe("The area of a circle with a diameter of 8 cm");
    expect(answerLabel("nb", "circle-area")).toBe("Svar i cm²");
    expect(answerInputMode("circle-area")).toBe("decimal");
  });
});

describe("practice", () => {
  it("lays the circle's pieces side by side, and gives the area only on the last step", async () => {
    const user = await practise(circleArea, "circle-area-small");
    const prompt = screen.getByTestId("prompt");
    expect(within(prompt).getByTestId("circle-figure").dataset.values).toBe("radius 3");
    expect(prompt.textContent).toContain("Hvor stort er arealet? Bruk 3,14 for π.");
    const steps = await helpSteps(user, 3, read);
    const pieces = "En sirkel med radius 3 cm. Under sirkelen ligger bitene ved siden av hverandre, annenhver opp og ned. Sammen er de nesten et rektangel som er 9,42 cm langt og 3 cm høyt.";
    expect(steps.map(({ drawn, label, working }) => ({ drawn, label, working }))).toEqual([
      { drawn: "radius 3", label: "En sirkel med radius 3 cm.", working: [] },
      { drawn: "3 9.42", label: pieces, working: ["3,14 · 3 = 9,42"] },
      { drawn: "3 9.42", label: `${pieces} Arealet er 28,26 cm².`, working: ["3,14 · 3 = 9,42", "9,42 · 3 = 28,26"] },
    ]);
    steps.slice(0, 2).forEach((step) => expect(step.all).not.toContain("28,26"));
    expect(screen.getAllByTestId("circle-piece")).toHaveLength(16);
    expect((await answer(user, "28,26 cm²")).textContent).toContain("Riktig. Arealet er 28,26 cm².");
  });

  it("finds the radius first when the diameter is given, in English", async () => {
    const user = await practise(circleArea, "circle-area-large", "en");
    const steps = await helpSteps(user, 4, read);
    expect(steps.map(({ drawn, working }) => ({ drawn, working }))).toEqual([
      { drawn: "diameter 8", working: [] },
      { drawn: "radius 4", working: ["8 ÷ 2 = 4"] },
      { drawn: "4 12.56", working: ["8 ÷ 2 = 4", "3.14 · 4 = 12.56"] },
      { drawn: "4 12.56", working: ["8 ÷ 2 = 4", "3.14 · 4 = 12.56", "12.56 · 4 = 50.24"] },
    ]);
    expect(steps[1]?.label).toBe("A circle with a diameter of 8 cm. The radius is 4 cm.");
    expect((await answer(user, "50.24")).dataset.status).toBe("correct");
  });

  it("names the slips", async () => {
    const user = await practise(circleArea, "circle-area-small");
    for (const [text, feedback] of [
      ["18,84", "18,84 er hvor mange centimeter omkretsen er."],
      ["9,42", "bare én gang"],
      ["113,04", "Du har brukt diameteren som radius."],
      ["9", "Gang også med 3,14."],
      ["27", "Du har brukt 3 for π."],
      ["282,6", "kommaet står feil"],
      ["28", "Du er svært nær."],
      ["1", "Finn radien, gang den med seg selv"],
    ] as const)
      expect((await answer(user, text)).textContent).toContain(feedback);
  });
});

describe("the lesson and the self-check", () => {
  it("steps through an authored circle", async () => {
    const api = createFakeApi();
    const user = userEvent.setup();
    render(<StepVisual type="circle-area" a={8} b={1} lang="nb" api={api} />);
    const next = await screen.findByTestId("step-visual-next");
    for (let i = 0; i < 3; i++) await user.click(next);
    expect(screen.getByTestId("circle-area-solved").textContent).toBe("12,56 · 4 = 50,24");
    expect(api.calls).toContain("getVisualSteps circle-area 8 1");
  });

  it("writes the question and the answer in the summary", async () => {
    const summary = await takeCheck(circleArea, "circle-area-small", "18,84");
    expect(summary.textContent).toContain("Arealet av en sirkel med radius 3 cm");
    expect(screen.getByTestId("check-correct-answer").textContent).toContain("28,26");
  });
});
