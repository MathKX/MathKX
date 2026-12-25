// specs/100: multiplying two two-digit numbers. Practice, the rectangle split in four as help, the lesson's visual, and the self-check.
// The service supplies every number and judges every answer.
import { cleanup, render, screen, within } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { afterEach, describe, expect, it } from "vitest";
import { answerLabel, spokenQuestion, writtenQuestion } from "../src/components/math/MathExpr";
import { LongProductStep } from "../src/components/math/LongProduct";
import { StepVisual } from "../src/components/math/StepVisual";
import { createFakeApi } from "./fakeApi";
import { longProduct } from "./longProductFake";
import { answer, helpSteps, practise, takeCheck, working } from "./topicPage";

afterEach(() => {
  cleanup();
  window.localStorage.clear();
  window.history.replaceState(null, "", "/");
});

const read = (panel: HTMLElement) => ({
  inside: within(panel).queryAllByTestId("grid-part").map((n) => n.textContent),
  label: within(panel).getByRole("img").getAttribute("aria-label"),
  working: working(panel),
});

describe("a question", () => {
  it("is written as a product, and said in words", () => {
    expect(writtenQuestion("nb", "long-product", 23, 14)).toBe("23 × 14");
    expect(spokenQuestion("nb", "long-product", 23, 14)).toBe(spokenQuestion("nb", "times", 23, 14));
    expect(answerLabel("nb", "long-product")).toBe("Svar");
  });
});

describe("practice", () => {
  it("fills in two parts at a time, and gives the answer on the last step only", async () => {
    const user = await practise(longProduct, "long-product-small");
    const steps = await helpSteps(user, 4, read);
    const split = "Rektangel delt i fire. Lengden er delt i 20 og 3, og høyden i 10 og 4.";
    const tens = `${split} Delen med lengde 20 og høyde 10 er 200. Delen med lengde 3 og høyde 10 er 30.`;
    const ones = `${tens} Delen med lengde 20 og høyde 4 er 80. Delen med lengde 3 og høyde 4 er 12.`;
    const lines = ["20 · 10 = 200", "3 · 10 = 30", "20 · 4 = 80", "3 · 4 = 12"];
    expect(steps.map(({ all: _, ...step }) => step)).toEqual([
      { inside: [], label: split, working: [] },
      { inside: ["200", "30"], label: tens, working: lines.slice(0, 2) },
      { inside: ["200", "30", "80", "12"], label: ones, working: lines },
      { inside: ["200", "30", "80", "12"], label: ones, working: [...lines, "200 + 30 + 80 + 12 = 322"] },
    ]);
    steps.slice(0, 3).forEach((step) => expect(step.all).not.toContain("322"));
    expect((await answer(user, "322")).textContent).toContain("Riktig!");
  });

  it("works in English", async () => {
    const user = await practise(longProduct, "long-product-large", "en");
    const steps = await helpSteps(user, 4, read);
    expect(steps[0]?.all).toContain("Split 58 into 50 and 8, and 42 into 40 and 2.");
    expect(steps[3]?.working.at(-1)).toBe("2000 + 320 + 100 + 16 = 2436");
    expect((await answer(user, "2 436")).dataset.status).toBe("correct");
  });

  it("names the slips", async () => {
    const user = await practise(longProduct, "long-product-small");
    for (const [text, feedback] of [
      ["37", "Du har lagt sammen."],
      ["212", "Du har ganget tierne med tierne og enerne med enerne."],
      ["115", "Du har ganget 23 med hvert siffer i 14 for seg."],
      ["230", "Del begge tallene i tiere og enere."],
      ["142", "Se på nullene"],
      ["422", "Se om du har lagt sammen de fire delene riktig."],
      ["300", "Del begge tallene i tiere og enere"],
    ] as const)
      expect((await answer(user, text)).textContent).toContain(feedback);
  });
});

describe("the lesson and the self-check", () => {
  it("shows the rectangle in one piece until the first step splits it", () => {
    render(<LongProductStep a={23} b={14} state={{}} lang="nb" />);
    expect(screen.getByRole("img", { name: "Rektangel med lengde 23 og høyde 14." }).textContent).toBe("2314");
    expect(screen.queryByTestId("grid-part")).toBeNull();
  });

  it("steps through an authored product", async () => {
    const api = createFakeApi();
    const user = userEvent.setup();
    render(<StepVisual type="long-product" a={46} b={38} lang="nb" api={api} />);
    const next = await screen.findByTestId("step-visual-next");
    for (let i = 0; i < 3; i++) await user.click(next);
    expect(read(document.body).working.at(-1)).toBe("1200 + 180 + 320 + 48 = 1748");
    expect(api.calls).toContain("getVisualSteps long-product 46 38");
  });

  it("writes the question and the answer in the summary", async () => {
    const summary = await takeCheck(longProduct, "long-product-medium", "624");
    expect(summary.textContent).toContain("24 × 36");
    expect(screen.getByTestId("check-correct-answer").textContent).toContain("864");
  });
});
