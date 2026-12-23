// specs/075: a whole number divided by a fraction. Practice, the bar as help, the lesson's visual, and the self-check. The service
// supplies every number and judges every answer.
import { cleanup, render, screen, waitFor, within } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { afterEach, describe, expect, it } from "vitest";
import type { CheckDto } from "../src/api/types";
import { App } from "../src/App";
import { accessibleQuestion, answerHint, answerInputMode, spokenQuestion, writtenQuestion } from "../src/components/math/MathExpr";
import { StepVisual } from "../src/components/math/StepVisual";
import { wholeByFractionSkill } from "./wholeByFractionFake";
import { createFakeApi } from "./fakeApi";

afterEach(() => {
  cleanup();
  window.localStorage.clear();
  window.history.replaceState(null, "", "/");
});

const SMALL = "numbers.dividing-whole-numbers-by-fractions.whole-by-fraction-small"; // 3 : 1/4 = 12
const MEDIUM = "numbers.dividing-whole-numbers-by-fractions.whole-by-fraction-medium"; // 4 : 2/3 = 6
const LARGE = "numbers.dividing-whole-numbers-by-fractions.whole-by-fraction-large"; // 2 : 3/4 = 8/3

async function practise(definition: string, lang?: "en") {
  if (lang) window.localStorage.setItem("mathkx.language.v1", lang);
  const skill = wholeByFractionSkill(definition);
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

/** Each step of the help: its words, the numbers in its groups, how it is described, and its working. */
async function helpSteps(user: ReturnType<typeof userEvent.setup>) {
  await user.click(screen.getByTestId("toggle-help"));
  const panel = await screen.findByTestId("help-panel");
  const steps: { text: string; groups: string; label: string | null; working: string[] }[] = [];
  for (let i = 0; i < 3; i++) {
    await user.click(within(panel).getByTestId("help-next"));
    const previous = steps.at(-1)?.text;
    await waitFor(() => expect(within(panel).getByTestId("help-step-text").textContent).not.toBe(previous));
    steps.push({
      text: within(panel).getByTestId("help-step-text").textContent ?? "",
      groups: within(panel).queryAllByTestId("fit-number").map((n) => n.textContent).join(" "),
      label: within(panel).getByRole("img").getAttribute("aria-label"),
      working: [...(within(panel).queryByTestId("fit-solved")?.querySelectorAll(".mkx-cuboid__total") ?? [])].map((part) => part.textContent ?? ""),
    });
  }
  return { panel, steps };
}

describe("a question", () => {
  it("is written with the language’s own division sign, and says the fraction in words", () => {
    expect(writtenQuestion("nb", "whole-by-fraction", 2, 3, 4)).toBe("2 : 3/4");
    expect(writtenQuestion("en", "whole-by-fraction", 2, 3, 4)).toBe("2 ÷ 3/4");
    expect(spokenQuestion("nb", "whole-by-fraction", 2, 3, 4)).toBe("2 delt på 3 firedeler. Hva blir det?");
    expect(accessibleQuestion("en", "whole-by-fraction", 2, 3, 4)).toContain("2 divided by 3 quarters");
    expect(answerInputMode("whole-by-fraction")).toBe("text"); // a digit pad may have no slash
    // The answer may be a whole number, as it may when two fractions are divided.
    expect(answerHint("nb", "whole-by-fraction")).toBe("Skriv et helt tall, eller en brøk med skråstrek: teller/nevner");
    expect(answerHint("en", "fraction-quotient")).toBe("Write a whole number, or a fraction with a slash: numerator/denominator");
  });
});

describe("practice", () => {
  it("cuts the wholes, groups the parts, and names the quotient only on the last step", async () => {
    const user = await practise(LARGE);
    expect(screen.getByTestId("prompt").querySelector("math")?.textContent).toBe("2:34=?");
    const { panel, steps } = await helpSteps(user);
    const cut = "En stripe på 2 hele. Hver hel er delt i 4 like store deler. Under stripen er 3 firedeler merket. Antall deler i den: 3.";
    expect(steps.map(({ groups, label }) => ({ groups, label }))).toEqual([
      { groups: "", label: "En stripe på 2 hele." },
      { groups: "", label: cut },
      { groups: "1 2", label: `${cut} Hele grupper: 2. Deler til overs: 2. Svaret er 8 tredeler.` },
    ]);
    // Each fraction is written for the eye and said in words.
    expect(steps.map(({ working }) => working)).toEqual([[], [], ["2 : 3/43 firedeler", "= 8/38 tredeler"]]);
    expect(steps[1]?.text).toContain("2 · 4 = 8 deler i alt");
    expect(within(panel).getByTestId("fit-groups")).toBeTruthy();
    expect((await answer(user, "8/3")).textContent).toContain("Riktig.");
  });

  it("does not count the unit fractions before the last step", async () => {
    const user = await practise(SMALL);
    await user.click(screen.getByTestId("toggle-help"));
    const panel = await screen.findByTestId("help-panel");
    for (let i = 0; i < 2; i++) {
      await user.click(within(panel).getByTestId("help-next"));
      await waitFor(() => expect(within(panel).getByTestId("help-step-text").textContent).toContain(`Steg ${i + 1} av 3`));
      expect(panel.textContent).not.toContain("12");
      expect(within(panel).queryByTestId("fit-working")).toBeNull();
    }
    await user.click(within(panel).getByTestId("help-next"));
    expect((await within(panel).findByTestId("fit-solved")).textContent).toContain("= 12");
    expect((await answer(user, "12")).textContent).toContain("Riktig.");
  });

  it("takes a whole number when the fraction fits a whole number of times", async () => {
    const user = await practise(MEDIUM);
    const { steps } = await helpSteps(user);
    expect(steps[2]?.groups).toBe("1 2 3 4 5 6");
    expect(steps[2]?.text).toContain("12 : 2 = 6.");
    expect(steps[2]?.working).toEqual(["4 : 2/32 tredeler", "= 6"]);
    expect((await answer(user, "6")).textContent).toContain("Riktig.");
  });

  it("names the slips", async () => {
    const user = await practise(LARGE);
    for (const [text, feedback] of [
      ["8", "er hvor mange deler det blir i alt"],
      ["6/4", "Du har ganget 2 med"],
      ["2/3", "Du har delt 2 på 3."],
      ["3/8", "Finn i stedet hvor mange ganger"],
      ["5/4", "Du har trukket"],
      ["2", "Du har funnet de hele gangene"],
      ["10/4", "som en del av én hel"],
      ["7/3", "Gang 2 med 4 for å finne"],
    ] as const)
      expect((await answer(user, text)).textContent).toContain(feedback);
  });

  it("says the figure and the working in English", async () => {
    const user = await practise(LARGE, "en");
    await user.click(screen.getByTestId("toggle-help"));
    expect((await screen.findByTestId("fit-bar")).getAttribute("aria-label")).toBe("A bar of 2 wholes.");
    expect(screen.queryByTestId("fit-working")).toBeNull();
    await user.click(screen.getByTestId("toggle-help"));
    const { steps } = await helpSteps(user);
    expect(steps[2]?.working).toEqual(["2 ÷ 3/43 quarters", "= 8/38 thirds"]);
    expect(steps[2]?.label).toContain("Whole groups: 2. Parts left over: 2. The answer is 8 thirds.");
  });
});

describe("the lesson", () => {
  it("steps through an authored division, and gives the quotient in lowest terms too", async () => {
    const api = createFakeApi();
    const user = userEvent.setup();
    render(<StepVisual type="whole-by-fraction" a={2} b={4} c={5} lang="nb" api={api} />);
    const next = await screen.findByTestId("step-visual-next");
    await user.click(next);
    await user.click(next);
    expect([...screen.getByTestId("fit-solved").querySelectorAll(".mkx-cuboid__total")].map((part) => part.textContent)).toEqual(["2 : 4/54 femdeler", "= 10/410 firedeler", "= 5/25 halve"]);
    expect(api.calls).toContain("getVisualSteps whole-by-fraction 2 4 5");
  });
});

describe("the self-check", () => {
  it("gives the right answer, and the learner’s own, in its summary", async () => {
    const skill = wholeByFractionSkill(LARGE);
    const check: CheckDto = {
      id: "numbers.dividing-whole-numbers-by-fractions.check",
      version: 1,
      skill: skill.id,
      title: { nb: "Dele et helt tall på en brøk", en: "Dividing a whole number by a fraction" },
      scope: { nb: "Dele hele tall på brøker.", en: "Dividing whole numbers by fractions." },
      questions: [{ definition: LARGE, version: 1, seed: "1" }],
    };
    render(<App api={createFakeApi({ skills: [skill], checks: [check] })} initialPath={`/checks/${check.id}`} />);
    const user = userEvent.setup();
    await user.click(await screen.findByTestId("check-start"));
    await screen.findByTestId("independent-question");
    await user.type(screen.getByTestId("answer"), "7/3");
    await user.click(screen.getByTestId("check-save"));
    expect((await screen.findByTestId("check-correct-answer")).textContent).toContain("8/38 tredeler");
    expect(screen.getByTestId("check-summary").textContent).toContain("2 : 3/43 firedeler");
    expect(screen.getByTestId("check-your-answer").textContent).toContain("7/37 tredeler");
  });
});
