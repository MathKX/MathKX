// specs/079: the volume of a cylinder. Practice, the bottom layer as help, the lesson's visual, and the self-check. The service
// supplies every number and judges every answer.
import { cleanup, render, screen, within } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { afterEach, describe, expect, it } from "vitest";
import { answerLabel, spokenQuestion, writtenQuestion } from "../src/components/math/MathExpr";
import { StepVisual } from "../src/components/math/StepVisual";
import { createFakeApi } from "./fakeApi";
import { cylinder } from "./cylinderFake";
import { answer, helpSteps, practise, takeCheck, working } from "./topicPage";

afterEach(() => {
  cleanup();
  window.localStorage.clear();
  window.history.replaceState(null, "", "/");
});

const read = (panel: HTMLElement) => ({
  drawn: within(panel).getByTestId("cylinder-figure").dataset.values,
  layer: within(panel).queryByTestId("cylinder-layer")?.dataset.share ?? null,
  label: within(panel).getByRole("img").getAttribute("aria-label"),
  working: working(panel),
});

describe("a question", () => {
  it("says the height and which length is given, and is answered in cm³", () => {
    expect(spokenQuestion("nb", "cylinder-volume", 6, 8, 1)).toBe("En sylinder har diameter 6 cm og høyde 8 cm. Hvor stort er volumet i kubikkcentimeter? Bruk 3,14 for pi.");
    expect(spokenQuestion("en", "cylinder-volume", 4, 5, 2)).toBe("A cylinder has a radius of 4 cm and a height of 5 cm. How large is its volume in cubic centimetres? Use 3.14 for pi.");
    expect(writtenQuestion("nb", "cylinder-volume", 4, 5, 2)).toBe("Volumet av en sylinder med radius 4 cm og høyde 5 cm");
    expect(writtenQuestion("en", "cylinder-volume", 6, 8, 1)).toBe("The volume of a cylinder with a diameter of 6 cm and a height of 8 cm");
    expect(answerLabel("nb", "cylinder-volume")).toBe("Svar i cm³");
  });
});

describe("practice", () => {
  it("marks the bottom layer, and gives the volume only on the last step", async () => {
    const user = await practise(cylinder, "cylinder-volume-small");
    const prompt = screen.getByTestId("prompt");
    expect(within(prompt).getByTestId("cylinder-figure").dataset.values).toBe("radius 4 5");
    expect(prompt.textContent).toContain("Hvor stort er volumet? Bruk 3,14 for π.");
    const steps = await helpSteps(user, 3, read);
    const given = "En sylinder med radius 4 cm og høyde 5 cm.";
    const bottom = `${given} Bunnen har arealet 50,24 cm². Det nederste laget, 1 cm høyt, er merket.`;
    expect(steps.map(({ all: _, ...step }) => step)).toEqual([
      { drawn: "radius 4 5", layer: null, label: given, working: [] },
      { drawn: "radius 4 5", layer: "1/5", label: bottom, working: ["3,14 · 4 · 4 = 50,24"] },
      { drawn: "radius 4 5", layer: "1/5", label: `${bottom} Volumet er 251,2 cm³.`, working: ["3,14 · 4 · 4 = 50,24", "50,24 · 5 = 251,2"] },
    ]);
    steps.slice(0, 2).forEach((step) => expect(step.all).not.toContain("251,2"));
    expect((await answer(user, "251,2 cm³")).textContent).toContain("Riktig. Volumet er 251,2 cm³.");
  });

  it("finds the radius first when the diameter is given, in English", async () => {
    const user = await practise(cylinder, "cylinder-volume-large", "en");
    const steps = await helpSteps(user, 4, read);
    expect(steps.map(({ drawn, working }) => ({ drawn, working }))).toEqual([
      { drawn: "diameter 6 8", working: [] },
      { drawn: "radius 3 8", working: ["6 ÷ 2 = 3"] },
      { drawn: "radius 3 8", working: ["6 ÷ 2 = 3", "3.14 · 3 · 3 = 28.26"] },
      { drawn: "radius 3 8", working: ["6 ÷ 2 = 3", "3.14 · 3 · 3 = 28.26", "28.26 · 8 = 226.08"] },
    ]);
    expect(steps[1]?.label).toBe("A cylinder with a diameter of 6 cm and a height of 8 cm. The radius is 3 cm.");
    expect((await answer(user, "226.08")).dataset.status).toBe("correct");
  });

  it("names the slips", async () => {
    const user = await practise(cylinder, "cylinder-volume-small");
    for (const [text, feedback] of [
      ["125,6", "125,6 er arealet av den krumme siden"],
      ["62,8", "bare én gang"],
      ["1004,8", "Du har brukt diameteren som radius."],
      ["50,24", "50,24 cm² er arealet av bunnen."],
      ["80", "Gang også med 3,14."],
      ["240", "Du har brukt 3 for π."],
      ["55,24", "Du har lagt høyden til"],
      ["2512", "kommaet står feil"],
      ["251", "Du er svært nær."],
      ["1", "Finn først arealet av bunnen"],
    ] as const)
      expect((await answer(user, text)).textContent).toContain(feedback);
  });
});

describe("the lesson and the self-check", () => {
  it("steps through an authored cylinder", async () => {
    const api = createFakeApi();
    const user = userEvent.setup();
    render(<StepVisual type="cylinder-volume" a={6} b={8} c={1} lang="nb" api={api} />);
    const next = await screen.findByTestId("step-visual-next");
    for (let i = 0; i < 3; i++) await user.click(next);
    expect(screen.getByTestId("cylinder-solved").textContent).toBe("28,26 · 8 = 226,08");
    expect(api.calls).toContain("getVisualSteps cylinder-volume 6 8 1");
  });

  it("writes the question and the answer in the summary", async () => {
    const summary = await takeCheck(cylinder, "cylinder-volume-large", "28,26");
    expect(summary.textContent).toContain("Volumet av en sylinder med diameter 6 cm og høyde 8 cm");
    expect(screen.getByTestId("check-correct-answer").textContent).toContain("226,08");
  });
});
