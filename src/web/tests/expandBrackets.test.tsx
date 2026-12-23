// specs/088: expanding brackets. Practice, the box as help, the lesson's visual, and the self-check. The service supplies every
// number and judges every answer.
import { cleanup, render, screen, within } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { afterEach, describe, expect, it } from "vitest";
import { accessibleQuestion, answerInputMode, answerLabel, writtenQuestion } from "../src/components/math/MathExpr";
import { StepVisual } from "../src/components/math/StepVisual";
import { createFakeApi } from "./fakeApi";
import { expandBrackets } from "./expandBracketsFake";
import { answer, helpSteps, practise, takeCheck, working } from "./topicPage";

afterEach(() => {
  cleanup();
  window.localStorage.clear();
  window.history.replaceState(null, "", "/");
});

const texts = (panel: HTMLElement, id: string) => within(panel).queryAllByTestId(id).map((e) => e.textContent);
const read = (panel: HTMLElement) => ({
  box: [...texts(panel, "bracket-box-side"), ...texts(panel, "bracket-box-over")],
  cells: texts(panel, "bracket-box-cell"),
  label: within(panel).getByRole("img").getAttribute("aria-label"),
  working: working(panel),
});

describe("a question", () => {
  it("is written with its signs, and said in words to a screen reader", () => {
    const ask = "Hvilket tall uten x får du? Ta med minustegnet hvis tallet er negativt.";
    expect(writtenQuestion("nb", "expand-brackets", 3, 1, 4)).toBe(`Gang inn i parentesen: 3(x\u00a0+\u00a04). ${ask}`);
    expect(writtenQuestion("en", "expand-brackets", -2, 3, -5)).toBe("Expand the brackets: −2(3x\u00a0−\u00a05). Which number without x do you get? Include the minus sign if the number is negative.");
    expect(accessibleQuestion("nb", "expand-brackets", -2, 3, -5)).toBe(`Gang inn i parentesen: minus 2 ganger parentes 3 x minus 5 parentes slutt. ${ask}`);
    expect(accessibleQuestion("en", "expand-brackets", 3, 1, 4)).toContain("Expand the brackets: 3 times open bracket x plus 4 close bracket.");
    expect(answerLabel("nb", "expand-brackets", 3, 1)).toBe("Svar");
  });

  it("has a keyboard with a minus sign", () => expect(answerInputMode("expand-brackets")).toBe("text"));
});

describe("practice", () => {
  it("multiplies each term in turn, and gives the answer on the last step only", async () => {
    const user = await practise(expandBrackets, "expand-brackets-small");
    expect(screen.getByTestId("prompt").textContent).toContain("Gang inn i parentesen: 3(x\u00a0+\u00a05).");
    const steps = await helpSteps(user, 3, read);
    const box = ["3 ·", "x", "+5"];
    const label = "Et rutenett med 3 på siden. Øverst står x og 5.";
    expect(steps.map(({ all: _, ...step }) => step)).toEqual([
      { box, cells: [], label, working: [] },
      { box, cells: ["3x"], label: `${label} Under x står 3 x.`, working: [] },
      { box, cells: ["3x", "+15"], label: `${label} Under x står 3 x. Under 5 står 15.`, working: ["3(x\u00a0+\u00a05) = 3x + 153 ganger parentes x pluss 5 parentes slutt er 3 x pluss 15."] },
    ]);
    // The step names what the question asks for, not only the whole expression (PR 171 review).
    expect(steps[2]?.all).toContain("Uttrykket blir 3x + 15, og tallet uten x er 15.");
    expect((await answer(user, "15")).textContent).toContain("Riktig. Tallet uten x er 15.");
  });

  it("writes and says the signs when the number in front is negative, in English", async () => {
    const user = await practise(expandBrackets, "expand-brackets-large", "en");
    const steps = await helpSteps(user, 3, read);
    expect(steps[2]).toMatchObject({
      box: ["−2 ·", "4x", "−7"],
      cells: ["−8x", "+14"],
      label: "A grid with negative 2 at the side. At the top are 4 x and negative 7. Under 4 x is negative 8 x. Under negative 7 is 14.",
      working: ["−2(4x\u00a0−\u00a07) = −8x + 14negative 2 times open bracket 4 x minus 7 close bracket is negative 8 x plus 14."],
    });
    expect(steps[2]?.all).toContain("(−2) · (−7) = 14. The expression becomes −8x + 14, and the number without x is 14.");
    expect((await answer(user, "14")).dataset.status).toBe("correct");
  });

  it("shows the question's own box before the first step", async () => {
    const user = await practise(expandBrackets, "expand-brackets-medium");
    await user.click(screen.getByTestId("toggle-help"));
    expect((await screen.findAllByTestId("bracket-box-over")).map((e) => e.textContent)).toEqual(["2x", "−9"]);
    expect(screen.queryByTestId("bracket-box-cell")).toBeNull();
  });

  it.each([
    ["expand-brackets-small", [["5", "Du har ikke ganget det siste leddet."], ["8", "Du har lagt sammen tallet foran parentesen og tallet uten x i den."], ["3", "Det er tallet foran x."], ["18", "De er ikke like ledd"], ["7", "Gang tallet foran parentesen med det siste leddet i den"]]],
    ["expand-brackets-medium", [["27", "Riktig tall, men feil fortegn."], ["-9", "Du har ikke ganget det siste leddet."]]],
  ] as const)("names the slips in %s", async (family, slips) => {
    const user = await practise(expandBrackets, family);
    for (const [text, feedback] of slips) expect((await answer(user, text)).textContent).toContain(feedback);
  });
});

describe("the lesson and the self-check", () => {
  it("steps through authored numbers", async () => {
    const api = createFakeApi();
    const user = userEvent.setup();
    render(<StepVisual type="expand-brackets" a={3} b={2} c={-4} lang="nb" api={api} />);
    const next = await screen.findByTestId("step-visual-next");
    for (let i = 0; i < 2; i++) await user.click(next);
    expect(screen.getByTestId("bracket-box-solved").firstElementChild?.textContent).toBe("3(2x\u00a0−\u00a04) = 6x − 12");
    expect(api.calls).toContain("getVisualSteps expand-brackets 3 2 -4");
  });

  it("writes the question and the answer in the summary", async () => {
    const summary = await takeCheck(expandBrackets, "expand-brackets-medium", "27");
    expect(summary.textContent).toContain("Gang inn i parentesen: 3(2x\u00a0−\u00a09).");
    expect(summary.textContent).toContain("3 ganger parentes 2 x minus 9 parentes slutt.");
    expect(screen.getByTestId("check-correct-answer").textContent).toContain("−27");
  });
});
