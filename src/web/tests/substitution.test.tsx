// specs/051: putting a number in an expression. Practice, the working line by line as help, the lesson's visual, and
// the self-check. The service supplies every value and judges every answer; the app writes them.
import {
  cleanup,
  render,
  screen,
  waitFor,
  within,
} from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { afterEach, describe, expect, it } from "vitest";
import type { CheckDto } from "../src/api/types";
import { App } from "../src/App";
import {
  answerLabel,
  spokenQuestion,
  writtenQuestion,
} from "../src/components/math/MathExpr";
import { StepVisual } from "../src/components/math/StepVisual";
import { createFakeApi } from "./fakeApi";
import { substitutionSkill } from "./substitutionFake";

afterEach(() => {
  cleanup();
  window.localStorage.clear();
  window.history.replaceState(null, "", "/");
});

const SMALL = "algebra.substitution.substitute-small"; // 3x + 2 when x = 4
const LARGE = "algebra.substitution.substitute-large"; // 9x + 40 when x = 10

async function practise(definition: string, lang?: "en") {
  if (lang) window.localStorage.setItem("mathkx.language.v1", lang);
  const skill = substitutionSkill(definition);
  render(
    <App
      api={createFakeApi({ skills: [skill] })}
      initialPath={`/practice/${skill.id}`}
    />,
  );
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

const lines = (root: HTMLElement) =>
  within(root)
    .queryAllByTestId("substitution-line")
    .map((l) => l.textContent);

describe("a question", () => {
  it("is said in words, written for My work, and answered as a number", () => {
    expect(spokenQuestion("nb", "substitution", 3, 2, 4)).toBe(
      "Hva er 3 ganger x pluss 2 når x er 4?",
    );
    expect(spokenQuestion("en", "substitution", 3, 2, 4)).toBe(
      "What is 3 times x plus 2 when x is 4?",
    );
    expect(writtenQuestion("nb", "substitution", 3, 2, 4)).toBe(
      "3x + 2 når x = 4",
    );
    expect(answerLabel("nb", "substitution")).toBe(answerLabel("nb", "two-step"));
  });
});

describe("practice", () => {
  it("writes the expression, then x swapped, then the product, and the value only on the last step", async () => {
    const user = await practise(SMALL);
    const prompt = screen.getByTestId("prompt");
    expect(prompt.textContent).toContain("3x+2=?");
    expect(prompt.textContent).toContain("når");
    expect((await answer(user, "34")).textContent).toContain(
      "3x betyr 3 · x, så gang dem.",
    );
    await user.click(screen.getByTestId("toggle-help"));
    const panel = await screen.findByTestId("help-panel");
    // Before the first step, only the question's own expression: x is not yet swapped.
    expect(lines(panel)).toEqual(["3x + 2"]);
    const seen: (string | null)[][] = [];
    const texts: string[] = [];
    for (let i = 0; i < 3; i++) {
      await user.click(within(panel).getByTestId("help-next"));
      const previous = texts.at(-1);
      await waitFor(() => {
        const text = within(panel).getByTestId("help-step-text").textContent;
        expect(text).toBeTruthy();
        expect(text).not.toBe(previous);
      });
      texts.push(within(panel).getByTestId("help-step-text").textContent ?? "");
      seen.push(lines(panel));
    }
    expect(seen).toEqual([
      ["3x + 2", "= 3 · 4 + 2"],
      ["3x + 2", "= 3 · 4 + 2", "= 12 + 2"],
      ["3x + 2", "= 3 · 4 + 2", "= 12 + 2", "= 14"],
    ]);
    expect(within(panel).getByTestId("substitution-value").tagName).toBe(
      "STRONG",
    );
    texts.slice(0, 2).forEach((t) => expect(t).not.toContain("14"));
    expect((await answer(user, "14")).dataset.status).toBe("correct");
  });

  it("names the three numbers added and the product without the constant", async () => {
    const user = await practise(SMALL);
    expect((await answer(user, "9")).textContent).toContain(
      "3x betyr 3 · x, ikke 3 + x.",
    );
    expect((await answer(user, "12")).textContent).toContain(
      "Husk å legge til 2 også.",
    );
    expect((await answer(user, "15")).textContent).toContain(
      "Bytt ut x med 4, gang med 3, og legg til 2.",
    );
  });

  it("names the numbers side by side, in English", async () => {
    const user = await practise(LARGE, "en");
    expect((await answer(user, "950")).textContent).toContain(
      "9x means 9 · x, so multiply them.",
    );
    expect((await answer(user, "130")).dataset.status).toBe("correct");
  });
});

describe("the lesson", () => {
  it("steps through an authored expression", async () => {
    const api = createFakeApi();
    const user = userEvent.setup();
    render(
      <StepVisual type="substitution" a={5} b={1} c={3} lang="nb" api={api} />,
    );
    const next = await screen.findByTestId("step-visual-next");
    for (let i = 0; i < 2; i++) await user.click(next);
    expect(lines(document.body)).toEqual([
      "5x + 1",
      "= 5 · 3 + 1",
      "= 15 + 1",
      "= 16",
    ]);
    expect(api.calls).toContain("getVisualSteps substitution 5 1 3");
  });
});

describe("the self-check", () => {
  it("writes the questions in its summary", async () => {
    const skill = substitutionSkill(SMALL);
    const check: CheckDto = {
      id: "algebra.substitution.check",
      version: 1,
      skill: skill.id,
      title: { nb: "Sette inn tall i uttrykk", en: "Putting numbers in expressions" },
      scope: { nb: "Sett inn.", en: "Substitute." },
      questions: [
        { definition: SMALL, version: 1, seed: "1" },
        { definition: LARGE, version: 1, seed: "1" },
      ],
    };
    render(
      <App
        api={createFakeApi({ skills: [skill], checks: [check] })}
        initialPath={`/checks/${check.id}`}
      />,
    );
    const user = userEvent.setup();
    await user.click(await screen.findByTestId("check-start"));
    await screen.findByTestId("independent-question");
    await user.type(screen.getByTestId("answer"), "14");
    await user.click(screen.getByTestId("check-save"));
    await waitFor(() =>
      expect(screen.getByTestId("prompt").textContent).toContain("9x+40"),
    );
    await user.type(screen.getByTestId("answer"), "130");
    await user.click(screen.getByTestId("check-save"));
    const summary = await screen.findByTestId("check-summary");
    expect(summary.textContent).toContain("3x + 2 når x = 4");
    expect(summary.textContent).toContain("9x + 40 når x = 10");
  });

  it("gives the value of a question answered wrongly", async () => {
    const skill = substitutionSkill(SMALL);
    const check: CheckDto = {
      id: "algebra.substitution.check",
      version: 1,
      skill: skill.id,
      title: { nb: "Sette inn tall i uttrykk", en: "Putting numbers in expressions" },
      scope: { nb: "Sett inn.", en: "Substitute." },
      questions: [{ definition: SMALL, version: 1, seed: "1" }],
    };
    render(
      <App
        api={createFakeApi({ skills: [skill], checks: [check] })}
        initialPath={`/checks/${check.id}`}
      />,
    );
    const user = userEvent.setup();
    await user.click(await screen.findByTestId("check-start"));
    await screen.findByTestId("independent-question");
    await user.type(screen.getByTestId("answer"), "34");
    await user.click(screen.getByTestId("check-save"));
    const summary = await screen.findByTestId("check-summary");
    await waitFor(() => expect(summary.textContent).toContain("14"));
  });
});
