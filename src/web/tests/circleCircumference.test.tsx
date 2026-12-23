// specs/076: the circumference of a circle. Practice, the circle as help, the lesson's visual, and the self-check. The service
// supplies every number and judges every answer.
import { cleanup, render, screen, waitFor, within } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { afterEach, describe, expect, it } from "vitest";
import type { CheckDto } from "../src/api/types";
import { App } from "../src/App";
import { answerHint, answerInputMode, answerLabel, spokenQuestion, writtenQuestion } from "../src/components/math/MathExpr";
import { StepVisual } from "../src/components/math/StepVisual";
import { circleSkill } from "./circleFake";
import { createFakeApi } from "./fakeApi";

afterEach(() => {
  cleanup();
  window.localStorage.clear();
  window.history.replaceState(null, "", "/");
});

const SMALL = "geometry.circle-circumference.circle-small"; // diameter 5: 15.7
const LARGE = "geometry.circle-circumference.circle-large"; // radius 3: 18.84

async function practise(definition: string, lang?: "en") {
  if (lang) window.localStorage.setItem("mathkx.language.v1", lang);
  const skill = circleSkill(definition);
  render(<App api={createFakeApi({ skills: [skill] })} initialPath={`/practice/${skill.id}`} />);
  await screen.findByTestId("prompt");
  return userEvent.setup();
}

async function answer(user: ReturnType<typeof userEvent.setup>, text: string) {
  const field = screen.getByTestId("answer");
  await user.clear(field);
  await user.type(field, text);
  await user.click(screen.getByTestId("check"));
  return screen.findByTestId("result");
}

/** Each step of the help: what is drawn, how it is described, its working, and everything it says. */
async function helpSteps(user: ReturnType<typeof userEvent.setup>, count: number) {
  await user.click(screen.getByTestId("toggle-help"));
  const panel = await screen.findByTestId("help-panel");
  const steps: { drawn: string | undefined; label: string | null; working: (string | null)[]; all: string }[] = [];
  let previous: string | null = null;
  for (let i = 0; i < count; i++) {
    await user.click(within(panel).getByTestId("help-next"));
    await waitFor(() => expect(within(panel).getByTestId("help-step-text").textContent).not.toBe(previous));
    previous = within(panel).getByTestId("help-step-text").textContent;
    const figure = within(panel).getByTestId("circle-figure");
    steps.push({ drawn: figure.dataset.values, label: figure.getAttribute("aria-label"), working: [...panel.querySelectorAll(".mkx-cuboid__working")].map((line) => line.textContent), all: panel.textContent ?? "" });
  }
  return steps;
}

describe("a question", () => {
  it("says which length is given, and is answered in cm with a decimal", () => {
    expect(spokenQuestion("nb", "circle-circumference", 5, 1)).toBe("En sirkel har diameter 5 cm. Hvor lang er omkretsen i centimeter? Bruk 3,14 for pi.");
    expect(spokenQuestion("en", "circle-circumference", 3, 2)).toBe("A circle has a radius of 3 cm. How long is its circumference in centimetres? Use 3.14 for pi.");
    expect(writtenQuestion("nb", "circle-circumference", 3, 2)).toBe("Omkretsen av en sirkel med radius 3 cm");
    expect(writtenQuestion("en", "circle-circumference", 5, 1)).toBe("The circumference of a circle with a diameter of 5 cm");
    expect(answerLabel("nb", "circle-circumference")).toBe("Svar i cm");
    expect(answerInputMode("circle-circumference")).toBe("decimal");
    expect(answerHint("nb", "circle-circumference")).toBe("Skriv svaret med komma, slik: 40,25");
  });
});

describe("practice", () => {
  it("draws the circle, lays the diameter along its circumference, and gives the length only on the last step", async () => {
    const user = await practise(SMALL);
    const prompt = screen.getByTestId("prompt");
    const question = within(prompt).getByTestId("circle-figure");
    expect(question.getAttribute("aria-hidden")).toBe("true"); // the words beside it say the same
    expect(question.dataset.values).toBe("diameter 5");
    expect(within(prompt).getByTestId("circle-length").textContent).toBe("5 cm");
    expect(prompt.textContent).toContain("Hvor lang er omkretsen? Bruk 3,14 for π.");
    const steps = await helpSteps(user, 3);
    const line = "En sirkel med diameter 5 cm. Under sirkelen er omkretsen rettet ut til en linje. Langs den får diameteren på 5 cm plass 3 ganger, og det er litt igjen.";
    expect(steps.map(({ drawn, label, working }) => ({ drawn, label, working }))).toEqual([
      { drawn: "diameter 5", label: "En sirkel med diameter 5 cm.", working: [] },
      { drawn: "diameter 5 unrolled", label: line, working: ["3 · 5 = 15"] },
      { drawn: "diameter 5 unrolled", label: `${line} Omkretsen er 15,7 cm.`, working: ["3 · 5 = 15", "3,14 · 5 = 15,7"] },
    ]);
    steps.slice(0, 2).forEach((step) => expect(step.all).not.toContain("15,7"));
    expect(screen.getAllByTestId("circle-across").map((part) => part.textContent)).toEqual(["5 cm", "5 cm", "5 cm"]);
    expect((await answer(user, "15,7")).textContent).toContain("Riktig. Omkretsen er 15,7 cm.");
  });

  it("finds the diameter first when the radius is given, in English", async () => {
    const user = await practise(LARGE, "en");
    expect(within(screen.getByTestId("prompt")).getByTestId("circle-figure").dataset.values).toBe("radius 3");
    const steps = await helpSteps(user, 4);
    expect(steps.map(({ drawn, working }) => ({ drawn, working }))).toEqual([
      { drawn: "radius 3", working: [] },
      { drawn: "diameter 6", working: ["2 · 3 = 6"] },
      { drawn: "diameter 6 unrolled", working: ["2 · 3 = 6", "3 · 6 = 18"] },
      { drawn: "diameter 6 unrolled", working: ["2 · 3 = 6", "3 · 6 = 18", "3.14 · 6 = 18.84"] },
    ]);
    expect(steps[3]?.label).toBe("A circle with a radius of 3 cm. The diameter is 6 cm. Under the circle, the circumference is straightened to a line. The diameter of 6 cm fits 3 times along it, and a little is left. The circumference is 18.84 cm.");
    expect((await answer(user, "18.84")).dataset.status).toBe("correct");
  });

  it("names the slips", async () => {
    const user = await practise(SMALL);
    for (const [text, feedback] of [
      ["7,85", "Det er bare halve omkretsen."],
      ["31,4", "Du vet allerede diameteren"],
      ["19,625", "19,625 er hvor mange kvadratcentimeter arealet er."],
      ["15", "Du har ganget diameteren med 3."],
      ["8,14", "Du har lagt til 3,14."],
      ["157", "kommaet står feil"],
      ["15,71", "Du er svært nær."],
      ["20", "Finn diameteren, og gang den med 3,14."],
      ["-15,7", "Finn diameteren, og gang den med 3,14."],
    ] as const)
      expect((await answer(user, text)).textContent).toContain(feedback);
    // More decimals than the service reads (PR 159 review).
    expect((await answer(user, "15,7000000001")).dataset.status).toBe("invalid-response");
  });
});

describe("the lesson", () => {
  it("steps through an authored circle", async () => {
    const api = createFakeApi();
    const user = userEvent.setup();
    render(<StepVisual type="circle-circumference" a={3} b={2} lang="nb" api={api} />);
    const next = await screen.findByTestId("step-visual-next");
    expect(screen.getByTestId("circle-figure").dataset.values).toBe("radius 3");
    for (let i = 0; i < 3; i++) await user.click(next);
    expect(screen.getByTestId("circle-solved").textContent).toBe("3,14 · 6 = 18,84");
    expect(api.calls).toContain("getVisualSteps circle-circumference 3 2");
  });
});

describe("the self-check", () => {
  it("writes the questions and the answers in its summary", async () => {
    const skill = circleSkill(SMALL);
    const check: CheckDto = { id: "geometry.circle-circumference.check", version: 1, skill: skill.id, title: skill.name, scope: { nb: "Sirkler.", en: "Circles." }, questions: [{ definition: SMALL, version: 1, seed: "1" }] };
    render(<App api={createFakeApi({ skills: [skill], checks: [check] })} initialPath={`/checks/${check.id}`} />);
    const user = userEvent.setup();
    await user.click(await screen.findByTestId("check-start"));
    await screen.findByTestId("independent-question");
    await user.type(screen.getByTestId("answer"), "7,85");
    await user.click(screen.getByTestId("check-save"));
    expect((await screen.findByTestId("check-correct-answer")).textContent).toContain("15,7");
    expect(screen.getByTestId("check-summary").textContent).toContain("Omkretsen av en sirkel med diameter 5 cm");
    expect(screen.getByTestId("check-your-answer").textContent).toContain("7,85");
  });
});
