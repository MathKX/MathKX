// specs/103: a speed in another unit. Practice, the table as help, the lesson's visual, and the self-check. The service supplies every
// number and judges every answer.
import { cleanup, render, screen, within } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { afterEach, describe, expect, it } from "vitest";
import { accessibleQuestion, answerHint, answerLabel, writtenQuestion } from "../src/components/math/MathExpr";
import { StepVisual } from "../src/components/math/StepVisual";
import { createFakeApi } from "./fakeApi";
import { speedUnit } from "./speedUnitFake";
import { answer, helpSteps, practise, takeCheck, working } from "./topicPage";

afterEach(() => {
  cleanup();
  window.localStorage.clear();
  window.history.replaceState(null, "", "/");
});

const plain = (text: string | null | undefined) => text?.replace(/\u00a0/g, " ");
const read = (panel: HTMLElement) => ({
  rows: within(panel).getAllByRole("row").slice(1).map((row) => within(row).getAllByRole("cell").map((cell) => plain(cell.textContent)).join(": ")),
  working: working(panel).map(plain),
});

describe("a question", () => {
  it("gives one unit and asks for the other", () => {
    expect(writtenQuestion("nb", "speed-unit", 5, 1)).toBe("Farten er 5 m/s. Hvor mange km/t er det?");
    expect(writtenQuestion("en", "speed-unit", 90, 2)).toBe("The speed is 90 km/h. How many m/s is that?");
    expect(accessibleQuestion("nb", "speed-unit", 90, 2)).toBe("Farten er 90 kilometer i timen. Hvor mange meter per sekund er det?");
    expect(answerLabel("nb", "speed-unit", 1)).toBe("Svar i km/t");
    expect(answerLabel("en", "speed-unit", 2)).toBe("Answer in m/s");
    expect(answerHint("en", "speed-unit", 1)).toBe("If the answer has decimals, write them after a decimal point, like this: 40.25"); // 5 m/s is 18 km/h
  });
});

describe("practice", () => {
  it("goes from a second to an hour, and to kilometres on the last step only", async () => {
    const user = await practise(speedUnit, "speed-unit-small");
    const steps = await helpSteps(user, 3, read);
    expect(steps.map(({ all: _, ...step }) => step)).toEqual([
      { rows: ["1 sekund: 7 m", "1 time: ? m", "1 time: ? km"], working: ["60 · 60 = 3600"] },
      { rows: ["1 sekund: 7 m", "1 time: 25 200 m", "1 time: ? km"], working: ["60 · 60 = 3600", "7 · 3600 = 25 200"] },
      { rows: ["1 sekund: 7 m", "1 time: 25 200 m", "1 time: 25,2 km"], working: ["60 · 60 = 3600", "7 · 3600 = 25 200", "25 200 : 1000 = 25,2"] },
    ]);
    expect((await answer(user, "25,2")).textContent).toContain("Riktig! Svaret er 25,2.");
  });

  it("goes from an hour to a second, in English", async () => {
    const user = await practise(speedUnit, "speed-unit-large", "en");
    const steps = await helpSteps(user, 3, read);
    expect(steps[0]).toMatchObject({ rows: ["1 hour: 45 km", "1 hour: 45 000 m", "1 second: ? m"], working: ["45 · 1000 = 45 000"] });
    expect(steps[2]).toMatchObject({ rows: ["1 hour: 45 km", "1 hour: 45 000 m", "1 second: 12.5 m"], working: ["45 · 1000 = 45 000", "60 · 60 = 3600", "45 000 ÷ 3600 = 12.5"] });
    steps.slice(0, 2).forEach((step) => expect(step.all).not.toContain("12.5"));
    expect((await answer(user, "12.5")).dataset.status).toBe("correct");
  });

  it("shows the speed given before the first step", async () => {
    const user = await practise(speedUnit, "speed-unit-medium");
    await user.click(screen.getByTestId("toggle-help"));
    expect((await screen.findByTestId("speed-row-given")).textContent).toBe("1 sekund30 m");
    expect(screen.getByRole("table", { name: "Hvor langt det blir på ett sekund og på én time" })).toBeDefined();
  });

  it("names the slips", async () => {
    const user = await practise(speedUnit, "speed-unit-medium");
    for (const [text, feedback] of [
      ["8,33", "hvis du regner motsatt vei."],
      ["108 000", "hvor mange meter det blir på én time."],
      ["1800", "hvor mange meter det blir på ett minutt."],
      ["30", "Det er tallet i oppgaven."],
      ["90", "hvis du regner med 3 eller 4."],
      ["10,8", "de står på feil plass."],
      ["33,6", "En time er 3600 sekunder"],
    ] as const) expect((await answer(user, text)).textContent).toContain(feedback);
  });
});

describe("the lesson and the self-check", () => {
  it("steps through an authored speed", async () => {
    const api = createFakeApi();
    const user = userEvent.setup();
    render(<StepVisual type="speed-unit" a={90} b={2} lang="nb" api={api} />);
    const next = await screen.findByTestId("step-visual-next");
    for (let i = 0; i < 2; i++) await user.click(next);
    expect(read(document.body).rows).toEqual(["1 time: 90 km", "1 time: 90 000 m", "1 sekund: 25 m"]);
    expect(api.calls).toContain("getVisualSteps speed-unit 90 2");
  });

  it("writes the question and the answer in the summary", async () => {
    const summary = await takeCheck(speedUnit, "speed-unit-large", "162");
    expect(summary.textContent).toContain("Farten er 45 km/t. Hvor mange m/s er det?");
    expect(screen.getByTestId("check-correct-answer").textContent).toContain("12,5");
  });
});
