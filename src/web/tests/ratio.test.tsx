// specs/038: sharing in a ratio. Practice, the strip of equal parts as help, the lesson's visual, and the self-check.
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
import { ratioSkill } from "./ratioFake";

afterEach(() => {
  cleanup();
  window.localStorage.clear();
  window.history.replaceState(null, "", "/");
});

const SMALL = "numbers.ratio.ratio-small"; // 30 kr as 2 : 3
const MEDIUM = "numbers.ratio.ratio-medium"; // 25 kr as 1 : 4
const LARGE = "numbers.ratio.ratio-large"; // 450 kr as 2 : 7

async function practise(definition: string, lang?: "en") {
  if (lang) window.localStorage.setItem("mathkx.language.v1", lang);
  const skill = ratioSkill(definition);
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
  first: within(root).queryAllByTestId("ratio-part-first").length,
  second: within(root).queryAllByTestId("ratio-part-second").length,
  values: within(root)
    .queryAllByTestId("ratio-part-value")
    .map((v) => v.textContent),
  x: within(root).queryByTestId("ratio-x")?.textContent ?? null,
  working: within(root).queryByTestId("ratio-working")?.textContent ?? null,
});

async function helpSteps(
  user: ReturnType<typeof userEvent.setup>,
  count: number,
) {
  await user.click(screen.getByTestId("toggle-help"));
  const panel = await screen.findByTestId("help-panel");
  const steps: {
    strip: ReturnType<typeof strip>;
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
      strip: strip(panel),
      text: within(panel).getByTestId("help-step-text").textContent ?? "",
      description: within(panel)
        .getByTestId("ratio-strip")
        .getAttribute("aria-label"),
      all: panel.textContent ?? "",
    });
  }
  return steps;
}

describe("a question", () => {
  it("is said and written in words, and answered in kr", () => {
    expect(spokenQuestion("nb", "ratio-share", 2, 3, 30)).toBe(
      "Ada og Ben deler 30 kr i forholdet 2 til 3. Hvor mye får Ada?",
    );
    expect(spokenQuestion("en", "ratio-share", 2, 3, 30)).toBe(
      "Ada and Ben share 30 kr in the ratio 2 to 3. How much does Ada get?",
    );
    expect(writtenQuestion("nb", "ratio-share", 2, 3, 30)).toBe(
      "Ada og Ben deler 30 kr i forholdet 2 : 3. Hvor mye får Ada?",
    );
    expect(answerLabel("nb", "ratio-share")).toBe("Svar i kr");
    // My work and the self-check summary say the colon too (PR 119 review).
    expect(accessibleQuestion("nb", "ratio-share", 2, 3, 30)).toBe(
      "Ada og Ben deler 30 kr i forholdet 2 til 3. Hvor mye får Ada?",
    );
  });
});

describe("practice", () => {
  it("draws the parts, then their size, and Ada's share only on the last step", async () => {
    const user = await practise(SMALL);
    expect((await answer(user, "18")).textContent).toContain(
      "Det er det Ben får.",
    );
    const steps = await helpSteps(user, 3);
    expect(steps.map((s) => s.strip)).toEqual([
      { first: 2, second: 3, values: [], x: null, working: null },
      {
        first: 2,
        second: 3,
        values: ["6", "6", "6", "6", "6"],
        x: null,
        working: "30 : 5 = 6",
      },
      {
        first: 2,
        second: 3,
        values: ["6", "6", "6", "6", "6"],
        x: "12 kr",
        working: "30 : 5 = 62 · 6 = 12 kr",
      },
    ]);
    steps.slice(0, 2).forEach((s) => expect(s.all).not.toContain("12"));
    // Ada's numbers are marked, so high contrast can write them in the highlight's own text colour (PR 119 review).
    expect(document.querySelectorAll(".mkx-ratio__value--first")).toHaveLength(
      2,
    );
    expect(steps[0]?.description).toBe(
      "En stripe delt i 5 like store deler, 30 kr til sammen. Ada har 2 av dem, Ben 3.",
    );
    expect(steps[2]?.description).toContain("Ada får 12 kr.");
    expect((await answer(user, "12 kr")).dataset.status).toBe("correct");
  });

  it("names one part and half the amount", async () => {
    const user = await practise(SMALL);
    expect((await answer(user, "6")).textContent).toContain("Det er én del.");
    expect((await answer(user, "15")).textContent).toContain(
      "Det er halvparten.",
    );
    expect((await answer(user, "10")).textContent).toContain(
      "Del beløpet på antall deler i alt",
    );
  });

  it("gives one part and the share on one last step when Ada has one part", async () => {
    const user = await practise(MEDIUM);
    const steps = await helpSteps(user, 2);
    expect(steps[0]?.strip.values).toEqual([]);
    expect(steps[0]?.strip.x).toBeNull();
    expect(steps[1]?.text).toContain(
      "Hver del er 25 : 5 = 5 kr. Ada får 1 del, altså 5 kr.",
    );
    expect(steps[1]?.strip.working).toBe("25 : 5 = 5");
    expect(steps[1]?.strip.x).toBe("5 kr");
  });

  it("writes the division with ÷ in English", async () => {
    const user = await practise(LARGE, "en");
    expect((await answer(user, "50")).textContent).toContain(
      "That is one part.",
    );
    const steps = await helpSteps(user, 2);
    expect(steps[1]?.text).toContain("Each part is 450 ÷ 9 = 50 kr.");
    expect((await answer(user, "100")).dataset.status).toBe("correct");
  });
});

describe("the lesson", () => {
  it("steps through an authored question", async () => {
    const api = createFakeApi();
    const user = userEvent.setup();
    render(
      <StepVisual type="ratio-share" a={3} b={1} c={20} lang="nb" api={api} />,
    );
    const next = await screen.findByTestId("step-visual-next");
    expect(screen.getByTestId("ratio-strip").dataset.shares).toBe("3 1 20");
    await user.click(next);
    expect(screen.getByTestId("ratio-working").textContent).toBe("20 : 4 = 5");
    expect(api.calls).toContain("getVisualSteps ratio-share 3 1 20");
  });
});

describe("the self-check", () => {
  it("writes the questions in its summary", async () => {
    const skill = ratioSkill(SMALL);
    const check: CheckDto = {
      id: "numbers.ratio.check",
      version: 1,
      skill: skill.id,
      title: { nb: "Dele i et forhold", en: "Sharing in a ratio" },
      scope: { nb: "Forhold.", en: "Ratio." },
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
    await user.type(screen.getByTestId("answer"), "12");
    await user.click(screen.getByTestId("check-save"));
    await waitFor(() =>
      expect(screen.getByTestId("prompt").textContent).toContain(
        "Ada og Ben deler 450 kr",
      ),
    );
    await user.type(screen.getByTestId("answer"), "100");
    await user.click(screen.getByTestId("check-save"));
    const summary = await screen.findByTestId("check-summary");
    expect(summary.textContent).toContain(
      "Ada og Ben deler 30 kr i forholdet 2 : 3. Hvor mye får Ada?",
    );
    expect(summary.textContent).toContain(
      "Ada og Ben deler 450 kr i forholdet 2 : 7. Hvor mye får Ada?",
    );
    expect(
      within(summary)
        .getAllByTestId("check-expression")
        .map((e) => e.querySelector(".mkx-visually-hidden")?.textContent),
    ).toEqual([
      "Ada og Ben deler 30 kr i forholdet 2 til 3. Hvor mye får Ada?",
      "Ada og Ben deler 450 kr i forholdet 2 til 7. Hvor mye får Ada?",
    ]);
  });
});
