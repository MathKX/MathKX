// specs/096: multiplying two-digit numbers. Practice, the split rectangle as help, the lesson's visual, and the self-check. The
// service supplies every number and judges every answer.
import { cleanup, render, screen, within } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { afterEach, describe, expect, it } from "vitest";
import { answerLabel, spokenQuestion, writtenQuestion } from "../src/components/math/MathExpr";
import { StepVisual } from "../src/components/math/StepVisual";
import { createFakeApi } from "./fakeApi";
import { twoDigitProduct } from "./twoDigitProductFake";
import { answer, helpSteps, practise, takeCheck, working } from "./topicPage";

afterEach(() => {
  cleanup();
  window.localStorage.clear();
  window.history.replaceState(null, "", "/");
});

const read = (panel: HTMLElement) => ({
  parts: within(panel).queryAllByTestId("split-part").map((n) => n.textContent),
  label: within(panel).getByRole("img").getAttribute("aria-label"),
  working: working(panel),
});

describe("a question", () => {
  it("is written as a product, and said in words", () => {
    expect(writtenQuestion("nb", "two-digit-product", 23, 4)).toBe("23 × 4");
    expect(spokenQuestion("nb", "two-digit-product", 23, 4)).toBe("23 ganger 4. Hva blir det?");
    expect(answerLabel("nb", "two-digit-product")).toBe("Svar");
  });
});

describe("practice", () => {
  it("fills in the parts one by one, and gives the answer on the last step only", async () => {
    const user = await practise(twoDigitProduct, "two-digit-product-medium");
    const steps = await helpSteps(user, 3, read);
    const split = "Rektangel med høyde 4. Lengden er delt i 20 og 3.";
    expect(steps.map(({ all: _, ...step }) => step)).toEqual([
      { parts: ["80"], label: `${split} Delen med lengde 20 er 80.`, working: ["20 · 4 = 80"] },
      { parts: ["80", "12"], label: `${split} Delen med lengde 20 er 80. Delen med lengde 3 er 12.`, working: ["20 · 4 = 80", "3 · 4 = 12"] },
      { parts: ["80", "12"], label: `${split} Delen med lengde 20 er 80. Delen med lengde 3 er 12.`, working: ["20 · 4 = 80", "3 · 4 = 12", "80 + 12 = 92"] },
    ]);
    expect((await answer(user, "92")).textContent).toContain("Riktig!");
  });

  it("goes above 100, in English", async () => {
    const user = await practise(twoDigitProduct, "two-digit-product-large", "en");
    const steps = await helpSteps(user, 3, read);
    expect(steps[2]?.working).toEqual(["60 · 8 = 480", "7 · 8 = 56", "480 + 56 = 536"]);
    expect(steps[2]?.label).toBe("Rectangle 8 high. Its length is split into 60 and 7. The part 60 long is 480. The part 7 long is 56.");
    expect((await answer(user, "536")).dataset.status).toBe("correct");
  });

  it.each([
    ["two-digit-product-medium", [["27", "Du har lagt sammen."], ["82", "Husk tierne du får når du ganger enerne."], ["812", "ved siden av hverandre"], ["83", "Gang både tierne og enerne med 4"], ["69", "Du har tatt med 23 én gang for mye eller for lite."], ["500", "Gang tierne med 4 først"]]],
    ["two-digit-product-small", [["408", "Gang tierne med 4 først"], ["42", "Du har ikke fått med alt."]]],
  ] as const)("names the slips in %s", async (family, slips) => {
    const user = await practise(twoDigitProduct, family);
    for (const [text, feedback] of slips) expect((await answer(user, text)).textContent).toContain(feedback);
  });
});

describe("the lesson and the self-check", () => {
  it("steps through an authored product", async () => {
    const api = createFakeApi();
    const user = userEvent.setup();
    render(<StepVisual type="two-digit-product" a={48} b={3} lang="nb" api={api} />);
    const next = await screen.findByTestId("step-visual-next");
    for (let i = 0; i < 2; i++) await user.click(next);
    expect(working(document.body)).toEqual(["40 · 3 = 120", "8 · 3 = 24", "120 + 24 = 144"]);
    expect(api.calls).toContain("getVisualSteps two-digit-product 48 3");
  });

  it("writes the question and the answer in the summary", async () => {
    const summary = await takeCheck(twoDigitProduct, "two-digit-product-medium", "82");
    expect(summary.textContent).toContain("23 × 4");
    expect(screen.getByTestId("check-correct-answer").textContent).toContain("92");
  });
});
