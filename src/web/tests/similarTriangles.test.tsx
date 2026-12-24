// specs/099: sides of similar triangles. Practice, the marked pair as help, the lesson's visual, and the self-check. The service
// supplies every number and judges every answer.
import { cleanup, render, screen, within } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { afterEach, describe, expect, it } from "vitest";
import { answerLabel, spokenQuestion, writtenQuestion } from "../src/components/math/MathExpr";
import { StepVisual } from "../src/components/math/StepVisual";
import { createFakeApi } from "./fakeApi";
import { similarTriangles } from "./similarTrianglesFake";
import { answer, helpSteps, practise, takeCheck, working } from "./topicPage";

afterEach(() => {
  cleanup();
  window.localStorage.clear();
  window.history.replaceState(null, "", "/");
});

const read = (panel: HTMLElement) => ({
  long: within(panel).getAllByTestId("similar-length").map((n) => n.textContent),
  marked: within(panel).queryAllByTestId("similar-marked").length,
  label: within(panel).getByRole("img").getAttribute("aria-label"),
  working: working(panel).map((line) => line?.replaceAll("\u00a0", " ")),
});

describe("a question", () => {
  it("says which sides match, and is answered in cm", () => {
    expect(spokenQuestion("nb", "similar-triangles", 4, 6, 12)).toBe(
      "To trekanter er formlike. Den første har sider på 4 cm og 6 cm. I den andre er siden på 12 cm den som svarer til 4 cm. Hvor mange centimeter er siden som svarer til 6 cm?",
    );
    expect(writtenQuestion("nb", "similar-triangles", 4, 6, 12)).toBe("Formlike trekanter: 4 cm svarer til 12 cm. Hva svarer 6 cm til?");
    expect(writtenQuestion("en", "similar-triangles", 20, 12, 5)).toBe("Similar triangles: 20 cm matches 5 cm. What does 12 cm match?");
    expect(answerLabel("nb", "similar-triangles")).toBe("Svar i cm");
  });
});

describe("practice", () => {
  it("marks the pair, finds the number of times, and gives the side on the last step only", async () => {
    const user = await practise(similarTriangles, "similar-triangles-small");
    const prompt = screen.getByTestId("prompt");
    expect(within(prompt).getAllByTestId("similar-length").map((n) => n.textContent)).toEqual(["4 cm", "6 cm", "12 cm", "?"]);
    expect(within(prompt).queryByTestId("similar-marked")).toBeNull();
    expect(prompt.textContent).toContain("Trekantene er formlike. Hvor lang er siden merket med spørsmålstegn?");
    const steps = await helpSteps(user, 3, read);
    const last = "Siden som svarer til 6 cm, er merket med spørsmålstegn.";
    const given = "To formlike trekanter. Den første har sider på 4 cm og 6 cm. I den andre er siden på 12 cm den som svarer til 4 cm. Sidene på 4 cm og 12 cm er merket.";
    const times = `${given} Sidene er 3 ganger så lange i den andre trekanten.`;
    const asked = ["4 cm", "6 cm", "12 cm", "?"];
    expect(steps.map(({ all: _, ...step }) => step)).toEqual([
      { long: asked, marked: 2, label: `${given} ${last}`, working: [] },
      { long: asked, marked: 2, label: `${times} ${last}`, working: ["12 : 4 = 3"] },
      { long: ["4 cm", "6 cm", "12 cm", "18 cm"], marked: 2, label: `${times} Siden som svarer til 6 cm, er 18 cm.`, working: ["12 : 4 = 3", "6 · 3 = 18"] },
    ]);
    steps.slice(0, 2).forEach((step) => expect(step.all).not.toContain("18"));
    expect((await answer(user, "18 cm")).textContent).toContain("Riktig! Siden er 18 cm.");
  });

  it("divides when the second triangle is smaller, in English", async () => {
    const user = await practise(similarTriangles, "similar-triangles-medium", "en");
    const steps = await helpSteps(user, 3, read);
    expect(steps[2]?.working).toEqual(["20 ÷ 5 = 4", "12 ÷ 4 = 3"]);
    expect(steps[1]?.label).toContain("The sides are 4 times as long in the first triangle.");
    expect((await answer(user, "3")).dataset.status).toBe("correct");
  });

  it.each([["nb", "12 : 8 = 1,5", "10 · 1,5 = 15"], ["en", "12 ÷ 8 = 1.5", "10 · 1.5 = 15"]] as const)("writes one and a half the way %s does", async (lang, first, second) => {
    const user = await practise(similarTriangles, "similar-triangles-large", lang === "en" ? "en" : undefined);
    expect((await helpSteps(user, 3, read))[2]?.working).toEqual([first, second]);
  });

  it("names the slips", async () => {
    const user = await practise(similarTriangles, "similar-triangles-small");
    for (const [text, feedback] of [
      ["14", "Du har regnet med at forskjellen er like stor"],
      ["3", "Bruk det til å finne siden som svarer til 6 cm."],
      ["2", "Du har regnet motsatt vei."],
      ["12", "Den siden er allerede oppgitt."],
      ["72", "Du har ganget to sider med hverandre."],
      ["20", "Finn to sider som hører sammen"],
    ] as const)
      expect((await answer(user, text)).textContent).toContain(feedback);
  });
});

describe("the lesson and the self-check", () => {
  it("steps through an authored pair of triangles", async () => {
    const api = createFakeApi();
    const user = userEvent.setup();
    render(<StepVisual type="similar-triangles" a={20} b={12} c={5} lang="nb" api={api} />);
    const next = await screen.findByTestId("step-visual-next");
    for (let i = 0; i < 2; i++) await user.click(next);
    expect(read(document.body).working).toEqual(["20 : 5 = 4", "12 : 4 = 3"]);
    expect(api.calls).toContain("getVisualSteps similar-triangles 20 12 5");
  });

  it("writes the question and the answer in the summary", async () => {
    const summary = await takeCheck(similarTriangles, "similar-triangles-large", "14");
    expect(summary.textContent).toContain("Formlike trekanter: 8 cm svarer til 12 cm. Hva svarer 10 cm til?");
    expect(screen.getByTestId("check-correct-answer").textContent).toContain("15");
  });
});
