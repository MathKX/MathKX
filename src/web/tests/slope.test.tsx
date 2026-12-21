// specs/053: the slope of a line through two points. Practice, the grid as help, the lesson's visual, and the
// self-check. The service supplies every value and judges every answer; the app draws the grid from them.
import {
  cleanup,
  render,
  screen,
  waitFor,
  within,
} from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { afterEach, describe, expect, it } from "vitest";
import type { CheckDto } from "../src/api/types";
import { App } from "../src/App";
import {
  accessibleQuestion,
  answerLabel,
  spokenQuestion,
  writtenQuestion,
} from "../src/components/math/MathExpr";
import { StepVisual } from "../src/components/math/StepVisual";
import { createFakeApi } from "./fakeApi";
import { slopeSkill } from "./slopeFake";

afterEach(() => {
  cleanup();
  window.localStorage.clear();
  window.history.replaceState(null, "", "/");
});

const SMALL = "functions.slope.slope-small"; // (5, 1) and (7, 7): slope 3
const MEDIUM = "functions.slope.slope-medium"; // (1, 4) and (4, 10): slope 2
const LARGE = "functions.slope.slope-large"; // (2, 9) and (5, 3): slope -2

async function practise(definition: string, lang?: "en") {
  if (lang) window.localStorage.setItem("mathkx.language.v1", lang);
  const skill = slopeSkill(definition);
  render(
    <App
      api={createFakeApi({ skills: [skill] })}
      initialPath={`/practice/${skill.id}`}
    />,
  );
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

const grid = (root: HTMLElement) => ({
  points: within(root).getAllByTestId("slope-point").length,
  names: within(root).getAllByTestId("slope-name").map((n) => n.textContent),
  run: within(root).queryByTestId("slope-run")?.textContent ?? null,
  rise: within(root).queryByTestId("slope-rise")?.textContent ?? null,
  working: within(root).queryByTestId("slope-working")?.textContent ?? null,
});

async function helpSteps(user: ReturnType<typeof userEvent.setup>) {
  await user.click(screen.getByTestId("toggle-help"));
  const panel = await screen.findByTestId("help-panel");
  const steps: {
    grid: ReturnType<typeof grid>;
    text: string;
    description: string | null;
    all: string;
  }[] = [];
  for (let i = 0; i < 3; i++) {
    await user.click(within(panel).getByTestId("help-next"));
    const previous = steps.at(-1)?.text;
    await waitFor(() =>
      expect(within(panel).getByTestId("help-step-text").textContent).not.toBe(
        previous,
      ),
    );
    steps.push({
      grid: grid(panel),
      text: within(panel).getByTestId("help-step-text").textContent ?? "",
      description: within(panel)
        .getByTestId("slope-grid")
        .getAttribute("aria-label"),
      all: panel.textContent ?? "",
    });
  }
  return steps;
}

describe("a question", () => {
  it("is said and written in words, and has no unit", () => {
    expect(spokenQuestion("nb", "slope", 1, 3, 4, 9)).toBe(
      "En linje går gjennom punktet med x lik 1 og y lik 3, og punktet med x lik 4 og y lik 9. Hva er stigningstallet til linjen?",
    );
    expect(spokenQuestion("en", "slope", 1, 3, 4, 9)).toBe(
      "A line goes through the point with x equal to 1 and y equal to 3, and the point with x equal to 4 and y equal to 9. What is the slope of the line?",
    );
    expect(writtenQuestion("nb", "slope", 1, 3, 4, 9)).toBe(
      "En linje går gjennom punktene (1, 3) og (4, 9). Hva er stigningstallet?",
    );
    expect(accessibleQuestion("nb", "slope", 1, 3, 4, 9)).toBe(
      "En linje går gjennom punktet med x lik 1 og y lik 3, og punktet med x lik 4 og y lik 9. Hva er stigningstallet til linjen?",
    );
    expect(answerLabel("nb", "slope")).toBe("Svar");
  });
});

describe("practice", () => {
  it("draws the two points, then the steps between them, and the slope only on the last step", async () => {
    const user = await practise(SMALL);
    // A falling line's slope is negative, so the field opens a keyboard with a minus sign (Codex review).
    expect(screen.getByTestId("answer").getAttribute("inputmode")).toBe("text");
    expect((await answer(user, "6")).textContent).toContain(
      "Det er hvor mye y endrer seg fra det ene punktet til det andre.",
    );
    const steps = await helpSteps(user);
    const names = ["(5, 1)", "(7, 7)"];
    expect(steps.map((s) => s.grid)).toEqual([
      { points: 2, names, run: null, rise: null, working: null },
      { points: 2, names, run: "2", rise: "6", working: null },
      { points: 2, names, run: "2", rise: "6", working: "6 : 2 = 3" },
    ]);
    steps.slice(0, 2).forEach((s) => {
      expect(s.text.replace(/^Steg \d av 3/, "")).not.toMatch(/\b3\b/);
      expect(s.description).not.toMatch(/\b3\b/);
    });
    expect(steps[0]?.description).toBe("Et rutenett med en rett linje gjennom punktene (5, 1) og (7, 7).");
    expect(steps[1]?.text).toContain("Fra det første punktet til det andre øker x med 2, og y øker med 6.");
    expect(steps[1]?.description).toContain("Fra det første punktet går du 2 ruter til høyre og 6 ruter opp til det andre.");
    expect(steps[2]?.text).toContain("Stigningstallet er endringen i y delt på endringen i x: 6\u00a0:\u00a02 = 3.");
    expect(steps[2]?.description).toContain("Stigningstallet er 3.");
    expect((await answer(user, "3")).dataset.status).toBe("correct");
  });

  it("names how far x grows, and one point's y shared by its x", async () => {
    const user = await practise(MEDIUM);
    expect((await answer(user, "3")).textContent).toContain("Det er hvor mye x øker.");
    expect((await answer(user, "4")).textContent).toContain("Det er y delt på x for ett av punktene.");
    expect((await answer(user, "-2")).textContent).toContain("Tallet er riktig, men fortegnet er feil.");
    expect((await answer(user, "7")).textContent).toContain("Ikke riktig ennå.");
    expect((await answer(user, "2")).dataset.status).toBe("correct");
  });

  it("steps a falling line down, in English", async () => {
    const user = await practise(LARGE, "en");
    expect((await answer(user, "2")).textContent).toContain("The number is right, but the sign is wrong.");
    const steps = await helpSteps(user);
    expect(steps[1]?.grid.rise).toBe("−6");
    expect(steps[1]?.text).toContain("From the first point to the second, x grows by 3 and y falls by 6. The change in y is then negative.");
    expect(steps[1]?.description).toContain("From the first point you go 3 squares to the right and 6 squares down to the second.");
    expect(steps[2]?.text).toContain("The slope is the change in y divided by the change in x: −6\u00a0÷\u00a03 = −2.");
    expect(steps[2]?.grid.working).toBe("−6 ÷ 3 = −2");
    expect((await answer(user, "−2")).dataset.status).toBe("correct");
  });
});

describe("the lesson", () => {
  it("steps through an authored question", async () => {
    const api = createFakeApi();
    const user = userEvent.setup();
    render(<StepVisual type="slope" a={1} b={3} c={4} d={9} lang="nb" api={api} />);
    const next = await screen.findByTestId("step-visual-next");
    expect(screen.getByTestId("slope-grid").dataset.values).toBe("1 3 4 9");
    await user.click(next);
    expect(screen.getByTestId("slope-rise").textContent).toBe("6");
    expect(api.calls).toContain("getVisualSteps slope 1 3 4 9");
  });
});

describe("the self-check", () => {
  it("writes the questions in its summary, and says the points in words", async () => {
    const skill = slopeSkill(SMALL);
    const check: CheckDto = {
      id: "functions.slope.check",
      version: 1,
      skill: skill.id,
      title: { nb: "Stigningstall", en: "Slope" },
      scope: { nb: "Brattere.", en: "Steeper." },
      questions: [
        { definition: SMALL, version: 1, seed: "1" },
        { definition: LARGE, version: 1, seed: "1" },
      ],
    };
    render(
      <App
        api={createFakeApi({ skills: [skill], checks: [check] })}
        initialPath={`/checks/${check.id}`}
      />,
    );
    const user = userEvent.setup();
    await user.click(await screen.findByTestId("check-start"));
    await screen.findByTestId("independent-question");
    await user.type(screen.getByTestId("answer"), "6");
    await user.click(screen.getByTestId("check-save"));
    await waitFor(() =>
      expect(screen.getByTestId("prompt").textContent).toContain("(2, 9) og (5, 3)"),
    );
    await user.type(screen.getByTestId("answer"), "-2");
    await user.click(screen.getByTestId("check-save"));
    const summary = await screen.findByTestId("check-summary");
    expect(summary.textContent).toContain("En linje går gjennom punktene (5, 1) og (7, 7). Hva er stigningstallet?");
    expect(
      within(summary)
        .getAllByTestId("check-expression")
        .map((e) => e.querySelector(".mkx-visually-hidden")?.textContent),
    ).toEqual([
      // The summary groups its questions, the one answered right first.
      "En linje går gjennom punktet med x lik 2 og y lik 9, og punktet med x lik 5 og y lik 3. Hva er stigningstallet til linjen?",
      "En linje går gjennom punktet med x lik 5 og y lik 1, og punktet med x lik 7 og y lik 7. Hva er stigningstallet til linjen?",
    ]);
  });
});
