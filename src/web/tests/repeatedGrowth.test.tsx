// specs/091: an amount after several years of growth. Practice, the bars as help, the lesson's visual, and the self-check. The
// service supplies every number and judges every answer.
import { cleanup, render, screen, within } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { afterEach, describe, expect, it } from "vitest";
import { accessibleQuestion, answerHint, answerLabel, writtenQuestion } from "../src/components/math/MathExpr";
import { StepVisual } from "../src/components/math/StepVisual";
import { createFakeApi } from "./fakeApi";
import { repeatedGrowth } from "./repeatedGrowthFake";
import { answer, helpSteps, practise, takeCheck, working } from "./topicPage";

afterEach(() => {
  cleanup();
  window.localStorage.clear();
  window.history.replaceState(null, "", "/");
});

const plain = (text: string | null | undefined) => text?.replace(/\u00a0/g, " ");
const read = (panel: HTMLElement) => ({
  labels: within(panel).getAllByTestId("growth-years-label").map((e) => plain(e.textContent)),
  widths: within(panel).getAllByTestId("growth-years-bar").map((e) => Math.round(Number(e.getAttribute("width")))),
  label: plain(within(panel).getByRole("img").getAttribute("aria-label")),
  working: working(panel).map(plain),
});

describe("a question", () => {
  it("says what grows or falls, by how much, and for how long", () => {
    expect(plain(writtenQuestion("nb", "repeated-growth", 20000, 5, 2))).toBe("Du har 20 000 kr i et fond som vokser med 5 % hvert år. Hvor mange kroner er det i fondet etter 2 år?");
    expect(plain(writtenQuestion("en", "repeated-growth", 200000, -10, 3))).toBe("A car is worth 200 000 kr. Its value falls by 10% every year. How many kroner is the car worth after 3 years?");
    expect(plain(accessibleQuestion("nb", "repeated-growth", 200000, -10, 3))).toBe("En bil er verdt 200 000 kroner. Verdien synker med 10 prosent hvert år. Hvor mange kroner er bilen verdt etter 3 år?");
    expect(plain(accessibleQuestion("en", "repeated-growth", 2000, 5, 2))).toBe("You have 2000 kroner in a fund that grows by 5 percent every year. How many kroner are in the fund after 2 years?");
    expect(answerLabel("nb", "repeated-growth")).toBe("Svar i kr");
    expect(answerHint("nb", "repeated-growth")).toBeUndefined();
  });
});

describe("practice", () => {
  it("works out one year at a time, and the last one on the last step only", async () => {
    const user = await practise(repeatedGrowth, "repeated-growth-small");
    const steps = await helpSteps(user, 3, read);
    const bars = "En stripe for beløpet nå, og en for hvert år.";
    expect(steps.map(({ all: _, ...step }) => step)).toEqual([
      { labels: ["Nå: 2000 kr"], widths: [168], label: `${bars} Nå: 2000 kr.`, working: ["Vekstfaktor: 1,05"] },
      { labels: ["Nå: 2000 kr", "Etter 1 år: 2100 kr"], widths: [168, 176], label: `${bars} Nå: 2000 kr. Etter 1 år: 2100 kr.`, working: ["Vekstfaktor: 1,05", "2000 · 1,05 = 2100"] },
      {
        labels: ["Nå: 2000 kr", "Etter 1 år: 2100 kr", "Etter 2 år: 2205 kr"],
        widths: [168, 176, 185],
        label: `${bars} Nå: 2000 kr. Etter 1 år: 2100 kr. Etter 2 år: 2205 kr.`,
        working: ["Vekstfaktor: 1,05", "2000 · 1,05 = 2100", "2100 · 1,05 = 2205"],
      },
    ]);
    expect(plain((await answer(user, "2 205 kr")).textContent)).toContain("Riktig.");
  });

  it("works out the first two of three years together, in English", async () => {
    const user = await practise(repeatedGrowth, "repeated-growth-medium", "en");
    const steps = await helpSteps(user, 3, read);
    expect(steps.map((s) => s.working)).toEqual([
      ["Growth factor: 1.1"],
      ["Growth factor: 1.1", "4000 · 1.1 = 4400", "4400 · 1.1 = 4840"],
      ["Growth factor: 1.1", "4000 · 1.1 = 4400", "4400 · 1.1 = 4840", "4840 · 1.1 = 5324"],
    ]);
    expect(steps[2]?.labels).toEqual(["Now: 4000 kr", "After 1 year: 4400 kr", "After 2 years: 4840 kr", "After 3 years: 5324 kr"]);
    expect((await answer(user, "5324")).dataset.status).toBe("correct");
  });

  it("writes a large right answer with a space, as the working does", async () => {
    const user = await practise(repeatedGrowth, "repeated-growth-large");
    expect(plain((await answer(user, "162000")).textContent)).toContain("Beløpet er 162 000 kr til slutt.");
  });

  it("shows the amount now before the first step, and not the factor", async () => {
    const user = await practise(repeatedGrowth, "repeated-growth-large");
    await user.click(screen.getByTestId("toggle-help"));
    expect((await screen.findAllByTestId("growth-years-label")).map((e) => plain(e.textContent))).toEqual(["Nå: 200 000 kr"]);
    expect(screen.queryByTestId("growth-years-factor")).toBeNull();
  });

  it.each([
    ["repeated-growth-small", [["2100", "feil antall ganger"], ["2200", "like stor hvert år"], ["205", "Det er bare endringen."], ["1805", "motsatt vei"], ["4200", "Du har ganget med antall år."], ["4500", "Prosent betyr hundredeler"], ["7", "Finn vekstfaktoren først"]]],
    ["repeated-growth-large", [["160 000", "like stor hvert år"], ["38 000", "Det er bare endringen."], ["242000", "motsatt vei"]]],
  ] as const)("names the slips in %s", async (family, slips) => {
    const user = await practise(repeatedGrowth, family);
    for (const [text, feedback] of slips) expect((await answer(user, text)).textContent).toContain(feedback);
  });
});

describe("the lesson and the self-check", () => {
  it("steps through an authored amount that falls", async () => {
    const api = createFakeApi();
    const user = userEvent.setup();
    render(<StepVisual type="repeated-growth" a={400000} b={-20} c={3} lang="nb" api={api} />);
    const next = await screen.findByTestId("step-visual-next");
    for (let i = 0; i < 2; i++) await user.click(next);
    expect(plain(screen.getByTestId("growth-years-solved").textContent)).toBe("256 000 · 0,8 = 204 800");
    expect(api.calls).toContain("getVisualSteps repeated-growth 400000 -20 3");
  });

  it("writes the question and the answer in the summary", async () => {
    const summary = await takeCheck(repeatedGrowth, "repeated-growth-large", "160000");
    expect(plain(summary.textContent)).toContain("En bil er verdt 200 000 kr. Verdien synker med 10 % hvert år.");
    expect(plain(summary.textContent)).toContain("Verdien synker med 10 prosent hvert år.");
    expect(plain(screen.getByTestId("check-correct-answer").textContent)).toContain("162 000");
  });
});
