// specs/062: a decimal taken from a decimal. Practice, the columns as help with what was exchanged, the lesson's visual, and
// the self-check. The service supplies every digit and judges every answer.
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

const SMALL = "numbers.subtracting-decimals.decimal-difference-small"; // 1.2 − 0.5 = 0.7
const MEDIUM = "numbers.subtracting-decimals.decimal-difference-medium"; // 1.5 − 0.73 = 0.77
const LARGE = "numbers.subtracting-decimals.decimal-difference-large"; // 3.45 − 1.1 = 2.35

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

/** The digits of a row, an empty cell as "-". */
const row = (panel: HTMLElement, id: string) => {
  const found = within(panel).queryByTestId(`decimal-${id}`);
  return found ? [...found.querySelectorAll("td")].map((cell) => cell.textContent || "-").join(" ") : null;
};
const struck = (panel: HTMLElement) => [...panel.querySelectorAll(".mkx-decimal__struck")].map((digit) => digit.textContent).join(" ");

async function helpSteps(user: ReturnType<typeof userEvent.setup>) {
  await user.click(screen.getByTestId("toggle-help"));
  const panel = await screen.findByTestId("help-panel");
  const steps: { text: string; rows: (string | null)[]; struck: string; solved: string | null }[] = [];
  for (let i = 0; i < 3; i++) {
    await user.click(within(panel).getByTestId("help-next"));
    const previous = steps.at(-1)?.text;
    await waitFor(() => expect(within(panel).getByTestId("help-step-text").textContent).not.toBe(previous));
    steps.push({
      text: within(panel).getByTestId("help-step-text").textContent ?? "",
      rows: ["exchanged", "first", "second", "difference"].map((id) => row(panel, id)),
      struck: struck(panel),
      solved: within(panel).queryByTestId("decimal-solved")?.textContent ?? null,
    });
  }
  return { panel, steps };
}

describe("a question", () => {
  it("is written and read with each language's decimal mark, in its own order", () => {
    expect(writtenQuestion("nb", "decimal-difference", 120, 50)).toBe("1,2 − 0,5");
    expect(writtenQuestion("en", "decimal-difference", 120, 57)).toBe("1.2 − 0.57");
    expect(spokenQuestion("nb", "decimal-difference", 120, 50)).toBe("1,2 minus 0,5. Hva blir det?");
    expect(answerInputMode("decimal-difference")).toBe("decimal");
    expect(answerHint("nb", "decimal-difference")).toBe("Skriv svaret med komma, slik: 40,25");
  });
});

describe("practice", () => {
  it("fills the empty place, and exchanges only on the last step", async () => {
    const user = await practise(MEDIUM);
    expect(screen.getByTestId("prompt").querySelector("math")?.textContent).toBe("1,5−0,73=?");
    expect((await answer(user, "1,23")).textContent).toContain("må du veksle 1 fra kolonnen til venstre til ti");
    const { steps } = await helpSteps(user);
    expect(steps.map((s) => [s.rows, s.struck, s.solved])).toEqual([
      [[null, "1, 5 -", "0, 7 3", null], "", null],
      [[null, "1, 5 0", "0, 7 3", null], "", null],
      [["0 14 10", "1, 5 0", "0, 7 3", "0, 7 7"], "1 5 0", "1,5 − 0,73 = 0,77"],
    ]);
    expect(steps[1]?.text).toContain("1,5 har ingen hundredeler. Skriv en null der: 1,5 = 1,50.");
    expect((await answer(user, "0,77")).textContent).toContain("Riktig. 1,5 − 0,73 = 0,77.");
  });

  it("names the slips", async () => {
    const user = await practise(SMALL);
    for (const [text, feedback] of [
      ["1,7", "Her skal du trekke 0,5 fra 1,2."],
      ["1,3", "Du har trukket det øverste sifferet fra det nederste i en kolonne."],
      ["7", "kommaet står feil. Tenk etter omtrent hvor stort 1,2 − 0,5 må bli."],
      ["2", "Ikke riktig ennå. Skriv 0,5 under 1,2"],
    ] as const)
      expect((await answer(user, text)).textContent).toContain(feedback);
  });

  it("names its rows for a screen reader, and has none for an exchange that is not needed, in English", async () => {
    const user = await practise(LARGE, "en");
    const { panel, steps } = await helpSteps(user);
    expect(steps[2]).toMatchObject({ rows: [null, "3. 4 5", "1. 1 0", "2. 3 5"], struck: "", solved: "3.45 − 1.1 = 2.35" });
    expect(steps[2]?.text).not.toContain("exchange");
    const table = within(panel).getByRole("table", { name: "3.45 − 1.1, place by place" });
    expect(within(table).getAllByRole("rowheader").map((h) => h.querySelector(".mkx-visually-hidden")?.textContent)).toEqual(["3.45", "minus 1.1", "Difference"]);
  });
});

describe("the lesson", () => {
  it("steps through an authored difference, with a row for what was exchanged", async () => {
    const api = createFakeApi();
    const user = userEvent.setup();
    render(<StepVisual type="decimal-difference" a={143} b={63} lang="nb" api={api} />);
    const next = await screen.findByTestId("step-visual-next");
    await user.click(next);
    await user.click(next);
    expect(screen.getByTestId("decimal-solved").textContent).toBe("1,43 − 0,63 = 0,80 = 0,8");
    expect(screen.getByRole("rowheader", { name: "Etter veksling" })).toBeTruthy();
    expect(api.calls).toContain("getVisualSteps decimal-difference 143 63");
  });
});

describe("the self-check", () => {
  it("gives the right answers with a comma in its summary", async () => {
    const skill = decimalSkill(SMALL);
    const check: CheckDto = {
      id: "numbers.subtracting-decimals.check",
      version: 1,
      skill: skill.id,
      title: { nb: "Trekke fra desimaltall", en: "Subtracting decimals" },
      scope: { nb: "Trekke fra desimaltall.", en: "Subtracting decimals." },
      questions: [{ definition: SMALL, version: 1, seed: "1" }],
    };
    render(<App api={createFakeApi({ skills: [skill], checks: [check] })} initialPath={`/checks/${check.id}`} />);
    const user = userEvent.setup();
    await user.click(await screen.findByTestId("check-start"));
    await screen.findByTestId("independent-question");
    await user.type(screen.getByTestId("answer"), "1,3");
    await user.click(screen.getByTestId("check-save"));
    expect((await screen.findByTestId("check-correct-answer")).textContent).toBe("Riktig svar: 0,7");
    expect(screen.getByTestId("check-summary").textContent).toContain("1,2 − 0,5");
  });
});
