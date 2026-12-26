// specs/107: the volume of a pyramid. Practice, the box around it as help, the lesson's visual, and the self-check. The service supplies
// every number and judges every answer.
import { cleanup, render, screen, within } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { afterEach, describe, expect, it } from "vitest";
import { answerLabel, spokenQuestion, writtenQuestion } from "../src/components/math/MathExpr";
import { StepVisual } from "../src/components/math/StepVisual";
import { createFakeApi } from "./fakeApi";
import { pyramid } from "./pyramidFake";
import { answer, helpSteps, practise, takeCheck, working } from "./topicPage";

afterEach(() => {
  cleanup();
  window.localStorage.clear();
  window.history.replaceState(null, "", "/");
});

const plain = (text: string | null | undefined) => text?.replace(/\u00a0/g, " ");
const lengths = (panel: HTMLElement) => ["length", "width", "height"].map((name) => plain(within(panel).getByTestId(`pyramid-${name}`).textContent));
const read = (panel: HTMLElement) => ({
  lengths: lengths(panel),
  base: within(panel).queryAllByTestId("pyramid-base").length,
  box: within(panel).queryAllByTestId("pyramid-box").length,
  label: within(panel).getByRole("img").getAttribute("aria-label"),
  working: working(panel).map(plain),
});

describe("a question", () => {
  it("gives the three lengths in words, and is answered in cm³", () => {
    expect(spokenQuestion("nb", "pyramid-volume", 6, 4, 9)).toBe(
      "En pyramide står på et rektangel som er 6 cm langt og 4 cm bredt. Pyramiden er 9 cm høy. Hvor stort er volumet i kubikkcentimeter?",
    );
    expect(writtenQuestion("nb", "pyramid-volume", 6, 4, 9)).toBe("Volumet av en pyramide med grunnflate 6 cm × 4 cm og høyde 9 cm");
    expect(writtenQuestion("en", "pyramid-volume", 6, 4, 9)).toBe("The volume of a pyramid with a base of 6 cm × 4 cm and a height of 9 cm");
    expect(answerLabel("nb", "pyramid-volume")).toBe("Svar i cm³");
  });
});

describe("practice", () => {
  it("marks the base, draws the box, and gives the volume on the last step only", async () => {
    const user = await practise(pyramid, "pyramid-rectangle");
    const prompt = screen.getByTestId("prompt");
    expect(lengths(prompt)).toEqual(["6 cm", "4 cm", "9 cm"]);
    expect(within(prompt).queryByTestId("pyramid-base")).toBeNull();
    expect(prompt.textContent).toContain("Hvor stort er volumet av pyramiden?");
    const steps = await helpSteps(user, 3, read);
    const given = "En pyramide på et rektangel som er 6 cm langt og 4 cm bredt. Pyramiden er 9 cm høy.";
    const base = `${given} Grunnflaten er merket. Arealet er 24 cm².`;
    const box = `${base} Rundt pyramiden er det tegnet en boks med samme grunnflate og høyde. Volumet av boksen er 216 cm³.`;
    const all = ["6 cm", "4 cm", "9 cm"];
    expect(steps.map(({ all: _, ...step }) => step)).toEqual([
      { lengths: all, base: 1, box: 0, label: base, working: ["6 · 4 = 24"] },
      { lengths: all, base: 1, box: 1, label: box, working: ["6 · 4 = 24", "24 · 9 = 216"] },
      { lengths: all, base: 1, box: 1, label: `${box} Volumet av pyramiden er 72 cm³.`, working: ["6 · 4 = 24", "24 · 9 = 216", "216 : 3 = 72"] },
    ]);
    steps.slice(0, 2).forEach((step) => expect(step.all).not.toContain("72"));
    expect((await answer(user, "72 cm³")).textContent).toContain("Riktig! Volumet er 72 cm³.");
  });

  it("shows the pyramid alone before the first step", async () => {
    const user = await practise(pyramid, "pyramid-square");
    await user.click(screen.getByTestId("toggle-help"));
    expect(read(await screen.findByTestId("pyramid-step"))).toMatchObject({ base: 0, box: 0, working: [] });
  });

  it("is worked through in English", async () => {
    const user = await practise(pyramid, "pyramid-any-height", "en");
    const steps = await helpSteps(user, 3, read);
    expect(steps[2]?.working).toEqual(["9 · 4 = 36", "36 · 7 = 252", "252 ÷ 3 = 84"]);
    expect(steps[2]?.label).toContain("The volume of the pyramid is 84 cm³.");
    expect((await answer(user, "84")).textContent).toContain("Correct! The volume is 84 cm³.");
  });

  it("names the slips", async () => {
    const user = await practise(pyramid, "pyramid-rectangle");
    for (const [text, feedback] of [
      ["216", "Det er volumet av en boks med samme grunnflate og høyde."],
      ["108", "Du har delt på 2"],
      ["24", "Det er arealet av grunnflaten."],
      ["19", "Det er summen av de tre lengdene."],
      ["7", "Ikke riktig ennå."],
    ] as const) expect((await answer(user, text)).textContent).toContain(feedback);
    expect((await answer(user, "72")).dataset.status).toBe("correct");
  });
});

describe("the lesson and the self-check", () => {
  it("steps through an authored pyramid", async () => {
    const api = createFakeApi();
    const user = userEvent.setup();
    render(<StepVisual type="pyramid-volume" a={5} b={5} c={6} lang="nb" api={api} />);
    const next = await screen.findByTestId("step-visual-next");
    for (let i = 0; i < 2; i++) await user.click(next);
    expect(read(document.body)).toMatchObject({ box: 1, working: ["5 · 5 = 25", "25 · 6 = 150", "150 : 3 = 50"] });
    expect(api.calls).toContain("getVisualSteps pyramid-volume 5 5 6");
  });

  it("writes the question and the answer in the summary", async () => {
    const summary = await takeCheck(pyramid, "pyramid-rectangle", "216");
    expect(summary.textContent).toContain("Volumet av en pyramide med grunnflate 6 cm × 4 cm og høyde 9 cm");
    expect(screen.getByTestId("check-correct-answer").textContent).toContain("72");
  });
});
