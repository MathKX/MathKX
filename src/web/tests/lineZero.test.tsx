// specs/104: where a line crosses the x-axis. Practice, the drawing as help, the lesson's visual, and the self-check. The service
// supplies every number and judges every answer.
import { cleanup, render, screen, within } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { afterEach, describe, expect, it } from "vitest";
import { accessibleQuestion, answerInputMode, writtenQuestion } from "../src/components/math/MathExpr";
import { StepVisual } from "../src/components/math/StepVisual";
import { createFakeApi } from "./fakeApi";
import { lineZero } from "./lineZeroFake";
import { answer, helpSteps, practise, takeCheck, working } from "./topicPage";

afterEach(() => {
  cleanup();
  window.localStorage.clear();
  window.history.replaceState(null, "", "/");
});

const plain = (text: string | null | undefined) => text?.replace(/\u00a0/g, " ");
const read = (panel: HTMLElement) => ({
  constant: within(panel).getByTestId("line-zero-constant").textContent,
  value: within(panel).getByTestId("line-zero-value").textContent,
  label: within(panel).getByRole("img").getAttribute("aria-label"),
  working: working(panel).map(plain),
});

describe("a question", () => {
  it("gives the line, in writing and in words", () => {
    expect(plain(writtenQuestion("nb", "line-zero", 2, -6))).toBe("En linje er gitt ved y = 2x − 6. Hva er x der linjen krysser x-aksen?");
    expect(plain(writtenQuestion("en", "line-zero", -2, 10))).toBe("A line is given by y = −2x + 10. What is x where the line crosses the x-axis?");
    expect(accessibleQuestion("nb", "line-zero", 2, -6)).toBe("En linje er gitt ved y er lik 2 x minus 6. Hva er x der linjen krysser x-aksen?");
    expect(answerInputMode("line-zero")).toBe("text"); // a phone's digit pad may have no minus sign
  });
});

describe("practice", () => {
  it("solves the equation, and names the zero on the last step only", async () => {
    const user = await practise(lineZero, "line-zero-small");
    const steps = await helpSteps(user, 3, read);
    const line = "En linje som stiger mot høyre, krysser y-aksen i −10.";
    const asked = `${line} Et spørsmålstegn står der den krysser x-aksen, til høyre for y-aksen.`;
    expect(steps.map(({ all: _, ...step }) => step)).toEqual([
      { constant: "−10", value: "?", label: asked, working: ["2x − 10 = 0"] },
      { constant: "−10", value: "?", label: asked, working: ["2x − 10 = 0", "2x = 10"] },
      { constant: "−10", value: "5", label: `${line} Den krysser x-aksen i 5.`, working: ["2x − 10 = 0", "2x = 10", "x = 10 : 2 = 5"] },
    ]);
    expect((await answer(user, "5")).textContent).toContain("Riktig! Linjen krysser x-aksen der x er 5.");
  });

  it("divides by a negative number in brackets, in English", async () => {
    const user = await practise(lineZero, "line-zero-large", "en");
    const steps = await helpSteps(user, 3, read);
    expect(steps[2]).toMatchObject({ value: "7", label: "A line that falls to the right crosses the y-axis at 14. It crosses the x-axis at 7.", working: ["−2x + 14 = 0", "−2x = −14", "x = −14 ÷ (−2) = 7"] });
    expect((await answer(user, "7")).dataset.status).toBe("correct");
  });

  it("shows the line before the first step, to the left for a negative zero", async () => {
    const user = await practise(lineZero, "line-zero-medium");
    await user.click(screen.getByTestId("toggle-help"));
    expect((await screen.findByRole("img", { name: /til venstre for y-aksen/ })).textContent).toContain("?");
    expect(working(screen.getByTestId("line-zero-step"))).toEqual([]);
  });

  it("names the slips", async () => {
    const user = await practise(lineZero, "line-zero-medium");
    for (const [text, feedback] of [
      ["4", "Tallet er riktig, men fortegnet er feil."],
      ["12", "Det er der linjen krysser y-aksen."],
      ["-12", "Så mye er 3x til sammen."],
      ["3", "Det er stigningstallet."],
      ["-15", "hvis du trekker fra tallet foran x."],
      ["0", "Sett 0 inn for y"],
    ] as const) expect((await answer(user, text)).textContent).toContain(feedback);
    expect((await answer(user, "-4")).dataset.status).toBe("correct");
  });
});

describe("the lesson and the self-check", () => {
  it("steps through an authored line", async () => {
    const api = createFakeApi();
    const user = userEvent.setup();
    render(<StepVisual type="line-zero" a={2} b={-6} lang="nb" api={api} />);
    const next = await screen.findByTestId("step-visual-next");
    for (let i = 0; i < 2; i++) await user.click(next);
    expect(read(document.body)).toMatchObject({ value: "3", working: ["2x − 6 = 0", "2x = 6", "x = 6 : 2 = 3"] });
    expect(api.calls).toContain("getVisualSteps line-zero 2 -6");
  });

  it("writes the question and the answer in the summary", async () => {
    const summary = await takeCheck(lineZero, "line-zero-medium", "4");
    expect(plain(summary.textContent)).toContain("En linje er gitt ved y = 3x + 12.");
    expect(screen.getByTestId("check-correct-answer").textContent).toContain("−4");
  });
});
