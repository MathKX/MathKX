// specs/073: a whole number times a fraction. Practice, the bars as help, the lesson's visual, and the self-check. The service
// supplies every number and judges every answer.
import { cleanup, render, screen, waitFor, within } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { afterEach, describe, expect, it } from "vitest";
import type { CheckDto } from "../src/api/types";
import { App } from "../src/App";
import { accessibleQuestion, answerHint, answerInputMode, spokenQuestion, writtenQuestion } from "../src/components/math/MathExpr";
import { StepVisual } from "../src/components/math/StepVisual";
import { fractionTimesSkill } from "./fractionTimesFake";
import { createFakeApi } from "./fakeApi";

afterEach(() => {
  cleanup();
  window.localStorage.clear();
  window.history.replaceState(null, "", "/");
});

const SMALL = "numbers.fractions-times-whole-numbers.fraction-times-small"; // 4 · 1/5 = 4/5
const MEDIUM = "numbers.fractions-times-whole-numbers.fraction-times-medium"; // 3 · 2/5 = 6/5
const LARGE = "numbers.fractions-times-whole-numbers.fraction-times-large"; // 6 · 3/4 = 18/4 = 9/2

async function practise(definition: string, lang?: "en") {
  if (lang) window.localStorage.setItem("mathkx.language.v1", lang);
  const skill = fractionTimesSkill(definition);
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

/** Each step of the help: its words, what is counted beside the bars, how it is described, and its working. */
async function helpSteps(user: ReturnType<typeof userEvent.setup>) {
  await user.click(screen.getByTestId("toggle-help"));
  const panel = await screen.findByTestId("help-panel");
  const steps: { text: string; counts: string; label: string | null; working: string[] }[] = [];
  for (let i = 0; i < 3; i++) {
    await user.click(within(panel).getByTestId("help-next"));
    const previous = steps.at(-1)?.text;
    await waitFor(() => expect(within(panel).getByTestId("help-step-text").textContent).not.toBe(previous));
    steps.push({
      text: within(panel).getByTestId("help-step-text").textContent ?? "",
      counts: within(panel).queryAllByTestId("mixed-count").map((count) => count.textContent).join(" "),
      label: within(panel).getByRole("img").getAttribute("aria-label"),
      working: [...(within(panel).queryByTestId("repeated-solved")?.querySelectorAll(".mkx-cuboid__total") ?? [])].map((part) => part.textContent ?? ""),
    });
  }
  return { panel, steps };
}

describe("a question", () => {
  it("is written as a product, and says the fraction in words", () => {
    expect(writtenQuestion("nb", "fraction-times", 3, 2, 5)).toBe("3 · 2/5");
    expect(spokenQuestion("nb", "fraction-times", 3, 2, 5)).toBe("3 ganger 2 femdeler. Hva blir det?");
    expect(accessibleQuestion("en", "fraction-times", 3, 2, 5)).toContain("3 times 2 fifths");
    expect(answerInputMode("fraction-times")).toBe("text"); // a digit pad may have no slash
    expect(answerHint("nb", "fraction-times")).toBe("Skriv brøken med skråstrek: teller/nevner");
  });
});

describe("practice", () => {
  it("draws a bar for each time, counts the parts, and names the product only on the last step", async () => {
    const user = await practise(MEDIUM);
    expect(screen.getByTestId("prompt").querySelector("math")?.textContent).toBe("3·25=?");
    const { panel, steps } = await helpSteps(user);
    const drawn = "3 striper som er 1 hver, delt i 5 like store deler. Fargelagt i hver stripe: 2. Det er 2 femdeler.";
    const counted = `${drawn} Fargelagte deler talt etter hver stripe: 2, 4, 6. Til sammen 6.`;
    expect(steps.map(({ counts, label }) => ({ counts, label }))).toEqual([
      { counts: "", label: drawn },
      { counts: "2 4 6", label: counted },
      { counts: "2 4 6", label: counted },
    ]);
    // Each fraction is written for the eye and said in words.
    expect(steps.map(({ working }) => working)).toEqual([[], [], ["3 · 2/52 femdeler = 6/56 femdeler"]]);
    expect(steps[1]?.text).toContain("Tell delene som er fargelagt: 3 · 2 = 6.");
    expect(steps[2]?.text).toContain("nevneren er fortsatt 5.");
    expect(within(panel).getAllByTestId("mixed-bar").map((bar) => bar.getAttribute("data-coloured"))).toEqual(["2", "2", "2"]);
    expect((await answer(user, "6/5")).textContent).toContain("Riktig.");
  });

  it("names the slips", async () => {
    const user = await practise(MEDIUM);
    for (const [text, feedback] of [
      ["6", "er hvor mange deler det blir."],
      ["6/15", "Gang bare telleren."],
      ["2/15", "Du har ganget nevneren"],
      ["5/5", "Du har lagt 3 til telleren."],
      ["17/5", "Du har lagt sammen 3 og"],
      ["5/6", "Brøken er snudd."],
      ["7/5", "Regn ut 3 · 2"],
    ] as const)
      expect((await answer(user, text)).textContent).toContain(feedback);
  });

  it("gives a product that can be simplified in lowest terms too, in English", async () => {
    const user = await practise(LARGE, "en");
    await user.click(screen.getByTestId("toggle-help"));
    const bars = await screen.findByTestId("repeated-bars");
    expect(bars.getAttribute("aria-label")).toBe("6 bars that are 1 each, cut into 4 equal parts. Coloured in each bar: 3. That is 3 quarters.");
    expect(screen.queryAllByTestId("mixed-count")).toEqual([]);
    await user.click(screen.getByTestId("toggle-help"));
    const { steps } = await helpSteps(user);
    expect(steps[2]?.working).toEqual(["6 · 3/43 quarters = 18/418 quarters = 9/29 halves"]);
  });
});

describe("the lesson", () => {
  it("steps through an authored fraction", async () => {
    const api = createFakeApi();
    const user = userEvent.setup();
    render(<StepVisual type="fraction-times" a={4} b={3} c={8} lang="nb" api={api} />);
    const next = await screen.findByTestId("step-visual-next");
    await user.click(next);
    await user.click(next);
    expect(screen.getByTestId("repeated-solved").textContent).toContain("3/2");
    expect(api.calls).toContain("getVisualSteps fraction-times 4 3 8");
  });
});

describe("the self-check", () => {
  it("gives the right answer, and the learner’s own, in its summary", async () => {
    const skill = fractionTimesSkill(SMALL);
    const check: CheckDto = {
      id: "numbers.fractions-times-whole-numbers.check",
      version: 1,
      skill: skill.id,
      title: { nb: "Gange brøk med et helt tall", en: "Multiplying a fraction by a whole number" },
      scope: { nb: "Gange brøker med hele tall.", en: "Multiplying fractions by whole numbers." },
      questions: [{ definition: SMALL, version: 1, seed: "1" }],
    };
    render(<App api={createFakeApi({ skills: [skill], checks: [check] })} initialPath={`/checks/${check.id}`} />);
    const user = userEvent.setup();
    await user.click(await screen.findByTestId("check-start"));
    await screen.findByTestId("independent-question");
    await user.type(screen.getByTestId("answer"), "4/20");
    await user.click(screen.getByTestId("check-save"));
    expect((await screen.findByTestId("check-correct-answer")).textContent).toContain("4/54 femdeler");
    expect(screen.getByTestId("check-summary").textContent).toContain("4 · 1/51 femdel");
    expect(screen.getByTestId("check-your-answer").textContent).toContain("4/204");
  });
});
