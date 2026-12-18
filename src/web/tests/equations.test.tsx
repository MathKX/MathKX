// specs/023: equations with negative numbers. Practice, the working as help, the lesson's visual, and the self-check. The
// service supplies every line and judges every answer; the app writes them.
import { cleanup, render, screen, waitFor, within } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { afterEach, describe, expect, it } from "vitest";
import type { CheckDto } from "../src/api/types";
import { App } from "../src/App";
import { equationText, spokenEquation } from "../src/components/math/EquationSteps";
import { answerInputMode, spokenQuestion, writtenQuestion } from "../src/components/math/MathExpr";
import { StepVisual } from "../src/components/math/StepVisual";
import { createFakeApi } from "./fakeApi";
import { equationSkill } from "./equationFake";

afterEach(() => {
  cleanup();
  window.localStorage.clear();
  window.history.replaceState(null, "", "/");
});

const SUM = "algebra.linear-equations.undo-a-sum"; // x + 7 = 3
const PRODUCT = "algebra.linear-equations.undo-a-product"; // −3x = 12
const TWO = "algebra.linear-equations.two-steps"; // 2x − 5 = −11

async function practise(definition: string, lang?: "en") {
  if (lang) window.localStorage.setItem("mathkx.language.v1", lang);
  const skill = equationSkill(definition);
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

/** The lines of the working: what the eye sees of each, and what a screen reader hears. */
const lines = (panel: HTMLElement) =>
  within(panel)
    .getAllByTestId("equation-line")
    .map((line) => ({ seen: within(line).getByTestId("written").textContent, heard: line.querySelector(".mkx-visually-hidden")?.textContent }));

async function helpSteps(user: ReturnType<typeof userEvent.setup>, count: number) {
  await user.click(screen.getByTestId("toggle-help"));
  const panel = await screen.findByTestId("help-panel");
  const before = lines(panel);
  const steps: { text: string; lines: ReturnType<typeof lines> }[] = [];
  for (let i = 0; i < count; i++) {
    await user.click(within(panel).getByTestId("help-next"));
    const previous = steps.at(-1)?.text;
    await waitFor(() => {
      const text = within(panel).getByTestId("help-step-text").textContent;
      expect(text).toBeTruthy();
      expect(text).not.toBe(previous);
    });
    steps.push({ text: within(panel).getByTestId("help-step-text").textContent ?? "", lines: lines(panel) });
  }
  return { panel, before, steps };
}

describe("an equation", () => {
  it("is written and read as mathematics writes it", () => {
    expect([equationText(1, 7, 3), equationText(1, -4, -9), equationText(-1, 4, -2), equationText(-3, 0, 12), equationText(2, -5, -11)]).toEqual([
      "x + 7 = 3",
      "x − 4 = −9",
      "−x + 4 = −2",
      "−3x = 12",
      "2x − 5 = −11",
    ]);
    expect(spokenEquation("nb", 2, -5, -11)).toBe("2 x minus 5 er lik minus 11");
    expect(spokenEquation("en", -1, 4, -2)).toBe("negative 1 x plus 4 equals negative 2");
    expect(spokenQuestion("nb", "signed-equation", -3, 12, 0)).toBe("minus 3 x er lik 12. Hva er x?");
    expect(writtenQuestion("en", "signed-equation", 2, -11, -5)).toBe("2x − 5 = −11");
    expect(answerInputMode("signed-equation")).toBe("text"); // a phone's digit pad may have no minus sign
  });
});

describe("practice", () => {
  it("solves x + 7 = 3, names the slips, and gives x on the second step only", async () => {
    const user = await practise(SUM);
    expect(screen.getByTestId("prompt").querySelector("math")?.textContent).toBe("x+7=3");
    expect((await answer(user, "4")).textContent).toContain("Se på fortegnet");
    expect((await answer(user, "10")).textContent).toContain("feil vei");
    const { before, steps } = await helpSteps(user, 2);
    expect(before.map((l) => l.seen)).toEqual(["x+7=3"]); // the question, before the first step
    expect(steps[0]?.lines.map((l) => l.seen)).toEqual(["x+7=3"]);
    expect(steps[1]?.lines).toEqual([
      { seen: "x+7=3| − 7", heard: "x pluss 7 er lik 3. Ta bort 7 på begge sider" },
      { seen: "x=−4", heard: "x er lik minus 4" },
    ]);
    expect(steps[0]?.text).not.toContain("−4");
    expect((await answer(user, "−4")).dataset.status).toBe("correct");
  });

  it("divides by a negative number, naming multiplying instead", async () => {
    const user = await practise(PRODUCT);
    expect((await answer(user, "-36")).textContent).toContain("Du har ganget");
    const { steps } = await helpSteps(user, 2);
    expect(steps[1]?.lines.map((l) => l.seen)).toEqual(["−3x=12| : (−3)", "x=−4"]);
    expect(steps[1]?.text).toContain("x = 12 : (−3) = −4");
  });

  it("takes two steps in English, and divides last", async () => {
    const user = await practise(TWO, "en");
    expect((await answer(user, "-8")).textContent).toContain("the wrong way");
    const { steps } = await helpSteps(user, 3);
    expect(steps.map((s) => s.lines.length)).toEqual([1, 2, 3]);
    expect(steps[1]?.lines.map((l) => l.seen)).toEqual(["2x−5=−11| + 5", "2x=−6"]);
    expect(steps[2]?.lines.at(-2)?.heard).toBe("2 x equals negative 6. Divide both sides by 2");
    expect(steps.slice(0, 2).every((s) => !s.text.includes("x = −3"))).toBe(true);
    expect((await answer(user, "-3")).dataset.status).toBe("correct");
  });
});

describe("the lesson", () => {
  it("steps through an authored equation", async () => {
    const api = createFakeApi();
    const user = userEvent.setup();
    render(<StepVisual type="signed-equation" a={2} b={-11} c={-5} lang="nb" api={api} />);
    const next = await screen.findByTestId("step-visual-next");
    expect(screen.getAllByTestId("equation-line")).toHaveLength(1);
    await user.click(next);
    expect(screen.getAllByTestId("equation-line")).toHaveLength(2);
    expect(api.calls).toContain("getVisualSteps signed-equation 2 -11 -5");
  });
});

describe("the self-check", () => {
  it("writes the equations in its summary", async () => {
    const skill = equationSkill(SUM);
    const check: CheckDto = {
      id: "algebra.linear-equations.check",
      version: 1,
      skill: skill.id,
      title: { nb: "Likninger", en: "Equations" },
      scope: { nb: "Likninger.", en: "Equations." },
      questions: [
        { definition: SUM, version: 1, seed: "1" },
        { definition: TWO, version: 1, seed: "1" },
      ],
    };
    render(<App api={createFakeApi({ skills: [skill], checks: [check] })} initialPath={`/checks/${check.id}`} />);
    const user = userEvent.setup();
    await user.click(await screen.findByTestId("check-start"));
    await screen.findByTestId("independent-question");
    await user.type(screen.getByTestId("answer"), "-4");
    await user.click(screen.getByTestId("check-save"));
    await waitFor(() => expect(screen.getByTestId("prompt").querySelector("math")?.textContent).toBe("2x−5=−11"));
    await user.type(screen.getByTestId("answer"), "-3");
    await user.click(screen.getByTestId("check-save"));
    const summary = await screen.findByTestId("check-summary");
    expect(summary.textContent).toContain("x + 7 = 3");
    expect(summary.textContent).toContain("2x − 5 = −11");
  });
});
