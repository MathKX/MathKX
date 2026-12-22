// specs/069: rounding a decimal. Practice, the number line as help, the lesson's visual, and the self-check. The
// service supplies every number and judges every answer.
import { cleanup, render, screen, waitFor, within } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { afterEach, describe, expect, it } from "vitest";
import type { CheckDto } from "../src/api/types";
import { App } from "../src/App";
import { answerHint, answerInputMode, spokenQuestion, writtenQuestion } from "../src/components/math/MathExpr";
import { StepVisual } from "../src/components/math/StepVisual";
import { decimalSkill } from "./decimalFake";
import { createFakeApi } from "./fakeApi";

afterEach(() => {
  cleanup();
  window.localStorage.clear();
  window.history.replaceState(null, "", "/");
});

const SMALL = "numbers.rounding-decimals.decimal-round-small"; // 86.5 to 87
const MEDIUM = "numbers.rounding-decimals.decimal-round-medium"; // 2.96 to 3.0
const LARGE = "numbers.rounding-decimals.decimal-round-large"; // 6.48 to 6

async function practise(definition: string, lang?: "en") {
  if (lang) window.localStorage.setItem("mathkx.language.v1", lang);
  const skill = decimalSkill(definition);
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

/** Each step of the help: its words, the numbers written on the line, and what a screen reader hears. */
async function helpSteps(user: ReturnType<typeof userEvent.setup>) {
  await user.click(screen.getByTestId("toggle-help"));
  const panel = await screen.findByTestId("help-panel");
  const before = within(panel).getByTestId("rounding-question").textContent;
  const steps: { text: string; numbers: (string | null)[]; label: string }[] = [];
  for (let i = 0; i < 3; i++) {
    await user.click(within(panel).getByTestId("help-next"));
    const previous = steps.at(-1)?.text;
    await waitFor(() => {
      const text = within(panel).getByTestId("help-step-text").textContent;
      expect(text).toBeTruthy();
      expect(text).not.toBe(previous);
    });
    const line = within(panel).getByTestId("rounding-line");
    steps.push({
      text: within(panel).getByTestId("help-step-text").textContent ?? "",
      numbers: [...line.querySelectorAll("text")].map((t) => t.textContent),
      label: line.getAttribute("aria-label") ?? "",
    });
  }
  return { before, panel, steps };
}

describe("a question", () => {
  it("is written and read in words, with the place as a word and each language's decimal mark", () => {
    expect(writtenQuestion("nb", "decimal-round", 347, 10)).toBe("Rund av 3,47 til nærmeste tidel");
    expect(writtenQuestion("en", "decimal-round", 470, 100)).toBe("Round 4.7 to the nearest whole number");
    expect(spokenQuestion("nb", "decimal-round", 470, 100)).toBe("Rund av 4,7 til nærmeste hele tall.");
    expect(spokenQuestion("en", "decimal-round", 347, 10)).toBe("Round 3.47 to the nearest tenth.");
    expect(answerInputMode("decimal-round")).toBe("decimal");
  });

  it("does not say that every answer has a decimal mark", () => {
    expect(answerHint("nb", "decimal-round")).toBe("Har svaret desimaler, skriver du dem etter et komma, slik: 40,25");
    expect(answerHint("en", "decimal-round")).toBe("If the answer has decimals, write them after a decimal point, like this: 40.25");
  });
});

describe("practice", () => {
  it("draws the line between the neighbours, and marks the answer only on the last step", async () => {
    const user = await practise(MEDIUM);
    expect(screen.getByTestId("prompt").textContent).toContain("Rund av 2,96 til nærmeste tidel");
    const { before, panel, steps } = await helpSteps(user);
    expect(before).toBe("Rund av 2,96 til nærmeste tidel");
    expect(steps.map((s) => s.numbers)).toEqual([
      ["2,9", "3,0", "2,96"],
      ["2,9", "3,0", "2,95", "2,96"],
      ["2,9", "3,0", "2,95", "2,96"],
    ]);
    expect(steps.map((s) => s.label.includes("ringen på 3,0"))).toEqual([false, false, true]);
    expect(steps[0]?.label).toBe("Tallinje fra 2,9 til 3,0. Prikken står på 2,96.");
    expect(steps[2]?.text).toContain("2,96 er større enn midten, så 2,96 ligger nærmest 3,0. 2,96 avrundet er 3,0.");
    // Six of the ten parts along, just past halfway, with the ring at the end.
    const x = (id: string, at: string) => Number(within(panel).getByTestId(id).getAttribute(at));
    expect((x("rounding-number", "cx") - x("rounding-half", "x1")) / (x("rounding-answer", "cx") - x("rounding-half", "x1"))).toBeCloseTo(0.2);
    expect((await answer(user, "3,0")).textContent).toContain("Riktig. 2,96 avrundet er 3,0.");
  });

  it("names the slips", async () => {
    const user = await practise(LARGE);
    for (const [text, feedback] of [
      ["7", "Ikke rund av i to steg. Se på hele tallet 6,48"],
      ["6,48", "Det er 6,48 uten avrunding."],
      ["6,5", "tidel eller helt tall?"],
      ["60", "kommaet står på feil plass"],
      ["8", "Ikke riktig ennå. Finn de to nærmeste tallene"],
    ] as const)
      expect((await answer(user, text)).textContent).toContain(feedback);
    expect((await answer(user, "6")).dataset.status).toBe("correct");
  });

  it("names the other neighbour", async () => {
    const user = await practise(MEDIUM);
    expect((await answer(user, "2,9")).textContent).toContain("2,9 er et av de to nærmeste, men ikke det som ligger nærmest 2,96.");
  });

  it("rounds up from halfway, in English", async () => {
    const user = await practise(SMALL, "en");
    expect((await answer(user, "86")).textContent).toContain("86.5 is exactly halfway between two numbers. Then we round up.");
    const { steps } = await helpSteps(user);
    expect(steps[2]?.numbers).toEqual(["86", "87", "86.5", "86.5"]);
    expect(steps[2]?.text).toContain("86.5 is exactly halfway. Then we round up, so 86.5 rounded is 87.");
  });
});

describe("the lesson", () => {
  it("steps through an authored question", async () => {
    const api = createFakeApi();
    const user = userEvent.setup();
    render(<StepVisual type="decimal-round" a={347} b={10} lang="nb" api={api} />);
    const next = await screen.findByTestId("step-visual-next");
    await user.click(next);
    await user.click(next);
    expect(screen.getByTestId("rounding-line").getAttribute("aria-label")).toContain("En pil går fra 3,47 til ringen på 3,5.");
    expect(api.calls).toContain("getVisualSteps decimal-round 347 10");
  });
});

describe("the self-check", () => {
  it("writes the question and the right answer in its summary", async () => {
    const skill = decimalSkill(LARGE);
    const check: CheckDto = {
      id: "numbers.rounding-decimals.check",
      version: 1,
      skill: skill.id,
      title: { nb: "Avrunding av desimaltall", en: "Rounding decimals" },
      scope: { nb: "Avrunding av desimaltall.", en: "Rounding decimals." },
      questions: [{ definition: LARGE, version: 1, seed: "1" }],
    };
    render(<App api={createFakeApi({ skills: [skill], checks: [check] })} initialPath={`/checks/${check.id}`} />);
    const user = userEvent.setup();
    await user.click(await screen.findByTestId("check-start"));
    await screen.findByTestId("independent-question");
    await user.type(screen.getByTestId("answer"), "7");
    await user.click(screen.getByTestId("check-save"));
    expect((await screen.findByTestId("check-correct-answer")).textContent).toBe("Riktig svar: 6");
    expect(screen.getByTestId("check-summary").textContent).toContain("Rund av 6,48 til nærmeste hele tall");
  });
});
