// specs/033: the mean. Practice, the bars as help, the lesson's visual, and the self-check. The service supplies every
// value and judges every answer; the app draws the bars from the numbers and writes them.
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
import { pairKey } from "../src/state/selection";
import { meanSkill } from "./meanFake";
import { createFakeApi } from "./fakeApi";

afterEach(() => {
  cleanup();
  window.localStorage.clear();
  window.history.replaceState(null, "", "/");
});

const SMALL = "statistics.mean.mean-small"; // 2, 3, and 10
const LARGE = "statistics.mean.mean-large"; // 30, 55, and 95

async function practise(definition: string, lang?: "en") {
  if (lang) window.localStorage.setItem("mathkx.language.v1", lang);
  const skill = meanSkill(definition);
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

const figure = (root: HTMLElement) => ({
  values: within(root).queryByTestId("mean-bars")?.dataset.values ?? null,
  x: within(root).queryByTestId("mean-x")?.textContent ?? null,
  working: within(root).queryByTestId("mean-working")?.textContent ?? null,
});

async function helpSteps(user: ReturnType<typeof userEvent.setup>) {
  await user.click(screen.getByTestId("toggle-help"));
  const panel = await screen.findByTestId("help-panel");
  const steps: {
    text: string;
    figure: ReturnType<typeof figure>;
    description: string | null;
  }[] = [];
  for (let i = 0; i < 3; i++) {
    await user.click(within(panel).getByTestId("help-next"));
    const previous = steps.at(-1)?.text;
    await waitFor(() => {
      const text = within(panel).getByTestId("help-step-text").textContent;
      expect(text).toBeTruthy();
      expect(text).not.toBe(previous);
    });
    steps.push({
      text: within(panel).getByTestId("help-step-text").textContent ?? "",
      figure: figure(panel),
      description: within(panel)
        .getByTestId("mean-bars")
        .getAttribute("aria-label"),
    });
  }
  return steps;
}

describe("a question", () => {
  it("is said and written in words, with a plain answer label", () => {
    expect(spokenQuestion("nb", "mean", 2, 3, 10)).toBe(
      "Hva er gjennomsnittet av 2, 3 og 10?",
    );
    expect(spokenQuestion("en", "mean", 2, 3, 10)).toBe(
      "What is the mean of 2, 3, and 10?",
    );
    expect(writtenQuestion("nb", "mean", 2, 3, 10)).toBe(
      "Gjennomsnittet av 2, 3 og 10",
    );
    expect(answerLabel("nb", "mean")).toBe(answerLabel("nb", "addition"));
  });
});

describe("avoiding recent questions", () => {
  it("takes the same three numbers in another order as the same question", () => {
    // PR 114 review: the generator gives both 2, 3, 10 and 10, 2, 3.
    expect(pairKey(10, 2, 3, undefined, "mean")).toBe(
      pairKey(2, 3, 10, undefined, "mean"),
    );
    expect(pairKey(2, 3, 10, undefined, "mean")).not.toBe(
      pairKey(2, 4, 9, undefined, "mean"),
    );
  });
});

describe("practice", () => {
  it("writes the numbers, names the middle number, and adds before it shares", async () => {
    const user = await practise(SMALL);
    const prompt = screen.getByTestId("prompt");
    expect(prompt.textContent).toContain("Gjennomsnittet av 2, 3 og 10");
    expect(within(prompt).queryByTestId("mean-bars")).toBeNull();
    expect((await answer(user, "3")).textContent).toContain(
      "Det er tallet i midten når du setter tallene i rekkefølge.",
    );
    const steps = await helpSteps(user);
    expect(steps.map((s) => s.figure)).toEqual([
      { values: "2 3 10", x: null, working: null },
      { values: "2 3 10", x: null, working: "2 + 3 + 10 = 15" },
      { values: "2 3 10", x: "5", working: "15 : 3 = 5" },
    ]);
    expect(steps[0]?.text).toContain("jevner dem ut");
    expect(steps[0]?.description).toBe("Tre søyler, 2, 3 og 10 høye.");
    expect(steps[2]?.description).toContain(
      "Jevnet ut er alle tre søylene 5 høye.",
    );
    expect((await answer(user, "5")).dataset.status).toBe("correct");
  });

  it("names a sum divided by 2, in English", async () => {
    const user = await practise(LARGE, "en");
    expect((await answer(user, "90")).textContent).toContain(
      "That is half the sum.",
    );
    expect((await answer(user, "180")).textContent).toContain(
      "That is the sum of the numbers.",
    );
    expect((await answer(user, "65")).textContent).toContain(
      "the largest and the smallest",
    );
  });
});

describe("the lesson", () => {
  it("steps through an authored question", async () => {
    const api = createFakeApi();
    const user = userEvent.setup();
    render(<StepVisual type="mean" a={4} b={8} c={6} lang="nb" api={api} />);
    const next = await screen.findByTestId("step-visual-next");
    expect(screen.getByTestId("mean-bars").dataset.values).toBe("4 8 6");
    await user.click(next);
    expect(screen.getByTestId("mean-working").textContent).toBe(
      "4 + 8 + 6 = 18",
    );
    expect(api.calls).toContain("getVisualSteps mean 4 8 6");
  });
});

describe("the self-check", () => {
  it("writes the questions in its summary", async () => {
    const skill = meanSkill(SMALL);
    const check: CheckDto = {
      id: "statistics.mean.check",
      version: 1,
      skill: skill.id,
      title: { nb: "Gjennomsnitt", en: "The mean" },
      scope: { nb: "Gjennomsnitt.", en: "The mean." },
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
        "30, 55 og 95",
      ),
    );
    await user.type(screen.getByTestId("answer"), "60");
    await user.click(screen.getByTestId("check-save"));
    const summary = await screen.findByTestId("check-summary");
    expect(summary.textContent).toContain("Gjennomsnittet av 2, 3 og 10");
    expect(summary.textContent).toContain("Gjennomsnittet av 30, 55 og 95");
  });
});
