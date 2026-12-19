// specs/039: a price cut by a percent. Practice, the strip for the price as help, the lesson's visual, and the
// self-check. The service supplies every value and judges every answer; the app draws the strip from them.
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
import { discountSkill } from "./discountFake";

afterEach(() => {
  cleanup();
  window.localStorage.clear();
  window.history.replaceState(null, "", "/");
});

const SMALL = "numbers.discount.discount-small"; // 200 kr cut by 25 %
const MEDIUM = "numbers.discount.discount-medium"; // 80 kr cut by 50 %
const LARGE = "numbers.discount.discount-large"; // 900 kr cut by 30 %

async function practise(definition: string, lang?: "en") {
  if (lang) window.localStorage.setItem("mathkx.language.v1", lang);
  const skill = discountSkill(definition);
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
  cut: within(root).getByTestId("discount-cut").textContent,
  x: within(root).queryByTestId("discount-x")?.textContent ?? null,
  working: within(root).queryByTestId("discount-working")?.textContent ?? null,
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
        .getByTestId("discount-strip")
        .getAttribute("aria-label"),
      all: panel.textContent ?? "",
    });
  }
  return steps;
}

describe("a question", () => {
  it("is said and written in words, and answered in kr", () => {
    expect(spokenQuestion("nb", "discount", 400, 25)).toBe(
      "En jakke koster 400 kr. Prisen settes ned med 25 prosent. Hva koster jakka nå?",
    );
    expect(spokenQuestion("en", "discount", 400, 25)).toBe(
      "A jacket costs 400 kr. Its price is cut by 25 percent. What does the jacket cost now?",
    );
    expect(writtenQuestion("nb", "discount", 400, 25)).toBe(
      "En jakke koster 400 kr. Prisen settes ned med 25\u00a0%. Hva koster jakka nå?",
    );
    expect(accessibleQuestion("nb", "discount", 400, 25)).toBe(
      "En jakke koster 400 kr. Prisen settes ned med 25 prosent. Hva koster jakka nå?",
    );
    expect(answerLabel("nb", "discount")).toBe("Svar i kr");
  });
});

describe("practice", () => {
  it("marks the cut, gives it in kroner, and the new price only on the last step", async () => {
    const user = await practise(SMALL);
    expect((await answer(user, "50")).textContent).toContain(
      "Det er avslaget.",
    );
    const steps = await helpSteps(user, 3);
    expect(steps.map((s) => s.strip)).toEqual([
      { cut: "25\u00a0% avslag", x: null, working: null },
      {
        cut: "25\u00a0% avslag (50 kr)",
        x: null,
        working: "200 · 25 : 100 = 50",
      },
      {
        cut: "25\u00a0% avslag (50 kr)",
        x: "150 kr",
        working: "200 · 25 : 100 = 50200 − 50 = 150 kr",
      },
    ]);
    steps.slice(0, 2).forEach((s) => expect(s.all).not.toContain("150"));
    expect(steps[0]?.description).toBe(
      "En stripe for hele prisen, 200 kr. Den siste delen, 25\u00a0%, er avslaget.",
    );
    expect(steps[2]?.description).toContain("Den nye prisen er 150 kr.");
    expect((await answer(user, "150 kr")).dataset.status).toBe("correct");
  });

  it("names the cut added and the percent taken as kroner", async () => {
    const user = await practise(SMALL);
    expect((await answer(user, "250")).textContent).toContain(
      "Det er prisen med avslaget lagt til.",
    );
    expect((await answer(user, "175")).textContent).toContain(
      "Det er prisen minus prosenttallet.",
    );
    expect((await answer(user, "160")).textContent).toContain(
      "Finn avslaget i kroner",
    );
  });

  it("gives the cut and the new price on one last step at half price", async () => {
    const user = await practise(MEDIUM);
    const steps = await helpSteps(user, 2);
    expect(steps[0]?.strip.x).toBeNull();
    expect(steps[0]?.all).not.toContain("40");
    expect(steps[1]?.text).toContain(
      "Avslaget er 50\u00a0% av 80 kr: 80 · 50 : 100 = 40 kr. Den nye prisen er 80 − 40 = 40 kr.",
    );
    expect(steps[1]?.strip.x).toBe("40 kr");
  });

  it("writes the division with ÷ and the percent sign close in English", async () => {
    const user = await practise(LARGE, "en");
    expect((await answer(user, "870")).textContent).toContain(
      "That is the price less the percent number.",
    );
    const steps = await helpSteps(user, 2);
    expect(steps[1]?.text).toContain(
      "The cut is 30% of 900 kr: 900 · 30 ÷ 100 = 270 kr.",
    );
    expect(steps[1]?.strip.cut).toBe("30% off (270 kr)");
    expect((await answer(user, "630")).dataset.status).toBe("correct");
  });
});

describe("the lesson", () => {
  it("steps through an authored question", async () => {
    const api = createFakeApi();
    const user = userEvent.setup();
    render(<StepVisual type="discount" a={400} b={25} lang="nb" api={api} />);
    const next = await screen.findByTestId("step-visual-next");
    expect(screen.getByTestId("discount-strip").dataset.values).toBe("400 25");
    await user.click(next);
    expect(screen.getByTestId("discount-working").textContent).toBe(
      "400 · 25 : 100 = 100",
    );
    expect(api.calls).toContain("getVisualSteps discount 400 25");
  });
});

describe("the self-check", () => {
  it("writes the questions in its summary, and says the percent", async () => {
    const skill = discountSkill(SMALL);
    const check: CheckDto = {
      id: "numbers.discount.check",
      version: 1,
      skill: skill.id,
      title: { nb: "Prisavslag i prosent", en: "A price cut by a percent" },
      scope: { nb: "Salg.", en: "Sale." },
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
    await user.type(screen.getByTestId("answer"), "150");
    await user.click(screen.getByTestId("check-save"));
    await waitFor(() =>
      expect(screen.getByTestId("prompt").textContent).toContain(
        "En jakke koster 900 kr.",
      ),
    );
    await user.type(screen.getByTestId("answer"), "630");
    await user.click(screen.getByTestId("check-save"));
    const summary = await screen.findByTestId("check-summary");
    expect(summary.textContent).toContain(
      "En jakke koster 200 kr. Prisen settes ned med 25\u00a0%. Hva koster jakka nå?",
    );
    expect(
      within(summary)
        .getAllByTestId("check-expression")
        .map((e) => e.querySelector(".mkx-visually-hidden")?.textContent),
    ).toEqual([
      "En jakke koster 200 kr. Prisen settes ned med 25 prosent. Hva koster jakka nå?",
      "En jakke koster 900 kr. Prisen settes ned med 30 prosent. Hva koster jakka nå?",
    ]);
  });
});
