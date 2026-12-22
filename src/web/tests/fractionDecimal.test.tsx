// specs/065: a fraction as a decimal. Practice, the squares as help, the lesson's visual, and the self-check. The service
// supplies every number and judges every answer.
import { cleanup, render, screen, waitFor, within } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { afterEach, describe, expect, it } from "vitest";
import type { CheckDto } from "../src/api/types";
import { App } from "../src/App";
import { accessibleQuestion, answerHint, answerInputMode, spokenQuestion, writtenQuestion } from "../src/components/math/MathExpr";
import { StepVisual } from "../src/components/math/StepVisual";
import { fractionDecimalSkill } from "./fractionDecimalFake";
import { createFakeApi } from "./fakeApi";

afterEach(() => {
  cleanup();
  window.localStorage.clear();
  window.history.replaceState(null, "", "/");
});

const SMALL = "numbers.fractions-as-decimals.fraction-decimal-small"; // 2/5 = 0.4
const MEDIUM = "numbers.fractions-as-decimals.fraction-decimal-medium"; // 2/4 = 0.50
const LARGE = "numbers.fractions-as-decimals.fraction-decimal-large"; // 7/4 = 1.75

async function practise(definition: string, lang?: "en") {
  if (lang) window.localStorage.setItem("mathkx.language.v1", lang);
  const skill = fractionDecimalSkill(definition);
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
      cut: within(panel).queryAllByTestId("square-cells").length > 0,
      label: within(panel).getByRole("img").getAttribute("aria-label"),
      working: [...(within(panel).queryByTestId("square-solved")?.querySelectorAll(".mkx-cuboid__total") ?? [])].map((part) => part.textContent ?? ""),
    });
  }
  return { panel, steps };
}

describe("a question", () => {
  it("is written with a slash, read in words, and answered with a decimal", () => {
    expect(writtenQuestion("nb", "fraction-decimal", 3, 4)).toBe("3/4 som desimaltall");
    expect(writtenQuestion("en", "fraction-decimal", 3, 4)).toBe("3/4 as a decimal");
    expect(spokenQuestion("nb", "fraction-decimal", 3, 4)).toBe("3 firedeler er lik hvilket desimaltall?");
    expect(spokenQuestion("en", "fraction-decimal", 3, 4)).toBe("3 quarters equals which decimal?");
    // My work's link: "3/4" may be read as a date (PR 148 review).
    expect(accessibleQuestion("nb", "fraction-decimal", 3, 4)).toBe("3 firedeler er lik hvilket desimaltall?");
    expect(accessibleQuestion("en", "fraction-percent", 3, 4)).toContain("3 quarters");
    expect(answerInputMode("fraction-decimal")).toBe("decimal");
    expect(answerHint("nb", "fraction-decimal")).toBe("Skriv svaret med komma, slik: 40,25");
  });
});

describe("practice", () => {
  it("draws the fraction, cuts it into hundredths, and counts them only on the last step", async () => {
    const user = await practise(MEDIUM);
    expect(screen.getByTestId("prompt").querySelector("math")?.textContent).toBe("24=?");
    expect((await answer(user, "2,4")).textContent).toContain("Telleren og nevneren er ikke sifrene i desimaltallet.");
    const { panel, steps } = await helpSteps(user);
    const drawn = "Et kvadrat delt i 4 like store deler. 2 er fargelagt.";
    const hundredths = `${drawn} Hvert kvadrat er også delt i 100 hundredeler.`;
    expect(steps.map(({ cut, label }) => ({ cut, label }))).toEqual([
      { cut: false, label: drawn },
      { cut: true, label: hundredths },
      { cut: true, label: `${hundredths} Hundredeler som er fargelagt: 50.` },
    ]);
    // Each fraction is written for the eye and said in words.
    expect(steps.map(({ working }) => working)).toEqual([[], [], ["2/42 firedeler", "= 50/10050 hundredeler", "= 0,50", "= 0,5"]]);
    expect(steps[2]?.text).toContain("Nullen til slutt kan sløyfes: 0,50 = 0,5.");
    expect([within(panel).getAllByTestId("square-coloured").length, within(panel).getAllByTestId("square-plain").length]).toEqual([2, 2]);
    expect((await answer(user, "0,5")).textContent).toContain("= 0,5.");
  });

  it("names the slips", async () => {
    const user = await practise(LARGE);
    for (const [text, feedback] of [
      ["1,3", "delene er ikke tideler eller hundredeler ennå"],
      ["0,25", "Det er verdien av én del."],
      ["175", "Sifrene er riktige, men kommaet står feil."],
      ["5", "til en brøk med nevner 10 eller 100."],
    ] as const)
      expect((await answer(user, text)).textContent).toContain(feedback);
  });

  it("draws a square for each whole when the fraction is above 1, in English", async () => {
    const user = await practise(LARGE, "en");
    const { panel, steps } = await helpSteps(user);
    expect(steps[0]).toMatchObject({ cut: false, label: "2 squares, each cut into 4 equal parts. 7 parts are coloured." });
    expect(steps[2]?.working.at(-1)).toBe("= 1.75");
    expect(within(panel).getAllByTestId("decimal-square-one")).toHaveLength(2);
    expect([within(panel).getAllByTestId("square-coloured").length, within(panel).getAllByTestId("square-plain").length]).toEqual([7, 1]);
  });

  it("says how many squares there are before the first step too", async () => {
    // The help opens on the figure alone, with no step yet (PR 148 review).
    const user = await practise(LARGE);
    await user.click(screen.getByTestId("toggle-help"));
    expect((await screen.findByTestId("decimal-square")).getAttribute("aria-label")).toBe("2 kvadrater, hvert delt i 4 like store deler. 7 deler er fargelagt.");
    expect(screen.getAllByTestId("decimal-square-one")).toHaveLength(2);
  });

  it("cuts into tenths when the parts go into ten", async () => {
    const user = await practise(SMALL);
    const { panel, steps } = await helpSteps(user);
    expect(steps[1]?.text).toContain("Da får hvert kvadrat 5 · 2 = 10 deler.");
    // Nine lines down between the tenths, and none across.
    const lines = within(panel).getByTestId("square-cells").getAttribute("d") ?? "";
    expect([lines.match(/V/g)?.length, lines.match(/H/g)]).toEqual([9, null]);
  });
});

describe("the lesson", () => {
  it("steps through an authored fraction", async () => {
    const api = createFakeApi();
    const user = userEvent.setup();
    render(<StepVisual type="fraction-decimal" a={7} b={5} lang="nb" api={api} />);
    const next = await screen.findByTestId("step-visual-next");
    await user.click(next);
    await user.click(next);
    expect(screen.getByTestId("square-solved").textContent).toContain("= 1,4");
    expect(api.calls).toContain("getVisualSteps fraction-decimal 7 5");
  });
});

describe("the self-check", () => {
  it("gives the right answers with a comma in its summary", async () => {
    const skill = fractionDecimalSkill(SMALL);
    const check: CheckDto = {
      id: "numbers.fractions-as-decimals.check",
      version: 1,
      skill: skill.id,
      title: { nb: "Brøk som desimaltall", en: "Fractions as decimals" },
      scope: { nb: "Skrive brøker som desimaltall.", en: "Writing fractions as decimals." },
      questions: [{ definition: SMALL, version: 1, seed: "1" }],
    };
    render(<App api={createFakeApi({ skills: [skill], checks: [check] })} initialPath={`/checks/${check.id}`} />);
    const user = userEvent.setup();
    await user.click(await screen.findByTestId("check-start"));
    await screen.findByTestId("independent-question");
    await user.type(screen.getByTestId("answer"), "2,5");
    await user.click(screen.getByTestId("check-save"));
    expect((await screen.findByTestId("check-correct-answer")).textContent).toBe("Riktig svar: 0,4");
    expect(screen.getByTestId("check-summary").textContent).toContain("2/5");
  });
});
