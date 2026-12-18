// specs/024: the order of operations. Practice, the working as help, the lesson's visual, and the self-check. The service
// supplies every value and judges every answer; the app writes them.
import { cleanup, render, screen, waitFor, within } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { afterEach, describe, expect, it } from "vitest";
import type { CheckDto } from "../src/api/types";
import { App } from "../src/App";
import { orderText, spokenOrder } from "../src/components/math/OrderSteps";
import { accessibleQuestion, spokenQuestion, writtenQuestion } from "../src/components/math/MathExpr";
import { StepVisual } from "../src/components/math/StepVisual";
import { createFakeApi } from "./fakeApi";
import { orderSkill } from "./orderFake";

afterEach(() => {
  cleanup();
  window.localStorage.clear();
  window.history.replaceState(null, "", "/");
});

const PLUS = "numbers.order-of-operations.plus-times"; // 3 + 4 · 2
const MINUS = "numbers.order-of-operations.minus-times"; // 20 − 4 · 3
const BRACKETS = "numbers.order-of-operations.brackets-times"; // (3 + 4) · 2

async function practise(definition: string, lang?: "en") {
  if (lang) window.localStorage.setItem("mathkx.language.v1", lang);
  const skill = orderSkill(definition);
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

/** The lines of the working: what the eye sees of each, and what a screen reader hears. */
const lines = (panel: HTMLElement) =>
  within(panel)
    .getAllByTestId("order-line")
    .map((line) => ({ seen: within(line).getByTestId("written").textContent, heard: line.querySelector(".mkx-visually-hidden")?.textContent }));

async function helpSteps(user: ReturnType<typeof userEvent.setup>) {
  await user.click(screen.getByTestId("toggle-help"));
  const panel = await screen.findByTestId("help-panel");
  const before = lines(panel);
  const steps: { text: string; lines: ReturnType<typeof lines>; marked: number }[] = [];
  for (let i = 0; i < 2; i++) {
    await user.click(within(panel).getByTestId("help-next"));
    const previous = steps.at(-1)?.text;
    await waitFor(() => {
      const text = within(panel).getByTestId("help-step-text").textContent;
      expect(text).toBeTruthy();
      expect(text).not.toBe(previous);
    });
    steps.push({
      text: within(panel).getByTestId("help-step-text").textContent ?? "",
      lines: lines(panel),
      marked: within(panel).queryAllByTestId("order-first").length,
    });
  }
  return { before, steps };
}

describe("a question", () => {
  it("is written and read as mathematics writes it, with the brackets said", () => {
    expect([orderText("plus-times", 3, 4, 2), orderText("minus-times", 20, 4, 3), orderText("brackets-times", 3, 4, 2)]).toEqual([
      "3 + 4 · 2",
      "20 − 4 · 3",
      "(3 + 4) · 2",
    ]);
    expect(spokenOrder("nb", "brackets-times", 3, 4, 2)).toBe("parentes 3 pluss 4 parentes slutt, ganger 2");
    expect(spokenQuestion("en", "plus-times", 3, 4, 2)).toBe("3 plus 4 times 2. What does it come to?");
    expect(writtenQuestion("nb", "minus-times", 20, 4, 3)).toBe("20 − 4 · 3");
    expect(accessibleQuestion("en", "brackets-times", 3, 4, 2)).toBe("open bracket 3 plus 4 close bracket, times 2"); // My work's link (PR 105 review)
    expect(accessibleQuestion("en", "times", 3, 4)).toBe(writtenQuestion("en", "times", 3, 4));
  });
});

describe("practice", () => {
  it("names working left to right, and gives the answer on the second step only", async () => {
    const user = await practise(PLUS);
    expect(screen.getByTestId("prompt").querySelector("math")?.textContent).toBe("3+4·2=?");
    expect((await answer(user, "14")).textContent).toContain("fra venstre mot høyre");
    const { before, steps } = await helpSteps(user);
    expect(before.map((l) => l.seen)).toEqual(["3+4·2"]); // the question, before the first step
    expect(steps[0]?.lines).toEqual([
      { seen: "3+4·2", heard: "3 pluss 4 ganger 2" },
      { seen: "=3+8", heard: "er lik 3 pluss 8" },
    ]);
    expect(steps[0]?.marked).toBe(1);
    expect(steps[0]?.text).not.toContain("11");
    expect(steps[1]?.lines.at(-1)).toEqual({ seen: "=11", heard: "er lik 11" });
    expect((await answer(user, "11")).dataset.status).toBe("correct");
  });

  it("works the brackets first, and names leaving them out", async () => {
    const user = await practise(BRACKETS);
    expect((await answer(user, "11")).textContent).toContain("parentes");
    const { steps } = await helpSteps(user);
    expect(steps[1]?.lines.map((l) => l.seen)).toEqual(["(3+4)·2", "=7·2", "=14"]);
  });

  it("multiplies before subtracting, in English", async () => {
    const user = await practise(MINUS, "en");
    expect((await answer(user, "48")).textContent).toContain("left to right");
    const { steps } = await helpSteps(user);
    expect(steps[0]?.text).toContain("4 · 3 = 12");
    expect(steps[1]?.lines.map((l) => l.heard)).toEqual(["20 minus 4 times 3", "equals 20 minus 12", "equals 8"]);
  });
});

describe("the lesson", () => {
  it("steps through an authored question", async () => {
    const api = createFakeApi();
    const user = userEvent.setup();
    render(<StepVisual type="brackets-times" a={3} b={4} c={2} lang="nb" api={api} />);
    const next = await screen.findByTestId("step-visual-next");
    expect(screen.getAllByTestId("order-line")).toHaveLength(2); // a lesson's visual opens on its first step
    await user.click(next);
    expect(screen.getAllByTestId("order-line")).toHaveLength(3);
    expect(api.calls).toContain("getVisualSteps brackets-times 3 4 2");
  });
});

describe("the self-check", () => {
  it("writes the questions in its summary", async () => {
    const skill = orderSkill(PLUS);
    const check: CheckDto = {
      id: "numbers.order-of-operations.check",
      version: 1,
      skill: skill.id,
      title: { nb: "Regnerekkefølge", en: "Order of operations" },
      scope: { nb: "Regnerekkefølge.", en: "Order of operations." },
      questions: [
        { definition: PLUS, version: 1, seed: "1" },
        { definition: BRACKETS, version: 1, seed: "1" },
      ],
    };
    render(<App api={createFakeApi({ skills: [skill], checks: [check] })} initialPath={`/checks/${check.id}`} />);
    const user = userEvent.setup();
    await user.click(await screen.findByTestId("check-start"));
    await screen.findByTestId("independent-question");
    await user.type(screen.getByTestId("answer"), "11");
    await user.click(screen.getByTestId("check-save"));
    await waitFor(() => expect(screen.getByTestId("prompt").querySelector("math")?.textContent).toBe("(3+4)·2=?"));
    await user.type(screen.getByTestId("answer"), "14");
    await user.click(screen.getByTestId("check-save"));
    const summary = await screen.findByTestId("check-summary");
    expect(summary.textContent).toContain("3 + 4 · 2");
    expect(summary.textContent).toContain("(3 + 4) · 2");
    // A screen reader hears the brackets in the summary too (PR 105 review).
    const heard = within(summary)
      .getAllByTestId("check-expression")
      .map((e) => e.querySelector(".mkx-visually-hidden")?.textContent);
    expect(heard).toContain("parentes 3 pluss 4 parentes slutt, ganger 2");
  });
});
