// specs/080: the time from a distance and a speed. Practice, the road as help, the lesson's visual, and the self-check. The service
// supplies every number and judges every answer.
import { cleanup, render, screen, within } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { afterEach, describe, expect, it } from "vitest";
import { accessibleQuestion, answerHint, answerInputMode, answerLabel, spokenQuestion, writtenQuestion } from "../src/components/math/MathExpr";
import { StepVisual } from "../src/components/math/StepVisual";
import { createFakeApi } from "./fakeApi";
import { travelTime } from "./travelTimeFake";
import { answer, helpSteps, practise, takeCheck, working } from "./topicPage";

afterEach(() => {
  cleanup();
  window.localStorage.clear();
  window.history.replaceState(null, "", "/");
});

const read = (panel: HTMLElement) => ({
  hours: within(panel).queryAllByTestId("travel-hour").length,
  km: within(panel).queryAllByTestId("travel-km").map((km) => km.textContent),
  marks: within(panel).queryAllByTestId("travel-mark").map((mark) => mark.textContent),
  label: within(panel).getByRole("img").getAttribute("aria-label"),
  working: working(panel),
});

describe("a question", () => {
  it("is asked in words, and answered in hours", () => {
    expect(spokenQuestion("nb", "travel-time", 180, 60)).toBe("En bil skal kjøre 180 kilometer. Farten er 60 kilometer i timen. Hvor mange timer tar turen?");
    expect(accessibleQuestion("en", "travel-time", 180, 60)).toBe("A car is to drive 180 kilometres. Its speed is 60 kilometres an hour. How many hours does the trip take?");
    expect(writtenQuestion("nb", "travel-time", 180, 60)).toBe("En bil skal kjøre 180 km. Farten er 60 km/t. Hvor mange timer tar turen?");
    expect(writtenQuestion("en", "travel-time", 180, 60)).toBe("A car is to drive 180 km. Its speed is 60 km/h. How many hours does the trip take?");
    expect(answerLabel("nb", "travel-time")).toBe("Svar i timer");
    expect(answerHint("en", "travel-time")).toBe("Write half hours as a decimal, like this: 7.5");
    expect(answerInputMode("travel-time")).toBe("decimal");
  });
});

describe("practice", () => {
  it("marks the first hour, and cuts the road into hours only on the last step", async () => {
    const user = await practise(travelTime, "travel-time-small");
    expect(screen.getByTestId("prompt").textContent).toContain("Hvor mange timer tar turen?");
    const steps = await helpSteps(user, 3, read);
    const road = "En vei på 180 km. Bilen kjører med farten 60 km/t.";
    expect(steps.map(({ all: _, ...step }) => step)).toEqual([
      { hours: 0, km: [], marks: [], label: road, working: [] },
      { hours: 1, km: ["60km"], marks: ["0 t", "1 t"], label: `${road} Den første timen er merket. Den er 60 km av veien.`, working: ["180 : 60 = ?"] },
      { hours: 3, km: ["60km", "60km", "60km"], marks: ["0 t", "1 t", "2 t", "3 t"], label: `${road} Veien er delt i 3 timer på 60 km hver.`, working: ["180 : 60 = 3"] },
    ]);
    expect((await answer(user, "3 timer")).textContent).toContain("Riktig. Turen tar 3 timer.");
  });

  it("shows the half hour that is left, in English", async () => {
    const user = await practise(travelTime, "travel-time-large", "en");
    const last = (await helpSteps(user, 3, read))[2];
    expect(last?.km).toEqual(["80km", "80km", "40km"]);
    expect(screen.getAllByTestId("travel-rest")).toHaveLength(1);
    expect(last?.label).toBe("A road of 200 km. The car drives at 80 km/h. The road is divided into 2 hours of 80 km each. At the end, 40 km is left, which takes half an hour.");
    expect(last?.working).toEqual(["200 ÷ 80 = 2.5"]);
    expect((await answer(user, "2.5 hours")).dataset.status).toBe("correct");
  });

  it("names the slips", async () => {
    const user = await practise(travelTime, "travel-time-large");
    for (const [text, feedback] of [
      ["2,3", "En time har 60 minutter, ikke 100."],
      ["2", "Ta med den halve timen"],
      ["16000", "Du har ganget"],
      ["120", "Du har trukket farten"],
      ["0,4", "Du har delt farten på strekningen."],
      ["25", "kommaet står feil"],
      ["7", "Del strekningen på farten"],
    ] as const)
      expect((await answer(user, text)).textContent).toContain(feedback);
  });
});

describe("the lesson and the self-check", () => {
  it("steps through an authored drive", async () => {
    const api = createFakeApi();
    const user = userEvent.setup();
    render(<StepVisual type="travel-time" a={200} b={80} lang="nb" api={api} />);
    const next = await screen.findByTestId("step-visual-next");
    for (let i = 0; i < 2; i++) await user.click(next);
    expect(screen.getByTestId("travel-solved").textContent).toBe("200 : 80 = 2,5");
    expect(api.calls).toContain("getVisualSteps travel-time 200 80");
  });

  it("writes the question and the answer in the summary", async () => {
    const summary = await takeCheck(travelTime, "travel-time-large", "2,3");
    expect(summary.textContent).toContain("En bil skal kjøre 200 km.");
    expect(screen.getByTestId("check-correct-answer").textContent).toContain("2,5");
  });
});
