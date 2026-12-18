// specs/027: place value. Practice, the table as help, the lesson's visual, and the self-check. The service supplies
// every value and judges every answer; the app writes them.
import { cleanup, render, screen, waitFor, within } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { afterEach, describe, expect, it } from "vitest";
import type { CheckDto } from "../src/api/types";
import { App } from "../src/App";
import { spokenQuestion, writtenQuestion } from "../src/components/math/MathExpr";
import { StepVisual } from "../src/components/math/StepVisual";
import { createFakeApi } from "./fakeApi";
import { placeSkill } from "./placeFake";

afterEach(() => {
  cleanup();
  window.localStorage.clear();
  window.history.replaceState(null, "", "/");
});

const THREE = "numbers.place-value.place-three-digit"; // the 4 in 347
const FOUR = "numbers.place-value.place-four-digit"; // the 4 in 1462

async function practise(definition: string, lang?: "en") {
  if (lang) window.localStorage.setItem("mathkx.language.v1", lang);
  const skill = placeSkill(definition);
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

/** What the table shows: its digits, the marked column's header, and the worth row. */
const table = (panel: HTMLElement) =>
  within(panel).queryByTestId("place-table")
    ? {
        digits: within(panel)
          .getAllByTestId("place-digit")
          .map((td) => Number(td.textContent)),
        marked: within(panel).queryByTestId("place-marked")?.textContent?.replaceAll("\u00ad", "") ?? null, // without soft hyphens
        worth: within(panel).queryByTestId("place-worth")?.textContent ?? null,
      }
    : undefined;

async function helpSteps(user: ReturnType<typeof userEvent.setup>) {
  await user.click(screen.getByTestId("toggle-help"));
  const panel = await screen.findByTestId("help-panel");
  const before = within(panel).queryByTestId("place-question")?.textContent;
  const steps: { text: string; table: ReturnType<typeof table> }[] = [];
  for (let i = 0; i < 3; i++) {
    await user.click(within(panel).getByTestId("help-next"));
    const previous = steps.at(-1)?.text;
    await waitFor(() => {
      const text = within(panel).getByTestId("help-step-text").textContent;
      expect(text).toBeTruthy();
      expect(text).not.toBe(previous);
    });
    steps.push({ text: within(panel).getByTestId("help-step-text").textContent ?? "", table: table(panel) });
  }
  return { before, steps };
}

describe("a question", () => {
  it("is written and read in words, with the digit asked", () => {
    expect(writtenQuestion("nb", "place-value", 347, 10, 4)).toBe("Hva er sifferet 4 verdt i 347?");
    expect(writtenQuestion("en", "place-value", 1462, 100, 4)).toBe("What is the digit 4 worth in 1462?");
    expect(spokenQuestion("nb", "place-value", 347, 10, 4)).toBe("Hva er sifferet 4 verdt i tallet 347?");
  });
});

describe("practice", () => {
  it("names the digit alone, and marks the column before the answer", async () => {
    const user = await practise(THREE);
    expect(screen.getByTestId("prompt").textContent).toContain("Hva er sifferet 4 verdt i 347?");
    expect((await answer(user, "4")).textContent).toContain("sifferet alene");
    expect((await answer(user, "47")).textContent).toContain("47 er tallet fra sifferet og ut");
    const { before, steps } = await helpSteps(user);
    expect(before).toBe("Hva er sifferet 4 verdt i 347?"); // the question, before the first step
    expect(steps.map((s) => s.table)).toEqual([
      { digits: [3, 4, 7], marked: null, worth: null },
      { digits: [3, 4, 7], marked: "Tiere (10), merket", worth: null },
      { digits: [3, 4, 7], marked: "Tiere (10), merket", worth: "Verdi: 40" },
    ]);
    expect(steps[2]?.text).toContain("Sifferet 4 er verdt 4 · 10 = 40.");
    expect((await answer(user, "40")).dataset.status).toBe("correct");
  });

  it("names the place next to it, in English", async () => {
    const user = await practise(FOUR, "en");
    expect((await answer(user, "4000")).textContent).toContain("place next to it");
    const { steps } = await helpSteps(user);
    expect(steps[1]?.table?.marked).toBe("Hundreds (100), marked");
    expect(steps[2]?.table?.worth).toBe("Worth: 400");
  });
});

describe("the lesson", () => {
  it("steps through an authored question", async () => {
    const api = createFakeApi();
    const user = userEvent.setup();
    render(<StepVisual type="place-value" a={1462} b={100} lang="nb" api={api} />);
    const next = await screen.findByTestId("step-visual-next");
    expect(screen.getAllByTestId("place-digit").map((td) => td.textContent)).toEqual(["1", "4", "6", "2"]); // its first step
    expect(screen.queryByTestId("place-marked")).toBeNull();
    await user.click(next);
    expect(screen.getByTestId("place-marked")).toBeTruthy();
    expect(api.calls).toContain("getVisualSteps place-value 1462 100");
  });
});

describe("the self-check", () => {
  it("writes the questions in its summary", async () => {
    const skill = placeSkill(THREE);
    const check: CheckDto = {
      id: "numbers.place-value.check",
      version: 1,
      skill: skill.id,
      title: { nb: "Plassverdi", en: "Place value" },
      scope: { nb: "Plassverdi.", en: "Place value." },
      questions: [
        { definition: THREE, version: 1, seed: "1" },
        { definition: FOUR, version: 1, seed: "1" },
      ],
    };
    render(<App api={createFakeApi({ skills: [skill], checks: [check] })} initialPath={`/checks/${check.id}`} />);
    const user = userEvent.setup();
    await user.click(await screen.findByTestId("check-start"));
    await screen.findByTestId("independent-question");
    await user.type(screen.getByTestId("answer"), "40");
    await user.click(screen.getByTestId("check-save"));
    await waitFor(() => expect(screen.getByTestId("prompt").textContent).toContain("Hva er sifferet 4 verdt i 1462?"));
    await user.type(screen.getByTestId("answer"), "400");
    await user.click(screen.getByTestId("check-save"));
    const summary = await screen.findByTestId("check-summary");
    expect(summary.textContent).toContain("Hva er sifferet 4 verdt i 347?");
    expect(summary.textContent).toContain("Hva er sifferet 4 verdt i 1462?");
  });
});
