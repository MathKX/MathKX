// specs/090: the growth factor of a change in percent. Practice, the bars as help, the lesson's visual, and the self-check. The
// service supplies every number and judges every answer.
import { cleanup, render, screen, within } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { afterEach, describe, expect, it } from "vitest";
import { accessibleQuestion, answerHint, writtenQuestion } from "../src/components/math/MathExpr";
import { StepVisual } from "../src/components/math/StepVisual";
import { createFakeApi } from "./fakeApi";
import { growthFactor } from "./growthFactorFake";
import { answer, helpSteps, practise, takeCheck, working } from "./topicPage";

afterEach(() => {
  cleanup();
  window.localStorage.clear();
  window.history.replaceState(null, "", "/");
});

const plain = (text: string | null | undefined) => text?.replace(/\u00a0/g, " ");
const read = (panel: HTMLElement) => ({
  labels: within(panel).getAllByTestId("growth-label").map((e) => plain(e.textContent)),
  widths: within(panel).getAllByTestId("growth-bar").map((e) => Number(e.getAttribute("width"))),
  label: plain(within(panel).getByRole("img").getAttribute("aria-label")),
  working: working(panel).map(plain),
});

describe("a question", () => {
  it("says whether the price goes up or down", () => {
    expect(plain(writtenQuestion("nb", "growth-factor", 25, 1))).toBe("En pris går opp med 25 %. Hva er vekstfaktoren?");
    expect(plain(writtenQuestion("en", "growth-factor", 15, 2))).toBe("A price goes down by 15%. What is the growth factor?");
    expect(accessibleQuestion("nb", "growth-factor", 15, 2)).toBe("En pris går ned med 15 prosent. Hva er vekstfaktoren?");
    expect(answerHint("nb", "growth-factor")).toContain("med komma");
  });
});

describe("practice", () => {
  it("finds the new percent first, and the factor on the last step only", async () => {
    const user = await practise(growthFactor, "growth-factor-small");
    const steps = await helpSteps(user, 3, read);
    const before = "En stripe viser den gamle prisen, 100 %.";
    const both = `${before} En lengre stripe viser den nye prisen, 125 %.`;
    expect(steps.map(({ all: _, ...step }) => step)).toEqual([
      { labels: ["Før: 100 %"], widths: [150], label: before, working: [] },
      { labels: ["Før: 100 %", "Etter: 125 %"], widths: [150, 187.5], label: both, working: ["100 % + 25 % = 125 %"] },
      { labels: ["Før: 100 %", "Etter: 125 %"], widths: [150, 187.5], label: both, working: ["100 % + 25 % = 125 %", "125 : 100 = 1,25"] },
    ]);
    expect((await answer(user, "1,25")).textContent).toContain("Riktig. Vekstfaktoren er 1,25.");
  });

  it("subtracts when the price goes down, in English", async () => {
    const user = await practise(growthFactor, "growth-factor-medium", "en");
    const steps = await helpSteps(user, 3, read);
    expect(steps[2]).toMatchObject({ labels: ["Before: 100%", "After: 85%"], widths: [150, 127.5], label: "A bar shows the old price, 100%. A shorter bar shows the new price, 85%.", working: ["100% − 15% = 85%", "85 ÷ 100 = 0.85"] });
    expect((await answer(user, "0.85")).dataset.status).toBe("correct");
  });

  it("shows the old price before the first step", async () => {
    const user = await practise(growthFactor, "growth-factor-large");
    await user.click(screen.getByTestId("toggle-help"));
    expect((await screen.findAllByTestId("growth-label")).map((e) => plain(e.textContent))).toEqual(["Før: 100 %"]);
    expect(screen.queryByTestId("growth-sum")).toBeNull();
  });

  it.each([
    ["growth-factor-small", [["0,25", "Det er bare endringen på 25 %."], ["0,75", "når prisen går motsatt vei"], ["125", "Den nye prisen er 125 % av den gamle."], ["12,5", "Du har de riktige sifrene"], ["3", "Den gamle prisen er 100 %."]]],
    ["growth-factor-large", [["1,4", "4 % er 4 hundredeler."], ["0,96", "når prisen går motsatt vei"]]],
  ] as const)("names the slips in %s", async (family, slips) => {
    const user = await practise(growthFactor, family);
    for (const [text, feedback] of slips) expect(plain((await answer(user, text)).textContent)).toContain(feedback);
  });
});

describe("the lesson and the self-check", () => {
  it("steps through an authored change", async () => {
    const api = createFakeApi();
    const user = userEvent.setup();
    render(<StepVisual type="growth-factor" a={99} b={2} lang="nb" api={api} />);
    const next = await screen.findByTestId("step-visual-next");
    for (let i = 0; i < 2; i++) await user.click(next);
    expect(plain(screen.getByTestId("growth-sum").textContent)).toBe("100 % − 99 % = 1 %");
    expect(screen.getByTestId("growth-solved").textContent).toBe("1 : 100 = 0,01");
    expect(api.calls).toContain("getVisualSteps growth-factor 99 2");
  });

  it("writes the question and the answer in the summary", async () => {
    const summary = await takeCheck(growthFactor, "growth-factor-medium", "1,15");
    expect(plain(summary.textContent)).toContain("En pris går ned med 15 %. Hva er vekstfaktoren?");
    expect(summary.textContent).toContain("En pris går ned med 15 prosent.");
    expect(screen.getByTestId("check-correct-answer").textContent).toContain("0,85");
  });
});
