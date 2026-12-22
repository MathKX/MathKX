// specs/071: a fraction as a mixed number. Practice, the bars as help, the lesson's visual, and the self-check. The service
// supplies every number and judges every answer.
import { cleanup, render, screen, waitFor, within } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { afterEach, describe, expect, it } from "vitest";
import type { CheckDto } from "../src/api/types";
import { App } from "../src/App";
import { accessibleQuestion, answerHint, answerInputMode, spokenQuestion, writtenQuestion } from "../src/components/math/MathExpr";
import { StepVisual } from "../src/components/math/StepVisual";
import { fractionMixedSkill } from "./fractionMixedFake";
import { typedMixed } from "../src/components/math/Fraction";
import { createFakeApi } from "./fakeApi";

afterEach(() => {
  cleanup();
  window.localStorage.clear();
  window.history.replaceState(null, "", "/");
});

const SMALL = "numbers.fractions-as-mixed-numbers.fraction-mixed-small"; // 8/5 = 1 3/5
const MEDIUM = "numbers.fractions-as-mixed-numbers.fraction-mixed-medium"; // 11/4 = 2 3/4
const LARGE = "numbers.fractions-as-mixed-numbers.fraction-mixed-large"; // 57/10 = 5 7/10

async function practise(definition: string, lang?: "en") {
  if (lang) window.localStorage.setItem("mathkx.language.v1", lang);
  const skill = fractionMixedSkill(definition);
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
      working: [...(within(panel).queryByTestId("whole-solved")?.querySelectorAll(".mkx-cuboid__total") ?? [])].map((part) => part.textContent ?? ""),
    });
  }
  return { panel, steps };
}

describe("a question", () => {
  it("is written as a fraction, said in words, and answered with a mixed number", () => {
    expect(writtenQuestion("nb", "fraction-mixed", 11, 4)).toBe("11/4 som blandet tall");
    expect(writtenQuestion("en", "fraction-mixed", 11, 4)).toBe("11/4 as a mixed number");
    expect(spokenQuestion("nb", "fraction-mixed", 11, 4)).toBe("11 firedeler er lik hvilket blandet tall?");
    expect(accessibleQuestion("en", "fraction-mixed", 11, 4)).toBe("11 quarters equals which mixed number?");
    expect(answerInputMode("fraction-mixed")).toBe("text"); // a digit pad may have no space and no slash
    expect(answerHint("nb", "fraction-mixed")).toBe("Skriv det hele tallet, et mellomrom og brøken, slik: 7\u00a01/2");
  });

  it("keeps a typed answer's wholes and fraction together, and leaves anything else as it was", () => {
    expect(["2 3/4", "2   3 / 4", "3/4", "2", "2 3", "ca. 2 3/4"].map(typedMixed)).toEqual(["2\u00a03/4", "2\u00a03 / 4", "3/4", "2", "2 3", "ca. 2 3/4"]);
  });
});

describe("practice", () => {
  it("draws the parts, counts the full bars, and names the mixed number only on the last step", async () => {
    const user = await practise(MEDIUM);
    expect(screen.getByTestId("prompt").querySelector("math")?.textContent).toBe("114=?");
    const { panel, steps } = await helpSteps(user);
    const drawn = "3 striper som er 1 hver, delt i 4 like store deler. Deler som er fargelagt i hver stripe: 4, 4, 3.";
    const full = `${drawn} Fulle striper: 2, med 8 deler til sammen.`;
    expect(steps.map(({ cut, label }) => ({ cut, label }))).toEqual([
      { cut: true, label: drawn },
      { cut: true, label: full },
      { cut: true, label: `${full} Deler til overs i den siste stripen: 3.` },
    ]);
    // Each number is written for the eye and said in words.
    expect(steps.map(({ working }) => working)).toEqual([[], [], ["11/411 firedeler = 2\u00a03/42 og 3 firedeler"]]);
    expect(steps[1]?.text).toContain("Tell de fulle stripene: 2. Det er 2 · 4 = 8 deler.");
    expect(steps[2]?.text).toContain("Til overs: 11 − 8 = 3.");
    expect(within(panel).getAllByTestId("mixed-bar").map((bar) => bar.getAttribute("data-coloured"))).toEqual(["4", "4", "3"]);
    expect(within(panel).getAllByTestId("mixed-count").map((count) => count.textContent)).toEqual(["1", "1", "3/4"]);
    expect((await answer(user, "2 3/4")).textContent).toContain("Riktig.");
  });

  it("names the slips", async () => {
    const user = await practise(MEDIUM);
    const again = await answer(user, "11/4");
    expect([again.getAttribute("data-status"), again.textContent]).toEqual(["invalid-response", expect.stringContaining("som et blandet tall")]);
    for (const [text, feedback] of [
      ["1 7/4", "men det er fortsatt en hel eller mer i brøken."],
      ["3/4", "Du har bare tatt med delene som er til overs."],
      ["2", "Du har bare tatt med de hele."],
      ["3 2/4", "To av tallene har byttet plass."],
      ["2 3/11", "så nevneren er fortsatt 4."],
      ["2 1/4", "Du har riktig antall hele."],
      ["1 3/4", "Hvor mange ganger er det plass til 4 i 11?"],
      ["5", "Hvor mange hele får du av 11 deler"],
    ] as const)
      expect((await answer(user, text)).textContent).toContain(feedback);
  });

  it("draws the cut bars before the first step, in English", async () => {
    const user = await practise(LARGE, "en");
    await user.click(screen.getByTestId("toggle-help"));
    expect((await screen.findByTestId("whole-bars")).getAttribute("aria-label")).toBe("6 bars that are 1 each, cut into 10 equal parts. Coloured parts in each bar: 10, 10, 10, 10, 10, 7.");
    expect(screen.queryAllByTestId("mixed-count")).toEqual([]);
  });
});

describe("the lesson", () => {
  it("steps through an authored fraction", async () => {
    const api = createFakeApi();
    const user = userEvent.setup();
    render(<StepVisual type="fraction-mixed" a={29} b={8} lang="nb" api={api} />);
    const next = await screen.findByTestId("step-visual-next");
    await user.click(next);
    await user.click(next);
    expect(screen.getByTestId("whole-solved").textContent).toContain("3\u00a05/8");
    expect(api.calls).toContain("getVisualSteps fraction-mixed 29 8");
  });
});

describe("the self-check", () => {
  it("gives the right answer, and the learner’s own, as mixed numbers in its summary", async () => {
    const skill = fractionMixedSkill(SMALL);
    const check: CheckDto = {
      id: "numbers.fractions-as-mixed-numbers.check",
      version: 1,
      skill: skill.id,
      title: { nb: "Brøk som blandet tall", en: "Fractions as mixed numbers" },
      scope: { nb: "Skrive brøker som blandede tall.", en: "Writing fractions as mixed numbers." },
      questions: [{ definition: SMALL, version: 1, seed: "1" }],
    };
    render(<App api={createFakeApi({ skills: [skill], checks: [check] })} initialPath={`/checks/${check.id}`} />);
    const user = userEvent.setup();
    await user.click(await screen.findByTestId("check-start"));
    await screen.findByTestId("independent-question");
    await user.type(screen.getByTestId("answer"), "1 1/5");
    await user.click(screen.getByTestId("check-save"));
    expect((await screen.findByTestId("check-correct-answer")).textContent).toContain("1\u00a03/51 og 3 femdeler");
    expect(screen.getByTestId("check-summary").textContent).toContain("8/58 femdeler som blandet tall");
    expect(screen.getByTestId("check-your-answer").textContent).toContain("1\u00a01/51 og 1 femdel");
  });
});
