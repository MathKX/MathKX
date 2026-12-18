// specs/026: rounding. Practice, the number line as help, the lesson's visual, and the self-check. The service supplies
// every value and judges every answer; the app draws them.
import { cleanup, render, screen, waitFor, within } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { afterEach, describe, expect, it } from "vitest";
import type { CheckDto } from "../src/api/types";
import { App } from "../src/App";
import { accessibleQuestion, spokenQuestion, writtenQuestion } from "../src/components/math/MathExpr";
import { StepVisual } from "../src/components/math/StepVisual";
import { createFakeApi } from "./fakeApi";
import { roundingSkill } from "./roundingFake";

afterEach(() => {
  cleanup();
  window.localStorage.clear();
  window.history.replaceState(null, "", "/");
});

const TEN = "numbers.rounding.round-to-ten"; // 347 to the nearest ten
const HUNDRED = "numbers.rounding.round-to-hundred"; // 349 to the nearest hundred
const HALF = "numbers.rounding.round-to-ten-small"; // 65 to the nearest ten

async function practise(definition: string, lang?: "en") {
  if (lang) window.localStorage.setItem("mathkx.language.v1", lang);
  const skill = roundingSkill(definition);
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

/** What the line shows: its ends, whether halfway and the answer are drawn, and what a screen reader hears. */
const line = (panel: HTMLElement) => {
  const svg = within(panel).queryByTestId("rounding-line");
  return svg
    ? {
        ends: [Number(svg.dataset.lower), Number(svg.dataset.upper)],
        half: within(panel).queryByTestId("rounding-half") !== null,
        answer: within(panel).queryByTestId("rounding-answer") !== null,
        label: svg.getAttribute("aria-label") ?? "",
      }
    : undefined;
};

async function helpSteps(user: ReturnType<typeof userEvent.setup>) {
  await user.click(screen.getByTestId("toggle-help"));
  const panel = await screen.findByTestId("help-panel");
  const before = within(panel).queryByTestId("rounding-question")?.textContent;
  const steps: { text: string; line: ReturnType<typeof line> }[] = [];
  for (let i = 0; i < 3; i++) {
    await user.click(within(panel).getByTestId("help-next"));
    const previous = steps.at(-1)?.text;
    await waitFor(() => {
      const text = within(panel).getByTestId("help-step-text").textContent;
      expect(text).toBeTruthy();
      expect(text).not.toBe(previous);
    });
    steps.push({ text: within(panel).getByTestId("help-step-text").textContent ?? "", line: line(panel) });
  }
  return { before, steps };
}

describe("a question", () => {
  it("is written and read in words, with the place as a word", () => {
    expect(writtenQuestion("nb", "round", 347, 10)).toBe("Rund av 347 til nærmeste tier");
    expect(writtenQuestion("en", "round", 349, 100)).toBe("Round 349 to the nearest hundred");
    expect(spokenQuestion("nb", "round", 349, 100)).toBe("Rund av 349 til nærmeste hundrer.");
    expect(accessibleQuestion("en", "round", 347, 10)).toBe("Round 347 to the nearest ten");
  });
});

describe("practice", () => {
  it("names the other neighbour, and draws the line before the answer", async () => {
    const user = await practise(TEN);
    expect(screen.getByTestId("prompt").textContent).toContain("Rund av 347 til nærmeste tier");
    expect((await answer(user, "340")).textContent).toContain("ikke den som ligger nærmest 347");
    expect((await answer(user, "300")).textContent).toContain("en annen plass");
    const { before, steps } = await helpSteps(user);
    expect(before).toBe("Rund av 347 til nærmeste tier"); // the question, before the first step
    expect(steps.map((s) => s.line)).toEqual([
      { ends: [340, 350], half: false, answer: false, label: "Tallinje fra 340 til 350. Prikken står på 347." },
      { ends: [340, 350], half: true, answer: false, label: "Tallinje fra 340 til 350. Prikken står på 347. Midten, 345, er merket med en lang strek." },
      {
        ends: [340, 350],
        half: true,
        answer: true,
        label: "Tallinje fra 340 til 350. Prikken står på 347. Midten, 345, er merket med en lang strek. En pil går fra 347 til ringen på 350.",
      },
    ]);
    expect(steps[2]?.text).toContain("347 er større enn midten, så 347 ligger nærmest 350. 347 avrundet er 350.");
    expect((await answer(user, "350")).dataset.status).toBe("correct");
  });

  it("names rounding in two steps, in English", async () => {
    const user = await practise(HUNDRED, "en");
    expect((await answer(user, "400")).textContent).toContain("Do not round in two steps");
    const { steps } = await helpSteps(user);
    expect(steps[0]?.line?.ends).toEqual([300, 400]);
    expect(steps[2]?.text).toContain("349 is less than halfway, so 349 is nearest to 300. 349 rounded is 300.");
  });

  it("rounds up from halfway", async () => {
    const user = await practise(HALF);
    expect((await answer(user, "60")).textContent).toContain("Da runder vi opp");
    const { steps } = await helpSteps(user);
    expect(steps[2]?.text).toContain("65 ligger akkurat på midten. Da runder vi opp, så 65 avrundet er 70.");
  });
});

describe("the lesson", () => {
  it("steps through an authored question", async () => {
    const api = createFakeApi();
    const user = userEvent.setup();
    render(<StepVisual type="round" a={347} b={100} lang="nb" api={api} />);
    const next = await screen.findByTestId("step-visual-next");
    expect(screen.getByTestId("rounding-line").dataset.lower).toBe("300"); // a lesson's visual opens on its first step
    expect(screen.queryByTestId("rounding-answer")).toBeNull();
    await user.click(next);
    expect(screen.getByTestId("rounding-half")).toBeTruthy();
    expect(api.calls).toContain("getVisualSteps round 347 100");
  });
});

describe("the self-check", () => {
  it("writes the questions in its summary", async () => {
    const skill = roundingSkill(TEN);
    const check: CheckDto = {
      id: "numbers.rounding.check",
      version: 1,
      skill: skill.id,
      title: { nb: "Avrunding", en: "Rounding" },
      scope: { nb: "Avrunding.", en: "Rounding." },
      questions: [
        { definition: TEN, version: 1, seed: "1" },
        { definition: HUNDRED, version: 1, seed: "1" },
      ],
    };
    render(<App api={createFakeApi({ skills: [skill], checks: [check] })} initialPath={`/checks/${check.id}`} />);
    const user = userEvent.setup();
    await user.click(await screen.findByTestId("check-start"));
    await screen.findByTestId("independent-question");
    await user.type(screen.getByTestId("answer"), "350");
    await user.click(screen.getByTestId("check-save"));
    await waitFor(() => expect(screen.getByTestId("prompt").textContent).toContain("Rund av 349 til nærmeste hundrer"));
    await user.type(screen.getByTestId("answer"), "400");
    await user.click(screen.getByTestId("check-save"));
    const summary = await screen.findByTestId("check-summary");
    expect(summary.textContent).toContain("Rund av 347 til nærmeste tier");
    expect(summary.textContent).toContain("Rund av 349 til nærmeste hundrer");
  });
});
