// specs/097: division with a remainder. Practice, the bar as help, the lesson's visual, and the self-check. The service supplies every
// number and judges every answer.
import { cleanup, render, screen, within } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { afterEach, describe, expect, it } from "vitest";
import { answerLabel, spokenQuestion, writtenQuestion } from "../src/components/math/MathExpr";
import { StepVisual } from "../src/components/math/StepVisual";
import { createFakeApi } from "./fakeApi";
import { divisionRemainder } from "./divisionRemainderFake";
import { answer, helpSteps, practise, takeCheck, working } from "./topicPage";

afterEach(() => {
  cleanup();
  window.localStorage.clear();
  window.history.replaceState(null, "", "/");
});

const read = (panel: HTMLElement) => ({
  groups: within(panel).queryAllByTestId("remainder-group").length,
  numbers: within(panel).getAllByTestId("remainder-number").map((n) => n.textContent),
  label: within(panel).getByRole("img").getAttribute("aria-label"),
  working: working(panel),
});

describe("a question", () => {
  it("is written with the language's own division sign, and said in words", () => {
    expect(writtenQuestion("nb", "division-remainder", 17, 5)).toBe("17\u00a0:\u00a05. Hva blir resten?");
    expect(writtenQuestion("en", "division-remainder", 17, 5)).toBe("17\u00a0÷\u00a05. What is the remainder?");
    expect(spokenQuestion("nb", "division-remainder", 17, 5)).toBe("17 delt på 5. Hva blir resten?");
    expect(answerLabel("nb", "division-remainder")).toBe("Svar");
  });
});

describe("practice", () => {
  it("marks off the groups, and gives what is left over on the last step only", async () => {
    const user = await practise(divisionRemainder, "division-remainder-small");
    const steps = await helpSteps(user, 3, read);
    const groups = "En stripe viser 17. 3 grupper med 5 er merket av, til sammen 15. Resten av stripen er for kort til en gruppe til.";
    expect(steps.map(({ all: _, ...step }) => step)).toEqual([
      { groups: 0, numbers: ["17"], label: "En stripe viser 17.", working: [] },
      { groups: 3, numbers: ["15"], label: groups, working: ["3 · 5 = 15"] },
      { groups: 3, numbers: ["15", "2"], label: `${groups} Det som er til overs, er 2.`, working: ["3 · 5 = 15", "17 − 15 = 2"] },
    ]);
    expect((await answer(user, "2")).textContent).toContain("Riktig! Resten er 2.");
  });

  it("goes beyond the times tables, in English", async () => {
    const user = await practise(divisionRemainder, "division-remainder-large", "en");
    const steps = await helpSteps(user, 3, read);
    expect(steps[1]?.all).toContain("15 groups of 3 make 45. One more group makes 48, and that is too much.");
    expect(steps[2]?.working).toEqual(["15 · 3 = 45", "47 − 45 = 2"]);
    expect((await answer(user, "2")).dataset.status).toBe("correct");
  });

  it("names the slips", async () => {
    const user = await practise(divisionRemainder, "division-remainder-medium");
    for (const [text, feedback] of [
      ["5", "Det er hvor mange hele grupper du får."],
      ["35", "Så mye går med til hele grupper. Trekk det fra 38"],
      ["10", "Resten må være mindre enn 7"],
      ["0", "7 går ikke opp i 38"],
      ["4", "Så mange mangler du på en gruppe til."],
      ["2", "Finn hvor mye som går med til hele grupper med 7"],
    ] as const)
      expect((await answer(user, text)).textContent).toContain(feedback);
  });
});

describe("the lesson and the self-check", () => {
  it("steps through an authored division", async () => {
    const api = createFakeApi();
    const user = userEvent.setup();
    render(<StepVisual type="division-remainder" a={50} b={8} lang="nb" api={api} />);
    const next = await screen.findByTestId("step-visual-next");
    for (let i = 0; i < 2; i++) await user.click(next);
    expect(working(document.body)).toEqual(["6 · 8 = 48", "50 − 48 = 2"]);
    expect(api.calls).toContain("getVisualSteps division-remainder 50 8");
  });

  it("writes the question and the answer in the summary", async () => {
    const summary = await takeCheck(divisionRemainder, "division-remainder-medium", "5");
    expect(summary.textContent).toContain("38\u00a0:\u00a07. Hva blir resten?");
    expect(screen.getByTestId("check-correct-answer").textContent).toContain("3");
  });
});
