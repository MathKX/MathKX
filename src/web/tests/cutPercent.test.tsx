// specs/047: the percentage a price is cut by. Practice, the strip for the old price as help, the lesson's visual, and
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
import { cutPercentSkill } from "./cutPercentFake";

afterEach(() => {
  cleanup();
  window.localStorage.clear();
  window.history.replaceState(null, "", "/");
});

const SMALL = "numbers.cut-percent.cut-percent-small"; // 50 kr to 40 kr: 10/50 = 1/5, 20 %
const MEDIUM = "numbers.cut-percent.cut-percent-medium"; // 160 kr to 40 kr: 120/160 = 3/4, 75 %
const LARGE = "numbers.cut-percent.cut-percent-large"; // 250 kr to 150 kr: 100/250 = 2/5, 40 %

async function practise(definition: string, lang?: "en") {
  if (lang) window.localStorage.setItem("mathkx.language.v1", lang);
  const skill = cutPercentSkill(definition);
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
  cut: within(root).getByTestId("cut-percent-cut").textContent,
  lines: within(root).queryAllByTestId("cut-percent-line").length,
  working: within(root).queryByTestId("cut-percent-working")?.textContent ?? null,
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
        .getByTestId("cut-percent-strip")
        .getAttribute("aria-label"),
      all: panel.textContent ?? "",
    });
  }
  return steps;
}

describe("a question", () => {
  it("is said in words, written in kroner, and answered in percent", () => {
    expect(spokenQuestion("nb", "cut-percent", 400, 300)).toBe(
      "En jakke kostet 400 kroner. Nå koster den 300 kroner. Hvor mange prosent er prisen satt ned med?",
    );
    expect(writtenQuestion("nb", "cut-percent", 400, 300)).toBe(
      "En jakke kostet 400 kr. Nå koster den 300 kr. Hvor mange prosent er prisen satt ned med?",
    );
    expect(accessibleQuestion("nb", "cut-percent", 400, 300)).toBe(
      "En jakke kostet 400 kroner. Nå koster den 300 kroner. Hvor mange prosent er prisen satt ned med?",
    );
    expect(spokenQuestion("en", "cut-percent", 400, 300)).toBe(
      "A jacket cost 400 kroner. Now it costs 300 kroner. By what percentage is the price cut?",
    );
    expect(answerLabel("nb", "cut-percent")).toBe("Svar i %");
  });
});

describe("practice", () => {
  it("finds the cut, cuts the strip into parts, and gives the percent only on the last step", async () => {
    const user = await practise(MEDIUM);
    expect((await answer(user, "120")).textContent).toContain(
      "Det er avslaget i kroner.",
    );
    const steps = await helpSteps(user);
    expect(steps.map((s) => s.strip)).toEqual([
      { cut: "Avslag: ?", lines: 0, working: null },
      { cut: "Avslag: 120 kr", lines: 3, working: "160 − 40 = 120120/160 = 3/4" },
      {
        cut: "Avslag: 120 kr = 75\u00a0%",
        lines: 3,
        working: "160 − 40 = 120120/160 = 3/4100\u00a0% : 4 = 25\u00a0%3 · 25\u00a0% = 75\u00a0%",
      },
    ]);
    steps.slice(0, 2).forEach((s) => expect(s.all).not.toContain("75"));
    expect(steps[0]?.description).toBe(
      "En stripe for den gamle prisen, 160 kr, som er 100\u00a0%. Den nye prisen, 40 kr, står fra venstre, og avslaget er farget til høyre.",
    );
    expect(steps[1]?.description).toContain("Avslaget er 120 kr.");
    expect(steps[2]?.description).toContain("Avslaget er 75\u00a0%.");
    expect((await answer(user, "75 %")).dataset.status).toBe("correct");
  });

  it("names the new price's percent, the new price as the base, and anything else", async () => {
    const user = await practise(MEDIUM);
    expect((await answer(user, "25")).textContent).toContain(
      "Det er den nye prisen i prosent av den gamle.",
    );
    expect((await answer(user, "300")).textContent).toContain(
      "Det er avslaget i prosent av den nye prisen.",
    );
    expect((await answer(user, "76")).textContent).toContain(
      "Finn avslaget i kroner",
    );
  });

  it("calls the cut one part when it is one part", async () => {
    const user = await practise(SMALL);
    await answer(user, "21");
    const steps = await helpSteps(user);
    expect(steps[1]?.strip.working).toBe("50 − 40 = 1010/50 = 1/5");
    expect(steps[2]?.strip.working).toBe("50 − 40 = 1010/50 = 1/5100\u00a0% : 5 = 20\u00a0%");
    expect(steps[2]?.text).toContain("Avslaget er én del");
    steps.slice(0, 2).forEach((s) => expect(s.all).not.toContain("20"));
  });

  it("writes the division with ÷ in English", async () => {
    const user = await practise(LARGE, "en");
    expect((await answer(user, "100")).textContent).toContain(
      "That is the cut in kroner.",
    );
    const steps = await helpSteps(user);
    expect(steps[2]?.text).toContain("Each part is 100% ÷ 5 = 20%.");
    expect(steps[2]?.strip.cut).toBe("Cut: 100 kr = 40%");
    expect((await answer(user, "40 percent")).dataset.status).toBe("correct");
  });
});

describe("the lesson", () => {
  it("steps through an authored question", async () => {
    const api = createFakeApi();
    const user = userEvent.setup();
    render(<StepVisual type="cut-percent" a={400} b={300} lang="nb" api={api} />);
    const next = await screen.findByTestId("step-visual-next");
    expect(screen.getByTestId("cut-percent-strip").dataset.values).toBe("400 300");
    await user.click(next);
    expect(screen.getByTestId("cut-percent-working").textContent).toBe("400 − 300 = 100100/400 = 1/4");
    expect(api.calls).toContain("getVisualSteps cut-percent 400 300");
  });
});

describe("the self-check", () => {
  it("writes the questions in its summary, and says the prices", async () => {
    const skill = cutPercentSkill(SMALL);
    const check: CheckDto = {
      id: "numbers.cut-percent.check",
      version: 1,
      skill: skill.id,
      title: { nb: "Hvor mange prosent er prisen satt ned?", en: "By what percentage is the price cut?" },
      scope: { nb: "Avslaget.", en: "The cut." },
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
    await user.type(screen.getByTestId("answer"), "20");
    await user.click(screen.getByTestId("check-save"));
    await waitFor(() =>
      expect(screen.getByTestId("prompt").textContent).toContain(
        "En jakke kostet 250 kr.",
      ),
    );
    await user.type(screen.getByTestId("answer"), "40");
    await user.click(screen.getByTestId("check-save"));
    const summary = await screen.findByTestId("check-summary");
    expect(summary.textContent).toContain(
      "En jakke kostet 50 kr. Nå koster den 40 kr. Hvor mange prosent er prisen satt ned med?",
    );
    expect(
      within(summary)
        .getAllByTestId("check-expression")
        .map((e) => e.querySelector(".mkx-visually-hidden")?.textContent),
    ).toEqual([
      "En jakke kostet 50 kroner. Nå koster den 40 kroner. Hvor mange prosent er prisen satt ned med?",
      "En jakke kostet 250 kroner. Nå koster den 150 kroner. Hvor mange prosent er prisen satt ned med?",
    ]);
  });
});
