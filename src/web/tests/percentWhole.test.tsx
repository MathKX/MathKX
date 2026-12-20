// specs/046: the whole from a part and its percent. Practice, the strip for the pupils as help, the lesson's visual, and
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
import { percentWholeSkill } from "./percentWholeFake";

afterEach(() => {
  cleanup();
  window.localStorage.clear();
  window.history.replaceState(null, "", "/");
});

const SMALL = "numbers.whole-from-percent.whole-from-percent-small"; // 20 % are 6: 1/5, 30 in all
const MEDIUM = "numbers.whole-from-percent.whole-from-percent-medium"; // 35 % are 21: 7/20, one part 3, 60 in all
const LARGE = "numbers.whole-from-percent.whole-from-percent-large"; // 75 % are 90: 3/4, one part 30, 120 in all

async function practise(definition: string, lang?: "en") {
  if (lang) window.localStorage.setItem("mathkx.language.v1", lang);
  const skill = percentWholeSkill(definition);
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
  all: within(root).getByTestId("percent-whole-all").textContent,
  count: within(root).getByTestId("percent-whole-count").textContent,
  cuts: within(root).queryAllByTestId("percent-whole-cut").length,
  working: within(root).queryByTestId("percent-whole-working")?.textContent ?? null,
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
        .getByTestId("percent-whole-strip")
        .getAttribute("aria-label"),
      all: panel.textContent ?? "",
    });
  }
  return steps;
}

describe("a question", () => {
  it("is said in words, written with the percent sign, and answered in pupils", () => {
    expect(spokenQuestion("nb", "percent-whole", 12, 30)).toBe(
      "30 prosent av elevene sykler til skolen. Det er 12 elever. Hvor mange elever er det i alt?",
    );
    expect(writtenQuestion("nb", "percent-whole", 12, 30)).toBe(
      "30\u00a0% av elevene sykler til skolen. Det er 12 elever. Hvor mange elever er det i alt?",
    );
    expect(accessibleQuestion("nb", "percent-whole", 12, 30)).toBe(
      "30 prosent av elevene sykler til skolen. Det er 12 elever. Hvor mange elever er det i alt?",
    );
    expect(spokenQuestion("en", "percent-whole", 12, 30)).toBe(
      "30 percent of the pupils cycle to school. That is 12 pupils. How many pupils are there in all?",
    );
    expect(answerLabel("nb", "percent-whole")).toBe("Svar");
  });
});

describe("practice", () => {
  it("cuts the strip into parts, and gives all the pupils only on the last step", async () => {
    const user = await practise(MEDIUM);
    expect((await answer(user, "21")).textContent).toContain(
      "Det er elevene som sykler.",
    );
    const steps = await helpSteps(user);
    expect(steps.map((s) => s.strip)).toEqual([
      { all: "? elever = 100\u00a0%", count: "21 elever = 35\u00a0%", cuts: 0, working: null },
      { all: "? elever = 100\u00a0%", count: "21 elever = 35\u00a0%", cuts: 19, working: "35\u00a0% = 7/2021 : 7 = 3" },
      {
        all: "60 elever = 100\u00a0%",
        count: "21 elever = 35\u00a0%",
        cuts: 19,
        working: "35\u00a0% = 7/2021 : 7 = 320 · 3 = 60",
      },
    ]);
    steps.slice(0, 2).forEach((s) => expect(s.all).not.toContain("60"));
    expect(steps[0]?.description).toBe(
      "En stripe for alle elevene, som er 100\u00a0%. De 21 elevene som sykler, er 35\u00a0%, farget fra venstre.",
    );
    expect(steps[1]?.description).toContain("Én del er 3 elever.");
    expect(steps[2]?.description).toContain("Alle de 20 delene er 60 elever.");
    expect((await answer(user, "60 elever")).dataset.status).toBe("correct");
  });

  it("names one part, the others, and anything else", async () => {
    const user = await practise(MEDIUM);
    expect((await answer(user, "3")).textContent).toContain("Det er én del.");
    expect((await answer(user, "39")).textContent).toContain(
      "Det er elevene som ikke sykler.",
    );
    expect((await answer(user, "61")).textContent).toContain(
      "Finn hvor mange elever én del er",
    );
  });

  it("calls the pupils one part when the percent is one part", async () => {
    const user = await practise(SMALL);
    await answer(user, "31");
    const steps = await helpSteps(user);
    expect(steps[1]?.strip.working).toBe("20\u00a0% = 1/5");
    expect(steps[1]?.text).toContain(
      "Stripen er delt i 5 like store deler, og de 6 elevene er én av dem.",
    );
    expect(steps[2]?.strip.working).toBe("20\u00a0% = 1/55 · 6 = 30");
    steps.slice(0, 2).forEach((s) => expect(s.all).not.toContain("30"));
  });

  it("writes the division with ÷ in English", async () => {
    const user = await practise(LARGE, "en");
    expect((await answer(user, "30")).textContent).toContain(
      "That is one part.",
    );
    const steps = await helpSteps(user);
    expect(steps[1]?.text).toContain("One part is 90 ÷ 3 = 30 pupils.");
    expect(steps[2]?.text).toContain("All 4 parts are 4 · 30 = 120 pupils.");
    expect(steps[2]?.strip.all).toBe("120 pupils = 100%");
    expect((await answer(user, "120 pupils")).dataset.status).toBe("correct");
  });
});

describe("the lesson", () => {
  it("steps through an authored question", async () => {
    const api = createFakeApi();
    const user = userEvent.setup();
    render(<StepVisual type="percent-whole" a={12} b={30} lang="nb" api={api} />);
    const next = await screen.findByTestId("step-visual-next");
    expect(screen.getByTestId("percent-whole-strip").dataset.values).toBe("12 30");
    await user.click(next);
    expect(screen.getByTestId("percent-whole-working").textContent).toBe("30\u00a0% = 3/1012 : 3 = 4");
    expect(api.calls).toContain("getVisualSteps percent-whole 12 30");
  });
});

describe("the self-check", () => {
  it("writes the questions in its summary, and says the percent", async () => {
    const skill = percentWholeSkill(SMALL);
    const check: CheckDto = {
      id: "numbers.whole-from-percent.check",
      version: 1,
      skill: skill.id,
      title: { nb: "Finn det hele fra prosenten", en: "Find the whole from a percentage" },
      scope: { nb: "Det hele.", en: "The whole." },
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
    await user.type(screen.getByTestId("answer"), "30");
    await user.click(screen.getByTestId("check-save"));
    await waitFor(() =>
      expect(screen.getByTestId("prompt").textContent).toContain(
        "Det er 90 elever.",
      ),
    );
    await user.type(screen.getByTestId("answer"), "120");
    await user.click(screen.getByTestId("check-save"));
    const summary = await screen.findByTestId("check-summary");
    expect(summary.textContent).toContain(
      "20\u00a0% av elevene sykler til skolen. Det er 6 elever. Hvor mange elever er det i alt?",
    );
    expect(
      within(summary)
        .getAllByTestId("check-expression")
        .map((e) => e.querySelector(".mkx-visually-hidden")?.textContent),
    ).toEqual([
      "20 prosent av elevene sykler til skolen. Det er 6 elever. Hvor mange elever er det i alt?",
      "75 prosent av elevene sykler til skolen. Det er 90 elever. Hvor mange elever er det i alt?",
    ]);
  });
});
