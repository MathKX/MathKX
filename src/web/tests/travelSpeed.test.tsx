// specs/081: the speed from a distance and a time. Practice, the road as help, the lesson's visual, and the self-check. The service
// supplies every number and judges every answer.
import { cleanup, render, screen, within } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { afterEach, describe, expect, it } from "vitest";
import { accessibleQuestion, answerHint, answerInputMode, answerLabel, spokenQuestion, writtenQuestion } from "../src/components/math/MathExpr";
import { StepVisual } from "../src/components/math/StepVisual";
import { createFakeApi } from "./fakeApi";
import { travelSpeed } from "./travelSpeedFake";
import { answer, helpSteps, practise, takeCheck, working } from "./topicPage";

afterEach(() => {
  cleanup();
  window.localStorage.clear();
  window.history.replaceState(null, "", "/");
});

const read = (panel: HTMLElement) => ({
  km: within(panel).queryAllByTestId("travel-km").map((km) => km.textContent).join(" "),
  marks: within(panel).queryAllByTestId("travel-mark").map((mark) => mark.textContent).join(", "),
  label: within(panel).getByRole("img").getAttribute("aria-label"),
  working: working(panel),
});

describe("a question", () => {
  it("is asked in words, with the time in hours, and answered in km an hour", () => {
    expect(spokenQuestion("nb", "travel-speed", 200, 5)).toBe("En bil kjører 200 kilometer på 2,5 timer. Hva er farten i gjennomsnitt, i kilometer i timen?");
    expect(accessibleQuestion("en", "travel-speed", 200, 5)).toBe("A car drives 200 kilometres in 2.5 hours. What is its average speed, in kilometres an hour?");
    expect(writtenQuestion("nb", "travel-speed", 180, 6)).toBe("En bil kjører 180 km på 3 timer. Hva er farten i gjennomsnitt?");
    expect(answerLabel("nb", "travel-speed")).toBe("Svar i km/t");
    expect(answerLabel("en", "travel-speed")).toBe("Answer in km/h");
    expect(answerHint("en", "travel-speed")).toBeUndefined();
    expect(answerInputMode("travel-speed")).toBe("decimal");
  });
});

describe("practice", () => {
  it("shows the hours from the start, and their km only on the last step", async () => {
    const user = await practise(travelSpeed, "travel-speed-small");
    expect(screen.getByTestId("prompt").textContent).toContain("En bil kjører 180 km på 3 timer.");
    const steps = await helpSteps(user, 3, read);
    const marks = "0 t, 1 t, 2 t, 3 t";
    const road = "En vei på 180 km som tar 3 timer.";
    const asked = `${road} Veien er delt i 3 hele timer. Hvor mange km hver time er, er merket med spørsmålstegn.`;
    expect(steps.map(({ all: _, ...step }) => step)).toEqual([
      { km: "?km ?km ?km", marks, label: asked, working: [] },
      { km: "?km ?km ?km", marks, label: asked, working: ["180 : 3 = ?"] },
      { km: "60km 60km 60km", marks, label: `${road} Hver time er 60 km av veien.`, working: ["180 : 3 = 60"] },
    ]);
    steps.slice(0, 2).forEach((step) => expect(step.all).not.toMatch(/\b60\b/));
    expect((await answer(user, "60 km/t")).textContent).toContain("Riktig. Farten er 60 km/t.");
  });

  it("goes by way of half hours when there is one, in English", async () => {
    const user = await practise(travelSpeed, "travel-speed-large", "en");
    const steps = await helpSteps(user, 3, read);
    expect(steps.map(({ km, working }) => ({ km, working }))).toEqual([
      { km: "?km ?km ?km", working: [] },
      { km: "40km 40km 40km 40km 40km", working: ["200 ÷ 5 = 40"] },
      { km: "80km 80km 40km", working: ["200 ÷ 5 = 40", "40 · 2 = 80"] },
    ]);
    expect(steps[0]?.marks).toBe("0 h, 1 h, 2 h, 2.5 h");
    expect(steps[1]?.label).toBe("A road of 200 km that takes 2.5 hours. The road is divided into 5 half hours of 40 km each.");
    expect(steps[2]?.label).toBe("A road of 200 km that takes 2.5 hours. Each hour is 80 km of the road. The half hour at the end is 40 km.");
    expect((await answer(user, "80")).dataset.status).toBe("correct");
  });

  it("names the slips", async () => {
    const user = await practise(travelSpeed, "travel-speed-large");
    for (const [text, feedback] of [
      ["40", "Så langt kjører bilen på en halv time."],
      ["100", "ta med den halve timen"],
      ["86,96", "som desimaltall er den 0,5, ikke 0,3"],
      ["500", "Du har ganget"],
      ["197,5", "Du har trukket timene"],
      ["0,0125", "Du har delt timene på strekningen."],
      ["800", "kommaet står feil"],
      ["7", "Farten er hvor langt bilen kjører på én time."],
    ] as const)
      expect((await answer(user, text)).textContent).toContain(feedback);
  });
});

describe("the lesson and the self-check", () => {
  it("steps through an authored drive", async () => {
    const api = createFakeApi();
    const user = userEvent.setup();
    render(<StepVisual type="travel-speed" a={200} b={5} lang="nb" api={api} />);
    const next = await screen.findByTestId("step-visual-next");
    for (let i = 0; i < 2; i++) await user.click(next);
    expect(screen.getByTestId("travel-speed-solved").textContent).toBe("40 · 2 = 80");
    expect(api.calls).toContain("getVisualSteps travel-speed 200 5");
  });

  it("keeps the last half hour's mark and the km of narrow parts apart (PR 164 review)", async () => {
    const user = userEvent.setup();
    render(<StepVisual type="travel-speed" a={440} b={11} lang="en" api={createFakeApi()} />);
    await user.click(await screen.findByTestId("step-visual-next"));
    const rows = screen.getAllByTestId("travel-mark").map((mark) => [mark.textContent, Number(mark.getAttribute("y"))] as const);
    expect(rows.map(([text]) => text)).toEqual(["0 h", "1 h", "2 h", "3 h", "4 h", "5 h", "5.5 h"]);
    expect(rows.at(-1)?.[1]).toBeGreaterThan((rows.at(-2)?.[1] ?? 0) + 18);
    expect(screen.getAllByTestId("travel-km").map((km) => km.textContent)).toEqual(Array(11).fill("40"));
  });

  it("writes the question and the answer in the summary", async () => {
    const summary = await takeCheck(travelSpeed, "travel-speed-large", "40");
    expect(summary.textContent).toContain("En bil kjører 200 km på 2,5 timer.");
    expect(screen.getByTestId("check-correct-answer").textContent).toContain("80");
  });
});
