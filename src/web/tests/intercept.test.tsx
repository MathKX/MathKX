// specs/055: where a line through two points crosses the y axis. Practice, the grid as help, the lesson's visual, and
// the self-check. The service supplies every value and judges every answer; the app draws the grid from them.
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
import { interceptSkill } from "./interceptFake";

afterEach(() => {
  cleanup();
  window.localStorage.clear();
  window.history.replaceState(null, "", "/");
});

const SMALL = "functions.intercept.intercept-small"; // (2, 6) and (5, 9): slope 1, intercept 4
const MEDIUM = "functions.intercept.intercept-medium"; // (2, 6) and (4, 4): slope -1, intercept 8
const LARGE = "functions.intercept.intercept-large"; // (1, 7) and (3, 3): slope -2, intercept 9

async function practise(definition: string, lang?: "en") {
  if (lang) window.localStorage.setItem("mathkx.language.v1", lang);
  const skill = interceptSkill(definition);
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
  points: within(root).getAllByTestId("intercept-point").length,
  names: within(root).getAllByTestId("intercept-name").map((n) => n.textContent),
  run: within(root).queryByTestId("intercept-run")?.textContent ?? null,
  rise: within(root).queryByTestId("intercept-rise")?.textContent ?? null,
  // Where the line starts: at the first point until the last step, then at the y axis (Codex review).
  start: within(root).getByTestId("intercept-grid").querySelector(".mkx-intercept__line")?.getAttribute("x1") ?? null,
  value: within(root).queryByTestId("intercept-value")?.textContent ?? null,
  crossing: within(root).queryAllByTestId("intercept-crossing").length,
  working: within(root).queryByTestId("intercept-working")?.textContent ?? null,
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
        .getByTestId("intercept-grid")
        .getAttribute("aria-label"),
      all: panel.textContent ?? "",
    });
  }
  return steps;
}

describe("a question", () => {
  it("is said and written in words, and has no unit", () => {
    expect(spokenQuestion("nb", "intercept", 2, 6, 5, 9)).toBe(
      "En linje går gjennom punktet med x lik 2 og y lik 6, og punktet med x lik 5 og y lik 9. Hvilken y-verdi har linjen der den krysser y-aksen?",
    );
    expect(spokenQuestion("en", "intercept", 2, 6, 5, 9)).toBe(
      "A line goes through the point with x equal to 2 and y equal to 6, and the point with x equal to 5 and y equal to 9. At what value of y does the line cross the y axis?",
    );
    expect(writtenQuestion("nb", "intercept", 2, 6, 5, 9)).toBe(
      "En linje går gjennom punktene (2, 6) og (5, 9). Hvilken y-verdi har den der den krysser y-aksen?",
    );
    expect(accessibleQuestion("nb", "intercept", 2, 6, 5, 9)).toBe(
      "En linje går gjennom punktet med x lik 2 og y lik 6, og punktet med x lik 5 og y lik 9. Hvilken y-verdi har linjen der den krysser y-aksen?",
    );
    expect(answerLabel("nb", "intercept")).toBe("Svar");
  });
});

describe("practice", () => {
  it("draws the two points, then the steps and the slope, and the way back to the y axis only on the last step", async () => {
    const user = await practise(SMALL);
    // The intercept is never below 0 on this grid: the field keeps the number keyboard.
    expect(screen.getByTestId("answer").getAttribute("inputmode")).toBe("numeric");
    expect((await answer(user, "6")).textContent).toContain("Det er y-verdien til ett av punktene");
    const steps = await helpSteps(user);
    const names = ["(2, 6)", "(5, 9)"];
    expect(steps.map((s) => s.grid)).toEqual([
      { points: 2, names, run: null, rise: null, start: "104", value: null, crossing: 0, working: null },
      { points: 2, names, run: "3", rise: "3", start: "104", value: null, crossing: 0, working: null },
      { points: 2, names, run: "3", rise: "3", start: "64", value: "4", crossing: 1, working: "6 − 2 · 1 = 4" },
    ]);
    steps.slice(0, 2).forEach((s) => {
      expect(s.text.replace(/^Steg \d av 3/, "")).not.toMatch(/\b4\b/);
      expect(s.description).not.toMatch(/\b4\b/);
    });
    expect(steps[0]?.description).toBe("Et rutenett med en rett linje gjennom punktene (2, 6) og (5, 9).");
    expect(steps[1]?.text).toContain("Fra det første punktet til det andre øker x med 3 og y med 3, så stigningstallet er 1.");
    expect(steps[1]?.description).toContain("Fra det første punktet går du 3 ruter til høyre og 3 ruter opp til det andre. Stigningstallet er 1.");
    expect(steps[2]?.text).toContain("Fra (2, 6) er det 2 steg til venstre til y-aksen, og for hvert steg endrer y seg med stigningstallet den andre veien: 6\u00a0−\u00a02\u00a0·\u00a01 = 4.");
    expect(steps[2]?.description).toContain("Går du 2 ruter til venstre langs linjen fra det første punktet, kommer du til y-aksen i 4.");
    expect((await answer(user, "4")).dataset.status).toBe("correct");
  });

  it("names the slope, the wrong way, one step only, and a point's y", async () => {
    const user = await practise(MEDIUM);
    expect((await answer(user, "4")).textContent).toContain("Det er y-verdien til ett av punktene"); // 6 - 2 is also (4, 4)'s y
    expect((await answer(user, "7")).textContent).toContain("Du har bare gått ett steg.");
    expect((await answer(user, "5")).textContent).toContain("Ikke riktig ennå.");
    expect((await answer(user, "8")).dataset.status).toBe("correct");
  });

  it("steps a falling line down and back up, in English", async () => {
    const user = await practise(LARGE, "en");
    expect((await answer(user, "5")).textContent).toContain("You went the wrong way.");
    expect((await answer(user, "-2")).textContent).toContain("That is the slope.");
    const steps = await helpSteps(user);
    expect(steps[1]?.grid.rise).toBe("−4");
    expect(steps[1]?.text).toContain("From the first point to the second, x grows by 2 and y falls by 4, so the slope is −2.");
    expect(steps[1]?.description).toContain("From the first point you go 2 squares to the right and 4 squares down to the second. The slope is −2.");
    expect(steps[2]?.text).toContain("7\u00a0−\u00a01\u00a0·\u00a0(−2) = 9.");
    expect(steps[2]?.grid.working).toBe("7 − 1 · (−2) = 9");
    expect(steps[2]?.grid.value).toBe("9");
    expect((await answer(user, "9")).dataset.status).toBe("correct");
  });
});

describe("the lesson", () => {
  it("steps through an authored question", async () => {
    const api = createFakeApi();
    const user = userEvent.setup();
    render(<StepVisual type="intercept" a={2} b={6} c={5} d={9} lang="nb" api={api} />);
    const next = await screen.findByTestId("step-visual-next");
    expect(screen.getByTestId("intercept-grid").dataset.values).toBe("2 6 5 9");
    await user.click(next);
    expect(screen.getByTestId("intercept-rise").textContent).toBe("3");
    expect(api.calls).toContain("getVisualSteps intercept 2 6 5 9");
  });
});

describe("the self-check", () => {
  it("writes the questions in its summary, and says the points in words", async () => {
    const skill = interceptSkill(SMALL);
    const check: CheckDto = {
      id: "functions.intercept.check",
      version: 1,
      skill: skill.id,
      title: { nb: "Konstantledd", en: "The y-intercept" },
      scope: { nb: "Linjer.", en: "Lines." },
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
      expect(screen.getByTestId("prompt").textContent).toContain("(1, 7) og (3, 3)"),
    );
    await user.type(screen.getByTestId("answer"), "9");
    await user.click(screen.getByTestId("check-save"));
    const summary = await screen.findByTestId("check-summary");
    expect(summary.textContent).toContain("En linje går gjennom punktene (2, 6) og (5, 9). Hvilken y-verdi har den der den krysser y-aksen?");
    expect(
      within(summary)
        .getAllByTestId("check-expression")
        .map((e) => e.querySelector(".mkx-visually-hidden")?.textContent),
    ).toEqual([
      // The summary groups its questions, the one answered right first.
      "En linje går gjennom punktet med x lik 1 og y lik 7, og punktet med x lik 3 og y lik 3. Hvilken y-verdi har linjen der den krysser y-aksen?",
      "En linje går gjennom punktet med x lik 2 og y lik 6, og punktet med x lik 5 og y lik 9. Hvilken y-verdi har linjen der den krysser y-aksen?",
    ]);
  });
});
