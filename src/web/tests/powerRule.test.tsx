// specs/085: powers of the same base multiplied or divided. Practice, the rows of factors as help, the lesson's visual, and the
// self-check. The service supplies every number and judges every answer.
import { cleanup, render, screen, within } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { afterEach, describe, expect, it } from "vitest";
import { App } from "../src/App";
import { accessibleQuestion, answerLabel, writtenQuestion } from "../src/components/math/MathExpr";
import { StepVisual } from "../src/components/math/StepVisual";
import { createFakeApi } from "./fakeApi";
import { powerRule } from "./powerRuleFake";
import { topicSkill } from "./topicFake";
import { answer, helpSteps, practise, takeCheck, working } from "./topicPage";

afterEach(() => {
  cleanup();
  window.localStorage.clear();
  window.history.replaceState(null, "", "/");
});

const read = (panel: HTMLElement) => ({
  powers: within(panel).getAllByTestId("power-rule-power").map((e) => e.textContent),
  plain: within(panel).queryAllByTestId("power-rule-factor").length,
  marked: within(panel).queryAllByTestId("power-rule-marked").length,
  crossed: within(panel).queryAllByTestId("power-rule-crossed").length,
  counts: within(panel).queryAllByTestId("power-rule-count").map((e) => e.textContent),
  label: within(panel).getByRole("img").getAttribute("aria-label"),
  working: working(panel),
});

describe("a question", () => {
  it("writes the exponents raised, and says them in words to a screen reader", () => {
    expect(writtenQuestion("nb", "power-rule", 2, 3, 4)).toBe("Skriv 2³ · 2⁴ som én potens med grunntallet 2. Hva blir eksponenten?");
    expect(writtenQuestion("nb", "power-rule", 10, 9, -7)).toBe("Skriv 10⁹ : 10⁷ som én potens med grunntallet 10. Hva blir eksponenten?");
    expect(writtenQuestion("en", "power-rule", 5, 6, -2)).toBe("Write 5⁶ ÷ 5² as one power with the base 5. What is the exponent?");
    expect(accessibleQuestion("nb", "power-rule", 2, 3, 4)).toBe("Skriv 2 opphøyd i 3 ganger 2 opphøyd i 4 som én potens med grunntallet 2. Hva blir eksponenten?");
    expect(accessibleQuestion("en", "power-rule", 5, 6, -2)).toBe("Write 5 to the power of 6 divided by 5 to the power of 2 as one power with the base 5. What is the exponent?");
    expect(answerLabel("nb", "power-rule", 3, 4)).toBe("Svar");
  });
});

describe("practice", () => {
  it("counts the factors of powers multiplied, and gives the exponent on the last step only", async () => {
    const user = await practise(powerRule, "power-rule-small");
    expect(screen.getByTestId("prompt").textContent).toContain("Skriv 2³ · 2⁴ som én potens");
    const steps = await helpSteps(user, 3, read);
    const rows = "To rader med faktorer som skal ganges sammen. Den første har 3 faktorer, og den andre har 4. Hver faktor er 2.";
    const shown = { powers: ["2³", "2⁴"], crossed: 0 };
    expect(steps.map(({ all: _, ...step }) => step)).toEqual([
      { ...shown, plain: 7, marked: 0, counts: [], label: rows, working: [] },
      { ...shown, plain: 7, marked: 0, counts: ["3 faktorer", "4 faktorer"], label: rows, working: [] },
      { ...shown, plain: 0, marked: 7, counts: ["3 faktorer", "4 faktorer"], label: `${rows} Det er 7 faktorer til sammen.`, working: ["3 + 4 = 7", "2³ · 2⁴ = 2⁷2 opphøyd i 3 ganger 2 opphøyd i 4 er 2 opphøyd i 7."] },
    ]);
    expect((await answer(user, "7")).textContent).toContain("Riktig. Eksponenten blir 7.");
  });

  it("crosses out factors of powers divided, in English", async () => {
    const user = await practise(powerRule, "power-rule-large", "en");
    const steps = await helpSteps(user, 3, read);
    const rows = "A fraction. There are 6 factors over the line and 2 under it. Each factor is 5.";
    const crossed = `${rows} 2 factors are crossed out over the line, and 2 under it.`;
    const counts = ["6 factors", "2 factors"];
    const powers = ["5⁶", "5²"];
    expect(steps.map(({ all: _, ...step }) => step)).toEqual([
      { powers, plain: 8, marked: 0, crossed: 0, counts: [], label: rows, working: [] },
      { powers, plain: 8, marked: 0, crossed: 4, counts, label: crossed, working: [] },
      { powers, plain: 4, marked: 4, crossed: 4, counts, label: `${crossed} There are 4 factors left over the line.`, working: ["6 − 2 = 4", "5⁶ ÷ 5² = 5⁴5 to the power of 6 divided by 5 to the power of 2 is 5 to the power of 4."] },
    ]);
    expect((await answer(user, "4")).dataset.status).toBe("correct");
  });

  it("shows the question's own powers before the first step", async () => {
    const user = await practise(powerRule, "power-rule-large");
    await user.click(screen.getByTestId("toggle-help"));
    expect(await screen.findByTestId("power-rule-line")).toBeTruthy();
    expect(screen.getAllByTestId("power-rule-power").map((e) => e.textContent)).toEqual(["5⁶", "5²"]);
    expect(screen.queryByTestId("power-rule-crossed")).toBeNull();
  });

  it.each([
    ["power-rule-small", [["12", "Du har ganget eksponentene."], ["1", "Du har trukket fra."], ["3", "Det er eksponenten til bare én av potensene."], ["128", "Så mye er hele potensen verdt."], ["8", "Når du deler, stryker du like mange"]]],
    ["power-rule-large", [["3", "Du har delt eksponentene."], ["8", "Du har lagt sammen."], ["6", "Det er eksponenten til bare én av potensene."], ["625", "Så mye er hele potensen verdt."]]],
  ] as const)("names the slips in %s", async (family, slips) => {
    const user = await practise(powerRule, family);
    for (const [text, feedback] of slips) expect((await answer(user, text)).textContent).toContain(feedback);
  });
});

describe("the lesson and the self-check", () => {
  it("steps through authored numbers", async () => {
    const api = createFakeApi();
    const user = userEvent.setup();
    render(<StepVisual type="power-rule" a={10} b={7} c={-5} lang="nb" api={api} />);
    const next = await screen.findByTestId("step-visual-next");
    for (let i = 0; i < 2; i++) await user.click(next);
    // Written for the eye, and said in words to a screen reader (PR 168 review).
    expect([...screen.getByTestId("power-rule-solved").children].map((part) => [part.textContent, part.getAttribute("aria-hidden")])).toEqual([["10⁷ : 10⁵ = 10²", "true"], ["10 opphøyd i 7 delt på 10 opphøyd i 5 er 10 opphøyd i 2.", null]]);
    expect(api.calls).toContain("getVisualSteps power-rule 10 7 -5");
  });

  it("says the question in words in the notice before a lesson that shows its answer (PR 168 review)", async () => {
    const api = createFakeApi({ skills: [topicSkill(powerRule, "power-rule-large")], lessonPractice: [{ definition: `${powerRule.skill}.power-rule-large`, version: 1, skill: powerRule.skill }] });
    const disclosing = { ...api, getInstance: async (...identity: Parameters<typeof api.getInstance>) => ({ ...(await api.getInstance(...identity)), lessons: [{ id: "number-bonds-to-ten", discloses: true }] }) };
    render(<App api={disclosing} initialPath={`/practice/${powerRule.skill}`} />);
    await userEvent.setup().click(await screen.findByTestId("to-lesson"));
    const title = (question: string) => `Leksjonen viser svaret på Skriv ${question} som én potens med grunntallet 5. Hva blir eksponenten?`;
    const heading = within(await screen.findByTestId("lesson-gate")).getByRole("heading", { name: title("5 opphøyd i 6 delt på 5 opphøyd i 2") });
    expect(heading.querySelector("[aria-hidden]")?.textContent).toBe(title("5⁶ : 5²"));
  });

  it("writes the question and the answer in the summary", async () => {
    const summary = await takeCheck(powerRule, "power-rule-large", "3");
    expect(summary.textContent).toContain("Skriv 5⁶ : 5² som én potens med grunntallet 5.");
    expect(summary.textContent).toContain("Skriv 5 opphøyd i 6 delt på 5 opphøyd i 2");
    expect(screen.getByTestId("check-correct-answer").textContent).toContain("4");
  });
});
