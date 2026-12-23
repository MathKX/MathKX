// specs/087: collecting like terms. Practice, the tiles as help, the lesson's visual, and the self-check. The service supplies every
// number and judges every answer.
import { cleanup, render, screen, within } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { afterEach, describe, expect, it } from "vitest";
import { accessibleQuestion, answerInputMode, answerLabel, writtenQuestion } from "../src/components/math/MathExpr";
import { StepVisual } from "../src/components/math/StepVisual";
import { createFakeApi } from "./fakeApi";
import { likeTerms } from "./likeTermsFake";
import { answer, helpSteps, practise, takeCheck, working } from "./topicPage";

afterEach(() => {
  cleanup();
  window.localStorage.clear();
  window.history.replaceState(null, "", "/");
});

const read = (panel: HTMLElement) => ({
  rows: within(panel).getAllByTestId("like-terms-row").map((e) => e.dataset.row),
  tiles: ["tile", "crossed", "kept"].map((kind) => within(panel).queryAllByTestId(`like-terms-${kind}`).length),
  label: within(panel).getByRole("img").getAttribute("aria-label"),
  working: working(panel),
});

describe("a question", () => {
  it("is written with its signs, and said in words to a screen reader", () => {
    expect(writtenQuestion("nb", "like-terms", 3, 4, 5)).toBe("Trekk sammen: 3x + 4 + 5x = ?x + 4. Hvilket tall skal stå foran x?");
    expect(writtenQuestion("en", "like-terms", 2, 3, -6)).toBe("Collect like terms: 2x + 3 − 6x = ?x + 3. Which number goes before x?");
    expect(accessibleQuestion("nb", "like-terms", 2, 3, -6)).toBe("Trekk sammen 2 x pluss 3 minus 6 x. Da får du et antall x-er pluss 3. Hvilket tall skal stå foran x?");
    expect(accessibleQuestion("en", "like-terms", 3, 4, 5)).toBe("Collect 3 x plus 4 plus 5 x. That gives a number of x’s plus 4. Which number goes before x?");
    expect(answerLabel("nb", "like-terms", 3, 4)).toBe("Svar");
  });

  it("has a keyboard with a minus sign", () => expect(answerInputMode("like-terms")).toBe("text"));
});

describe("practice", () => {
  it("puts the terms with x together, and gives the answer on the last step only", async () => {
    const user = await practise(likeTerms, "like-terms-small");
    expect(screen.getByTestId("prompt").textContent).toContain("Trekk sammen: 3x + 4 + 5x = ?x + 4.");
    const steps = await helpSteps(user, 3, read);
    const start = "3 brikker med x, 4 brikker med 1 og 5 brikker til med x.";
    const grouped = `${start} Brikkene med x står sammen, og de med 1 for seg selv.`;
    expect(steps.map(({ all: _, ...step }) => step)).toEqual([
      { rows: ["first", "constant", "last"], tiles: [12, 0, 0], label: start, working: [] },
      { rows: ["first", "last", "constant"], tiles: [12, 0, 0], label: grouped, working: [] },
      { rows: ["first", "last", "constant"], tiles: [4, 0, 8], label: grouped, working: ["3x + 4 + 5x = 8x + 43 x pluss 4 pluss 5 x er 8 x pluss 4."] },
    ]);
    // The step names what the question asks for, not only the whole expression (PR 171 review).
    expect(steps[2]?.all).toContain("Uttrykket blir 8x + 4, og tallet foran x er 8.");
    expect((await answer(user, "8")).textContent).toContain("Riktig. Tallet foran x er 8.");
  });

  it("crosses out pairs when more is subtracted than there is, in English", async () => {
    const user = await practise(likeTerms, "like-terms-large", "en");
    const steps = await helpSteps(user, 4, read);
    const start = "4 tiles with x, 5 tiles with 1, and 10 tiles with minus x.";
    const grouped = `${start} The tiles with x are together, and those with 1 on their own.`;
    const crossed = `${grouped} 4 tiles with x and 4 with minus x are crossed out.`;
    expect(steps.map(({ all: _, ...step }) => step)).toEqual([
      { rows: ["first", "constant", "last"], tiles: [19, 0, 0], label: start, working: [] },
      { rows: ["first", "last", "constant"], tiles: [19, 0, 0], label: grouped, working: [] },
      { rows: ["first", "last", "constant"], tiles: [11, 8, 0], label: crossed, working: [] },
      { rows: ["first", "last", "constant"], tiles: [5, 8, 6], label: `${crossed} 6 tiles with minus x are left.`, working: ["4x + 5 − 10x = −6x + 54 x plus 5 minus 10 x is negative 6 x plus 5."] },
    ]);
    expect(steps[3]?.all).toContain("The expression becomes −6x + 5, and the number before x is −6.");
    expect((await answer(user, "-6")).dataset.status).toBe("correct");
  });

  it("shows the question's own terms before the first step", async () => {
    const user = await practise(likeTerms, "like-terms-medium");
    await user.click(screen.getByTestId("toggle-help"));
    expect((await screen.findAllByTestId("like-terms-row")).map((e) => e.dataset.row)).toEqual(["first", "constant", "last"]);
    expect(screen.queryByTestId("like-terms-crossed")).toBeNull();
  });

  it.each([
    ["like-terms-small", [["12", "Du har regnet med tallet uten x også."], ["15", "Du har ganget tallene foran x."], ["3", "Det er tallet fra bare ett av leddene med x."], ["7", "Se bare på de to leddene med x"]]],
    ["like-terms-medium", [["14", "det er minus foran det siste leddet."], ["-4", "Antallet er riktig, men ikke fortegnet."], ["6", "Du har regnet med tallet uten x også."]]],
  ] as const)("names the slips in %s", async (family, slips) => {
    const user = await practise(likeTerms, family);
    for (const [text, feedback] of slips) expect((await answer(user, text)).textContent).toContain(feedback);
  });
});

describe("the lesson and the self-check", () => {
  it("steps through authored numbers, and says one tile in the singular", async () => {
    const api = createFakeApi();
    const user = userEvent.setup();
    render(<StepVisual type="like-terms" a={9} b={1} c={-3} lang="nb" api={api} />);
    const next = await screen.findByTestId("step-visual-next");
    for (let i = 0; i < 3; i++) await user.click(next);
    expect(screen.getByTestId("like-terms-solved").firstElementChild?.textContent).toBe("9x + 1 − 3x = 6x + 1");
    expect(screen.getByTestId("like-terms-figure").getAttribute("aria-label")).toContain("9 brikker med x, én brikke med 1 og 3 brikker med minus x.");
    expect(api.calls).toContain("getVisualSteps like-terms 9 1 -3");
  });

  it("writes the question and the answer in the summary", async () => {
    const summary = await takeCheck(likeTerms, "like-terms-large", "6");
    expect(summary.textContent).toContain("Trekk sammen: 4x + 5 − 10x = ?x + 5.");
    expect(summary.textContent).toContain("Trekk sammen 4 x pluss 5 minus 10 x.");
    expect(screen.getByTestId("check-correct-answer").textContent).toContain("−6");
  });
});
