// specs/040: a side from the perimeter. Practice, the sketch of the rectangle as help, the lesson's visual, and the
// self-check. The service supplies every value and judges every answer; the app draws the sketch from them.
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
import { createFakeApi } from "./fakeApi";
import { perimeterSideSkill } from "./perimeterSideFake";

afterEach(() => {
  cleanup();
  window.localStorage.clear();
  window.history.replaceState(null, "", "/");
});

const SMALL = "geometry.perimeter-side.perimeter-side-small"; // 18 cm, a side of 4 cm
const LARGE = "geometry.perimeter-side.perimeter-side-large"; // 70 cm, a side of 12 cm

async function practise(definition: string, lang?: "en") {
  if (lang) window.localStorage.setItem("mathkx.language.v1", lang);
  const skill = perimeterSideSkill(definition);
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

async function helpSteps(
  user: ReturnType<typeof userEvent.setup>,
  count: number,
) {
  await user.click(screen.getByTestId("toggle-help"));
  const panel = await screen.findByTestId("help-panel");
  const steps: {
    other: string | null;
    marked: boolean;
    working: string | null;
    text: string;
    description: string | null;
    all: string;
  }[] = [];
  for (let i = 0; i < count; i++) {
    await user.click(within(panel).getByTestId("help-next"));
    const previous = steps.at(-1)?.text;
    await waitFor(() =>
      expect(within(panel).getByTestId("help-step-text").textContent).not.toBe(
        previous,
      ),
    );
    steps.push({
      other: within(panel).getByTestId("side-other").textContent,
      marked: within(panel).queryByTestId("side-half") !== null,
      working: within(panel).queryByTestId("side-working")?.textContent ?? null,
      text: within(panel).getByTestId("help-step-text").textContent ?? "",
      description: within(panel)
        .getByTestId("side-sketch")
        .getAttribute("aria-label"),
      all: panel.textContent ?? "",
    });
  }
  return steps;
}

describe("a question", () => {
  it("is said and written in words, and answered in cm", () => {
    expect(spokenQuestion("nb", "perimeter-side", 30, 6)).toBe(
      "Et rektangel har omkrets 30 cm. Den ene siden er 6 cm. Hvor lang er den andre siden?",
    );
    expect(writtenQuestion("en", "perimeter-side", 30, 6)).toBe(
      "A rectangle has a perimeter of 30 cm. One side is 6 cm. How long is the other side?",
    );
    expect(answerLabel("nb", "perimeter-side")).toBe("Svar i cm");
  });
});

describe("practice", () => {
  it("halves the perimeter, and names the other side only on the last step", async () => {
    const user = await practise(SMALL);
    expect((await answer(user, "14")).textContent).toContain(
      "Det er omkretsen minus én side.",
    );
    const steps = await helpSteps(user, 3);
    expect(
      steps.map(({ other, marked, working }) => ({ other, marked, working })),
    ).toEqual([
      { other: "?", marked: false, working: null },
      { other: "?", marked: true, working: "18 : 2 = 9" },
      { other: "5 cm", marked: true, working: "18 : 2 = 99 − 4 = 5 cm" },
    ]);
    steps.slice(0, 2).forEach((s) => expect(s.all).not.toMatch(/\b5\b/));
    expect(steps[0]?.description).toBe(
      "En skisse av et rektangel med omkrets 18 cm. To motsatte sider er 4 cm, og de to andre er ukjente.",
    );
    expect(steps[2]?.description).toBe(
      "En skisse av et rektangel med omkrets 18 cm. To motsatte sider er 4 cm. Den øverste og den høyre siden er merket: halve omkretsen, 9 cm. De to andre sidene er 5 cm.",
    );
    expect((await answer(user, "5 cm")).dataset.status).toBe("correct");
  });

  it("names the sides not halved, half the perimeter, and the side given", async () => {
    const user = await practise(SMALL);
    expect((await answer(user, "10")).textContent).toContain(
      "Det er de to andre sidene til sammen.",
    );
    expect((await answer(user, "9")).textContent).toContain(
      "Det er halve omkretsen",
    );
    expect((await answer(user, "4")).textContent).toContain(
      "Det er siden du allerede vet.",
    );
  });

  it("writes the division with ÷ in English", async () => {
    const user = await practise(LARGE, "en");
    expect((await answer(user, "35")).textContent).toContain(
      "That is half the perimeter",
    );
    const steps = await helpSteps(user, 2);
    expect(steps[1]?.text).toContain(
      "Half the perimeter is one side of each length: 70 ÷ 2 = 35\u00a0cm.",
    );
    expect(steps[1]?.working).toBe("70 ÷ 2 = 35");
    expect((await answer(user, "23")).dataset.status).toBe("correct");
  });
});

describe("the lesson", () => {
  it("steps through an authored question", async () => {
    const api = createFakeApi();
    const user = userEvent.setup();
    render(
      <StepVisual type="perimeter-side" a={30} b={6} lang="nb" api={api} />,
    );
    const next = await screen.findByTestId("step-visual-next");
    expect(screen.getByTestId("side-sketch").dataset.values).toBe("30 6");
    await user.click(next);
    expect(screen.getByTestId("side-working").textContent).toBe("30 : 2 = 15");
    expect(api.calls).toContain("getVisualSteps perimeter-side 30 6");
  });
});

describe("the self-check", () => {
  it("writes the questions in its summary", async () => {
    const skill = perimeterSideSkill(SMALL);
    const check: CheckDto = {
      id: "geometry.perimeter-side.check",
      version: 1,
      skill: skill.id,
      title: {
        nb: "Finn en side fra omkretsen",
        en: "A side from the perimeter",
      },
      scope: { nb: "Rektangler.", en: "Rectangles." },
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
    await user.type(screen.getByTestId("answer"), "5");
    await user.click(screen.getByTestId("check-save"));
    await waitFor(() =>
      expect(screen.getByTestId("prompt").textContent).toContain(
        "Et rektangel har omkrets 70 cm.",
      ),
    );
    await user.type(screen.getByTestId("answer"), "23");
    await user.click(screen.getByTestId("check-save"));
    const summary = await screen.findByTestId("check-summary");
    expect(summary.textContent).toContain(
      "Et rektangel har omkrets 18 cm. Den ene siden er 4 cm. Hvor lang er den andre siden?",
    );
  });
});
