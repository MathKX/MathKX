// specs/070: a mixed number as a fraction. Practice, the bars as help, the lesson's visual, and the self-check. The service
// supplies every number and judges every answer.
import { cleanup, render, screen, waitFor, within } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { afterEach, describe, expect, it } from "vitest";
import type { CheckDto } from "../src/api/types";
import { App } from "../src/App";
import { accessibleQuestion, answerHint, answerInputMode, spokenQuestion, writtenQuestion } from "../src/components/math/MathExpr";
import { StepVisual } from "../src/components/math/StepVisual";
import { mixedFractionSkill } from "./mixedFractionFake";
import { FractionText } from "../src/components/math/Fraction";
import { createFakeApi } from "./fakeApi";

afterEach(() => {
  cleanup();
  window.localStorage.clear();
  window.history.replaceState(null, "", "/");
});

const SMALL = "numbers.mixed-numbers-as-fractions.mixed-fraction-small"; // 1 3/5 = 8/5
const MEDIUM = "numbers.mixed-numbers-as-fractions.mixed-fraction-medium"; // 2 3/4 = 11/4
const LARGE = "numbers.mixed-numbers-as-fractions.mixed-fraction-large"; // 5 7/10 = 57/10

async function practise(definition: string, lang?: "en") {
  if (lang) window.localStorage.setItem("mathkx.language.v1", lang);
  const skill = mixedFractionSkill(definition);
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

/** Each step of the help: its words, whether the bars are cut, how it is described, and its working. */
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
      cut: within(panel).queryAllByTestId("mixed-cells").length > 0,
      label: within(panel).getByRole("img").getAttribute("aria-label"),
      working: [...(within(panel).queryByTestId("mixed-solved")?.querySelectorAll(".mkx-cuboid__total") ?? [])].map((part) => part.textContent ?? ""),
    });
  }
  return { panel, steps };
}

describe("a question", () => {
  it("is written as a mixed number, and its wholes are said apart from its numerator", () => {
    expect(writtenQuestion("nb", "mixed-fraction", 2, 3, 4)).toBe("2\u00a03/4 som brøk");
    expect(writtenQuestion("en", "mixed-fraction", 2, 3, 4)).toBe("2\u00a03/4 as a fraction");
    expect(spokenQuestion("nb", "mixed-fraction", 2, 3, 4)).toBe("2 og 3 firedeler er lik hvilken brøk?");
    expect(spokenQuestion("en", "mixed-fraction", 1, 1, 2)).toBe("1 and 1 half equals which fraction?");
    expect(accessibleQuestion("nb", "mixed-fraction", 2, 3, 4)).toBe("2 og 3 firedeler er lik hvilken brøk?");
    expect(answerInputMode("mixed-fraction")).toBe("text");
    expect(answerHint("nb", "mixed-fraction")).toBe("Skriv brøken med skråstrek: teller/nevner");
  });

  it("is told in a text from a number that only stands before a fraction", () => {
    const { container } = render(<FractionText text={"2\u00a03/4 = 11/4, og 2 3/4"} lang="nb" />);
    expect([...container.querySelectorAll(".mkx-visually-hidden")].map((e) => e.textContent)).toEqual(["2 og 3 firedeler", "11 firedeler", "3 firedeler"]);
    expect([...container.querySelectorAll("[aria-hidden]")].map((e) => e.textContent)).toEqual(["2\u00a03/4", "11/4", "3/4"]);
  });
});

describe("practice", () => {
  it("draws the number, cuts it into parts, and counts them only on the last step", async () => {
    const user = await practise(MEDIUM);
    expect(screen.getByTestId("prompt").querySelector("math")?.textContent).toBe("234=?");
    expect(screen.getByTestId("prompt").querySelector("mfrac")?.textContent).toBe("34");
    const { panel, steps } = await helpSteps(user);
    const drawn = "3 striper som er 1 hver. Til sammen er 2 og 3 firedeler fargelagt.";
    const parts = `${drawn} Hver stripe er delt i 4 like store deler. Deler som er fargelagt i hver stripe: 4, 4, 3.`;
    expect(steps.map(({ cut, label }) => ({ cut, label }))).toEqual([
      { cut: false, label: drawn },
      { cut: true, label: parts },
      { cut: true, label: `${parts} Deler som er fargelagt til sammen: 11.` },
    ]);
    // Each number is written for the eye and said in words.
    expect(steps.map(({ working }) => working)).toEqual([[], [], ["2\u00a03/42 og 3 firedeler = 11/411 firedeler"]]);
    expect(steps[2]?.text).toContain("2 · 4 + 3 = 11.");
    expect(within(panel).getAllByTestId("mixed-bar").map((bar) => bar.getAttribute("data-coloured"))).toEqual(["4", "4", "3"]);
    expect(within(panel).getAllByTestId("mixed-count").map((count) => count.textContent)).toEqual(["4", "4", "3"]);
    expect((await answer(user, "11/4")).textContent).toContain("Riktig.");
  });

  it("names the slips", async () => {
    const user = await practise(MEDIUM);
    expect((await answer(user, "2 3/4")).getAttribute("data-status")).toBe("invalid-response");
    for (const [text, feedback] of [
      ["11", "Det er et helt tall."],
      ["3/4", "Du har bare tatt med brøkdelen."],
      ["5/4", "Du har lagt det hele tallet rett til telleren."],
      ["6/4", "pluss brøken, ikke det hele tallet ganger brøken."],
      ["23/4", "Du har satt det hele tallet foran telleren."],
      ["8/4", "Du har bare tatt med de hele."],
      ["4/11", "Brøken er snudd."],
      ["1/2", "Hvor mange deler er de hele"],
    ] as const)
      expect((await answer(user, text)).textContent).toContain(feedback);
  });

  it("draws a bar for each whole and one more before the first step, in English", async () => {
    const user = await practise(LARGE, "en");
    await user.click(screen.getByTestId("toggle-help"));
    expect((await screen.findByTestId("mixed-bars")).getAttribute("aria-label")).toBe("6 bars that are 1 each. 5 and 7 tenths is coloured in all.");
    expect(screen.getAllByTestId("mixed-bar")).toHaveLength(6);
    expect(screen.queryAllByTestId("mixed-count")).toEqual([]);
  });
});

describe("the lesson", () => {
  it("steps through an authored mixed number", async () => {
    const api = createFakeApi();
    const user = userEvent.setup();
    render(<StepVisual type="mixed-fraction" a={3} b={5} c={8} lang="nb" api={api} />);
    const next = await screen.findByTestId("step-visual-next");
    await user.click(next);
    await user.click(next);
    expect(screen.getByTestId("mixed-solved").textContent).toContain("29/8");
    expect(api.calls).toContain("getVisualSteps mixed-fraction 3 5 8");
  });
});

describe("the self-check", () => {
  it("gives the right answers as fractions in its summary", async () => {
    const skill = mixedFractionSkill(SMALL);
    const check: CheckDto = {
      id: "numbers.mixed-numbers-as-fractions.check",
      version: 1,
      skill: skill.id,
      title: { nb: "Blandede tall som brøk", en: "Mixed numbers as fractions" },
      scope: { nb: "Skrive blandede tall som brøk.", en: "Writing mixed numbers as fractions." },
      questions: [{ definition: SMALL, version: 1, seed: "1" }],
    };
    render(<App api={createFakeApi({ skills: [skill], checks: [check] })} initialPath={`/checks/${check.id}`} />);
    const user = userEvent.setup();
    await user.click(await screen.findByTestId("check-start"));
    await screen.findByTestId("independent-question");
    await user.type(screen.getByTestId("answer"), "4/5");
    await user.click(screen.getByTestId("check-save"));
    expect((await screen.findByTestId("check-correct-answer")).textContent).toContain("8/5");
    expect(screen.getByTestId("check-summary").textContent).toContain("1\u00a03/51 og 3 femdeler som brøk");
  });
});
