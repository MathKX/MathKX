// specs/064: a decimal divided by a whole number or a decimal. Practice, the bar as help, the lesson's visual, and the
// self-check. The service supplies every number and judges every answer.
import { cleanup, render, screen, waitFor, within } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { afterEach, describe, expect, it } from "vitest";
import type { CheckDto } from "../src/api/types";
import { App } from "../src/App";
import { answerHint, answerInputMode, spokenQuestion, writtenQuestion } from "../src/components/math/MathExpr";
import { StepVisual } from "../src/components/math/StepVisual";
import { decimalSkill } from "./decimalFake";
import { createFakeApi } from "./fakeApi";

afterEach(() => {
  cleanup();
  window.localStorage.clear();
  window.history.replaceState(null, "", "/");
});

const SMALL = "numbers.dividing-decimals.decimal-quotient-small"; // 3.6 : 4 = 0.9
const MEDIUM = "numbers.dividing-decimals.decimal-quotient-medium"; // 2.4 : 0.8 = 3
const LARGE = "numbers.dividing-decimals.decimal-quotient-large"; // 7.7 : 1.1 = 7

async function practise(definition: string, lang?: "en") {
  if (lang) window.localStorage.setItem("mathkx.language.v1", lang);
  const skill = decimalSkill(definition);
  render(<App api={createFakeApi({ skills: [skill] })} initialPath={`/practice/${skill.id}`} />);
  await screen.findByTestId("prompt");
  return userEvent.setup();
}

async function answer(user: ReturnType<typeof userEvent.setup>, text: string) {
  const field = screen.getByTestId("answer");
  await user.clear(field);
  await user.type(field, text);
  await user.click(screen.getByTestId("check"));
  return screen.findByTestId("result");
}

/** Each step of the help: its words, whether the bar is cut, how it is described, and its working. */
async function helpSteps(user: ReturnType<typeof userEvent.setup>) {
  await user.click(screen.getByTestId("toggle-help"));
  const panel = await screen.findByTestId("help-panel");
  const steps: { text: string; cut: boolean; label: string | null; working: string[] }[] = [];
  for (let i = 0; i < 3; i++) {
    await user.click(within(panel).getByTestId("help-next"));
    const previous = steps.at(-1)?.text;
    await waitFor(() => expect(within(panel).getByTestId("help-step-text").textContent).not.toBe(previous));
    steps.push({
      text: within(panel).getByTestId("help-step-text").textContent ?? "",
      cut: within(panel).queryByTestId("bar-cuts") !== null,
      label: within(panel).getByRole("img").getAttribute("aria-label"),
      working: [...(within(panel).queryByTestId("bar-working")?.querySelectorAll("li") ?? [])].map((li) => li.textContent ?? ""),
    });
  }
  return { panel, steps };
}

describe("a question", () => {
  it("is written and read with each language's decimal mark and division sign", () => {
    expect(writtenQuestion("nb", "decimal-quotient", 120, 300)).toBe("1,2 : 3");
    expect(writtenQuestion("en", "decimal-quotient", 200, 40)).toBe("2 ÷ 0.4");
    expect(spokenQuestion("nb", "decimal-quotient", 120, 30)).toBe("1,2 delt på 0,3. Hva blir det?");
    expect(spokenQuestion("en", "decimal-quotient", 120, 30)).toContain("1.2 divided by 0.3");
    expect(answerInputMode("decimal-quotient")).toBe("decimal");
    expect(answerHint("nb", "decimal-quotient")).toBe("Skriv svaret med komma, slik: 40,25");
  });
});

describe("practice", () => {
  it("draws the bar, cuts it into pieces, and counts them only on the last step", async () => {
    const user = await practise(MEDIUM);
    expect(screen.getByTestId("prompt").querySelector("math")?.textContent).toBe("2,4:0,8=?");
    expect((await answer(user, "0,3")).textContent).toContain("Her skal du finne hvor mange ganger 0,8 går opp i 2,4.");
    const { panel, steps } = await helpSteps(user);
    const drawn = "En stripe på 2,4, delt i 24 tideler.";
    expect(steps.map(({ cut, label, working }) => ({ cut, label, working }))).toEqual([
      { cut: false, label: drawn, working: [] },
      { cut: true, label: `${drawn} Den er delt i biter på 8 tideler.`, working: [] },
      { cut: true, label: `${drawn} Den er delt i biter på 8 tideler. Det er 3 biter.`, working: ["I tideler: 24 : 8 = 3", "2,4 : 0,8 = 3"] },
    ]);
    expect(steps[0]?.text).toContain("2,4 er 24 tideler, og 0,8 er 8 tideler.");
    expect(within(panel).getAllByTestId("bar-number").map((n) => n.textContent)).toEqual(["1", "2", "3"]);
    expect(within(panel).getByTestId("bar-piece").textContent).toBe("0,8");
    expect((await answer(user, "3")).textContent).toContain("Riktig. 2,4 : 0,8 = 3.");
  });

  it("names the slips", async () => {
    const user = await practise(LARGE);
    for (const [text, feedback] of [
      ["8,47", "Du har ganget tallene. Her skal du dele 7,7 på 1,1."],
      ["6,6", "Du har trukket 1,1 fra 7,7."],
      ["70", "kommaet står feil. Gang svaret med 1,1, og se om du får 7,7."],
      ["5", "Ikke riktig ennå. Gjør 7,7 om til tideler"],
    ] as const)
      expect((await answer(user, text)).textContent).toContain(feedback);
  });

  it("shares into equal parts when the other number is whole, in English", async () => {
    const user = await practise(SMALL, "en");
    expect((await answer(user, "9")).textContent).toContain("You found how many tenths each part gets.");
    const { panel, steps } = await helpSteps(user);
    expect(steps[1]).toMatchObject({ cut: true, label: "A bar of 3.6, marked in 36 tenths. It is cut into 4 equal parts.", working: [] });
    expect(steps[2]?.text).toContain("each part is 9 tenths. 3.6 ÷ 4 = 0.9.");
    expect(steps[2]?.working).toEqual(["In tenths: 36 ÷ 4 = 9", "3.6 ÷ 4 = 0.9"]);
    // 35 marks between the tenths and 3 cuts between the parts; the size of a part is named, and the parts are not numbered.
    expect(["bar-ticks", "bar-cuts"].map((id) => within(panel).getByTestId(id).getAttribute("d")?.match(/M/g)?.length)).toEqual([35, 3]);
    expect(within(panel).getByTestId("bar-piece").textContent).toBe("0.9");
    expect(within(panel).queryByTestId("bar-number")).toBeNull();
  });

  it("does not name the size of a part before the last step", async () => {
    const user = await practise(SMALL);
    await user.click(screen.getByTestId("toggle-help"));
    const panel = await screen.findByTestId("help-panel");
    await user.click(within(panel).getByTestId("help-next"));
    await user.click(within(panel).getByTestId("help-next"));
    await within(panel).findByTestId("bar-cuts");
    expect(within(panel).queryByTestId("bar-piece")).toBeNull();
  });
});

describe("the lesson", () => {
  it("steps through an authored quotient", async () => {
    const api = createFakeApi();
    const user = userEvent.setup();
    render(<StepVisual type="decimal-quotient" a={120} b={20} lang="nb" api={api} />);
    const next = await screen.findByTestId("step-visual-next");
    await user.click(next);
    await user.click(next);
    expect(screen.getByTestId("bar-solved").textContent).toBe("1,2 : 0,2 = 6");
    expect(api.calls).toContain("getVisualSteps decimal-quotient 120 20");
  });
});

describe("the self-check", () => {
  it("gives the right answers with a comma in its summary", async () => {
    const skill = decimalSkill(SMALL);
    const check: CheckDto = {
      id: "numbers.dividing-decimals.check",
      version: 1,
      skill: skill.id,
      title: { nb: "Dele desimaltall", en: "Dividing decimals" },
      scope: { nb: "Dele desimaltall.", en: "Dividing decimals." },
      questions: [{ definition: SMALL, version: 1, seed: "1" }],
    };
    render(<App api={createFakeApi({ skills: [skill], checks: [check] })} initialPath={`/checks/${check.id}`} />);
    const user = userEvent.setup();
    await user.click(await screen.findByTestId("check-start"));
    await screen.findByTestId("independent-question");
    await user.type(screen.getByTestId("answer"), "9");
    await user.click(screen.getByTestId("check-save"));
    expect((await screen.findByTestId("check-correct-answer")).textContent).toBe("Riktig svar: 0,9");
    expect(screen.getByTestId("check-summary").textContent).toContain("3,6 : 4");
  });
});
