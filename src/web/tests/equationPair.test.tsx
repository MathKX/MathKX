// specs/092: two equations with two unknowns. Practice, the columns as help, the lesson's visual, and the self-check. The service
// supplies every number and judges every answer.
import { cleanup, render, screen, within } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { afterEach, describe, expect, it } from "vitest";
import { accessibleQuestion, answerLabel, writtenQuestion } from "../src/components/math/MathExpr";
import { StepVisual } from "../src/components/math/StepVisual";
import { createFakeApi } from "./fakeApi";
import { equationPair } from "./equationPairFake";
import { answer, helpSteps, practise, takeCheck, working } from "./topicPage";

afterEach(() => {
  cleanup();
  window.localStorage.clear();
  window.history.replaceState(null, "", "/");
});

const plain = (text: string | null | undefined) => text?.replace(/\u00a0/g, " ");
const read = (panel: HTMLElement) => ({
  rows: within(panel).getAllByTestId("equation-pair-row").map((e) => e.textContent),
  crossed: within(panel).queryAllByTestId("equation-pair-crossed").length,
  label: within(panel).getByRole("img").getAttribute("aria-label"),
  working: working(panel),
});

describe("a question", () => {
  it("is written with both equations, and said in words to a screen reader", () => {
    expect(plain(writtenQuestion("nb", "equation-pair", 2, -3, 11, 4))).toBe("Finn x når begge likningene stemmer: 2x + y = 11 og 3x − y = 4.");
    expect(plain(writtenQuestion("en", "equation-pair", 3, 1, 19, 9))).toBe("Find x when both equations are true: 3x + y = 19 and x + y = 9.");
    expect(accessibleQuestion("nb", "equation-pair", 2, -3, 11, 4)).toBe("Finn x når begge likningene stemmer: 2 x pluss y er lik 11, og 3 x minus y er lik 4.");
    expect(accessibleQuestion("en", "equation-pair", 3, 1, 19, 9)).toBe("Find x when both equations are true: 3 x plus y equals 19, and x plus y equals 9.");
    expect(answerLabel("nb", "equation-pair")).toBe("Svar");
  });
});

describe("practice", () => {
  it("adds the equations so that y goes away, and gives the answer on the last step only", async () => {
    const user = await practise(equationPair, "equation-pair-medium");
    const steps = await helpSteps(user, 3, read);
    const start = "Likningene står under hverandre: 2 x pluss y er lik 11, og 3 x minus y er lik 4. De skal legges sammen.";
    const gone = `${start} y er strøket. Under streken står det 5 x er lik 15.`;
    const rows = ["2x+ y=11", "+3x− y=4"];
    expect(steps.map(({ all: _, ...step }) => step)).toEqual([
      { rows, crossed: 0, label: start, working: [] },
      { rows: [...rows, "5x=15"], crossed: 2, label: gone, working: [] },
      { rows: [...rows, "5x=15"], crossed: 2, label: gone, working: ["x = 3"] },
    ]);
    expect((await answer(user, "3")).textContent).toContain("Riktig. x er 3.");
  });

  it("subtracts one equation from the other, in English", async () => {
    const user = await practise(equationPair, "equation-pair-large", "en");
    const steps = await helpSteps(user, 3, read);
    expect(steps[2]?.rows).toEqual(["3x+ y=19", "−x+ y=9", "2x=10"]);
    expect(steps[2]?.label).toBe("The equations stand one under the other: 3 x plus y equals 19, and x plus y equals 9. The lower one is to be subtracted from the upper one. y is crossed out. Under the line it says 2 x equals 10.");
    expect(steps[2]?.working).toEqual(["x = 5"]);
    expect((await answer(user, "5")).dataset.status).toBe("correct");
  });

  it("shows the two equations before the first step, and not what to do with them", async () => {
    const user = await practise(equationPair, "equation-pair-small");
    await user.click(screen.getByTestId("toggle-help"));
    expect((await screen.findAllByTestId("equation-pair-row")).map((e) => e.textContent)).toEqual(["x+ y=10", "x− y=4"]);
    expect(screen.queryByTestId("equation-pair-sign")).toBeNull();
  });

  it.each([
    ["equation-pair-small", [["3", "Det er y."], ["14", "Del på hvor mange"], ["6", "Da forsvinner ikke y."], ["10", "Du har sett bort fra y."], ["8", "Sett svaret ditt inn for x"]]],
    ["equation-pair-large", [["4", "Det er y."], ["10", "Del på hvor mange"], ["28", "Da forsvinner ikke y."], ["9", "Du har sett bort fra y."]]],
  ] as const)("names the slips in %s", async (family, slips) => {
    const user = await practise(equationPair, family);
    for (const [text, feedback] of slips) expect((await answer(user, text)).textContent).toContain(feedback);
  });
});

describe("the lesson and the self-check", () => {
  it("steps through authored equations", async () => {
    const api = createFakeApi();
    const user = userEvent.setup();
    render(<StepVisual type="equation-pair" a={4} b={1} c={23} d={8} lang="nb" api={api} />);
    const next = await screen.findByTestId("step-visual-next");
    for (let i = 0; i < 2; i++) await user.click(next);
    expect(screen.getByTestId("equation-pair-solved").textContent).toBe("x = 5");
    expect(api.calls).toContain("getVisualSteps equation-pair 4 1 23 8");
  });

  it("writes the question and the answer in the summary", async () => {
    const summary = await takeCheck(equationPair, "equation-pair-large", "10");
    expect(plain(summary.textContent)).toContain("Finn x når begge likningene stemmer: 3x + y = 19 og x + y = 9.");
    expect(summary.textContent).toContain("3 x pluss y er lik 19, og x pluss y er lik 9.");
    expect(screen.getByTestId("check-correct-answer").textContent).toContain("5");
  });
});
