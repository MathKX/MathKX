// specs/089: a number outside brackets. Practice, the box and the lists as help, the lesson's visual, and the self-check. The
// service supplies every number and judges every answer.
import { cleanup, render, screen, within } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { afterEach, describe, expect, it } from "vitest";
import { accessibleQuestion, writtenQuestion } from "../src/components/math/MathExpr";
import { StepVisual } from "../src/components/math/StepVisual";
import { createFakeApi } from "./fakeApi";
import { factorOut } from "./factorOutFake";
import { answer, helpSteps, practise, takeCheck, working } from "./topicPage";

afterEach(() => {
  cleanup();
  window.localStorage.clear();
  window.history.replaceState(null, "", "/");
});

const texts = (panel: HTMLElement, id: string) => within(panel).queryAllByTestId(id).map((e) => e.textContent);
const read = (panel: HTMLElement) => ({
  box: [texts(panel, "bracket-box-side"), texts(panel, "bracket-box-over"), texts(panel, "bracket-box-cell")],
  lists: within(panel).queryAllByTestId("common-list").map((e) => e.dataset.of),
  answers: within(panel).queryAllByTestId("common-answer").length,
  label: within(panel).getByRole("img").getAttribute("aria-label"),
  working: working(panel),
});

it("writes a question with its signs, and says it in words to a screen reader", () => {
  expect(writtenQuestion("nb", "factor-out", 12, 18)).toBe("Sett størst mulig tall utenfor en parentes: 12x\u00a0+\u00a018. Hvilket tall setter du foran parentesen?");
  expect(writtenQuestion("en", "factor-out", 20, -12)).toBe("Take the largest possible number outside brackets: 20x\u00a0−\u00a012. Which number goes in front of the brackets?");
  expect(accessibleQuestion("nb", "factor-out", 20, -12)).toBe("Sett størst mulig tall utenfor en parentes: 20 x minus 12. Hvilket tall setter du foran parentesen?");
  expect(accessibleQuestion("en", "factor-out", 12, 18)).toContain("12 x plus 18.");
});

describe("practice", () => {
  it("lists the factors before the greatest is taken outside, on the last step only", async () => {
    const user = await practise(factorOut, "factor-out-medium");
    expect(screen.getByTestId("prompt").textContent).toContain("Sett størst mulig tall utenfor en parentes: 12x\u00a0+\u00a018.");
    const steps = await helpSteps(user, 3, read);
    const open = { box: [["? ·"], [], ["12x", "+18"]], answers: 0, label: "Et rutenett med 12 x og 18 i rutene. Tallet på siden mangler.", working: [] };
    expect(steps.map(({ all: _, ...step }) => step)).toEqual([
      { ...open, lists: [] },
      { ...open, lists: ["12", "18"] },
      {
        box: [["6 ·"], ["2x", "+3"], ["12x", "+18"]],
        lists: ["12", "18"],
        answers: 2,
        label: "Et rutenett med 6 på siden. Øverst står 2 x og 3. Under 2 x står 12 x. Under 3 står 18.",
        working: ["12x\u00a0+\u00a018 = 6(2x\u00a0+\u00a03)12 x pluss 18 er 6 ganger parentes 2 x pluss 3 parentes slutt."],
      },
    ]);
    expect(steps[2]?.all).toContain("Det største tallet i begge listene er 6.");
    expect((await answer(user, "6")).textContent).toContain("Riktig. 6 er det største tallet som går opp i begge.");
  });

  it("writes and says the minus sign, in English", async () => {
    const user = await practise(factorOut, "factor-out-large", "en");
    const steps = await helpSteps(user, 3, read);
    expect(steps[0]).toMatchObject({ box: [["? ·"], [], ["20x", "−12"]], label: "A grid with 20 x and negative 12 in the cells. The number at the side is missing." });
    expect(steps[2]).toMatchObject({
      box: [["4 ·"], ["5x", "−3"], ["20x", "−12"]],
      lists: ["20", "12"],
      label: "A grid with 4 at the side. At the top are 5 x and negative 3. Under 5 x is 20 x. Under negative 3 is negative 12.",
      working: ["20x\u00a0−\u00a012 = 4(5x\u00a0−\u00a03)20 x minus 12 is 4 times open bracket 5 x minus 3 close bracket."],
    });
    expect((await answer(user, "4")).dataset.status).toBe("correct");
  });

  it("shows the question's own terms before the first step", async () => {
    const user = await practise(factorOut, "factor-out-large");
    await user.click(screen.getByTestId("toggle-help"));
    expect((await screen.findAllByTestId("bracket-box-cell")).map((e) => e.textContent)).toEqual(["20x", "−12"]);
    expect(screen.queryByTestId("common-list")).toBeNull();
  });

  it.each([
    ["factor-out-medium", [["3", "3 går opp i begge tallene, men det finnes et større tall"], ["4", "4 går bare opp i ett av tallene."], ["30", "Du har regnet sammen de to tallene."], ["-6", "Skriv tallet uten minustegn."], ["5", "Skriv opp tallene som går opp i hvert av de to tallene"]]],
    ["factor-out-large", [["8", "Du har regnet sammen de to tallene."], ["1", "1 går opp i begge tallene, men det finnes et større tall"]]],
  ] as const)("names the slips in %s", async (family, slips) => {
    const user = await practise(factorOut, family);
    for (const [text, feedback] of slips) expect((await answer(user, text)).textContent).toContain(feedback);
  });
});

describe("the lesson and the self-check", () => {
  it("steps through authored numbers", async () => {
    const api = createFakeApi();
    const user = userEvent.setup();
    render(<StepVisual type="factor-out" a={20} b={-12} lang="nb" api={api} />);
    const next = await screen.findByTestId("step-visual-next");
    for (let i = 0; i < 2; i++) await user.click(next);
    expect(screen.getByTestId("factor-box-solved").firstElementChild?.textContent).toBe("20x\u00a0−\u00a012 = 4(5x\u00a0−\u00a03)");
    expect(api.calls).toContain("getVisualSteps factor-out 20 -12");
  });

  it("writes the question and the answer in the summary", async () => {
    const summary = await takeCheck(factorOut, "factor-out-large", "2");
    expect(summary.textContent).toContain("Sett størst mulig tall utenfor en parentes: 20x\u00a0−\u00a012.");
    expect(summary.textContent).toContain("20 x minus 12.");
    expect(screen.getByTestId("check-correct-answer").textContent).toContain("4");
  });
});
