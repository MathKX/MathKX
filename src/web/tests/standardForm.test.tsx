// specs/086: numbers in standard form. Practice, the ladder of tens as help, the lesson's visual, and the self-check. The service
// supplies every number and judges every answer.
import { cleanup, render, screen, within } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { afterEach, describe, expect, it } from "vitest";
import { accessibleQuestion, answerInputMode, answerLabel, writtenQuestion } from "../src/components/math/MathExpr";
import { StepVisual } from "../src/components/math/StepVisual";
import { createFakeApi } from "./fakeApi";
import { standardForm } from "./standardFormFake";
import { answer, helpSteps, practise, takeCheck, working } from "./topicPage";

afterEach(() => {
  cleanup();
  window.localStorage.clear();
  window.history.replaceState(null, "", "/");
});

const read = (panel: HTMLElement) => ({
  numbers: within(panel).getAllByTestId("standard-form-number").map((e) => e.dataset.number),
  by: [...new Set(within(panel).queryAllByTestId("standard-form-by").map((e) => e.textContent))],
  counts: within(panel).queryAllByTestId("standard-form-count").map((e) => e.textContent),
  label: within(panel).getByRole("img").getAttribute("aria-label"),
  working: working(panel),
});

describe("a question", () => {
  it("writes the powers raised, and says them in words to a screen reader", () => {
    expect(writtenQuestion("nb", "standard-form", 45, 3, 1)).toBe("Skriv 4,5 · 10³ som et vanlig tall.");
    expect(writtenQuestion("en", "standard-form", 30, 6, 1)).toBe("Write 3 · 10⁶ as an ordinary number.");
    expect(writtenQuestion("nb", "standard-form", 32, 6, 2)).toBe("Skriv 3\u00a0200\u00a0000 på standardform, som 3,2 · 10ⁿ. Hva er n?");
    expect(writtenQuestion("nb", "standard-form", 72, -5, 2)).toBe("Skriv 0,000072 på standardform, som 7,2 · 10ⁿ. Hva er n?");
    expect(writtenQuestion("en", "standard-form", 60, -3, 2)).toBe("Write 0.006 in standard form, as 6 · 10ⁿ. What is n?");
    expect(accessibleQuestion("nb", "standard-form", 45, 3, 1)).toBe("Skriv 4,5 ganger 10 opphøyd i 3 som et vanlig tall.");
    expect(accessibleQuestion("en", "standard-form", 72, -4, 2)).toBe("Write 0.00072 in standard form, as 7.2 times 10 to the power of n. What is n?");
    expect(answerLabel("nb", "standard-form", 45, 3)).toBe("Svar");
  });

  it("has a keyboard with a minus sign", () => expect(answerInputMode("standard-form")).toBe("text"));
});

describe("practice", () => {
  it("writes a number out by way of tens, and gives it on the last step only", async () => {
    const user = await practise(standardForm, "standard-form-small");
    expect(screen.getByTestId("prompt").textContent).toContain("Skriv 4,5 · 10³ som et vanlig tall.");
    const steps = await helpSteps(user, 3, read);
    expect(steps.map(({ all: _, ...step }) => step)).toEqual([
      { numbers: ["4.5"], by: [], counts: [], label: "Tallet foran er 4,5.", working: [] },
      { numbers: ["4.5", "45", "450"], by: ["· 10"], counts: ["1", "2"], label: "Tallet foran er 4,5. Ganger du med 10, én gang om gangen, får du 45; 450. Gangene er nummerert fra 1 til 2.", working: [] },
      { numbers: ["4.5", "45", "450", "4\u00a0500"], by: ["· 10"], counts: ["1", "2", "3"], label: "Tallet foran er 4,5. Ganger du med 10, én gang om gangen, får du 45; 450; 4\u00a0500. Gangene er nummerert fra 1 til 3.", working: ["4,5 · 10³ = 4\u00a05004,5 ganger 10 opphøyd i 3 er 4\u00a0500."] },
    ]);
    // The number may be typed with a space between its thousands, as the help writes it (FR-007).
    expect((await answer(user, "4 500")).textContent).toContain("Riktig. Svaret er 4500.");
  });

  it("finds the exponent of a small number by dividing, in English", async () => {
    const user = await practise(standardForm, "standard-form-large", "en");
    const steps = await helpSteps(user, 3, read);
    const numbers = ["7.2", "0.72", "0.072", "0.0072", "0.00072"];
    const ladder = "The number in front is 7.2. Dividing by 10, one time after another, gives 0.72, 0.072, 0.0072, 0.00072.";
    expect(steps.map(({ all: _, ...step }) => step)).toEqual([
      { numbers: ["7.2"], by: [], counts: [], label: "The number in front is 7.2.", working: [] },
      { numbers, by: ["÷ 10"], counts: [], label: ladder, working: [] },
      { numbers, by: ["÷ 10"], counts: ["1", "2", "3", "4"], label: `${ladder} The times are numbered from 1 to 4.`, working: ["7.2 · 10⁻⁴ = 0.000727.2 times 10 to the power of minus 4 is 0.00072."] },
    ]);
    expect((await answer(user, "-4")).dataset.status).toBe("correct");
  });

  it("shows the number in front before the first step", async () => {
    const user = await practise(standardForm, "standard-form-medium");
    await user.click(screen.getByTestId("toggle-help"));
    expect((await screen.findAllByTestId("standard-form-number")).map((e) => e.textContent)).toEqual(["3,2"]);
  });

  it.each([
    ["standard-form-small", [["45000", "Du har satt like mange nuller"], ["450", "Sifrene er riktige"], ["135", "Du har ganget med eksponenten."], ["1000", "Det er bare potensen av 10."], ["7", "Start med tallet foran"]]],
    ["standard-form-medium", [["5", "Du har telt nullene."], ["7", "Du har telt alle sifrene."], ["-6", "Antallet er riktig, men ikke fortegnet."]]],
    ["standard-form-large", [["-3", "Du har telt nullene."], ["-5", "Du har telt desimalene."], ["4", "Antallet er riktig, men ikke fortegnet."]]],
  ] as const)("names the slips in %s", async (family, slips) => {
    const user = await practise(standardForm, family);
    for (const [text, feedback] of slips) expect((await answer(user, text)).textContent).toContain(feedback);
  });
});

describe("the lesson and the self-check", () => {
  it("steps through authored numbers", async () => {
    const api = createFakeApi();
    const user = userEvent.setup();
    render(<StepVisual type="standard-form" a={87} b={8} c={2} lang="nb" api={api} />);
    const next = await screen.findByTestId("step-visual-next");
    for (let i = 0; i < 2; i++) await user.click(next);
    expect(screen.getByTestId("standard-form-solved").firstElementChild?.textContent).toBe("8,7 · 10⁸ = 870\u00a0000\u00a0000");
    expect(api.calls).toContain("getVisualSteps standard-form 87 8 2");
  });

  it("writes the question and the answer in the summary", async () => {
    const summary = await takeCheck(standardForm, "standard-form-large", "4");
    expect(summary.textContent).toContain("Skriv 0,00072 på standardform, som 7,2 · 10ⁿ.");
    expect(summary.textContent).toContain("som 7,2 ganger 10 opphøyd i n");
    expect(screen.getByTestId("check-correct-answer").textContent).toContain("−4");
  });
});
