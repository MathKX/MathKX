// specs/043: the missing number from the mean. Practice, the bars as help, the lesson's visual, and the self-check.
// The service supplies every value and judges every answer; the app draws the bars from them.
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
import { meanMissingSkill } from "./meanMissingFake";

afterEach(() => {
  cleanup();
  window.localStorage.clear();
  window.history.replaceState(null, "", "/");
});

const SMALL = "statistics.mean-missing.mean-missing-small"; // mean 4, 2 and 3
const LARGE = "statistics.mean-missing.mean-missing-large"; // mean 40, 20 and 35

async function practise(definition: string, lang?: "en") {
  if (lang) window.localStorage.setItem("mathkx.language.v1", lang);
  const skill = meanMissingSkill(definition);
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
    values: string | undefined;
    unknown: boolean;
    working: string[];
    text: string;
    description: string | null;
  }[] = [];
  for (let i = 0; i < count; i++) {
    await user.click(within(panel).getByTestId("help-next"));
    const previous = steps.at(-1)?.text;
    await waitFor(() =>
      expect(within(panel).getByTestId("help-step-text").textContent).not.toBe(
        previous,
      ),
    );
    const figure = within(panel).getByTestId("mean-bars");
    steps.push({
      values: figure.dataset.values,
      unknown: within(panel).queryByTestId("mean-unknown") !== null,
      working: within(panel)
        .queryAllByRole("listitem")
        .map((li) => li.textContent ?? ""),
      text: within(panel).getByTestId("help-step-text").textContent ?? "",
      description: figure.getAttribute("aria-label"),
    });
  }
  return steps;
}

describe("a question", () => {
  it("is written in words, with no unit", () => {
    expect(writtenQuestion("nb", "mean-missing", 6, 3, 5)).toBe(
      "Gjennomsnittet av tre tall er 6. To av tallene er 3 og 5. Hva er det tredje tallet?",
    );
    expect(accessibleQuestion("en", "mean-missing", 6, 3, 5)).toBe(
      "The mean of three numbers is 6. Two of the numbers are 3 and 5. What is the third number?",
    );
    expect(spokenQuestion("en", "mean-missing", 6, 3, 5)).toBe(
      "The mean of three numbers is 6. Two of the numbers are 3 and 5. What is the third number?",
    );
    expect(answerLabel("nb", "mean-missing")).toBe(answerLabel("nb", "mean"));
  });
});

describe("practice", () => {
  it("finds the total and the two given, and draws the third bar and names it only on the last step", async () => {
    const user = await practise(SMALL);
    expect((await answer(user, "12")).textContent).toContain(
      "Det er summen av alle tre tallene.",
    );
    const steps = await helpSteps(user, 3);
    expect(
      steps.map(({ values, unknown, working }) => ({
        values,
        unknown,
        working,
      })),
    ).toEqual([
      { values: "2 3 ?", unknown: true, working: [] },
      { values: "2 3 ?", unknown: true, working: ["3 · 4 = 12", "2 + 3 = 5"] },
      {
        values: "2 3 7",
        unknown: false,
        working: ["3 · 4 = 12", "2 + 3 = 5", "12 − 5 = 7"],
      },
    ]);
    expect(steps[0]?.description).toBe(
      "To søyler, 2 og 3 høye, og en tredje søyle med ukjent høyde. Den stiplede linjen viser gjennomsnittet, 4.",
    );
    expect(steps[2]?.description).toBe(
      "Tre søyler, 2, 3 og 7 høye. Den stiplede linjen viser gjennomsnittet, 4. Alle tre er til sammen 12, og de to kjente er til sammen 5.",
    );
    steps
      .slice(0, 2)
      .forEach((s) =>
        expect(`${s.text} ${s.description} ${s.working.join(" ")}`).not.toMatch(
          /\b7\b/,
        ),
      );
    expect((await answer(user, "7")).dataset.status).toBe("correct");
  });

  it("names the sum of the two given, the mean, and a number given", async () => {
    const user = await practise(SMALL);
    expect((await answer(user, "5")).textContent).toContain(
      "Det er summen av de to tallene du vet.",
    );
    expect((await answer(user, "4")).textContent).toContain(
      "Det er gjennomsnittet.",
    );
    expect((await answer(user, "2")).textContent).toContain(
      "Det er et av tallene du vet.",
    );
  });

  it("says the working in English", async () => {
    const user = await practise(LARGE, "en");
    expect((await answer(user, "55")).textContent).toContain(
      "That is the sum of the two numbers you know.",
    );
    const steps = await helpSteps(user, 3);
    expect(steps[2]?.working).toEqual([
      "3 · 40 = 120",
      "20 + 35 = 55",
      "120 − 55 = 65",
    ]);
    expect(steps[2]?.text).toContain(
      "The third number is the rest: 120 − 55 =\u00a065.",
    );
    expect((await answer(user, "65")).dataset.status).toBe("correct");
  });
});

describe("the lesson", () => {
  it("steps through an authored question", async () => {
    const api = createFakeApi();
    const user = userEvent.setup();
    render(
      <StepVisual type="mean-missing" a={6} b={3} c={5} lang="nb" api={api} />,
    );
    const next = await screen.findByTestId("step-visual-next");
    expect(screen.getByTestId("mean-bars").dataset.values).toBe("3 5 ?");
    await user.click(next);
    await user.click(next);
    expect(screen.getByTestId("mean-bars").dataset.values).toBe("3 5 10");
    expect(api.calls).toContain("getVisualSteps mean-missing 6 3 5");
  });
});

describe("the self-check", () => {
  it("writes the questions in its summary", async () => {
    const skill = meanMissingSkill(SMALL);
    const check: CheckDto = {
      id: "statistics.mean-missing.check",
      version: 1,
      skill: skill.id,
      title: {
        nb: "Det manglende tallet fra gjennomsnittet",
        en: "The missing number from the mean",
      },
      scope: { nb: "Tre tall.", en: "Three numbers." },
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
    await user.type(screen.getByTestId("answer"), "7");
    await user.click(screen.getByTestId("check-save"));
    await waitFor(() =>
      expect(screen.getByTestId("prompt").textContent).toContain(
        "Gjennomsnittet av tre tall er 40",
      ),
    );
    await user.type(screen.getByTestId("answer"), "65");
    await user.click(screen.getByTestId("check-save"));
    const summary = await screen.findByTestId("check-summary");
    expect(summary.textContent).toContain(
      "Gjennomsnittet av tre tall er 4. To av tallene er 2 og 3. Hva er det tredje tallet?",
    );
    expect(summary.textContent).toContain(
      "Gjennomsnittet av tre tall er 40. To av tallene er 20 og 35. Hva er det tredje tallet?",
    );
  });
});
