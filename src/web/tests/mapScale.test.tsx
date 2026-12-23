// specs/082: a length from the scale of a map or a drawing. Practice, the line as help, the lesson's visual, and the self-check.
// The service supplies every number and judges every answer.
import { cleanup, render, screen, within } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { afterEach, describe, expect, it } from "vitest";
import { accessibleQuestion, answerHint, answerLabel, spokenQuestion, writtenQuestion } from "../src/components/math/MathExpr";
import { StepVisual } from "../src/components/math/StepVisual";
import { createFakeApi } from "./fakeApi";
import { mapScale } from "./mapScaleFake";
import { answer, helpSteps, practise, takeCheck, working } from "./topicPage";

afterEach(() => {
  cleanup();
  window.localStorage.clear();
  window.history.replaceState(null, "", "/");
});

const plain = (text: string | null | undefined) => text?.replace(/\u00a0/g, " ");
const read = (panel: HTMLElement) => ({
  paper: within(panel).getByTestId("map-scale-paper").textContent,
  real: within(panel).getByTestId("map-scale-real").textContent,
  each: within(panel).queryByTestId("map-scale-each")?.textContent,
  ticks: within(panel).queryAllByTestId("map-scale-tick").length,
  label: plain(within(panel).getByRole("img").getAttribute("aria-label")),
  working: working(panel),
});

describe("a question", () => {
  it("gives the scale and one length, and names the unit asked for", () => {
    expect(plain(spokenQuestion("nb", "map-scale", 6, 50000, 1))).toBe("På et kart i målestokken 1 til 50 000 er en vei 6 centimeter lang. Hvor mange kilometer lang er veien i virkeligheten?");
    expect(plain(accessibleQuestion("en", "map-scale", 14, 200, 2))).toBe("A building is 14 metres long. How many centimetres long is it on a drawing with the scale 1 to 200?");
    expect(plain(writtenQuestion("nb", "map-scale", 2250, 25000, 2))).toBe("En vei er 2,25 km lang. Hvor mange cm lang er den på et kart i målestokken 1 : 25 000?");
    expect(plain(writtenQuestion("en", "map-scale", 7, 200, 1))).toBe("On a drawing with the scale 1 : 200, a building is 7 cm long. How many metres long is the building in reality?");
    expect([1, 2].flatMap((c) => [200, 50000].map((b) => answerLabel("nb", "map-scale", b, c)))).toEqual(["Svar i m", "Svar i km", "Svar i cm", "Svar i cm"]);
    // Only the kilometres may be a decimal.
    expect([1, 2].flatMap((c) => [200, 50000].map((b) => answerHint("nb", "map-scale", b, c) === undefined))).toEqual([true, false, true, true]);
  });
});

describe("practice", () => {
  it("marks 1 cm of the line, and gives the real length only on the last step", async () => {
    const user = await practise(mapScale, "map-scale-medium");
    expect(plain(screen.getByTestId("prompt").textContent)).toContain("På et kart i målestokken 1 : 50 000 er en vei 6 cm lang.");
    expect(screen.getByLabelText("Svar i km")).toBeTruthy();
    const steps = await helpSteps(user, 3, read);
    const given = "Et kart i målestokken 1 til 50 000. Lengden er 6 cm på papiret.";
    const asked = `${given} Lengden i virkeligheten er merket med et spørsmålstegn.`;
    const one = "Den første centimeteren er merket. Den er 0,5 km i virkeligheten.";
    const paper = "På papiret: 6 cm";
    expect(steps.map(({ all: _, ...step }) => step)).toEqual([
      { paper, real: "I virkeligheten: ? km", each: undefined, ticks: 5, label: asked, working: [] },
      { paper, real: "I virkeligheten: ? km", each: "0,5 km", ticks: 5, label: `${asked} ${one}`, working: [] },
      { paper, real: "I virkeligheten: 3 km", each: "0,5 km", ticks: 5, label: `${given} Lengden er 3 km i virkeligheten. ${one}`, working: ["6 · 0,5 = 3"] },
    ]);
    expect((await answer(user, "3")).textContent).toContain("Riktig. Svaret er 3.");
  });

  it("does not cut the line into centimetres before their number is found, in English", async () => {
    const user = await practise(mapScale, "map-scale-large", "en");
    const steps = await helpSteps(user, 3, read);
    expect(steps.map(({ paper, real, each, ticks, working }) => ({ paper, real, each, ticks, working }))).toEqual([
      { paper: "On paper: ? cm", real: "In reality: 2.25 km", each: undefined, ticks: 0, working: [] },
      { paper: "On paper: ? cm", real: "In reality: 2.25 km", each: "0.25 km", ticks: 0, working: [] },
      { paper: "On paper: 9 cm", real: "In reality: 2.25 km", each: "0.25 km", ticks: 8, working: ["2.25 ÷ 0.25 = 9"] },
    ]);
    expect(steps[1]?.label).toContain("The length on paper is marked with a question mark.");
    expect((await answer(user, "9")).dataset.status).toBe("correct");
  });

  it("shows the question's own numbers before the first step", async () => {
    const user = await practise(mapScale, "map-scale-large");
    await user.click(screen.getByTestId("toggle-help"));
    expect((await screen.findByTestId("map-scale-real")).textContent).toBe("I virkeligheten: 2,25 km");
    expect(screen.getByTestId("map-scale-paper").textContent).toBe("På papiret: ? cm");
  });

  it("names the slips from paper to reality", async () => {
    const user = await practise(mapScale, "map-scale-medium");
    for (const [text, feedback] of [
      ["300000", "i en mindre enhet"],
      ["3000", "i en mindre enhet"],
      ["0,5", "Så lang er 1 cm på papiret i virkeligheten."],
      ["12", "Du har delt."],
      ["6,5", "Du har lagt sammen."],
      ["30", "for stort eller for lite"],
      ["5", "Finn først hvor langt 1 cm på papiret er"],
    ] as const)
      expect((await answer(user, text)).textContent).toContain(feedback);
  });

  it("names the slips from reality to paper", async () => {
    const user = await practise(mapScale, "map-scale-large");
    for (const [text, feedback] of [
      ["2,25", "Det er lengden i virkeligheten."],
      ["225000", "Det er lengden i virkeligheten."],
      ["0,5625", "Du har ganget."],
      ["0,25", "Så lang er 1 cm på papiret i virkeligheten."],
    ] as const)
      expect((await answer(user, text)).textContent).toContain(feedback);
  });
});

describe("the lesson and the self-check", () => {
  it("steps through an authored length", async () => {
    const api = createFakeApi();
    const user = userEvent.setup();
    render(<StepVisual type="map-scale" a={7} b={200} c={1} lang="nb" api={api} />);
    const next = await screen.findByTestId("step-visual-next");
    for (let i = 0; i < 2; i++) await user.click(next);
    expect(screen.getByTestId("map-scale-solved").textContent).toBe("7 · 2 = 14");
    expect(api.calls).toContain("getVisualSteps map-scale 7 200 1");
  });

  it("writes the question and the answer in the summary", async () => {
    const summary = await takeCheck(mapScale, "map-scale-large", "2,25");
    expect(plain(summary.textContent)).toContain("En vei er 2,25 km lang. Hvor mange cm lang er den på et kart i målestokken 1 : 25 000?");
    expect(plain(summary.textContent)).toContain("Hvor mange centimeter lang er den på et kart i målestokken 1 til 25 000?"); // for a screen reader
    expect(screen.getByTestId("check-correct-answer").textContent).toContain("9");
  });
});
