// specs/032: angles. Practice, the figure as help, the lesson's visual, and the self-check. The service supplies every
// value and judges every answer; the app draws the figure from the angles and writes them.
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
  answerLabel,
  spokenQuestion,
  writtenQuestion,
} from "../src/components/math/MathExpr";
import { StepVisual } from "../src/components/math/StepVisual";
import { figureOf } from "../src/components/math/AngleFigure";
import { angleSkill } from "./angleFake";
import { createFakeApi } from "./fakeApi";

afterEach(() => {
  cleanup();
  window.localStorage.clear();
  window.history.replaceState(null, "", "/");
});

const LINE = "geometry.angles.angle-line"; // 130° on a line
const TRIANGLE = "geometry.angles.angle-triangle"; // 60° and 70° in a triangle
const POINT = "geometry.angles.angle-all"; // 150° and 120° around a point

async function practise(definition: string, lang?: "en") {
  if (lang) window.localStorage.setItem("mathkx.language.v1", lang);
  const skill = angleSkill(definition);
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

const labels = (root: HTMLElement) => ({
  a: within(root).queryByTestId("angle-a")?.textContent ?? null,
  b: within(root).queryByTestId("angle-b")?.textContent ?? null,
  x: within(root).queryByTestId("angle-x")?.textContent ?? null,
  working: within(root).queryByTestId("angle-working")?.textContent ?? null,
});

async function helpSteps(
  user: ReturnType<typeof userEvent.setup>,
  count: number,
) {
  await user.click(screen.getByTestId("toggle-help"));
  const panel = await screen.findByTestId("help-panel");
  const before = labels(panel);
  const steps: {
    text: string;
    figure: ReturnType<typeof labels>;
    description: string | null;
  }[] = [];
  for (let i = 0; i < count; i++) {
    await user.click(within(panel).getByTestId("help-next"));
    const previous = steps.at(-1)?.text;
    await waitFor(() => {
      const text = within(panel).getByTestId("help-step-text").textContent;
      expect(text).toBeTruthy();
      expect(text).not.toBe(previous);
    });
    steps.push({
      text: within(panel).getByTestId("help-step-text").textContent ?? "",
      figure: labels(panel),
      description: within(panel)
        .getByTestId("angle-figure")
        .getAttribute("aria-label"),
    });
  }
  return { before, steps };
}

describe("a question", () => {
  it("is said in words by its figure, and written for My work", () => {
    expect(spokenQuestion("nb", "missing-angle", 130, 0, 0)).toBe(
      "To vinkler står side om side på en rett linje. Den ene er 130 grader. Hvor stor er den andre?",
    );
    expect(spokenQuestion("en", "missing-angle", 150, 120, 2)).toBe(
      "Three angles lie around a point. Two of them are 150 degrees and 120 degrees. How big is the third?",
    );
    expect(writtenQuestion("nb", "missing-angle", 60, 70, 1)).toBe(
      "Den tredje vinkelen i en trekant med 60° og 70°",
    );
    expect(answerLabel("nb", "missing-angle")).toBe("Svar i grader");
  });
});

describe("the figure", () => {
  it("writes no two sizes over each other, in any figure a question can ask, at a phone's larger font", () => {
    // PR 113 review: a narrow triangle put its two given angles on top of each other. A label is as wide as its
    // characters at 22px, the phone's size, and 22px high.
    const box = (l: { x: number; y: number; text: string }) => ({
      ...l,
      w: l.text.length * 0.62 * 22,
      h: 22,
    });
    const overlapping: string[] = [];
    for (const kind of [0, 1, 2]) {
      const full = kind === 2 ? 360 : 180;
      for (let a = 30; a <= full; a += 5)
        for (
          let b = kind === 0 ? 0 : 30;
          b <= (kind === 0 ? 0 : full);
          b += 5
        ) {
          const x = full - a - b;
          if (x < 30) continue;
          for (const shown of [undefined, x]) {
            const labels = figureOf(kind, a, b, shown).labels.map(box);
            labels.forEach((p, i) =>
              labels.slice(i + 1).forEach((q) => {
                if (
                  Math.abs(p.x - q.x) < (p.w + q.w) / 2 + 2 &&
                  Math.abs(p.y - q.y) < (p.h + q.h) / 2 + 2
                )
                  overlapping.push(`${kind}: ${a}, ${b}`);
              }),
            );
          }
        }
    }
    expect(overlapping).toEqual([]);
  });
});

describe("practice", () => {
  it("draws the triangle, names a slip, and adds the angles before taking them away", async () => {
    const user = await practise(TRIANGLE);
    const prompt = screen.getByTestId("prompt");
    expect(
      within(prompt).getByTestId("angle-figure").getAttribute("aria-hidden"),
    ).toBe("true");
    expect(labels(prompt)).toEqual({
      a: "60°",
      b: "70°",
      x: "?",
      working: null,
    });
    expect(within(prompt).getByTestId("prompt-spoken").textContent).toContain(
      "Hvor stor er den tredje vinkelen?",
    );
    expect((await answer(user, "130")).textContent).toContain(
      "Du har lagt sammen vinklene du kjenner.",
    );
    const { before, steps } = await helpSteps(user, 3);
    expect(before).toEqual({ a: "60°", b: "70°", x: "?", working: null });
    expect(steps.map((s) => s.figure)).toEqual([
      { a: "60°", b: "70°", x: "?", working: null },
      { a: "60°", b: "70°", x: "?", working: "60° + 70° = 130°" },
      { a: "60°", b: "70°", x: "50°", working: "180° − 130° = 50°" },
    ]);
    expect(steps[0]?.text).toContain(
      "Vinklene i en trekant er 180° til sammen.",
    );
    expect(steps[0]?.description).toBe(
      "En trekant med vinklene 60°, 70° og en vinkel som mangler.",
    );
    expect(steps[2]?.description).toContain("Vinkelen som mangler, er 50°.");
    expect((await answer(user, "50")).dataset.status).toBe("correct");
  });

  it("takes one angle from 180 on a line, in English", async () => {
    const user = await practise(LINE, "en");
    expect((await answer(user, "230")).textContent).toContain(
      "Check what the angles make together",
    );
    const { steps } = await helpSteps(user, 2);
    expect(steps.map((s) => s.figure)).toEqual([
      { a: "130°", b: null, x: "?", working: null },
      { a: "130°", b: null, x: "50°", working: "180° − 130° = 50°" },
    ]);
  });

  it("takes two angles from 360 around a point", async () => {
    const user = await practise(POINT);
    expect((await answer(user, "210")).textContent).toContain(
      "Du har trukket fra bare én av vinklene.",
    );
    const { steps } = await helpSteps(user, 3);
    expect(steps[0]?.text).toContain(
      "Vinklene rundt et punkt er 360° til sammen.",
    );
    expect(steps[2]?.figure.working).toBe("360° − 270° = 90°");
  });
});

describe("the lesson", () => {
  it("steps through an authored question", async () => {
    const api = createFakeApi();
    const user = userEvent.setup();
    render(
      <StepVisual
        type="missing-angle"
        a={60}
        b={70}
        c={1}
        lang="nb"
        api={api}
      />,
    );
    const next = await screen.findByTestId("step-visual-next");
    expect(screen.getByTestId("angle-figure").dataset.kind).toBe("1");
    await user.click(next);
    expect(screen.getByTestId("angle-working").textContent).toBe(
      "60° + 70° = 130°",
    );
    expect(api.calls).toContain("getVisualSteps missing-angle 60 70 1");
  });
});

describe("the self-check", () => {
  it("writes the questions in its summary", async () => {
    const skill = angleSkill(TRIANGLE);
    const check: CheckDto = {
      id: "geometry.angles.check",
      version: 1,
      skill: skill.id,
      title: { nb: "Vinkler", en: "Angles" },
      scope: { nb: "Vinkler.", en: "Angles." },
      questions: [
        { definition: TRIANGLE, version: 1, seed: "1" },
        { definition: LINE, version: 1, seed: "1" },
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
    await user.type(screen.getByTestId("answer"), "50");
    await user.click(screen.getByTestId("check-save"));
    await waitFor(() =>
      expect(screen.getByTestId("prompt").getAttribute("data-form")).toBe(
        "missing-angle",
      ),
    );
    await waitFor(() =>
      expect(
        within(screen.getByTestId("prompt")).getByTestId("angle-a").textContent,
      ).toBe("130°"),
    );
    await user.type(screen.getByTestId("answer"), "40");
    await user.click(screen.getByTestId("check-save"));
    const summary = await screen.findByTestId("check-summary");
    expect(summary.textContent).toContain(
      "Den tredje vinkelen i en trekant med 60° og 70°",
    );
    expect(summary.textContent).toContain(
      "Den andre vinkelen på en rett linje med 130°",
    );
  });
});
