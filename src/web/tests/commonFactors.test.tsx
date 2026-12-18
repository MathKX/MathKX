// specs/025: common factors and multiples. Practice, the lists as help, the lesson's visual, and the self-check. The
// service supplies every value and judges every answer; the app writes them.
import { cleanup, render, screen, waitFor, within } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { afterEach, describe, expect, it } from "vitest";
import type { CheckDto } from "../src/api/types";
import { App } from "../src/App";
import { accessibleQuestion, spokenQuestion, writtenQuestion } from "../src/components/math/MathExpr";
import { StepVisual } from "../src/components/math/StepVisual";
import { commonSkill } from "./commonFake";
import { createFakeApi } from "./fakeApi";

afterEach(() => {
  cleanup();
  window.localStorage.clear();
  window.history.replaceState(null, "", "/");
});

const FACTOR = "numbers.factors-and-multiples.common-factor"; // 12 and 18
const MULTIPLE = "numbers.factors-and-multiples.common-multiple"; // 4 and 6

async function practise(definition: string, lang?: "en") {
  if (lang) window.localStorage.setItem("mathkx.language.v1", lang);
  const skill = commonSkill(definition);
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

/** The lists on screen: whose they are, their numbers, and which are marked. */
const lists = (panel: HTMLElement) =>
  within(panel)
    .queryAllByTestId("common-list")
    .map((list) => ({
      of: Number(list.dataset.of),
      numbers: [...list.querySelectorAll("li")].map((li) => Number(li.firstChild?.textContent)),
      both: within(list)
        .queryAllByTestId("common-both")
        .map((li) => Number(li.firstChild?.textContent)),
      answer: within(list)
        .queryAllByTestId("common-answer")
        .map((li) => li.textContent),
    }));

async function helpSteps(user: ReturnType<typeof userEvent.setup>) {
  await user.click(screen.getByTestId("toggle-help"));
  const panel = await screen.findByTestId("help-panel");
  const before = within(panel).queryByTestId("common-question")?.textContent;
  const steps: { text: string; lists: ReturnType<typeof lists> }[] = [];
  for (let i = 0; i < 3; i++) {
    await user.click(within(panel).getByTestId("help-next"));
    const previous = steps.at(-1)?.text;
    await waitFor(() => {
      const text = within(panel).getByTestId("help-step-text").textContent;
      expect(text).toBeTruthy();
      expect(text).not.toBe(previous);
    });
    steps.push({ text: within(panel).getByTestId("help-step-text").textContent ?? "", lists: lists(panel) });
  }
  return { before, steps };
}

describe("a question", () => {
  it("is written and read in words", () => {
    expect(writtenQuestion("nb", "common-factor", 12, 18)).toBe("Største felles faktor av 12 og 18");
    expect(writtenQuestion("en", "common-multiple", 4, 6)).toBe("The least common multiple of 4 and 6");
    expect(spokenQuestion("nb", "common-multiple", 4, 6)).toBe("Hva er minste felles multiplum av 4 og 6?");
    expect(accessibleQuestion("en", "common-factor", 12, 18)).toBe("The greatest common factor of 12 and 18");
  });
});

describe("practice", () => {
  it("names a common factor that is not the greatest, and lists both before the answer", async () => {
    const user = await practise(FACTOR);
    expect(screen.getByTestId("prompt").textContent).toContain("Største felles faktor av 12 og 18");
    expect((await answer(user, "3")).textContent).toContain("større felles faktor");
    expect((await answer(user, "36")).textContent).toContain("minste felles multiplum");
    const { before, steps } = await helpSteps(user);
    expect(before).toBe("Største felles faktor av 12 og 18"); // the question, before the first step
    expect(steps[0]?.lists).toEqual([{ of: 12, numbers: [1, 2, 3, 4, 6, 12], both: [], answer: [] }]);
    expect(steps[1]?.lists.map((l) => l.numbers)).toEqual([
      [1, 2, 3, 4, 6, 12],
      [1, 2, 3, 6, 9, 18],
    ]);
    expect(steps[1]?.lists.flatMap((l) => l.answer)).toEqual([]);
    expect(steps[1]?.text).not.toContain("6,");
    expect(steps[2]?.lists[0]?.both).toEqual([1, 2, 3]);
    expect(steps[2]?.lists[0]?.answer).toEqual(["6, den største i begge listene"]); // what a screen reader hears
    expect((await answer(user, "6")).dataset.status).toBe("correct");
  });

  it("names the product as a common multiple that is not the least, in English", async () => {
    const user = await practise(MULTIPLE, "en");
    expect((await answer(user, "24")).textContent).toContain("not the least");
    const { steps } = await helpSteps(user);
    expect(steps[0]?.text).toContain("multiples of 4");
    expect(steps[2]?.lists.map((l) => l.numbers)).toEqual([
      [4, 8, 12, 16, 20, 24],
      [6, 12, 18, 24],
    ]);
    expect(steps[2]?.lists[1]?.both).toEqual([24]);
    expect(steps[2]?.text).toContain("least common multiple of 4 and 6 is 12");
  });
});

describe("the lesson", () => {
  it("steps through an authored question", async () => {
    const api = createFakeApi();
    const user = userEvent.setup();
    render(<StepVisual type="common-multiple" a={4} b={6} lang="nb" api={api} />);
    const next = await screen.findByTestId("step-visual-next");
    expect(screen.getAllByTestId("common-list")).toHaveLength(1); // a lesson's visual opens on its first step
    await user.click(next);
    expect(screen.getAllByTestId("common-list")).toHaveLength(2);
    expect(api.calls).toContain("getVisualSteps common-multiple 4 6");
  });
});

describe("the self-check", () => {
  it("writes the questions in its summary", async () => {
    const skill = commonSkill(FACTOR);
    const check: CheckDto = {
      id: "numbers.factors-and-multiples.check",
      version: 1,
      skill: skill.id,
      title: { nb: "Felles faktorer og multipler", en: "Common factors and multiples" },
      scope: { nb: "Felles faktorer og multipler.", en: "Common factors and multiples." },
      questions: [
        { definition: FACTOR, version: 1, seed: "1" },
        { definition: MULTIPLE, version: 1, seed: "1" },
      ],
    };
    render(<App api={createFakeApi({ skills: [skill], checks: [check] })} initialPath={`/checks/${check.id}`} />);
    const user = userEvent.setup();
    await user.click(await screen.findByTestId("check-start"));
    await screen.findByTestId("independent-question");
    await user.type(screen.getByTestId("answer"), "6");
    await user.click(screen.getByTestId("check-save"));
    await waitFor(() => expect(screen.getByTestId("prompt").textContent).toContain("Minste felles multiplum av 4 og 6"));
    await user.type(screen.getByTestId("answer"), "24");
    await user.click(screen.getByTestId("check-save"));
    const summary = await screen.findByTestId("check-summary");
    expect(summary.textContent).toContain("Største felles faktor av 12 og 18");
    expect(summary.textContent).toContain("Minste felles multiplum av 4 og 6");
  });
});
