// specs/044: a price raised by a percent. Practice, the strip for the price as help, the lesson's visual, and the
// self-check. The service supplies every value and judges every answer; the app draws the strip from them.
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
  accessibleQuestion,
  answerLabel,
  spokenQuestion,
  writtenQuestion,
} from "../src/components/math/MathExpr";
import { StepVisual } from "../src/components/math/StepVisual";
import { createFakeApi } from "./fakeApi";
import { markupSkill } from "./markupFake";

afterEach(() => {
  cleanup();
  window.localStorage.clear();
  window.history.replaceState(null, "", "/");
});

const SMALL = "numbers.markup.markup-small"; // 200 kr raised by 25 %
const MEDIUM = "numbers.markup.markup-medium"; // 80 kr raised by 50 %
const LARGE = "numbers.markup.markup-large"; // 650 kr raised by 40 %

async function practise(definition: string, lang?: "en") {
  if (lang) window.localStorage.setItem("mathkx.language.v1", lang);
  const skill = markupSkill(definition);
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

const strip = (root: HTMLElement) => ({
  rise: within(root).getByTestId("markup-rise").textContent,
  x: within(root).queryByTestId("markup-x")?.textContent ?? null,
  working: within(root).queryByTestId("markup-working")?.textContent ?? null,
});

async function helpSteps(user: ReturnType<typeof userEvent.setup>) {
  await user.click(screen.getByTestId("toggle-help"));
  const panel = await screen.findByTestId("help-panel");
  const steps: {
    strip: ReturnType<typeof strip>;
    text: string;
    description: string | null;
    all: string;
  }[] = [];
  for (let i = 0; i < 3; i++) {
    await user.click(within(panel).getByTestId("help-next"));
    const previous = steps.at(-1)?.text;
    await waitFor(() =>
      expect(within(panel).getByTestId("help-step-text").textContent).not.toBe(
        previous,
      ),
    );
    steps.push({
      strip: strip(panel),
      text: within(panel).getByTestId("help-step-text").textContent ?? "",
      description: within(panel)
        .getByTestId("markup-strip")
        .getAttribute("aria-label"),
      all: panel.textContent ?? "",
    });
  }
  return steps;
}

describe("a question", () => {
  it("is said and written in words, and answered in kr", () => {
    expect(spokenQuestion("nb", "markup", 400, 25)).toBe(
      "En sykkel koster 400 kr. Prisen settes opp med 25 prosent. Hva koster sykkelen nå?",
    );
    expect(spokenQuestion("en", "markup", 400, 25)).toBe(
      "A bike costs 400 kr. Its price is raised by 25 percent. What does the bike cost now?",
    );
    expect(writtenQuestion("nb", "markup", 400, 25)).toBe(
      "En sykkel koster 400 kr. Prisen settes opp med 25\u00a0%. Hva koster sykkelen nå?",
    );
    expect(accessibleQuestion("nb", "markup", 400, 25)).toBe(
      "En sykkel koster 400 kr. Prisen settes opp med 25 prosent. Hva koster sykkelen nå?",
    );
    expect(answerLabel("nb", "markup")).toBe("Svar i kr");
  });
});

describe("practice", () => {
  it("adds a part for the rise, gives it in kroner, and the new price only on the last step", async () => {
    const user = await practise(SMALL);
    expect((await answer(user, "50")).textContent).toContain(
      "Det er økningen.",
    );
    const steps = await helpSteps(user);
    expect(steps.map((s) => s.strip)).toEqual([
      { rise: "25\u00a0% økning", x: null, working: null },
      {
        rise: "25\u00a0% økning (50 kr)",
        x: null,
        working: "200 · 25 : 100 = 50",
      },
      {
        rise: "25\u00a0% økning (50 kr)",
        x: "250 kr",
        working: "200 · 25 : 100 = 50200 + 50 = 250 kr",
      },
    ]);
    steps.slice(0, 2).forEach((s) => expect(s.all).not.toContain("250"));
    expect(steps[0]?.description).toBe(
      "En stripe for den gamle prisen, 200 kr, med en del til for økningen, 25\u00a0%, på slutten.",
    );
    expect(steps[2]?.description).toContain(
      "Hele stripen er den nye prisen, 250 kr.",
    );
    expect((await answer(user, "250 kr")).dataset.status).toBe("correct");
  });

  it("names the rise taken away and the percent taken as kroner", async () => {
    const user = await practise(SMALL);
    expect((await answer(user, "150")).textContent).toContain(
      "Det er prisen med økningen trukket fra.",
    );
    expect((await answer(user, "225")).textContent).toContain(
      "Det er prisen pluss prosenttallet.",
    );
    expect((await answer(user, "260")).textContent).toContain(
      "Finn økningen i kroner",
    );
  });

  it("calls a half rise the rise, though it is also the price less the rise", async () => {
    const user = await practise(MEDIUM);
    expect((await answer(user, "40")).textContent).toContain(
      "Det er økningen.",
    );
  });

  it("writes the division with ÷ and the percent sign close in English", async () => {
    const user = await practise(LARGE, "en");
    expect((await answer(user, "690")).textContent).toContain(
      "That is the price plus the percent number.",
    );
    const steps = await helpSteps(user);
    expect(steps[1]?.text).toContain(
      "The rise is 40% of 650 kr: 650 · 40 ÷ 100 = 260 kr.",
    );
    expect(steps[1]?.strip.rise).toBe("40% up (260 kr)");
    expect(steps[2]?.text).toContain("The new price is 650 + 260 = 910\u00a0kr.");
    expect((await answer(user, "910")).dataset.status).toBe("correct");
  });
});

describe("the lesson", () => {
  it("steps through an authored question", async () => {
    const api = createFakeApi();
    const user = userEvent.setup();
    render(<StepVisual type="markup" a={400} b={25} lang="nb" api={api} />);
    const next = await screen.findByTestId("step-visual-next");
    expect(screen.getByTestId("markup-strip").dataset.values).toBe("400 25");
    await user.click(next);
    expect(screen.getByTestId("markup-working").textContent).toBe(
      "400 · 25 : 100 = 100",
    );
    expect(api.calls).toContain("getVisualSteps markup 400 25");
  });
});

describe("the self-check", () => {
  it("writes the questions in its summary, and says the percent", async () => {
    const skill = markupSkill(SMALL);
    const check: CheckDto = {
      id: "numbers.markup.check",
      version: 1,
      skill: skill.id,
      title: { nb: "Prisøkning i prosent", en: "A price raised by a percent" },
      scope: { nb: "Dyrere.", en: "Dearer." },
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
    await user.type(screen.getByTestId("answer"), "250");
    await user.click(screen.getByTestId("check-save"));
    await waitFor(() =>
      expect(screen.getByTestId("prompt").textContent).toContain(
        "En sykkel koster 650 kr.",
      ),
    );
    await user.type(screen.getByTestId("answer"), "910");
    await user.click(screen.getByTestId("check-save"));
    const summary = await screen.findByTestId("check-summary");
    expect(summary.textContent).toContain(
      "En sykkel koster 200 kr. Prisen settes opp med 25\u00a0%. Hva koster sykkelen nå?",
    );
    expect(
      within(summary)
        .getAllByTestId("check-expression")
        .map((e) => e.querySelector(".mkx-visually-hidden")?.textContent),
    ).toEqual([
      "En sykkel koster 200 kr. Prisen settes opp med 25 prosent. Hva koster sykkelen nå?",
      "En sykkel koster 650 kr. Prisen settes opp med 40 prosent. Hva koster sykkelen nå?",
    ]);
  });
});
