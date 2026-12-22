// specs/066: a decimal as a fraction. Practice, the squares as help, the lesson's visual, and the self-check. The service
// supplies every number and judges every answer.
import { cleanup, render, screen, waitFor, within } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { afterEach, describe, expect, it } from "vitest";
import type { CheckDto } from "../src/api/types";
import { App } from "../src/App";
import { answerHint, answerInputMode, spokenQuestion, writtenQuestion } from "../src/components/math/MathExpr";
import { StepVisual } from "../src/components/math/StepVisual";
import { pairKey } from "../src/state/selection";
import { decimalFractionSkill } from "./decimalFractionFake";
import { createFakeApi } from "./fakeApi";

afterEach(() => {
  cleanup();
  window.localStorage.clear();
  window.history.replaceState(null, "", "/");
});

const SMALL = "numbers.decimals-as-fractions.decimal-fraction-small"; // 0.3 = 3/10
const MEDIUM = "numbers.decimals-as-fractions.decimal-fraction-medium"; // 0.35 = 35/100 = 7/20
const LARGE = "numbers.decimals-as-fractions.decimal-fraction-large"; // 1.6 = 16/10 = 8/5

async function practise(definition: string, lang?: "en") {
  if (lang) window.localStorage.setItem("mathkx.language.v1", lang);
  const skill = decimalFractionSkill(definition);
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

/** Each step of the help: its words, whether the squares are cut, how it is described, and its working. */
async function helpSteps(user: ReturnType<typeof userEvent.setup>) {
  await user.click(screen.getByTestId("toggle-help"));
  const panel = await screen.findByTestId("help-panel");
  const steps: { text: string; cut: boolean; label: string | null; working: string[] }[] = [];
  for (let i = 0; i < 3; i++) {
    await user.click(within(panel).getByTestId("help-next"));
    const previous = steps.at(-1)?.text;
    await waitFor(() => expect(within(panel).getByTestId("help-step-text").textContent).not.toBe(previous));
    steps.push({
      text: within(panel).getByTestId("help-step-text").textContent ?? "",
      cut: within(panel).queryAllByTestId("place-cells").length > 0,
      label: within(panel).getByRole("img").getAttribute("aria-label"),
      working: [...(within(panel).queryByTestId("place-solved")?.querySelectorAll(".mkx-cuboid__total") ?? [])].map((part) => part.textContent ?? ""),
    });
  }
  return { panel, steps };
}

describe("a question", () => {
  it("is written and read as a decimal, and answered with a fraction", () => {
    expect(writtenQuestion("nb", "decimal-fraction", 75, 100)).toBe("0,75 som brøk");
    expect(writtenQuestion("en", "decimal-fraction", 7, 100)).toBe("0.07 as a fraction");
    expect(spokenQuestion("nb", "decimal-fraction", 16, 10)).toBe("1,6 er lik hvilken brøk?");
    expect(spokenQuestion("en", "decimal-fraction", 16, 10)).toBe("1.6 equals which fraction?");
    expect(answerInputMode("decimal-fraction")).toBe("text");
    expect(answerHint("nb", "decimal-fraction")).toBe("Skriv brøken med skråstrek: teller/nevner");
  });

  it("is another question when a fraction is turned round", () => {
    expect(pairKey(4, 5, undefined, undefined, "fraction-decimal")).not.toBe(pairKey(5, 4, undefined, undefined, "fraction-decimal"));
  });
});

describe("practice", () => {
  it("draws the decimal, cuts it into hundredths, and names the fraction only on the last step", async () => {
    const user = await practise(MEDIUM);
    expect(screen.getByTestId("prompt").querySelector("math")?.textContent).toBe("0,35=?");
    expect((await answer(user, "3/5")).textContent).toContain("Finn først hvor mange tideler eller hundredeler 0,35 er.");
    const { panel, steps } = await helpSteps(user);
    const drawn = "Et kvadrat som er 1. 0,35 av det er fargelagt.";
    const hundredths = `${drawn} Hvert kvadrat er delt i 100 hundredeler.`;
    expect(steps.map(({ cut, label }) => ({ cut, label }))).toEqual([
      { cut: false, label: drawn },
      { cut: true, label: hundredths },
      { cut: true, label: `${hundredths} Hundredeler som er fargelagt: 35.` },
    ]);
    // Each fraction is written for the eye and said in words.
    expect(steps.map(({ working }) => working)).toEqual([[], [], ["0,35", "= 35/10035 hundredeler", "= 7/207 delt på 20"]]);
    expect(within(panel).getByTestId("place-coloured").getAttribute("data-hundredths")).toBe("35");
    expect((await answer(user, "7/20")).textContent).toContain("0,35 = 7/20");
  });

  it("names the slips", async () => {
    const user = await practise(LARGE);
    expect((await answer(user, "0/0")).getAttribute("data-status")).toBe("invalid-response");
    for (const [text, feedback] of [
      ["16", "Det er et helt tall. Skriv 1,6 som en brøk"],
      ["6/10", "1,6 er større enn 1, så ta med de hele også."],
      ["10/16", "Brøken er snudd."],
      ["16/100", "Se på plassen til det siste sifferet i 1,6."],
      ["1/2", "Hvor mange tideler eller hundredeler er 1,6?"],
    ] as const)
      expect((await answer(user, text)).textContent).toContain(feedback);
  });

  it("draws a square for each whole when the decimal is above 1, in English", async () => {
    const user = await practise(LARGE, "en");
    await user.click(screen.getByTestId("toggle-help"));
    // The help opens on the figure alone, with no step yet.
    expect((await screen.findByTestId("place-square")).getAttribute("aria-label")).toBe("2 squares that are 1 each. 1.6 is coloured in all.");
    await user.click(screen.getByTestId("toggle-help"));
    const { panel, steps } = await helpSteps(user);
    expect(steps[0]).toMatchObject({ cut: false, label: "2 squares that are 1 each. 1.6 is coloured in all." });
    expect(steps[2]?.text).toContain("The fraction can be simplified:");
    expect(within(panel).getAllByTestId("place-coloured").map((part) => part.getAttribute("data-hundredths"))).toEqual(["100", "60"]);
  });

  it("cuts into tenths when there is one digit after the point", async () => {
    const user = await practise(SMALL);
    const { panel, steps } = await helpSteps(user);
    expect(steps[1]?.text).toContain("0,3 har ett siffer etter kommaet.");
    // A fraction already in lowest terms is not written twice.
    expect(steps[2]?.working).toEqual(["0,3", "= 3/103 tideler"]);
    // Nine lines down between the tenths, and none across.
    const lines = within(panel).getByTestId("place-cells").getAttribute("d") ?? "";
    expect([lines.match(/V/g)?.length, lines.match(/H/g)]).toEqual([9, null]);
  });
});

describe("the lesson", () => {
  it("steps through an authored decimal", async () => {
    const api = createFakeApi();
    const user = userEvent.setup();
    render(<StepVisual type="decimal-fraction" a={16} b={10} lang="nb" api={api} />);
    const next = await screen.findByTestId("step-visual-next");
    await user.click(next);
    await user.click(next);
    expect(screen.getByTestId("place-solved").textContent).toContain("8/5");
    expect(api.calls).toContain("getVisualSteps decimal-fraction 16 10");
  });
});

describe("the self-check", () => {
  it("gives the right answers as fractions in its summary", async () => {
    const skill = decimalFractionSkill(SMALL);
    const check: CheckDto = {
      id: "numbers.decimals-as-fractions.check",
      version: 1,
      skill: skill.id,
      title: { nb: "Desimaltall som brøk", en: "Decimals as fractions" },
      scope: { nb: "Skrive desimaltall som brøk.", en: "Writing decimals as fractions." },
      questions: [{ definition: SMALL, version: 1, seed: "1" }],
    };
    render(<App api={createFakeApi({ skills: [skill], checks: [check] })} initialPath={`/checks/${check.id}`} />);
    const user = userEvent.setup();
    await user.click(await screen.findByTestId("check-start"));
    await screen.findByTestId("independent-question");
    await user.type(screen.getByTestId("answer"), "1/3");
    await user.click(screen.getByTestId("check-save"));
    expect((await screen.findByTestId("check-correct-answer")).textContent).toContain("3/10");
    expect(screen.getByTestId("check-summary").textContent).toContain("0,3 som brøk");
  });
});
