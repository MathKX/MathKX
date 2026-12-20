// specs/048: the percentage a price is raised by. Practice, the strip for the new price as help, the lesson's visual, and
// the self-check. The service supplies every value and judges every answer; the app draws the strip from them.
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
import { risePercentSkill } from "./risePercentFake";

afterEach(() => {
  cleanup();
  window.localStorage.clear();
  window.history.replaceState(null, "", "/");
});

const SMALL = "numbers.rise-percent.rise-percent-small"; // 40 kr to 50 kr: 10/40 = 1/4, 25 %
const MEDIUM = "numbers.rise-percent.rise-percent-medium"; // 160 kr to 280 kr: 120/160 = 3/4, 75 %
const LARGE = "numbers.rise-percent.rise-percent-large"; // 250 kr to 350 kr: 100/250 = 2/5, 40 %

async function practise(definition: string, lang?: "en") {
  if (lang) window.localStorage.setItem("mathkx.language.v1", lang);
  const skill = risePercentSkill(definition);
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

const strip = (root: HTMLElement) => ({
  rise: within(root).getByTestId("rise-percent-rise").textContent,
  share: within(root).queryByTestId("rise-percent-share")?.textContent ?? null,
  lines: within(root).queryAllByTestId("rise-percent-line").length,
  working: within(root).queryByTestId("rise-percent-working")?.textContent ?? null,
});

async function helpSteps(user: ReturnType<typeof userEvent.setup>) {
  await user.click(screen.getByTestId("toggle-help"));
  const panel = await screen.findByTestId("help-panel");
  const steps: {
    strip: ReturnType<typeof strip>;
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
      strip: strip(panel),
      text: within(panel).getByTestId("help-step-text").textContent ?? "",
      description: within(panel)
        .getByTestId("rise-percent-strip")
        .getAttribute("aria-label"),
      all: panel.textContent ?? "",
    });
  }
  return steps;
}

describe("a question", () => {
  it("is said in words, written in kroner, and answered in percent", () => {
    expect(spokenQuestion("nb", "rise-percent", 400, 500)).toBe(
      "En sykkel kostet 400 kroner. Nå koster den 500 kroner. Hvor mange prosent er prisen satt opp med?",
    );
    expect(writtenQuestion("nb", "rise-percent", 400, 500)).toBe(
      "En sykkel kostet 400 kr. Nå koster den 500 kr. Hvor mange prosent er prisen satt opp med?",
    );
    expect(accessibleQuestion("nb", "rise-percent", 400, 500)).toBe(
      "En sykkel kostet 400 kroner. Nå koster den 500 kroner. Hvor mange prosent er prisen satt opp med?",
    );
    expect(spokenQuestion("en", "rise-percent", 400, 500)).toBe(
      "A bike cost 400 kroner. Now it costs 500 kroner. By what percentage is the price raised?",
    );
    expect(answerLabel("nb", "rise-percent")).toBe("Svar i %");
  });
});

describe("practice", () => {
  it("finds the rise, cuts the old price into parts, and gives the percent only on the last step", async () => {
    const user = await practise(MEDIUM);
    expect((await answer(user, "120")).textContent).toContain(
      "Det er økningen i kroner.",
    );
    const steps = await helpSteps(user);
    expect(steps.map((s) => s.strip)).toEqual([
      { rise: "Økning: ?", share: null, lines: 0, working: null },
      { rise: "Økning: 120 kr", share: null, lines: 5, working: "280 − 160 = 120120/160 = 3/4" },
      {
        rise: "Økning: 120 kr",
        share: "75\u00a0%",
        lines: 5,
        working: "280 − 160 = 120120/160 = 3/4100\u00a0% : 4 = 25\u00a0%3 · 25\u00a0% = 75\u00a0%",
      },
    ]);
    steps.slice(0, 2).forEach((s) => expect(s.all).not.toContain("75"));
    expect(steps[0]?.description).toBe(
      "En stripe for den nye prisen, 280 kr. Den gamle prisen, 160 kr, er 100\u00a0% og står fra venstre, og økningen er farget til høyre.",
    );
    expect(steps[1]?.description).toContain("Økningen er 120 kr.");
    expect(steps[2]?.description).toContain("Økningen er 75\u00a0%.");
    expect((await answer(user, "75 %")).dataset.status).toBe("correct");
  });

  it("names the new price's percent, the new price as the base, and anything else", async () => {
    const user = await practise(MEDIUM);
    expect((await answer(user, "175")).textContent).toContain(
      "Det er den nye prisen i prosent av den gamle.",
    );
    expect((await answer(user, "76")).textContent).toContain(
      "Finn økningen i kroner",
    );
  });

  it("names the rise as a percentage of the new price", async () => {
    const user = await practise(SMALL);
    expect((await answer(user, "20")).textContent).toContain(
      "Det er økningen i prosent av den nye prisen.",
    );
  });

  it("calls the rise one part when it is one part", async () => {
    const user = await practise(SMALL);
    await answer(user, "21");
    const steps = await helpSteps(user);
    expect(steps[1]?.strip.working).toBe("50 − 40 = 1010/40 = 1/4");
    expect(steps[2]?.strip.working).toBe("50 − 40 = 1010/40 = 1/4100\u00a0% : 4 = 25\u00a0%");
    expect(steps[2]?.text).toContain("Økningen er én del");
    steps.slice(0, 2).forEach((s) => expect(s.all).not.toContain("25"));
  });

  it("writes the division with ÷ in English", async () => {
    const user = await practise(LARGE, "en");
    expect((await answer(user, "100")).textContent).toContain(
      "That is the rise in kroner.",
    );
    const steps = await helpSteps(user);
    expect(steps[2]?.text).toContain("Each part is 100% ÷ 5 = 20%.");
    expect(steps[2]?.strip.rise).toBe("Rise: 100 kr");
    expect(steps[2]?.strip.share).toBe("40%");
    expect((await answer(user, "40 percent")).dataset.status).toBe("correct");
  });
});

describe("the lesson", () => {
  it("steps through an authored question", async () => {
    const api = createFakeApi();
    const user = userEvent.setup();
    render(<StepVisual type="rise-percent" a={400} b={500} lang="nb" api={api} />);
    const next = await screen.findByTestId("step-visual-next");
    expect(screen.getByTestId("rise-percent-strip").dataset.values).toBe("400 500");
    await user.click(next);
    expect(screen.getByTestId("rise-percent-working").textContent).toBe("500 − 400 = 100100/400 = 1/4");
    expect(api.calls).toContain("getVisualSteps rise-percent 400 500");
  });
});

describe("the self-check", () => {
  it("writes the questions in its summary, and says the prices", async () => {
    const skill = risePercentSkill(SMALL);
    const check: CheckDto = {
      id: "numbers.rise-percent.check",
      version: 1,
      skill: skill.id,
      title: { nb: "Hvor mange prosent er prisen satt opp?", en: "By what percentage is the price raised?" },
      scope: { nb: "Økningen.", en: "The rise." },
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
    await user.type(screen.getByTestId("answer"), "25");
    await user.click(screen.getByTestId("check-save"));
    await waitFor(() =>
      expect(screen.getByTestId("prompt").textContent).toContain(
        "En sykkel kostet 250 kr.",
      ),
    );
    await user.type(screen.getByTestId("answer"), "40");
    await user.click(screen.getByTestId("check-save"));
    const summary = await screen.findByTestId("check-summary");
    expect(summary.textContent).toContain(
      "En sykkel kostet 40 kr. Nå koster den 50 kr. Hvor mange prosent er prisen satt opp med?",
    );
    expect(
      within(summary)
        .getAllByTestId("check-expression")
        .map((e) => e.querySelector(".mkx-visually-hidden")?.textContent),
    ).toEqual([
      "En sykkel kostet 40 kroner. Nå koster den 50 kroner. Hvor mange prosent er prisen satt opp med?",
      "En sykkel kostet 250 kroner. Nå koster den 350 kroner. Hvor mange prosent er prisen satt opp med?",
    ]);
  });
});
