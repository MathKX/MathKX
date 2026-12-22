// specs/067: a decimal times 10 or 100. Practice, the place value table as help, the lesson's visual, and the self-check. The
// service supplies every digit and judges every answer.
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

const SMALL = "numbers.decimals-times-ten.decimal-shift-small"; // 0.9 · 10 = 9
const MEDIUM = "numbers.decimals-times-ten.decimal-shift-medium"; // 3.47 · 10 = 34.7
const FILL = "numbers.decimals-times-ten.decimal-shift-fill"; // 6.2 · 100 = 620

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

/** Each step of the help: its words, the rows of the table read cell by cell, and its working. */
async function helpSteps(user: ReturnType<typeof userEvent.setup>) {
  await user.click(screen.getByTestId("toggle-help"));
  const panel = await screen.findByTestId("help-panel");
  const steps: { text: string; rows: string[]; working: string | undefined }[] = [];
  for (let i = 0; i < 3; i++) {
    await user.click(within(panel).getByTestId("help-next"));
    const previous = steps.at(-1)?.text;
    await waitFor(() => expect(within(panel).getByTestId("help-step-text").textContent).not.toBe(previous));
    const table = within(panel).getByTestId("place-shift");
    steps.push({
      text: within(panel).getByTestId("help-step-text").textContent ?? "",
      rows: [...table.querySelectorAll("tbody tr")].map((row) => [...row.querySelectorAll("td")].map((cell) => cell.textContent || "_").join(" ")),
      working: within(panel).queryByTestId("shift-solved")?.textContent ?? undefined,
    });
  }
  return { panel, steps };
}

describe("a question", () => {
  it("is written and read with each language's decimal mark", () => {
    expect(writtenQuestion("nb", "decimal-shift", 350, 1000)).toBe("3,5 · 10");
    expect(writtenQuestion("en", "decimal-shift", 7, 10000)).toBe("0.07 · 100");
    expect(spokenQuestion("nb", "decimal-shift", 350, 1000)).toContain("3,5 ganger 10");
    expect(spokenQuestion("en", "decimal-shift", 350, 1000)).toContain("3.5 times 10");
    expect(answerInputMode("decimal-shift")).toBe("decimal");
    expect(answerHint("nb", "decimal-shift")).toBe("Skriv svaret med komma, slik: 40,25");
  });
});

describe("practice", () => {
  it("writes the digits in a table, moves them, and reads the answer only on the last step", async () => {
    const user = await practise(MEDIUM);
    expect(screen.getByTestId("prompt").querySelector("math")?.textContent).toBe("3,47·10=?");
    expect((await answer(user, "3,470")).textContent).toContain("Det er det samme tallet som 3,47.");
    const { panel, steps } = await helpSteps(user);
    expect(steps.map(({ rows, working }) => ({ rows, working }))).toEqual([
      { rows: ["_ 3, 4 7"], working: undefined },
      { rows: ["_ 3, 4 7", "_ ← ← ←"], working: undefined },
      { rows: ["_ 3, 4 7", "_ ← ← ←", "3 4, 7 _"], working: "3,47 · 10 = 34,7" },
    ]);
    expect(steps[1]?.text).toContain("Da flytter hvert siffer én plass til venstre.");
    // Each row and column has a name, and the arrows are told in words.
    const table = within(panel).getByRole("table", { name: "3,47 · 10 i en tabell med plassene." });
    expect(within(table).getAllByRole("columnheader").map((h) => h.textContent?.replaceAll("\u00ad", ""))).toEqual(["Tiere", "Enere", "Tideler", "Hundredeler"]);
    expect(within(table).getAllByRole("rowheader").map((h) => h.querySelector(".mkx-visually-hidden")?.textContent)).toEqual(["3,47", "Hvert siffer flytter én plass til venstre.", "Svaret"]);
    expect((await answer(user, "34,7")).textContent).toContain("Riktig. 3,47 · 10 = 34,7.");
  });

  it("names the slips", async () => {
    const user = await practise(FILL);
    for (const [text, feedback] of [
      ["0,062", "Svaret ditt er mindre enn 6,2. Når du ganger med 100, skal tallet bli større."],
      ["62", "Tell nullene i 100."],
      ["600,2", "Du har bare ganget det som står foran kommaet."],
      ["106,2", "Du har lagt sammen tallene. Her skal du gange 6,2 med 100."],
      ["600", "Ikke riktig ennå. Skriv 6,2 i en tabell"],
    ] as const)
      expect((await answer(user, text)).textContent).toContain(feedback);
  });

  it("fills the empty ones place with a zero, in English", async () => {
    const user = await practise(FILL, "en");
    const { steps } = await helpSteps(user);
    expect(steps[1]?.text).toContain("each digit moves two places to the left.");
    expect(steps[2]).toMatchObject({ rows: ["_ _ 6. 2", "_ _ ←← ←←", "6 2 0 _"], working: "6.2 · 100 = 620" });
    expect(steps[2]?.text).toContain("so you write 0 there.");
  });

  it("does not move the zero before the first digit", async () => {
    const user = await practise(SMALL);
    const { steps } = await helpSteps(user);
    expect(steps[2]?.rows).toEqual(["0, 9", "_ ←", "9 _"]);
  });
});

describe("the lesson", () => {
  it("steps through an authored product", async () => {
    const api = createFakeApi();
    const user = userEvent.setup();
    render(<StepVisual type="decimal-shift" a={460} b={10000} lang="nb" api={api} />);
    const next = await screen.findByTestId("step-visual-next");
    await user.click(next);
    await user.click(next);
    expect(screen.getByTestId("shift-solved").textContent).toBe("4,6 · 100 = 460");
    expect(api.calls).toContain("getVisualSteps decimal-shift 460 10000");
  });
});

describe("the self-check", () => {
  it("gives the right answers with a comma in its summary", async () => {
    const skill = decimalSkill(MEDIUM);
    const check: CheckDto = {
      id: "numbers.decimals-times-ten.check",
      version: 1,
      skill: skill.id,
      title: { nb: "Gange desimaltall med 10 og 100", en: "Multiplying decimals by 10 and 100" },
      scope: { nb: "Gange med 10 og 100.", en: "Multiplying by 10 and 100." },
      questions: [{ definition: MEDIUM, version: 1, seed: "1" }],
    };
    render(<App api={createFakeApi({ skills: [skill], checks: [check] })} initialPath={`/checks/${check.id}`} />);
    const user = userEvent.setup();
    await user.click(await screen.findByTestId("check-start"));
    await screen.findByTestId("independent-question");
    await user.type(screen.getByTestId("answer"), "9");
    await user.click(screen.getByTestId("check-save"));
    expect((await screen.findByTestId("check-correct-answer")).textContent).toBe("Riktig svar: 34,7");
    expect(screen.getByTestId("check-summary").textContent).toContain("3,47 · 10");
  });
});
