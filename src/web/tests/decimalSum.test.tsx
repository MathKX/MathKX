// specs/061: a decimal plus a decimal. Practice, the columns as help, the lesson's visual, and the self-check. The service
// supplies every digit and judges every answer; the app writes them with the language's decimal mark.
import { cleanup, render, screen, waitFor, within } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { afterEach, describe, expect, it } from "vitest";
import type { CheckDto } from "../src/api/types";
import { App } from "../src/App";
import { decimalText } from "../src/components/math/Decimals";
import { accessibleQuestion, answerHint, answerInputMode, spokenQuestion, writtenQuestion } from "../src/components/math/MathExpr";
import { StepVisual } from "../src/components/math/StepVisual";
import { localDecimal, translate } from "../src/i18n";
import { listAnswers } from "../src/state/observations";
import { pairKey } from "../src/state/selection";
import { decimalSkill } from "./decimalFake";
import { createFakeApi } from "./fakeApi";

afterEach(() => {
  cleanup();
  window.localStorage.clear();
  window.history.replaceState(null, "", "/");
});

const SMALL = "numbers.adding-decimals.decimal-sum-small"; // 0.7 + 0.5 = 1.2
const MEDIUM = "numbers.adding-decimals.decimal-sum-medium"; // 0.3 + 0.25 = 0.55
const LARGE = "numbers.adding-decimals.decimal-sum-large"; // 2.46 + 1.8 = 4.26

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

/** The digits of a row, an empty cell as "-", without what only a screen reader hears. */
const row = (panel: HTMLElement, id: string) => {
  const found = within(panel).queryByTestId(`decimal-${id}`);
  return found ? [...found.querySelectorAll("td")].map((cell) => cell.textContent || "-").join(" ") : null;
};

async function helpSteps(user: ReturnType<typeof userEvent.setup>) {
  await user.click(screen.getByTestId("toggle-help"));
  const panel = await screen.findByTestId("help-panel");
  const steps: { text: string; rows: (string | null)[]; solved: string | null }[] = [];
  for (let i = 0; i < 3; i++) {
    await user.click(within(panel).getByTestId("help-next"));
    const previous = steps.at(-1)?.text;
    await waitFor(() => expect(within(panel).getByTestId("help-step-text").textContent).not.toBe(previous));
    steps.push({
      text: within(panel).getByTestId("help-step-text").textContent ?? "",
      rows: ["carried", "first", "second", "sum"].map((id) => row(panel, id)),
      solved: within(panel).queryByTestId("decimal-solved")?.textContent ?? null,
    });
  }
  return { panel, steps };
}

describe("a decimal", () => {
  it.each([
    [30, 100, "0.3"],
    [25, 100, "0.25"],
    [5, 100, "0.05"],
    [100, 100, "1"],
    [998, 100, "9.98"],
    [12, 10, "1.2"],
    [7, 1, "7"],
  ])("writes %i over %i as %s", (value, denominator, text) => expect(decimalText(value, denominator)).toBe(text));

  it("has the language's mark, and leaves other text alone", () => {
    expect([localDecimal("nb", "1.25"), localDecimal("en", "1.25"), localDecimal("nb", "-0.5"), localDecimal("nb", "3/4"), localDecimal("nb", "1.2.3")]).toEqual(["1,25", "1.25", "-0,5", "3/4", "1.2.3"]);
  });

  it("is quoted as the learner wrote it", () => {
    expect(translate("nb", "feedback.invalid.notADecimal", { text: "1.25" })).toContain("«1.25»");
    expect(translate("nb", "feedback.decsum.correct", { a: "0.7", b: "0.5", x: "1.20" })).toBe("Riktig. 0,7 + 0,5 = 1,20.");
  });

  it("is listed with semicolons, since a comma may be inside it", () => {
    expect(listAnswers("decimal-sum", ["0,12", "1,2"])).toBe("0,12; 1,2");
    expect(listAnswers("addition", ["7", "8"])).toBe("7, 8");
  });
});

describe("a question", () => {
  it("is written and read with each language's decimal mark", () => {
    expect(writtenQuestion("nb", "decimal-sum", 30, 25)).toBe("0,3 + 0,25");
    expect(writtenQuestion("en", "decimal-sum", 30, 25)).toBe("0.3 + 0.25");
    expect(spokenQuestion("nb", "decimal-sum", 30, 25)).toContain("0,3 pluss 0,25");
    expect(spokenQuestion("en", "decimal-sum", 30, 25)).toContain("0.3 plus 0.25");
    expect(accessibleQuestion("nb", "decimal-sum", 30, 25)).toBe("0,3 + 0,25");
    expect(answerInputMode("decimal-sum")).toBe("decimal");
    expect([answerHint("nb", "decimal-sum"), answerHint("en", "decimal-sum")]).toEqual(["Skriv svaret med komma, slik: 40,25", "Write the answer with a decimal point, like this: 40.25"]);
  });

  it("is the same the other way round", () => {
    expect(pairKey(30, 25, undefined, undefined, "decimal-sum")).toBe(pairKey(25, 30, undefined, undefined, "decimal-sum"));
  });
});

describe("practice", () => {
  it("lines the points up, fills the empty place, and adds only on the last step", async () => {
    const user = await practise(MEDIUM);
    expect(screen.getByTestId("prompt").querySelector("math")?.textContent).toBe("0,3+0,25=?");
    expect((await answer(user, "0,28")).textContent).toContain("Tideler og hundredeler er blandet sammen. 0,3 og 0,25 har ulikt antall desimaler.");
    const { steps } = await helpSteps(user);
    expect(steps.map((s) => [s.rows, s.solved])).toEqual([
      [[null, "0, 3 -", "0, 2 5", null], null],
      [[null, "0, 3 0", "0, 2 5", null], null],
      [[null, "0, 3 0", "0, 2 5", "0, 5 5"], "0,3 + 0,25 = 0,55"],
    ]);
    expect(steps[1]?.text).toContain("0,3 har ingen hundredeler. Skriv en null der: 0,3 = 0,30.");
    expect((await answer(user, "0.55")).dataset.status).toBe("correct");
  });

  it("names the slips", async () => {
    const user = await practise(SMALL);
    for (const [text, feedback] of [
      ["0,12", "som et eget helt tall"],
      ["0,2", "Du mangler en veksling."],
      ["12", "kommaet står feil. Tenk etter omtrent hvor stort 0,7 + 0,5 må bli."],
      ["1", "Ikke riktig ennå. Skriv 0,7 og 0,5 under hverandre"],
    ] as const)
      expect((await answer(user, text)).textContent).toContain(feedback);
    await answer(user, "en komma to");
    expect(await screen.findByText(/Vi kunne ikke lese «en komma to» som et desimaltall/)).toBeTruthy();
  });

  it("shows what is carried, in rows a screen reader can name, in English", async () => {
    const user = await practise(LARGE, "en");
    const { panel, steps } = await helpSteps(user);
    expect(steps[2]).toMatchObject({ rows: ["1 - -", "2. 4 6", "1. 8 0", "4. 2 6"], solved: "2.46 + 1.8 = 4.26" });
    expect(steps[2]?.text).toContain("exchange ten for 1 in the next column to the left");
    const table = within(panel).getByRole("table", { name: "2.46 + 1.8, place by place" });
    expect(within(table).getAllByRole("rowheader").map((h) => h.querySelector(".mkx-visually-hidden")?.textContent)).toEqual(["Exchanged", "2.46", "plus 1.8", "Sum"]);
    expect(within(table).getAllByRole("columnheader").map((h) => h.textContent?.replace("\u00ad", ""))).toEqual(["Ones", "Tenths", "Hundredths"]);
    expect((await answer(user, "4.26")).dataset.status).toBe("correct");
  });
});

describe("the lesson", () => {
  it("steps through an authored sum and leaves out the zero at the end", async () => {
    const api = createFakeApi();
    const user = userEvent.setup();
    render(<StepVisual type="decimal-sum" a={70} b={30} lang="nb" api={api} />);
    const next = await screen.findByTestId("step-visual-next");
    await user.click(next);
    await user.click(next);
    expect(screen.getByTestId("decimal-solved").textContent).toBe("0,7 + 0,3 = 1,0 = 1");
    expect(screen.getByText(/Nullen til slutt kan sløyfes: 1,0 = 1\./)).toBeTruthy();
  });
});

describe("the self-check", () => {
  it("quotes the learner, and writes everything else with a comma, in its summary", async () => {
    const skill = decimalSkill(SMALL);
    const check: CheckDto = {
      id: "numbers.adding-decimals.check",
      version: 1,
      skill: skill.id,
      title: { nb: "Legge sammen desimaltall", en: "Adding decimals" },
      scope: { nb: "Legge sammen desimaltall.", en: "Adding decimals." },
      questions: [
        { definition: SMALL, version: 1, seed: "1" },
        { definition: LARGE, version: 1, seed: "1" },
      ],
    };
    render(<App api={createFakeApi({ skills: [skill], checks: [check] })} initialPath={`/checks/${check.id}`} />);
    const user = userEvent.setup();
    await user.click(await screen.findByTestId("check-start"));
    await screen.findByTestId("independent-question");
    await user.type(screen.getByTestId("answer"), "0.12"); // the learner's own mark is kept (PR 144 review)
    await user.click(screen.getByTestId("check-save"));
    await waitFor(() => expect(screen.getByTestId("prompt").querySelector("math")?.textContent).toBe("2,46+1,8=?"));
    await user.type(screen.getByTestId("answer"), "4,26");
    await user.click(screen.getByTestId("check-save"));
    const summary = await screen.findByTestId("check-summary");
    // Each right answer is asked for on its own, so they may arrive in either order.
    await waitFor(() => expect(screen.getAllByTestId("check-correct-answer").map((p) => p.textContent).sort()).toEqual(["Riktig svar: 1,2", "Riktig svar: 4,26"]));
    for (const text of ["0,7 + 0,5", "Ditt svar: 0.12", "2,46 + 1,8", "Ditt svar: 4,26"]) expect(summary.textContent).toContain(text);
    expect(summary.textContent?.replace("0.12", "")).not.toMatch(/\d\.\d|120|70 \+ 50/);
  });
});
