// specs/106: units of area. Practice, the split square as help, the lesson's visual, and the self-check. The service supplies every
// number and judges every answer.
import { cleanup, render, screen, within, waitFor } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { afterEach, describe, expect, it } from "vitest";
import { accessibleQuestion, answerLabel, isSaidApart, writtenQuestion } from "../src/components/math/MathExpr";
import { StepVisual } from "../src/components/math/StepVisual";
import { createFakeApi } from "./fakeApi";
import { areaUnit } from "./areaUnitFake";
import { answer, helpSteps, practise, takeCheck, working } from "./topicPage";

afterEach(() => {
  cleanup();
  window.localStorage.clear();
  window.history.replaceState(null, "", "/");
});

const plain = (text: string | null | undefined) => text?.replace(/\u00a0/g, " ");
const read = (panel: HTMLElement) => ({
  side: plain(within(panel).getByTestId("area-unit-side").textContent),
  grid: within(panel).queryAllByTestId("area-unit-grid").length,
  corner: within(panel).queryAllByTestId("area-unit-corner").length,
  label: plain(within(panel).getByRole("img").getAttribute("aria-label")),
  working: working(panel).map(plain),
});

describe("a question", () => {
  it("gives the units in writing and in words, and the answer's unit in the label", () => {
    expect(plain(writtenQuestion("nb", "area-unit", 30000, 10, 1000))).toBe("Gjør om 30 000 cm² til m².");
    expect(plain(accessibleQuestion("nb", "area-unit", 30000, 10, 1000))).toBe("Gjør om 30 000 kvadratcentimeter til kvadratmeter.");
    expect(accessibleQuestion("en", "area-unit", 3, 100, 1)).toBe("Change 3 square decimetres to square millimetres.");
    expect(isSaidApart("area-unit")).toBe(true);
    expect(answerLabel("nb", "area-unit", 1000, 10)).toBe("Svar i cm²");
  });
});

describe("practice", () => {
  it("splits the square before it names the answer, on the last step only", async () => {
    const user = await practise(areaUnit, "area-to-smaller");
    const steps = await helpSteps(user, 3, read);
    const square = "Et kvadrat på 1 dm². Siden er 1 dm = 10 cm.";
    const split = `${square} Det er delt i ruter, 10 bortover og 10 nedover.`;
    expect(steps.map(({ all: _, ...step }) => step)).toEqual([
      { side: "1 dm = 10 cm", grid: 0, corner: 0, label: square, working: [] },
      { side: "1 dm = 10 cm", grid: 1, corner: 0, label: split, working: ["10 · 10 = 100"] },
      { side: "1 dm = 10 cm", grid: 1, corner: 0, label: split, working: ["10 · 10 = 100", "4 · 100 = 400", "4 dm² = 400 cm²"] },
    ]);
    expect((await answer(user, "400")).dataset.status).toBe("correct");
  });

  it("splits one corner when the squares are too many to draw, in English", async () => {
    const user = await practise(areaUnit, "area-two-steps", "en");
    const steps = await helpSteps(user, 3, read);
    expect(steps[1]).toMatchObject({ grid: 1, corner: 1, label: "A square of 1 m². Its side is 1 m = 100 cm. It is split into squares, 10 across and 10 down.", working: ["100 · 100 = 10 000"] });
    expect(plain(screen.getByTestId("area-unit-note").textContent)).toBe("Each square is 1 dm². The one in the corner is split into 100 squares of 1 cm².");
    expect(steps[2]?.working).toEqual(["100 · 100 = 10 000", "30 000 ÷ 10 000 = 3", "30 000 cm² = 3 m²"]);
    expect((await answer(user, "3")).textContent).toContain("Correct!");
  });

  it("shows the square with its own unit before the first step", async () => {
    const user = await practise(areaUnit, "area-to-larger");
    await user.click(screen.getByTestId("toggle-help"));
    expect(plain((await screen.findByTestId("area-unit-side")).textContent)).toBe("1 cm");
    expect(working(screen.getByTestId("area-unit-step"))).toEqual([]);
  });

  it("names the slips", async () => {
    const user = await practise(areaUnit, "area-two-steps");
    for (const [text, feedback] of [
      ["300", "Slik regner du om lengder."],
      ["300 000", "hvis du regner motsatt vei"],
      ["30000", "Tallet må endre seg når enheten endrer seg."],
      ["30", "antallet nuller er feil"],
      ["7", "Finn ut hvor mange ruter"],
    ] as const) expect((await answer(user, text)).textContent).toContain(feedback);
    expect((await answer(user, "3")).dataset.status).toBe("correct");
  });
});

describe("the lesson and the self-check", () => {
  it("steps through an authored area", async () => {
    const api = createFakeApi();
    const user = userEvent.setup();
    render(<StepVisual type="area-unit" a={2} b={1000} c={10} lang="nb" api={api} />);
    const next = await screen.findByTestId("step-visual-next");
    for (let i = 0; i < 2; i++) await user.click(next);
    expect(read(document.body)).toMatchObject({ corner: 1, working: ["100 · 100 = 10 000", "2 · 10 000 = 20 000", "2 m² = 20 000 cm²"] });
    expect(api.calls).toContain("getVisualSteps area-unit 2 1000 10");
  });

  it("writes the question in the summary, and the correct answer with a space between the thousands", async () => {
    const summary = await takeCheck(areaUnit, "area-two-steps-down", "200");
    expect(plain(summary.textContent)).toContain("Gjør om 2 m² til cm².");
    await waitFor(() => expect(plain(screen.getByTestId("check-correct-answer").textContent)).toBe("Riktig svar: 20 000"));
  });

  it("writes the learner's own correct answer in the same way", async () => {
    await takeCheck(areaUnit, "area-two-steps-down", "20000");
    expect(plain(screen.getByTestId("check-correct-answer").textContent)).toBe("Riktig svar: 20 000");
  });
});
