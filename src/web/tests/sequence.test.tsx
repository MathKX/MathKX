// specs/058: a term of a sequence. Practice, the terms in boxes as help, the lesson's visual, and the self-check. The
// service supplies every value and judges every answer; the app draws the boxes from them.
import { cleanup, render, screen, waitFor, within } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { afterEach, describe, expect, it } from "vitest";
import type { CheckDto } from "../src/api/types";
import { App } from "../src/App";
import { accessibleQuestion, answerLabel, spokenQuestion, writtenQuestion } from "../src/components/math/MathExpr";
import { StepVisual } from "../src/components/math/StepVisual";
import { createFakeApi } from "./fakeApi";
import { sequenceSkill } from "./sequenceFake";

afterEach(() => {
  cleanup();
  window.localStorage.clear();
  window.history.replaceState(null, "", "/");
});

const SMALL = "functions.number-sequences.sequence-small"; // 4, 7, 10: number 8 is 25
const MEDIUM = "functions.number-sequences.sequence-medium"; // 7, 15, 23: number 14 is 111
const LARGE = "functions.number-sequences.sequence-large"; // 70, 66, 62: number 9 is 38

async function practise(definition: string, lang?: "en") {
  if (lang) window.localStorage.setItem("mathkx.language.v1", lang);
  const skill = sequenceSkill(definition);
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

const figure = (root: HTMLElement) => ({
  terms: within(root).getAllByTestId("sequence-term").map((e) => e.textContent),
  asked: within(root).getByTestId("sequence-asked").textContent,
  changes: within(root).queryAllByTestId("sequence-change").map((e) => e.textContent),
  count: within(root).queryByTestId("sequence-count")?.textContent ?? null,
  solved: within(root).queryByTestId("sequence-solved")?.textContent ?? null,
});

async function helpSteps(user: ReturnType<typeof userEvent.setup>) {
  await user.click(screen.getByTestId("toggle-help"));
  const panel = await screen.findByTestId("help-panel");
  const steps: { figure: ReturnType<typeof figure>; text: string; description: string | null; all: string }[] = [];
  for (let i = 0; i < 3; i++) {
    await user.click(within(panel).getByTestId("help-next"));
    const previous = steps.at(-1)?.text;
    await waitFor(() => expect(within(panel).getByTestId("help-step-text").textContent).not.toBe(previous));
    steps.push({
      figure: figure(panel),
      text: within(panel).getByTestId("help-step-text").textContent ?? "",
      description: within(panel).getByTestId("sequence-figure").getAttribute("aria-label"),
      all: panel.textContent ?? "",
    });
  }
  return steps;
}

describe("a question", () => {
  it("is written with three dots, said without them, and answered with a plain number", () => {
    expect(writtenQuestion("nb", "sequence", 4, 7, 10, 8)).toBe("Tallfølgen 4, 7, 10, … endrer seg like mye hver gang. Hva er tall nummer 8?");
    const said = "Tallfølgen 4, 7, 10 og så videre endrer seg like mye hver gang. Hva er tall nummer 8?";
    expect(spokenQuestion("nb", "sequence", 4, 7, 10, 8)).toBe(said);
    expect(accessibleQuestion("nb", "sequence", 4, 7, 10, 8)).toBe(said);
    expect(writtenQuestion("en", "sequence", 4, 7, 10, 8)).toBe("The sequence 4, 7, 10, … changes by the same amount each time. What is term number 8?");
    expect(answerLabel("nb", "sequence")).toBe("Svar");
  });
});

describe("practice", () => {
  it("marks the change, counts the steps, and gives the term only on the last step", async () => {
    const user = await practise(SMALL);
    expect((await answer(user, "28")).textContent).toContain("Det er ett steg for langt.");
    const steps = await helpSteps(user);
    const given = { terms: ["4", "7", "10"], changes: ["+ 3", "+ 3"] };
    expect(steps.map((s) => s.figure)).toEqual([
      { ...given, asked: "?", count: null, solved: null },
      { ...given, asked: "?", count: "7 steg", solved: null },
      { ...given, asked: "25", count: "7 steg", solved: "4 + 7 · 3 = 4 + 21 = 25" },
    ]);
    steps.slice(0, 2).forEach((s) => expect(s.all).not.toContain("25"));
    expect(steps[0]?.description).toBe("Tallfølgen begynner med 4, 7 og 10. Tall nummer 8 er ukjent. Tallene øker med 3 hver gang.");
    expect(steps[2]?.description).toContain("Tall nummer 8 er 25.");
    expect((await answer(user, "25")).dataset.status).toBe("correct");
  });

  it("names the steps alone, the change times the number, the next term, and anything else", async () => {
    const user = await practise(SMALL);
    for (const [text, feedback] of [
      ["21", "Det er bare det stegene utgjør til sammen. Husk at følgen begynner på 4."],
      ["24", "Du har ganget endringen med nummeret på tallet. Begynn på 4"],
      ["13", "Det er tall nummer 4, det neste i følgen."],
      ["26", "Ikke riktig ennå. Finn hvor mye tallene endrer seg hver gang"],
    ] as const)
      expect((await answer(user, text)).textContent).toContain(feedback);
  });

  it("takes away in a falling sequence", async () => {
    const user = await practise(LARGE);
    await answer(user, "34");
    const steps = await helpSteps(user);
    expect(steps[0]?.figure.changes).toEqual(["− 4", "− 4"]);
    expect(steps[0]?.text).toContain("Tallene 70, 66 og 62 synker med 4 hver gang.");
    expect(steps[2]?.figure.solved).toBe("70 − 8 · 4 = 70 − 32 = 38");
    expect(steps[2]?.text).toContain("Tall nummer 9 er 70 − 32 = 38.");
  });

  it("is in English too", async () => {
    const user = await practise(MEDIUM, "en");
    expect((await answer(user, "119")).textContent).toContain("That is one step too far.");
    const steps = await helpSteps(user);
    expect(steps[1]?.text).toContain("From term number 1 to term number 14 there are 14 − 1 = 13 steps.");
    expect(steps[2]?.figure).toMatchObject({ asked: "111", count: "13 steps", solved: "7 + 13 · 8 = 7 + 104 = 111" });
  });
});

describe("the lesson", () => {
  it("steps through an authored sequence", async () => {
    const api = createFakeApi();
    const user = userEvent.setup();
    render(<StepVisual type="sequence" a={70} b={66} c={62} d={9} lang="nb" api={api} />);
    const next = await screen.findByTestId("step-visual-next");
    expect(screen.getByTestId("sequence-figure").dataset.values).toBe("70 66 62 9");
    await user.click(next);
    await user.click(next);
    expect(screen.getByTestId("sequence-solved").textContent).toBe("70 − 8 · 4 = 70 − 32 = 38");
    expect(api.calls).toContain("getVisualSteps sequence 70 66 62 9");
  });
});

describe("the self-check", () => {
  it("writes the questions in its summary, and says them without the dots", async () => {
    const skill = sequenceSkill(SMALL);
    const check: CheckDto = {
      id: "functions.number-sequences.check",
      version: 1,
      skill: skill.id,
      title: { nb: "Tallfølger", en: "Number sequences" },
      scope: { nb: "Tallfølger.", en: "Number sequences." },
      questions: [
        { definition: SMALL, version: 1, seed: "1" },
        { definition: LARGE, version: 1, seed: "1" },
      ],
    };
    render(<App api={createFakeApi({ skills: [skill], checks: [check] })} initialPath={`/checks/${check.id}`} />);
    const user = userEvent.setup();
    await user.click(await screen.findByTestId("check-start"));
    await screen.findByTestId("independent-question");
    await user.type(screen.getByTestId("answer"), "25");
    await user.click(screen.getByTestId("check-save"));
    await waitFor(() => expect(screen.getByTestId("prompt").textContent).toContain("70, 66, 62, …"));
    await user.type(screen.getByTestId("answer"), "38");
    await user.click(screen.getByTestId("check-save"));
    const summary = await screen.findByTestId("check-summary");
    expect(summary.textContent).toContain("Tallfølgen 4, 7, 10, … endrer seg like mye hver gang. Hva er tall nummer 8?");
    expect(within(summary).getAllByTestId("check-expression").map((e) => e.querySelector(".mkx-visually-hidden")?.textContent)).toEqual([
      "Tallfølgen 4, 7, 10 og så videre endrer seg like mye hver gang. Hva er tall nummer 8?",
      "Tallfølgen 70, 66, 62 og så videre endrer seg like mye hver gang. Hva er tall nummer 9?",
    ]);
  });
});
