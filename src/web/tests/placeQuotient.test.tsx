// specs/068: a number divided by 10 or 100. Practice, the place value table as help, the lesson's visual, and the self-check. The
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

const SMALL = "numbers.dividing-by-ten.place-quotient-small"; // 45 : 10 = 4.5
const MEDIUM = "numbers.dividing-by-ten.place-quotient-medium"; // 40.6 : 10 = 4.06
const FILL = "numbers.dividing-by-ten.place-quotient-fill"; // 6 : 100 = 0.06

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
  it("is written and read with each language's division sign and decimal mark", () => {
    expect(writtenQuestion("nb", "place-quotient", 2460, 1000)).toBe("24,6 : 10");
    expect(writtenQuestion("en", "place-quotient", 800, 10000)).toBe("8 ÷ 100");
    expect(spokenQuestion("nb", "place-quotient", 2460, 1000)).toContain("24,6 delt på 10");
    expect(spokenQuestion("en", "place-quotient", 2460, 1000)).toContain("24.6 divided by 10");
    expect(answerInputMode("place-quotient")).toBe("decimal");
    expect(answerHint("nb", "place-quotient")).toBe("Skriv svaret med komma, slik: 40,25");
  });
});

describe("practice", () => {
  it("writes the digits in a table, moves them to the right, and reads the answer only on the last step", async () => {
    const user = await practise(MEDIUM);
    expect(screen.getByTestId("prompt").querySelector("math")?.textContent).toBe("40,6:10=?");
    expect((await answer(user, "406")).textContent).toContain("Svaret ditt er større enn 40,6. Når du deler på 10, skal tallet bli mindre.");
    const { panel, steps } = await helpSteps(user);
    expect(steps.map(({ rows, working }) => ({ rows, working }))).toEqual([
      { rows: ["4 0, 6 _"], working: undefined },
      { rows: ["4 0, 6 _", "→ → → _"], working: undefined },
      { rows: ["4 0, 6 _", "→ → → _", "_ 4, 0 6"], working: "40,6 : 10 = 4,06" },
    ]);
    expect(steps[1]?.text).toContain("Da flytter hvert siffer én plass til høyre.");
    // Each row and column has a name, and the arrows are told in words.
    const table = within(panel).getByRole("table", { name: "40,6 : 10 i en tabell med plassene." });
    expect(within(table).getAllByRole("columnheader").map((h) => h.textContent?.replaceAll("\u00ad", ""))).toEqual(["Tiere", "Enere", "Tideler", "Hundredeler"]);
    expect(within(table).getAllByRole("rowheader").map((h) => h.querySelector(".mkx-visually-hidden")?.textContent)).toEqual(["40,6", "Hvert siffer flytter én plass til høyre.", "Svaret"]);
    expect((await answer(user, "4,06")).textContent).toContain("Riktig. 40,6 : 10 = 4,06.");
  });

  it("names the slips", async () => {
    const user = await practise(MEDIUM);
    for (const [text, feedback] of [
      ["40,60", "Det er det samme tallet som 40,6."],
      ["0,406", "Tell nullene i 10."],
      ["4,6", "Nullen inne i 40,6 er borte."],
      ["4", "Svaret ditt mangler noe på slutten."],
      ["30,6", "Du har trukket 10 fra 40,6."],
      ["5", "Ikke riktig ennå. Skriv 40,6 i en tabell"],
    ] as const)
      expect((await answer(user, text)).textContent).toContain(feedback);
  });

  it("fills the empty places with zeros, in English", async () => {
    const user = await practise(FILL, "en");
    const { steps } = await helpSteps(user);
    expect(steps[1]?.text).toContain("each digit moves two places to the right.");
    expect(steps[2]).toMatchObject({ rows: ["6 _ _", "→→ _ _", "0. 0 6"], working: "6 ÷ 100 = 0.06" });
    expect(steps[2]?.text).toContain("neither ones nor tenths left, so you write 0 there.");
  });

  it("writes no decimal mark after a whole number", async () => {
    const user = await practise(SMALL);
    const { steps } = await helpSteps(user);
    expect(steps[2]?.rows).toEqual(["4 5 _", "→ → _", "_ 4, 5"]);
  });
});

describe("the lesson", () => {
  it("steps through an authored quotient", async () => {
    const api = createFakeApi();
    const user = userEvent.setup();
    render(<StepVisual type="place-quotient" a={800} b={10000} lang="nb" api={api} />);
    const next = await screen.findByTestId("step-visual-next");
    await user.click(next);
    await user.click(next);
    expect(screen.getByTestId("shift-solved").textContent).toBe("8 : 100 = 0,08");
    expect(api.calls).toContain("getVisualSteps place-quotient 800 10000");
  });
});

describe("the self-check", () => {
  it("gives the right answers with a comma in its summary", async () => {
    const skill = decimalSkill(MEDIUM);
    const check: CheckDto = {
      id: "numbers.dividing-by-ten.check",
      version: 1,
      skill: skill.id,
      title: { nb: "Dele på 10 og 100", en: "Dividing by 10 and 100" },
      scope: { nb: "Dele på 10 og 100.", en: "Dividing by 10 and 100." },
      questions: [{ definition: MEDIUM, version: 1, seed: "1" }],
    };
    render(<App api={createFakeApi({ skills: [skill], checks: [check] })} initialPath={`/checks/${check.id}`} />);
    const user = userEvent.setup();
    await user.click(await screen.findByTestId("check-start"));
    await screen.findByTestId("independent-question");
    await user.type(screen.getByTestId("answer"), "9");
    await user.click(screen.getByTestId("check-save"));
    expect((await screen.findByTestId("check-correct-answer")).textContent).toBe("Riktig svar: 4,06");
    expect(screen.getByTestId("check-summary").textContent).toContain("40,6 : 10");
  });
});
