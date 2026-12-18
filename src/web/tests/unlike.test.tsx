// specs/022: adding and subtracting fractions with different denominators. Practice, the two bars as help, the lesson's
// visuals, and the self-check. The service supplies every number and judges every answer; the app draws them.
import { cleanup, render, screen, waitFor, within } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { afterEach, describe, expect, it } from "vitest";
import type { CheckDto } from "../src/api/types";
import { App } from "../src/App";
import { answerHint, answerInputMode, spokenQuestion, writtenQuestion } from "../src/components/math/MathExpr";
import { StepVisual } from "../src/components/math/StepVisual";
import { pairKey } from "../src/state/selection";
import { createFakeApi } from "./fakeApi";
import { unlikeSkill } from "./unlikeFake";

afterEach(() => {
  cleanup();
  window.localStorage.clear();
  window.history.replaceState(null, "", "/");
});

const HALF = "numbers.unlike-fractions.add-to-a-half"; // 1/2 + 1/4
const ADD = "numbers.unlike-fractions.add"; // 1/2 + 1/3
const SUBTRACT = "numbers.unlike-fractions.subtract"; // 3/4 − 1/6

async function practise(definition: string, lang?: "en") {
  if (lang) window.localStorage.setItem("mathkx.language.v1", lang);
  const skill = unlikeSkill(definition);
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

/** What the eye sees of a text with fractions in it, without the words a screen reader hears. */
const seen = (element: HTMLElement) =>
  [...element.querySelectorAll(".mkx-visually-hidden")].reduce((text, hidden) => text.replace(hidden.textContent ?? "", ""), element.textContent ?? "");

/** The bars in the panel: their parts, and what a screen reader hears of each. */
const bars = (panel: HTMLElement) =>
  within(panel)
    .getAllByTestId("fraction-bar")
    .map((bar) => [Number(bar.dataset.parts), bar.getAttribute("aria-label")]);

async function helpSteps(user: ReturnType<typeof userEvent.setup>) {
  await user.click(screen.getByTestId("toggle-help"));
  const panel = await screen.findByTestId("help-panel");
  const steps: { text: string; bars: unknown }[] = [];
  for (let i = 0; i < 3; i++) {
    await user.click(within(panel).getByTestId("help-next"));
    const before = steps.at(-1)?.text;
    await waitFor(() => {
      const text = within(panel).getByTestId("help-step-text").textContent;
      expect(text).toBeTruthy();
      expect(text).not.toBe(before);
    });
    steps.push({ text: seen(within(panel).getByTestId("help-step-text")), bars: bars(panel) });
  }
  return { panel, steps };
}

describe("a question in words", () => {
  it("reads both fractions as words and writes them with a slash", () => {
    expect(spokenQuestion("nb", "unlike-fraction-sum", 1, 2, 1, 3)).toBe("1 halv pluss 1 tredel. Hva blir det?");
    expect(spokenQuestion("en", "unlike-fraction-difference", 3, 4, 1, 6)).toContain("3 quarters minus 1 sixth");
    expect(writtenQuestion("nb", "unlike-fraction-sum", 1, 2, 1, 3)).toBe("1/2 + 1/3");
    expect(writtenQuestion("en", "unlike-fraction-difference", 3, 4, 1, 6)).toBe("3/4 − 1/6");
    expect(answerInputMode("unlike-fraction-sum")).toBe("text"); // a phone's digit pad may have no slash
    expect(answerHint("nb", "unlike-fraction-sum")).toBeTruthy();
  });
});

describe("a recent question", () => {
  it("is the same sum in either order, but a difference keeps its order", () => {
    expect(pairKey(1, 2, 1, 3, "unlike-fraction-sum")).toBe(pairKey(1, 3, 1, 2, "unlike-fraction-sum"));
    expect(pairKey(1, 2, 1, 3, "unlike-fraction-sum")).not.toBe(pairKey(1, 2, 1, 4, "unlike-fraction-sum"));
    expect(pairKey(1, 2, 1, 3, "unlike-fraction-sum")).not.toBe(pairKey(2, 3, 1, 2, "unlike-fraction-sum"));
    expect(pairKey(3, 4, 1, 6, "unlike-fraction-difference")).not.toBe(pairKey(1, 6, 3, 4, "unlike-fraction-difference"));
  });
});

describe("practice", () => {
  it("adds a half and a third, names the slips, and cuts both bars into sixths before the answer", async () => {
    const user = await practise(ADD);
    expect(screen.getByTestId("prompt").querySelector("math")?.textContent).toBe("12+13=?");
    expect((await answer(user, "2/5")).textContent).toContain("tellerne og nevnerne hver for seg");
    expect((await answer(user, "2/6")).textContent).toContain("delene er ikke like store ennå");
    const whole = await answer(user, "2");
    expect(whole.textContent).toContain("2 er et helt tall");
    expect(whole.textContent).toContain("teller/nevner"); // a format, not a fraction that could be the answer
    const { steps } = await helpSteps(user);
    expect(steps.map((s) => s.bars)).toEqual([
      [
        [2, "Stripe delt i 2 like store deler. Farget: 1."],
        [3, "Stripe delt i 3 like store deler. Farget: 1."],
      ],
      [
        [6, "Stripe delt i 6 like store deler. Farget: 3. Hver del er delt i 3 biter."],
        [6, "Stripe delt i 6 like store deler. Farget: 2. Hver del er delt i 2 biter."],
      ],
      [[6, "Stripe delt i 6 like store deler. Farget: 3. Lagt til: 2. Brøken er 5 seksdeler."]],
    ]);
    expect(steps[1]?.text).toContain("1/2 = 3/6");
    expect(steps.slice(0, 2).every((s) => !s.text.includes("5/6"))).toBe(true);
    expect((await answer(user, "10/12")).dataset.status).toBe("correct");
  });

  it("subtracts in English, crossing out the parts taken away", async () => {
    const user = await practise(SUBTRACT, "en");
    expect((await answer(user, "2/2")).textContent).toContain("each on their own");
    const { steps } = await helpSteps(user);
    expect(steps[2]?.bars).toEqual([[12, "Bar cut into 12 equal parts. Coloured: 9. Crossed out: 2. The fraction is 7 twelfths."]]);
    expect(steps[2]?.text).toContain("So 3/4 − 1/6 = 7/12.");
    expect((await answer(user, "7/12")).dataset.status).toBe("correct");
  });

  it("shows the two fractions as they are asked before the first help step", async () => {
    const user = await practise(HALF);
    await user.click(screen.getByTestId("toggle-help"));
    const panel = await screen.findByTestId("help-panel");
    expect(bars(panel).map(([parts]) => parts)).toEqual([2, 4]);
  });
});

describe("the lesson", () => {
  it("steps through an authored sum of a half and a quarter", async () => {
    const api = createFakeApi();
    const user = userEvent.setup();
    render(<StepVisual type="unlike-fraction-sum" a={1} b={2} c={1} d={4} lang="nb" api={api} />);
    const next = await screen.findByTestId("step-visual-next");
    expect(screen.getAllByTestId("fraction-bar").map((bar) => bar.dataset.parts)).toEqual(["2", "4"]);
    await user.click(next);
    expect(screen.getAllByTestId("fraction-bar").map((bar) => bar.dataset.parts)).toEqual(["4", "4"]);
    expect(api.calls).toContain("getVisualSteps unlike-fraction-sum 1 2 1 4");
  });
});

describe("the self-check", () => {
  it("writes the questions with both fractions", async () => {
    const skill = unlikeSkill(ADD);
    const check: CheckDto = {
      id: "numbers.unlike-fractions.check",
      version: 1,
      skill: skill.id,
      title: { nb: "Ulike nevnere", en: "Different denominators" },
      scope: { nb: "Ulike nevnere.", en: "Different denominators." },
      questions: [
        { definition: ADD, version: 1, seed: "1" },
        { definition: SUBTRACT, version: 1, seed: "1" },
      ],
    };
    render(<App api={createFakeApi({ skills: [skill], checks: [check] })} initialPath={`/checks/${check.id}`} />);
    const user = userEvent.setup();
    await user.click(await screen.findByTestId("check-start"));
    await screen.findByTestId("independent-question");
    await user.type(screen.getByTestId("answer"), "5/6");
    await user.click(screen.getByTestId("check-save"));
    await waitFor(() => expect(screen.getByTestId("prompt").dataset.form).toBe("unlike-fraction-difference"));
    await user.type(screen.getByTestId("answer"), "7/12");
    await user.click(screen.getByTestId("check-save"));
    const summary = await screen.findByTestId("check-summary");
    expect(seen(summary)).toContain("1/2 + 1/3");
    expect(seen(summary)).toContain("3/4 − 1/6");
  });
});
