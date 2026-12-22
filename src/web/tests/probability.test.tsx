// specs/057: the probability of one draw. Practice, the balls as help, the lesson's visual, and the self-check. The
// service supplies every value and judges every answer; the app draws the balls from them.
import { cleanup, render, screen, waitFor, within } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { afterEach, describe, expect, it } from "vitest";
import type { CheckDto } from "../src/api/types";
import { App } from "../src/App";
import { accessibleQuestion, answerHint, spokenQuestion, writtenQuestion } from "../src/components/math/MathExpr";
import { StepVisual } from "../src/components/math/StepVisual";
import { createFakeApi } from "./fakeApi";
import { probabilitySkill } from "./probabilityFake";

afterEach(() => {
  cleanup();
  window.localStorage.clear();
  window.history.replaceState(null, "", "/");
});

const SMALL = "statistics.probability.probability-small"; // 3 red, 5 blue: 3/8
const MEDIUM = "statistics.probability.probability-medium"; // 4 red, 8 blue: 4/12 = 1/3
const LARGE = "statistics.probability.probability-large"; // 14 red, 6 blue: 14/20 = 7/10

async function practise(definition: string, lang?: "en") {
  if (lang) window.localStorage.setItem("mathkx.language.v1", lang);
  const skill = probabilitySkill(definition);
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

/** What a sighted learner reads: the words for a screen reader left out. */
const seen = (element: HTMLElement | null) => {
  if (!element) return null;
  const copy = element.cloneNode(true) as HTMLElement;
  copy.querySelectorAll(".mkx-visually-hidden").forEach((e) => e.remove());
  return copy.textContent;
};

const figure = (root: HTMLElement) => ({
  red: within(root).queryAllByTestId("probability-red").length,
  blue: within(root).queryAllByTestId("probability-blue").length,
  working: seen(within(root).queryByTestId("probability-working")),
});

async function helpSteps(user: ReturnType<typeof userEvent.setup>) {
  await user.click(screen.getByTestId("toggle-help"));
  const panel = await screen.findByTestId("help-panel");
  const steps: { figure: ReturnType<typeof figure>; text: string; description: string | null; all: string }[] = [];
  for (let i = 0; i < 3; i++) {
    await user.click(within(panel).getByTestId("help-next"));
    const previous = steps.at(-1)?.text;
    await waitFor(() => expect(seen(within(panel).getByTestId("help-step-text"))).not.toBe(previous));
    steps.push({
      figure: figure(panel),
      text: seen(within(panel).getByTestId("help-step-text")) ?? "",
      description: within(panel).getByTestId("probability-balls").getAttribute("aria-label"),
      all: seen(panel) ?? "",
    });
  }
  return steps;
}

describe("a question", () => {
  it("is said and written in words, and answered with a fraction", () => {
    const nb = "I en pose er det 3 røde og 5 blå kuler. Du trekker én tilfeldig kule. Hva er sannsynligheten for å trekke en rød kule?";
    expect(spokenQuestion("nb", "probability", 3, 5)).toBe(nb);
    expect(writtenQuestion("nb", "probability", 3, 5)).toBe(nb);
    expect(accessibleQuestion("nb", "probability", 3, 5)).toBe(nb);
    expect(spokenQuestion("en", "probability", 3, 5)).toBe(
      "A bag has 3 red and 5 blue balls. You draw one ball at random. What is the probability of drawing a red ball?",
    );
    expect(answerHint("nb", "probability")).toContain("skråstrek");
  });
});

describe("practice", () => {
  it("draws the balls, counts them, and gives the probability only on the last step", async () => {
    const user = await practise(SMALL);
    // A slash must be on the phone's keyboard.
    expect(screen.getByTestId("answer").getAttribute("inputmode")).not.toBe("numeric");
    expect((await answer(user, "3")).textContent).toContain("er bare ett tall. Skriv sannsynligheten som en brøk");
    const steps = await helpSteps(user);
    expect(steps.map((s) => s.figure)).toEqual([
      { red: 3, blue: 5, working: null },
      { red: 3, blue: 5, working: "Alle kulene: 3 + 5 = 8" },
      { red: 3, blue: 5, working: "Alle kulene: 3 + 5 = 8Rød kule: 3/8" },
    ]);
    steps.slice(0, 2).forEach((s) => expect(s.all).not.toContain("3/8"));
    expect(steps[0]?.description).toBe("3 røde kuler, merket R, og 5 blå kuler, merket B.");
    expect(steps[2]?.description).toBe("3 røde kuler, merket R, og 5 blå kuler, merket B. I alt 8 kuler. Sannsynligheten for en rød kule er 3 åttedeler.");
    expect((await answer(user, "3/8")).dataset.status).toBe("correct");
  });

  it("names red against blue, the blue balls, the numbers swapped, one ball, and anything else", async () => {
    const user = await practise(SMALL);
    for (const [text, feedback] of [
      ["3/5", "Det er de røde kulene mot de blå."],
      ["5/8", "Det er sannsynligheten for å trekke en blå kule."],
      ["8/3", "Tallene har byttet plass."],
      ["1/8", "Det er sannsynligheten for én bestemt kule."],
      ["2/8", "Ikke riktig ennå. Skriv de røde kulene over brøkstreken"],
    ] as const)
      expect((await answer(user, text)).textContent).toContain(feedback);
  });

  it("simplifies the fraction on the last step, and takes any equal fraction", async () => {
    const user = await practise(MEDIUM);
    await answer(user, "4/8");
    const steps = await helpSteps(user);
    expect(steps[2]?.figure.working).toBe("Alle kulene: 4 + 8 = 12Rød kule: 4/12 = 1/3");
    expect(steps[2]?.text).toContain("Brøken kan forkortes: 4/12 = 1/3.");
    expect((await answer(user, "1/3")).dataset.status).toBe("correct");
  });

  it("is in English too, with two rows of balls", async () => {
    const user = await practise(LARGE, "en");
    expect((await answer(user, "14/6")).textContent).toContain("That is the red balls against the blue ones.");
    const steps = await helpSteps(user);
    expect(steps[2]?.figure).toEqual({ red: 14, blue: 6, working: "All the balls: 14 + 6 = 20A red ball: 14/20 = 7/10" });
    expect(steps[2]?.text).toContain("14 of the 20 balls are red, so the probability of drawing a red ball is 14/20.");
  });
});

describe("the lesson", () => {
  it("steps through an authored bag", async () => {
    const api = createFakeApi();
    const user = userEvent.setup();
    render(<StepVisual type="probability" a={3} b={4} lang="nb" api={api} />);
    const next = await screen.findByTestId("step-visual-next");
    expect(screen.getByTestId("probability-balls").dataset.values).toBe("3 4");
    expect(screen.queryByTestId("probability-solved")).toBeNull();
    await user.click(next);
    await user.click(next);
    expect(seen(screen.getByTestId("probability-solved"))).toBe("Rød kule: 3/7");
    expect(api.calls).toContain("getVisualSteps probability 3 4");
  });
});

describe("the self-check", () => {
  it("writes the questions and the fractions in its summary", async () => {
    const skill = probabilitySkill(SMALL);
    const check: CheckDto = {
      id: "statistics.probability.check",
      version: 1,
      skill: skill.id,
      title: { nb: "Sannsynlighet", en: "Probability" },
      scope: { nb: "Sannsynlighet.", en: "Probability." },
      questions: [
        { definition: SMALL, version: 1, seed: "1" },
        { definition: LARGE, version: 1, seed: "1" },
      ],
    };
    render(<App api={createFakeApi({ skills: [skill], checks: [check] })} initialPath={`/checks/${check.id}`} />);
    const user = userEvent.setup();
    await user.click(await screen.findByTestId("check-start"));
    await screen.findByTestId("independent-question");
    await user.type(screen.getByTestId("answer"), "3/8");
    await user.click(screen.getByTestId("check-save"));
    await waitFor(() => expect(screen.getByTestId("prompt").textContent).toContain("14 røde og 6 blå kuler"));
    await user.type(screen.getByTestId("answer"), "6/20");
    await user.click(screen.getByTestId("check-save"));
    const summary = await screen.findByTestId("check-summary");
    expect(within(summary).getAllByTestId("check-expression").map((e) => e.querySelector(".mkx-visually-hidden")?.textContent)).toEqual([
      "I en pose er det 3 røde og 5 blå kuler. Du trekker én tilfeldig kule. Hva er sannsynligheten for å trekke en rød kule?",
      "I en pose er det 14 røde og 6 blå kuler. Du trekker én tilfeldig kule. Hva er sannsynligheten for å trekke en rød kule?",
    ]);
    expect(seen(summary)).toContain("6/20");
  });
});
