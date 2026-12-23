// specs/072: a fraction in lowest terms. Practice, the bar as help, the lesson's visual, and the self-check. The service
// supplies every number and judges every answer.
import { cleanup, render, screen, waitFor, within } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { afterEach, describe, expect, it } from "vitest";
import type { CheckDto } from "../src/api/types";
import { App } from "../src/App";
import { accessibleQuestion, answerHint, answerInputMode, spokenQuestion, writtenQuestion } from "../src/components/math/MathExpr";
import { StepVisual } from "../src/components/math/StepVisual";
import { simplifySkill } from "./simplifyFractionFake";
import { createFakeApi } from "./fakeApi";

afterEach(() => {
  cleanup();
  window.localStorage.clear();
  window.history.replaceState(null, "", "/");
});

const SMALL = "numbers.simplifying-fractions.simplify-small"; // 6/10 = 3/5
const MEDIUM = "numbers.simplifying-fractions.simplify-medium"; // 8/12 = 2/3
const LARGE = "numbers.simplifying-fractions.simplify-large"; // 21/28 = 3/4

async function practise(definition: string, lang?: "en") {
  if (lang) window.localStorage.setItem("mathkx.language.v1", lang);
  const skill = simplifySkill(definition);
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

/** Each step of the help: its words, whether the parts are gathered, how it is described, and its working. */
async function helpSteps(user: ReturnType<typeof userEvent.setup>) {
  await user.click(screen.getByTestId("toggle-help"));
  const panel = await screen.findByTestId("help-panel");
  const steps: { text: string; grouped: boolean; label: string | null; working: string[] }[] = [];
  for (let i = 0; i < 3; i++) {
    await user.click(within(panel).getByTestId("help-next"));
    const previous = steps.at(-1)?.text;
    await waitFor(() => expect(within(panel).getByTestId("help-step-text").textContent).not.toBe(previous));
    steps.push({
      text: within(panel).getByTestId("help-step-text").textContent ?? "",
      grouped: within(panel).queryAllByTestId("joined-groups").length > 0,
      label: within(panel).getByRole("img").getAttribute("aria-label"),
      working: [...(within(panel).queryByTestId("joined-solved")?.querySelectorAll(".mkx-cuboid__total") ?? [])].map((part) => part.textContent ?? ""),
    });
  }
  return { panel, steps };
}

describe("a question", () => {
  it("is written as a fraction, said in words, and says that the answer must be in lowest terms", () => {
    expect(writtenQuestion("nb", "simplify-fraction", 8, 12)).toBe("8/12 forkortet så mye som mulig");
    expect(writtenQuestion("en", "simplify-fraction", 8, 12)).toBe("8/12 in lowest terms");
    expect(spokenQuestion("nb", "simplify-fraction", 8, 12)).toBe("Hva er 8 tolvdeler når brøken er forkortet så mye som mulig?");
    expect(accessibleQuestion("en", "simplify-fraction", 8, 12)).toBe("What is 8 twelfths in lowest terms?");
    expect(answerInputMode("simplify-fraction")).toBe("text"); // a digit pad may have no slash
    expect(answerHint("nb", "simplify-fraction")).toBe("Forkort så mye som mulig. Skriv brøken med skråstrek: teller/nevner");
  });
});

describe("practice", () => {
  it("draws the parts, gathers them in groups, and names the answer only on the last step", async () => {
    const user = await practise(MEDIUM);
    expect(screen.getByTestId("prompt").querySelector("math")?.textContent).toBe("812=?");
    const { panel, steps } = await helpSteps(user);
    const drawn = "En stripe delt i 12 like store deler. Fargelagt: 8. Det er 8 tolvdeler.";
    const gathered = `${drawn} Delene er samlet i grupper på 4.`;
    expect(steps.map(({ grouped, label }) => ({ grouped, label }))).toEqual([
      { grouped: false, label: drawn },
      { grouped: true, label: gathered },
      { grouped: true, label: `${gathered} Under er en like lang stripe delt i 3 like store deler. Fargelagt: 2. Det er 2 tredeler.` },
    ]);
    // Each number is written for the eye and said in words.
    expect(steps.map(({ working }) => working)).toEqual([[], [], ["8/128 tolvdeler = 2/32 tredeler"]]);
    expect(steps[1]?.text).toContain("4 er det største tallet som går opp i både 8 og 12.");
    expect(steps[2]?.text).toContain("8 : 4 = 2 og 12 : 4 = 3.");
    expect(within(panel).getAllByTestId("joined-bar-row").map((bar) => bar.getAttribute("data-values"))).toEqual(["8/12", "2/3"]);
    expect((await answer(user, "2/3")).textContent).toContain("Riktig.");
  });

  it("names the slips", async () => {
    const user = await practise(MEDIUM);
    for (const [text, feedback] of [
      ["4/6", "men brøken kan forkortes mer."],
      ["8/12", "er ikke forkortet ennå."],
      ["4", "Del telleren og nevneren på 4, og fortsett til bare 1 går opp i begge."],
      ["2/12", "Du har bare delt ett av tallene."],
      ["3/2", "Brøken er snudd."],
      ["4/3", "på hvert sitt tall."],
      ["4/8", "Du har trukket det samme tallet fra telleren og nevneren"],
      ["7/11", "Hvilke tall går opp i både 8 og 12?"],
    ] as const)
      expect((await answer(user, text)).textContent).toContain(feedback);
  });

  it("draws the bar before the first step, in English", async () => {
    const user = await practise(LARGE, "en");
    await user.click(screen.getByTestId("toggle-help"));
    expect((await screen.findByTestId("joined-bar")).getAttribute("aria-label")).toBe("A bar cut into 28 equal parts. Coloured: 21. That is 21 over 28.");
    expect(screen.queryAllByTestId("joined-groups")).toEqual([]);
  });
});

describe("the lesson", () => {
  it("steps through an authored fraction", async () => {
    const api = createFakeApi();
    const user = userEvent.setup();
    render(<StepVisual type="simplify-fraction" a={24} b={32} lang="nb" api={api} />);
    const next = await screen.findByTestId("step-visual-next");
    await user.click(next);
    await user.click(next);
    expect(screen.getByTestId("joined-solved").textContent).toContain("3/4");
    expect(api.calls).toContain("getVisualSteps simplify-fraction 24 32");
  });
});

describe("the self-check", () => {
  it("gives the answer in lowest terms in its summary", async () => {
    const skill = simplifySkill(SMALL);
    const check: CheckDto = {
      id: "numbers.simplifying-fractions.check",
      version: 1,
      skill: skill.id,
      title: { nb: "Forkorte brøker", en: "Simplifying fractions" },
      scope: { nb: "Forkorte brøker så mye som mulig.", en: "Writing fractions in lowest terms." },
      questions: [{ definition: SMALL, version: 1, seed: "1" }],
    };
    render(<App api={createFakeApi({ skills: [skill], checks: [check] })} initialPath={`/checks/${check.id}`} />);
    const user = userEvent.setup();
    await user.click(await screen.findByTestId("check-start"));
    await screen.findByTestId("independent-question");
    await user.type(screen.getByTestId("answer"), "1/5");
    await user.click(screen.getByTestId("check-save"));
    expect((await screen.findByTestId("check-correct-answer")).textContent).toContain("3/53 femdeler");
    expect(screen.getByTestId("check-summary").textContent).toContain("6/106 tideler forkortet så mye som mulig");
    expect(screen.getByTestId("check-your-answer").textContent).toContain("1/51 femdel");
  });
});
