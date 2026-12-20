// specs/045: finding the percent. Practice, the strip for the pupils as help, the lesson's visual, and the self-check.
// The service supplies every value and judges every answer; the app draws the strip from them.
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
import { findPercentSkill } from "./findPercentFake";

afterEach(() => {
  cleanup();
  window.localStorage.clear();
  window.history.replaceState(null, "", "/");
});

const SMALL = "numbers.find-the-percent.find-percent-small"; // 9 of 12: 3/4, 75 %
const MEDIUM = "numbers.find-the-percent.find-percent-medium"; // 15 of 60: 1/4, 25 %
const LARGE = "numbers.find-the-percent.find-percent-large"; // 72 of 180: 2/5, 40 %

async function practise(definition: string, lang?: "en") {
  if (lang) window.localStorage.setItem("mathkx.language.v1", lang);
  const skill = findPercentSkill(definition);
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
  whole: within(root).getByTestId("find-percent-whole").textContent,
  count: within(root).getByTestId("find-percent-count").textContent,
  cuts: within(root).queryAllByTestId("find-percent-cut").length,
  working: within(root).queryByTestId("find-percent-working")?.textContent ?? null,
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
        .getByTestId("find-percent-strip")
        .getAttribute("aria-label"),
      all: panel.textContent ?? "",
    });
  }
  return steps;
}

describe("a question", () => {
  it("is said and written in words, and answered in %", () => {
    const nb = "Av 60 elever sykler 15 til skolen. Hvor mange prosent av elevene sykler?";
    expect(spokenQuestion("nb", "find-percent", 15, 60)).toBe(nb);
    expect(writtenQuestion("nb", "find-percent", 15, 60)).toBe(nb);
    expect(accessibleQuestion("nb", "find-percent", 15, 60)).toBe(nb);
    expect(spokenQuestion("en", "find-percent", 15, 60)).toBe(
      "Of 60 pupils, 15 cycle to school. What percentage of the pupils cycle?",
    );
    expect(answerLabel("nb", "find-percent")).toBe("Svar i %");
  });
});

describe("practice", () => {
  it("colours the part, cuts the strip into equal parts, and gives the percent only on the last step", async () => {
    const user = await practise(SMALL);
    expect((await answer(user, "9")).textContent).toContain(
      "Det er antallet elever som sykler, ikke prosenten.",
    );
    const steps = await helpSteps(user);
    expect(steps.map((s) => s.strip)).toEqual([
      { whole: "12 elever = 100\u00a0%", count: "9 elever", cuts: 0, working: null },
      { whole: "12 elever = 100\u00a0%", count: "9 elever", cuts: 3, working: "9/12 = 3/4" },
      {
        whole: "12 elever = 100\u00a0%",
        count: "9 elever = 75\u00a0%",
        cuts: 3,
        working: "9/12 = 3/4100\u00a0% : 4 = 25\u00a0%3 · 25\u00a0% = 75\u00a0%",
      },
    ]);
    steps.slice(0, 2).forEach((s) => expect(s.all).not.toContain("75"));
    expect(steps[0]?.description).toBe(
      "En stripe for alle 12 elevene, som er 100\u00a0%. De 9 som sykler, er farget fra venstre.",
    );
    expect(steps[2]?.description).toContain(
      "Hver del er 25\u00a0%, så den fargede delen er 75\u00a0%.",
    );
    expect((await answer(user, "75 %")).dataset.status).toBe("correct");
  });

  it("names the others' percent, the whole over the part, and anything else", async () => {
    const user = await practise(MEDIUM);
    expect((await answer(user, "75")).textContent).toContain(
      "Det er prosenten av de elevene som ikke sykler.",
    );
    expect((await answer(user, "4")).textContent).toContain(
      "Det er alle elevene delt på dem som sykler.",
    );
    expect((await answer(user, "30")).textContent).toContain(
      "Skriv dem som sykler som en brøk",
    );
  });

  it("says one part is the answer when the fraction has 1 on top", async () => {
    const user = await practise(MEDIUM);
    await answer(user, "30");
    const steps = await helpSteps(user);
    expect(steps[1]?.strip.working).toBe("15/60 = 1/4");
    expect(steps[2]?.strip.working).toBe("15/60 = 1/4100\u00a0% : 4 = 25\u00a0%");
    expect(steps[2]?.text).toContain(
      "Hver del er 100\u00a0% : 4 = 25\u00a0%. De som sykler, er én del, så 25\u00a0% av elevene sykler.",
    );
    steps.slice(0, 2).forEach((s) => expect(s.all).not.toContain("25"));
  });

  it("writes the division with ÷ in English", async () => {
    const user = await practise(LARGE, "en");
    expect((await answer(user, "72")).textContent).toContain(
      "That is the number of pupils who cycle, not the percentage.",
    );
    const steps = await helpSteps(user);
    expect(steps[1]?.text).toContain(
      "The strip is cut into 5 equal parts, and 2 of them are coloured.",
    );
    expect(steps[2]?.text).toContain(
      "Each part is 100% ÷ 5 = 20%. 2 parts are 2 · 20% = 40%, so 40% of the pupils cycle.",
    );
    expect(steps[2]?.strip.working).toBe("72/180 = 2/5100% ÷ 5 = 20%2 · 20% = 40%");
    expect((await answer(user, "40 percent")).dataset.status).toBe("correct");
  });
});

describe("the lesson", () => {
  it("steps through an authored question whose fraction cannot be simplified", async () => {
    const api = createFakeApi();
    const user = userEvent.setup();
    render(<StepVisual type="find-percent" a={3} b={10} lang="nb" api={api} />);
    const next = await screen.findByTestId("step-visual-next");
    expect(screen.getByTestId("find-percent-strip").dataset.values).toBe("3 10");
    await user.click(next);
    expect(screen.getByTestId("find-percent-working").textContent).toBe("3/10");
    expect(screen.getAllByTestId("find-percent-cut")).toHaveLength(9);
    expect(api.calls).toContain("getVisualSteps find-percent 3 10");
  });
});

describe("the self-check", () => {
  it("writes the questions in its summary", async () => {
    const skill = findPercentSkill(SMALL);
    const check: CheckDto = {
      id: "numbers.find-the-percent.check",
      version: 1,
      skill: skill.id,
      title: { nb: "Finn prosenten", en: "Find the percentage" },
      scope: { nb: "Prosenten.", en: "The percentage." },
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
    await user.type(screen.getByTestId("answer"), "75");
    await user.click(screen.getByTestId("check-save"));
    await waitFor(() =>
      expect(screen.getByTestId("prompt").textContent).toContain(
        "Av 180 elever sykler 72 til skolen.",
      ),
    );
    await user.type(screen.getByTestId("answer"), "40");
    await user.click(screen.getByTestId("check-save"));
    const summary = await screen.findByTestId("check-summary");
    expect(summary.textContent).toContain(
      "Av 12 elever sykler 9 til skolen. Hvor mange prosent av elevene sykler?",
    );
    expect(
      within(summary)
        .getAllByTestId("check-expression")
        .map((e) => e.querySelector(".mkx-visually-hidden")?.textContent),
    ).toEqual([
      "Av 12 elever sykler 9 til skolen. Hvor mange prosent av elevene sykler?",
      "Av 180 elever sykler 72 til skolen. Hvor mange prosent av elevene sykler?",
    ]);
  });
});
