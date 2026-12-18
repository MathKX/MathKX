// specs/021: multiplying and dividing negative numbers. Practice, the list of products and the table of signs as help,
// the lesson's visuals, and the self-check. The service supplies every row and sign and judges every answer; the app
// draws them.
import { cleanup, render, screen, waitFor, within } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { afterEach, describe, expect, it } from "vitest";
import type { CheckDto } from "../src/api/types";
import { App } from "../src/App";
import { answerInputMode, spokenQuestion, writtenQuestion } from "../src/components/math/MathExpr";
import { writtenText } from "../src/components/math/SignedFigures";
import { StepVisual } from "../src/components/math/StepVisual";
import { createFakeApi } from "./fakeApi";
import { signedSkill } from "./signedFake";

afterEach(() => {
  cleanup();
  window.localStorage.clear();
  window.history.replaceState(null, "", "/");
});

const TIMES = "numbers.integer-operations.times-a-negative"; // 3 · (−4)
const BOTH = "numbers.integer-operations.negative-times"; // −3 · (−4)
const DIVIDE = "numbers.integer-operations.divide-negatives"; // −12 : 3

async function practise(definition: string, lang?: "en") {
  if (lang) window.localStorage.setItem("mathkx.language.v1", lang);
  const skill = signedSkill(definition);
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

/** Opens visual help and returns what each step says, and what `look` sees in the panel then. */
async function helpSteps(user: ReturnType<typeof userEvent.setup>, look: (panel: HTMLElement) => unknown) {
  await user.click(screen.getByTestId("toggle-help"));
  const panel = await screen.findByTestId("help-panel");
  const steps: { text: string; seen: unknown }[] = [];
  for (let i = 0; i < 3; i++) {
    await user.click(within(panel).getByTestId("help-next"));
    const before = steps.at(-1)?.text;
    await waitFor(() => {
      const text = within(panel).getByTestId("help-step-text").textContent;
      expect(text).toBeTruthy();
      expect(text).not.toBe(before);
    });
    steps.push({ text: within(panel).getByTestId("help-step-text").textContent ?? "", seen: look(panel) });
  }
  return { panel, steps };
}

describe("a question in words", () => {
  it("reads a negative number as minus or negative, and writes it in brackets after an operator", () => {
    expect(spokenQuestion("nb", "signed-product", -3, -4)).toBe("minus 3 ganger minus 4. Hva blir det?");
    expect(spokenQuestion("en", "signed-quotient", -12, 3)).toBe("negative 12 divided by 3. What is it?");
    expect(writtenQuestion("nb", "signed-product", 3, -4)).toBe("3 × (−4)");
    expect(writtenQuestion("nb", "signed-quotient", 20, -4)).toBe("20 : (−4)");
    expect(writtenQuestion("en", "signed-quotient", -12, 3)).toBe("−12 ÷ 3");
    expect(answerInputMode("signed-product")).toBe("text"); // a phone's digit pad may have no minus sign
  });
});

describe("practice", () => {
  it("multiplies by a negative number, names the slips, and counts the pattern down to the answer", async () => {
    const user = await practise(TIMES);
    expect(screen.getByTestId("prompt").querySelector("math")?.textContent).toBe("3·(−4)=?");
    expect((await answer(user, "12")).textContent).toContain("Se på fortegnet.");
    expect((await answer(user, "-1")).textContent).toContain("−1 er 3 + (−4). Her skal du gange.");
    expect((await answer(user, "-8")).textContent).toContain("ett av tallene én gang for mye eller for lite");
    const rows = (panel: HTMLElement) => [...panel.querySelectorAll('[data-testid="pattern-row"]')].map((r) => writtenText(r));
    const asked = (panel: HTMLElement) => writtenText(panel.querySelector('[data-testid="pattern-asked"]'));
    const { steps } = await helpSteps(user, (panel) => [rows(panel), asked(panel)]);
    expect(steps.map((s) => s.seen)).toEqual([
      [["3 × 2 = 6", "3 × 1 = 3", "3 × 0 = 0"], "3 × (−4) = ?"],
      [["3 × 2 = 6", "3 × 1 = 3", "3 × 0 = 0", "3 × (−1) = −3", "3 × (−2) = −6", "3 × (−3) = −9"], "3 × (−4) = ?"],
      [["3 × 2 = 6", "3 × 1 = 3", "3 × 0 = 0", "3 × (−1) = −3", "3 × (−2) = −6", "3 × (−3) = −9"], "3 × (−4) = −12"],
    ]);
    expect(steps[1]?.text).toContain("For hver linje blir svaret 3 mindre.");
    expect(steps.slice(0, 2).every((s) => !s.text.includes("−12"))).toBe(true);
    expect((await answer(user, "−12")).dataset.status).toBe("correct");
  });

  it("finds that a negative times a negative is positive, as the answers grow past 0", async () => {
    const user = await practise(BOTH);
    const { steps } = await helpSteps(user, (panel) => writtenText(panel.querySelector('[data-testid="pattern-asked"]')));
    expect(steps.map((s) => s.seen)).toEqual(["−3 × (−4) = ?", "−3 × (−4) = ?", "−3 × (−4) = 12"]);
    expect(steps[0]?.text).toContain("la det første tallet bli 1 mindre");
    expect(steps[1]?.text).toContain("For hver linje blir svaret 4 større.");
    expect((await answer(user, "-12")).textContent).toContain("Se på fortegnet.");
    expect((await answer(user, "12")).dataset.status).toBe("correct");
  });

  it("divides by marking the sign the answer must have in a table of signs, in English with ÷", async () => {
    const user = await practise(DIVIDE, "en");
    expect(screen.getByTestId("prompt").querySelector("math")?.textContent).toBe("−12÷3=?");
    expect((await answer(user, "-36")).textContent).toContain("−36 is −12 × 3.");
    expect((await answer(user, "3")).textContent).toContain("3 is the number you divide by.");
    const look = (panel: HTMLElement) => [
      panel.querySelector('[data-testid="sign-answer"]')?.textContent ?? null,
      panel.querySelector('[data-testid="sign-marked"]')?.textContent ?? null,
      writtenText(panel.querySelector('[data-testid="sign-equation"]')),
    ];
    const { panel, steps } = await helpSteps(user, look);
    expect(steps.map((s) => s.seen)).toEqual([
      [null, null, "? × 3 = −12"],
      ["negative ◆ (the answer)", "− negative ◆ (the sign of −12)", "? × 3 = −12"],
      ["negative ◆ (the answer)", "− negative ◆ (the sign of −12)", "−4 × 3 = −12"],
    ]);
    expect(steps[1]?.text).toContain("different signs. So the number must be negative.");
    expect(panel.querySelector('[data-testid="sign-equation"]')?.textContent).toContain("negative 4 times 3 is negative 12");
    expect(within(panel).getByRole("table").querySelector("caption")?.textContent).toContain("The sign of a product");
    expect((await answer(user, "–4")).dataset.status).toBe("correct");
  });

  it("shows the question itself before the first help step", async () => {
    const user = await practise(DIVIDE);
    await user.click(screen.getByTestId("toggle-help"));
    const panel = await screen.findByTestId("help-panel");
    expect(panel.querySelector('[data-testid="signed-question"]')?.textContent).toBe("−12:3=?");
    expect(within(panel).queryByTestId("sign-rule")).toBeNull();
  });
});

describe("the lesson", () => {
  it("steps through an authored pattern of products", async () => {
    const api = createFakeApi();
    const user = userEvent.setup();
    render(<StepVisual type="signed-product" a={-2} b={-3} lang="nb" api={api} />);
    const next = await screen.findByTestId("step-visual-next");
    expect(screen.getAllByTestId("pattern-row").map((r) => writtenText(r))).toEqual(["2 × (−3) = −6", "1 × (−3) = −3", "0 × (−3) = 0"]);
    await user.click(next);
    expect(writtenText(screen.getAllByTestId("pattern-row").at(-1))).toBe("−1 × (−3) = 3");
    expect(writtenText(screen.getByTestId("pattern-asked"))).toBe("−2 × (−3) = ?");
    // A speech engine may skip a minus sign, so each row also says its numbers in words.
    expect(screen.getByTestId("pattern-asked").textContent).toContain("minus 2 ganger minus 3 er ukjent");
    expect(screen.getAllByTestId("pattern-row").at(-1)?.textContent).toContain("minus 1 ganger minus 3 er 3");
    expect(api.calls).toContain("getVisualSteps signed-product -2 -3");
  });
});

describe("the self-check", () => {
  it("writes the questions with their negative numbers", async () => {
    const skill = signedSkill(TIMES);
    const check: CheckDto = {
      id: "numbers.integer-operations.check",
      version: 1,
      skill: skill.id,
      title: { nb: "Negative tall", en: "Negative numbers" },
      scope: { nb: "Negative tall.", en: "Negative numbers." },
      questions: [
        { definition: TIMES, version: 1, seed: "1" },
        { definition: DIVIDE, version: 1, seed: "1" },
      ],
    };
    render(<App api={createFakeApi({ skills: [skill], checks: [check] })} initialPath={`/checks/${check.id}`} />);
    const user = userEvent.setup();
    await user.click(await screen.findByTestId("check-start"));
    await screen.findByTestId("independent-question");
    await user.type(screen.getByTestId("answer"), "-12");
    await user.click(screen.getByTestId("check-save"));
    await waitFor(() => expect(screen.getByTestId("prompt").dataset.form).toBe("signed-quotient"));
    await user.type(screen.getByTestId("answer"), "-4");
    await user.click(screen.getByTestId("check-save"));
    const summary = await screen.findByTestId("check-summary");
    expect(summary.textContent).toContain("3 × (−4)");
    expect(summary.textContent).toContain("−12 : 3");
  });
});
