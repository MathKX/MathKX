// specs/102: the angles of a polygon. Practice, the triangles from one corner as help, the lesson's visual, and the self-check. The
// service supplies every number and judges every answer.
import { cleanup, render, screen, within } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { afterEach, describe, expect, it } from "vitest";
import { accessibleQuestion, answerLabel, writtenQuestion } from "../src/components/math/MathExpr";
import { StepVisual } from "../src/components/math/StepVisual";
import { createFakeApi } from "./fakeApi";
import { polygonAngles } from "./polygonAnglesFake";
import { answer, helpSteps, practise, takeCheck, working } from "./topicPage";

afterEach(() => {
  cleanup();
  window.localStorage.clear();
  window.history.replaceState(null, "", "/");
});

const read = (panel: HTMLElement) => ({
  lines: within(panel).queryAllByTestId("polygon-line").length,
  label: within(panel).getByRole("img").getAttribute("aria-label"),
  working: working(panel).map((line) => line?.replaceAll("\u00a0", " ")),
});

describe("a question", () => {
  it("asks for the sum, for each angle, or for the last one, in degrees", () => {
    expect(writtenQuestion("nb", "polygon-angles", 5, 0)).toBe("En mangekant har 5 sider. Hvor mange grader er alle vinklene i mangekanten til sammen?");
    expect(writtenQuestion("en", "polygon-angles", 6, 1)).toBe("In a polygon, all 6 sides are the same length and all the angles are equal. How many degrees is each angle?");
    expect(writtenQuestion("nb", "polygon-angles", 4, 290)).toBe("En mangekant har 4 sider. Alle vinklene unntatt én er 290° til sammen. Hvor mange grader er den siste vinkelen?");
    expect(accessibleQuestion("nb", "polygon-angles", 4, 290)).toContain("unntatt én er 290 grader til sammen.");
    expect(answerLabel("nb", "polygon-angles")).toBe("Svar i grader");
  });
});

describe("practice", () => {
  it("splits the polygon, and gives the sum on the last step only", async () => {
    const user = await practise(polygonAngles, "polygon-sum");
    expect(screen.getByTestId("prompt").textContent).toContain("En mangekant har 5 sider.");
    const steps = await helpSteps(user, 2, read);
    const label = "En mangekant med 5 sider. Linjer fra ett hjørne deler den i 3 trekanter.";
    expect(steps.map(({ all: _, ...step }) => step)).toEqual([
      { lines: 2, label, working: [] },
      { lines: 2, label, working: ["3 · 180° = 540°"] },
    ]);
    expect(steps[0]?.all).not.toContain("540");
    expect((await answer(user, "540°")).textContent).toContain("Riktig! Svaret er 540°.");
  });

  it("shares the sum among equal angles, in English", async () => {
    const user = await practise(polygonAngles, "polygon-each", "en");
    const steps = await helpSteps(user, 3, read);
    expect(steps.map((step) => step.working)).toEqual([[], ["6 · 180° = 1080°"], ["6 · 180° = 1080°", "1080° ÷ 8 = 135°"]]);
    steps.slice(0, 2).forEach((step) => expect(step.all).not.toContain("135"));
    expect((await answer(user, "135")).dataset.status).toBe("correct");
  });

  it("shows the polygon without its lines before the first step", async () => {
    const user = await practise(polygonAngles, "polygon-last");
    await user.click(screen.getByTestId("toggle-help"));
    expect(await screen.findByRole("img", { name: "En mangekant med 4 sider." })).toBeDefined();
    expect(screen.queryByTestId("polygon-line")).toBeNull();
    await user.click(screen.getByTestId("help-next"));
    expect(await screen.findByRole("img", { name: "En mangekant med 4 sider. En linje mellom to hjørner deler den i 2 trekanter." })).toBeDefined();
    expect(screen.getAllByTestId("polygon-line")).toHaveLength(1);
  });

  it.each([
    ["polygon-sum", [["3", "Det er antall trekanter"], ["360", "360° er vinklene i en firkant til sammen."], ["900", "hvis du regner med 5 trekanter."], ["720", "én trekant for mye eller for lite."], ["541", "Del mangekanten i trekanter fra ett hjørne."]]],
    ["polygon-each", [["1080", "Det er alle vinklene til sammen."], ["45", "hvis du deler 360° på 8."]]],
    ["polygon-last", [["290", "Det er vinklene du kjenner fra før."], ["90", "Så stor ville hver vinkel vært"]]],
  ] as const)("names the slips of %s", async (family, slips) => {
    const user = await practise(polygonAngles, family);
    for (const [text, feedback] of slips) expect((await answer(user, text)).textContent).toContain(feedback);
  });
});

describe("the lesson and the self-check", () => {
  it("steps through an authored polygon", async () => {
    const api = createFakeApi();
    const user = userEvent.setup();
    render(<StepVisual type="polygon-angles" a={4} b={290} lang="nb" api={api} />);
    const next = await screen.findByTestId("step-visual-next");
    for (let i = 0; i < 2; i++) await user.click(next);
    expect(read(document.body)).toMatchObject({ lines: 1, working: ["2 · 180° = 360°", "360° − 290° = 70°"] });
    expect(api.calls).toContain("getVisualSteps polygon-angles 4 290");
  });

  it("writes the question and the answer in the summary", async () => {
    const summary = await takeCheck(polygonAngles, "polygon-last", "80");
    expect(summary.textContent).toContain("Alle vinklene unntatt én er 290° til sammen.");
    expect(screen.getByTestId("check-correct-answer").textContent).toContain("70");
  });
});
