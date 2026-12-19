// specs/037: going through one. Practice, the table of numbers and prices as help, the lesson's visual, and the
// self-check. The service supplies every value and judges every answer; the app writes the table from them.
import {
  cleanup,
  render,
  screen,
  waitFor,
  within,
} from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { afterEach, describe, expect, it } from "vitest";
import type { CheckDto } from "../src/api/types";
import { App } from "../src/App";
import {
  answerLabel,
  spokenQuestion,
  writtenQuestion,
} from "../src/components/math/MathExpr";
import { StepVisual } from "../src/components/math/StepVisual";
import { createFakeApi } from "./fakeApi";
import { rateSkill } from "./rateFake";

afterEach(() => {
  cleanup();
  window.localStorage.clear();
  window.history.replaceState(null, "", "/");
});

const SMALL = "numbers.unit-rate.rate-small"; // 3 for 12 kr, then 5
const LARGE = "numbers.unit-rate.rate-large"; // 8 for 200 kr, then 3

async function practise(definition: string, lang?: "en") {
  if (lang) window.localStorage.setItem("mathkx.language.v1", lang);
  const skill = rateSkill(definition);
  render(
    <App
      api={createFakeApi({ skills: [skill] })}
      initialPath={`/practice/${skill.id}`}
    />,
  );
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

/** The table's rows as they read, each "number | price". */
const rows = (root: HTMLElement) =>
  within(within(root).getByTestId("rate-table"))
    .getAllByRole("row")
    .slice(1)
    .map((row) =>
      within(row)
        .getAllByRole("cell")
        .map((cell) => cell.textContent)
        .join(" | "),
    );

describe("a question", () => {
  it("is said and written in words, and answered in kr", () => {
    expect(spokenQuestion("nb", "unit-rate", 3, 12, 5)).toBe(
      "3 billetter koster 12 kr. Hva koster 5 billetter?",
    );
    expect(spokenQuestion("en", "unit-rate", 3, 12, 5)).toBe(
      "3 tickets cost 12 kr. How much do 5 tickets cost?",
    );
    expect(writtenQuestion("nb", "unit-rate", 3, 12, 5)).toBe(
      "3 billetter koster 12 kr. Hva koster 5 billetter?",
    );
    expect(answerLabel("nb", "unit-rate")).toBe("Svar i kr");
  });
});

describe("practice", () => {
  it("adds a row for one, and the price asked about only on the last step", async () => {
    const user = await practise(SMALL);
    expect(screen.getByTestId("prompt").textContent).toContain(
      "3 billetter koster 12 kr. Hva koster 5 billetter?",
    );
    expect((await answer(user, "4")).textContent).toContain(
      "Det er prisen for én billett.",
    );
    await user.click(screen.getByTestId("toggle-help"));
    const panel = await screen.findByTestId("help-panel");
    // Before the first step: the question's own table.
    expect(rows(panel)).toEqual(["3 | 12 kr", "5 | ?"]);
    const seen: string[][] = [];
    const texts: string[] = [];
    for (let i = 0; i < 3; i++) {
      await user.click(within(panel).getByTestId("help-next"));
      const previous = texts.at(-1);
      await waitFor(() =>
        expect(
          within(panel).getByTestId("help-step-text").textContent,
        ).not.toBe(previous),
      );
      texts.push(within(panel).getByTestId("help-step-text").textContent ?? "");
      seen.push(rows(panel));
      if (i < 2) expect(panel.textContent).not.toContain("20");
    }
    expect(seen).toEqual([
      ["3 | 12 kr", "5 | ?"],
      ["3 | 12 kr", "1 | 4 kr", "5 | ?"],
      ["3 | 12 kr", "1 | 4 kr", "5 | 20 kr"],
    ]);
    expect(texts[1]).toContain("Én billett koster 12 : 3 = 4 kr.");
    expect(within(panel).getByTestId("rate-working").textContent).toBe(
      "12 : 3 = 45 · 4 = 20 kr",
    );
    expect((await answer(user, "20 kr")).dataset.status).toBe("correct");
  });

  it("names the difference in number added", async () => {
    const user = await practise(SMALL);
    expect((await answer(user, "14")).textContent).toContain(
      "Det er prisen med forskjellen i antall lagt til eller trukket fra.",
    );
    expect((await answer(user, "60")).textContent).toContain(
      "Det er hele prisen ganget med antallet.",
    );
    expect((await answer(user, "21")).textContent).toContain(
      "Del prisen på antallet for å finne prisen for én billett",
    );
  });

  it("writes the division with ÷ in English", async () => {
    const user = await practise(LARGE, "en");
    expect((await answer(user, "25")).textContent).toContain(
      "That is the price of one ticket.",
    );
    await user.click(screen.getByTestId("toggle-help"));
    const panel = await screen.findByTestId("help-panel");
    await user.click(within(panel).getByTestId("help-next"));
    await user.click(within(panel).getByTestId("help-next"));
    await waitFor(() =>
      expect(within(panel).getByTestId("help-step-text").textContent).toContain(
        "One ticket costs 200 ÷ 8 = 25 kr.",
      ),
    );
    expect(within(panel).getByTestId("rate-working").textContent).toBe(
      "200 ÷ 8 = 25",
    );
    expect((await answer(user, "75")).dataset.status).toBe("correct");
  });
});

describe("the lesson", () => {
  it("steps through an authored question", async () => {
    const api = createFakeApi();
    const user = userEvent.setup();
    render(
      <StepVisual type="unit-rate" a={3} b={12} c={5} lang="nb" api={api} />,
    );
    const next = await screen.findByTestId("step-visual-next");
    const root = screen.getByTestId("rate-step");
    expect(rows(root)).toEqual(["3 | 12 kr", "5 | ?"]);
    await user.click(next);
    expect(rows(screen.getByTestId("rate-step"))).toEqual([
      "3 | 12 kr",
      "1 | 4 kr",
      "5 | ?",
    ]);
    expect(api.calls).toContain("getVisualSteps unit-rate 3 12 5");
  });

  it("reads as a table with its column names", async () => {
    render(
      <StepVisual
        type="unit-rate"
        a={3}
        b={12}
        c={5}
        lang="nb"
        api={createFakeApi()}
      />,
    );
    const table = await screen.findByRole("table", {
      name: "Antall billetter og hva de koster",
    });
    expect(
      within(table)
        .getAllByRole("columnheader")
        .map((h) => h.textContent),
    ).toEqual(["Antall", "Pris"]);
  });
});

describe("the self-check", () => {
  it("writes the questions in its summary", async () => {
    const skill = rateSkill(SMALL);
    const check: CheckDto = {
      id: "numbers.unit-rate.check",
      version: 1,
      skill: skill.id,
      title: { nb: "Gå veien om én", en: "Going through one" },
      scope: { nb: "Billetter.", en: "Tickets." },
      questions: [
        { definition: SMALL, version: 1, seed: "1" },
        { definition: LARGE, version: 1, seed: "1" },
      ],
    };
    render(
      <App
        api={createFakeApi({ skills: [skill], checks: [check] })}
        initialPath={`/checks/${check.id}`}
      />,
    );
    const user = userEvent.setup();
    await user.click(await screen.findByTestId("check-start"));
    await screen.findByTestId("independent-question");
    await user.type(screen.getByTestId("answer"), "20");
    await user.click(screen.getByTestId("check-save"));
    await waitFor(() =>
      expect(screen.getByTestId("prompt").textContent).toContain(
        "8 billetter koster 200 kr.",
      ),
    );
    await user.type(screen.getByTestId("answer"), "75");
    await user.click(screen.getByTestId("check-save"));
    const summary = await screen.findByTestId("check-summary");
    expect(summary.textContent).toContain(
      "3 billetter koster 12 kr. Hva koster 5 billetter?",
    );
    expect(summary.textContent).toContain(
      "8 billetter koster 200 kr. Hva koster 3 billetter?",
    );
  });
});
