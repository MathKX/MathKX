// specs/060: a fraction divided by a fraction. Practice, the two bars as help, the lesson's visual, and the self-check. The
// service supplies every number and judges every answer; the app draws them.
import { cleanup, render, screen, waitFor, within } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { afterEach, describe, expect, it } from "vitest";
import type { CheckDto } from "../src/api/types";
import { App } from "../src/App";
import { accessibleQuestion, answerHint, answerInputMode, spokenQuestion, writtenQuestion } from "../src/components/math/MathExpr";
import { StepVisual } from "../src/components/math/StepVisual";
import { pairKey } from "../src/state/selection";
import { createFakeApi } from "./fakeApi";
import { quotientSkill } from "./quotientFake";

afterEach(() => {
  cleanup();
  window.localStorage.clear();
  window.history.replaceState(null, "", "/");
});

const SMALL = "numbers.dividing-fractions.fraction-quotient-small"; // 6/7 : 2/7 = 3
const MEDIUM = "numbers.dividing-fractions.fraction-quotient-medium"; // 1/6 : 1/2 = 1/3
const LARGE = "numbers.dividing-fractions.fraction-quotient-large"; // 5/6 : 3/8 = 20/9

async function practise(definition: string, lang?: "en") {
  if (lang) window.localStorage.setItem("mathkx.language.v1", lang);
  const skill = quotientSkill(definition);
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
const seen = (element: HTMLElement | null) => {
  if (!element) return null;
  const copy = element.cloneNode(true) as HTMLElement;
  copy.querySelectorAll(".mkx-visually-hidden").forEach((hidden) => hidden.remove());
  return copy.textContent;
};

async function helpSteps(user: ReturnType<typeof userEvent.setup>) {
  await user.click(screen.getByTestId("toggle-help"));
  const panel = await screen.findByTestId("help-panel");
  const steps: { text: string; bars: string | undefined; names: (string | null)[]; label: string | null; times: string[]; rest: string | null; solved: string | null }[] = [];
  for (let i = 0; i < 3; i++) {
    await user.click(within(panel).getByTestId("help-next"));
    const previous = steps.at(-1)?.text;
    await waitFor(() => expect(seen(within(panel).getByTestId("help-step-text"))).not.toBe(previous));
    const bars = within(panel).getByTestId("quotient-bars");
    steps.push({
      text: seen(within(panel).getByTestId("help-step-text")) ?? "",
      bars: bars.dataset.values,
      names: ["first", "second"].map((id) => within(panel).getByTestId(`quotient-${id}-name`).textContent),
      label: bars.getAttribute("aria-label"),
      times: within(panel).queryAllByTestId("quotient-time").map((g) => g.textContent ?? ""),
      rest: within(panel).queryByTestId("quotient-rest")?.textContent ?? null,
      solved: seen(within(panel).queryByTestId("quotient-solved")),
    });
  }
  return steps;
}

describe("a question", () => {
  it("reads both fractions as words, and writes each language's division sign", () => {
    expect(spokenQuestion("nb", "fraction-quotient", 3, 4, 2, 3)).toBe("3 firedeler delt på 2 tredeler. Hva blir det?");
    expect(accessibleQuestion("en", "fraction-quotient", 3, 4, 2, 3)).toBe("3 quarters divided by 2 thirds. What is the result?");
    expect(writtenQuestion("nb", "fraction-quotient", 3, 4, 2, 3)).toBe("3/4 : 2/3");
    expect(writtenQuestion("en", "fraction-quotient", 3, 4, 2, 3)).toBe("3/4 ÷ 2/3");
    expect(answerInputMode("fraction-quotient")).toBe("text"); // a phone's digit pad may have no slash
    expect(answerHint("nb", "fraction-quotient")).toBeTruthy();
  });

  it("keeps its order, and is never the same as the difference", () => {
    expect(pairKey(1, 2, 1, 3, "fraction-quotient")).not.toBe(pairKey(1, 3, 1, 2, "fraction-quotient"));
    expect(pairKey(1, 2, 1, 3, "fraction-quotient")).not.toBe(pairKey(1, 2, 1, 3, "unlike-fraction-difference"));
  });
});

describe("practice", () => {
  it("cuts both bars alike, and counts how often the second fits only on the last step", async () => {
    const user = await practise(LARGE);
    expect(screen.getByTestId("prompt").querySelector("math")?.textContent).toBe("56:38=?");
    expect((await answer(user, "15/48")).textContent).toContain("Det er produktet av de to brøkene.");
    const steps = await helpSteps(user);
    expect(steps.map((s) => [s.bars, s.names, s.times, s.rest, s.solved])).toEqual([
      ["5/6 3/8 -", ["5/6", "3/8"], [], null, null],
      ["20/24 9/24 -", ["5/6 = 20/24", "3/8 = 9/24"], [], null, null],
      ["20/24 9/24 2", ["5/6 = 20/24", "3/8 = 9/24"], ["1", "2"], "2/9", "5/6 : 3/8 = 20 : 9 = 20/9"],
    ]);
    expect(steps[1]?.text).toContain("Del begge stripene i 24 like store deler.");
    expect(steps[0]?.label).toBe("To like lange striper. Den øverste er delt i 6 like store deler, farget: 5. Den nederste er delt i 8, farget: 3.");
    expect(steps[2]?.label).toContain("Deler til overs: 2. Svaret er 20 nideler.");
    expect((await answer(user, "40/18")).dataset.status).toBe("correct");
  });

  it("names the slips", async () => {
    const user = await practise(LARGE);
    for (const [text, feedback] of [
      ["5/16", "Det er produktet av de to brøkene."],
      ["9/20", "Det er svaret på 3/8 : 5/6."],
      ["5/3", "Du har bare delt tellerne."],
      ["20/216", "Nevneren skal ikke være med i svaret."],
      ["2", "Ikke riktig ennå."],
    ] as const)
      expect(seen(await answer(user, text))).toContain(feedback);
  });

  it("takes a whole number, and does not cut parts that are the same size", async () => {
    const user = await practise(SMALL);
    await answer(user, "3/7");
    const steps = await helpSteps(user);
    expect(steps[1]?.text).toContain("Delene er like store i begge stripene.");
    expect(steps[2]).toMatchObject({ times: ["1", "2", "3"], rest: null, solved: "6/7 : 2/7 = 6 : 2 = 3" });
    expect((await answer(user, "3")).dataset.status).toBe("correct");
  });

  it("shows an answer below 1, in English", async () => {
    const user = await practise(MEDIUM, "en");
    await answer(user, "3");
    const steps = await helpSteps(user);
    expect(steps[2]).toMatchObject({ times: [], rest: "1/3", solved: "1/6 ÷ 1/2 = 1 ÷ 3 = 1/3" });
    expect((await answer(user, "1/3")).dataset.status).toBe("correct");
  });
});

describe("the lesson", () => {
  it("steps through an authored quotient and simplifies it", async () => {
    const api = createFakeApi();
    const user = userEvent.setup();
    render(<StepVisual type="fraction-quotient" a={5} b={8} c={3} d={4} lang="nb" api={api} />);
    const next = await screen.findByTestId("step-visual-next");
    await user.click(next);
    await user.click(next);
    expect(seen(screen.getByTestId("quotient-solved"))).toBe("5/8 : 3/4 = 5 : 6 = 5/6");
    expect(api.calls).toContain("getVisualSteps fraction-quotient 5 8 3 4");
  });
});

describe("the self-check", () => {
  it("writes a whole answer without a denominator in its summary", async () => {
    const skill = quotientSkill(SMALL);
    const check: CheckDto = {
      id: "numbers.dividing-fractions.check",
      version: 1,
      skill: skill.id,
      title: { nb: "Dele brøker", en: "Dividing fractions" },
      scope: { nb: "Dele brøker.", en: "Dividing fractions." },
      questions: [
        { definition: SMALL, version: 1, seed: "1" },
        { definition: LARGE, version: 1, seed: "1" },
      ],
    };
    render(<App api={createFakeApi({ skills: [skill], checks: [check] })} initialPath={`/checks/${check.id}`} />);
    const user = userEvent.setup();
    await user.click(await screen.findByTestId("check-start"));
    await screen.findByTestId("independent-question");
    await user.type(screen.getByTestId("answer"), "3/7");
    await user.click(screen.getByTestId("check-save"));
    await waitFor(() => expect(screen.getByTestId("prompt").querySelector("math")?.textContent).toBe("56:38=?"));
    await user.type(screen.getByTestId("answer"), "20/9");
    await user.click(screen.getByTestId("check-save"));
    const summary = seen(await screen.findByTestId("check-summary"));
    expect(summary).toContain("6/7 : 2/7");
    expect(summary).toContain("5/6 : 3/8");
    expect(summary).not.toContain("3/1");
  });
});
