// specs/041: a side from the area. Practice, the rows of squares as help, the lesson's visual, and the self-check.
// The service supplies every value and judges every answer; the app draws the squares from them.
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
import { areaSideSkill } from "./areaSideFake";

afterEach(() => {
  cleanup();
  window.localStorage.clear();
  window.history.replaceState(null, "", "/");
});

const SMALL = "geometry.area-side.area-side-small"; // 15 cm², a side of 3 cm
const LARGE = "geometry.area-side.area-side-large"; // 72 cm², a side of 9 cm

async function practise(definition: string, lang?: "en") {
  if (lang) window.localStorage.setItem("mathkx.language.v1", lang);
  const skill = areaSideSkill(definition);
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

async function helpSteps(
  user: ReturnType<typeof userEvent.setup>,
  count: number,
) {
  await user.click(screen.getByTestId("toggle-help"));
  const panel = await screen.findByTestId("help-panel");
  const steps: {
    other: string | null;
    row: number;
    cells: number;
    working: string | null;
    text: string;
    description: string | null;
  }[] = [];
  for (let i = 0; i < count; i++) {
    await user.click(within(panel).getByTestId("help-next"));
    const previous = steps.at(-1)?.text;
    await waitFor(() =>
      expect(within(panel).getByTestId("help-step-text").textContent).not.toBe(
        previous,
      ),
    );
    steps.push({
      other: within(panel).getByTestId("width-other").textContent,
      row: within(panel).queryAllByTestId("width-row-cell").length,
      cells: within(panel).queryAllByTestId("width-cell").length,
      working:
        within(panel).queryByTestId("width-working")?.textContent ?? null,
      text: within(panel).getByTestId("help-step-text").textContent ?? "",
      description: within(panel)
        .getByTestId("width-rectangle")
        .getAttribute("aria-label"),
    });
  }
  return steps;
}

describe("a question", () => {
  it("is said in words, written with cm², and answered in cm", () => {
    expect(spokenQuestion("nb", "area-side", 24, 6)).toBe(
      "Et rektangel har areal 24 kvadratcentimeter. Den ene siden er 6 cm. Hvor lang er den andre siden?",
    );
    expect(accessibleQuestion("en", "area-side", 24, 6)).toBe(
      "A rectangle has an area of 24 square centimetres. One side is 6 cm. How long is the other side?",
    );
    expect(writtenQuestion("en", "area-side", 24, 6)).toBe(
      "A rectangle has an area of 24 cm². One side is 6 cm. How long is the other side?",
    );
    expect(answerLabel("nb", "area-side")).toBe("Svar i cm");
  });
});

describe("practice", () => {
  it("lays one row, and fills the rows and names the other side only on the last step", async () => {
    const user = await practise(SMALL);
    expect((await answer(user, "12")).textContent).toContain(
      "Det er arealet minus siden.",
    );
    const steps = await helpSteps(user, 3);
    expect(
      steps.map(({ other, row, cells, working }) => ({
        other,
        row,
        cells,
        working,
      })),
    ).toEqual([
      { other: "?", row: 0, cells: 0, working: null },
      { other: "?", row: 3, cells: 0, working: null },
      { other: "5 cm", row: 3, cells: 12, working: "15 : 3 = 5" },
    ]);
    expect(steps[0]?.description).toBe(
      "Et rektangel med areal 15\u00a0cm². Den nederste siden er 3\u00a0cm, og den andre siden er ukjent.",
    );
    expect(steps[2]?.description).toBe(
      "Et rektangel med areal 15\u00a0cm². Den nederste siden er 3\u00a0cm. Den nederste raden har 3 ruter på 1\u00a0cm². Det er 5 slike rader, så den andre siden er 5\u00a0cm.",
    );
    steps
      .slice(0, 2)
      .forEach((s) =>
        expect(`${s.text} ${s.description}`).not.toMatch(/\b5\b/),
      );
    expect((await answer(user, "5 cm")).dataset.status).toBe("correct");
  });

  it("names the area times the side and the side given", async () => {
    const user = await practise(SMALL);
    expect((await answer(user, "45")).textContent).toContain(
      "Det er arealet ganget med siden.",
    );
    expect((await answer(user, "3")).textContent).toContain(
      "Det er siden du allerede vet.",
    );
  });

  it("names the perimeter's way, and writes the division with ÷ in English", async () => {
    const user = await practise(LARGE, "en");
    expect((await answer(user, "27")).textContent).toContain(
      "That is how you find a side from the perimeter",
    );
    const steps = await helpSteps(user, 3);
    expect(steps[2]?.working).toBe("72 ÷ 9 = 8");
    expect(steps[2]?.text).toContain(
      "72 ÷ 9 = 8, so there are 8 rows. The other side is 8 cm.",
    );
    expect((await answer(user, "8")).dataset.status).toBe("correct");
  });
});

describe("the lesson", () => {
  it("steps through an authored question", async () => {
    const api = createFakeApi();
    const user = userEvent.setup();
    render(<StepVisual type="area-side" a={24} b={6} lang="nb" api={api} />);
    const next = await screen.findByTestId("step-visual-next");
    expect(screen.getByTestId("width-rectangle").dataset.values).toBe("24 6");
    await user.click(next);
    expect(screen.getAllByTestId("width-row-cell")).toHaveLength(6);
    expect(api.calls).toContain("getVisualSteps area-side 24 6");
  });
});

describe("the self-check", () => {
  it("writes the questions in its summary, and says the square centimetres", async () => {
    const skill = areaSideSkill(SMALL);
    const check: CheckDto = {
      id: "geometry.area-side.check",
      version: 1,
      skill: skill.id,
      title: { nb: "Finn en side fra arealet", en: "A side from the area" },
      scope: { nb: "Rektangler.", en: "Rectangles." },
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
    await user.type(screen.getByTestId("answer"), "5");
    await user.click(screen.getByTestId("check-save"));
    await waitFor(() =>
      expect(screen.getByTestId("prompt").textContent).toContain(
        "Et rektangel har areal 72",
      ),
    );
    await user.type(screen.getByTestId("answer"), "8");
    await user.click(screen.getByTestId("check-save"));
    const summary = await screen.findByTestId("check-summary");
    expect(summary.textContent).toContain(
      "Et rektangel har areal 15\u00a0cm². Den ene siden er 3\u00a0cm. Hvor lang er den andre siden?",
    );
    expect(
      within(summary)
        .getAllByTestId("check-expression")
        .map((e) => e.querySelector(".mkx-visually-hidden")?.textContent),
    ).toEqual([
      "Et rektangel har areal 15 kvadratcentimeter. Den ene siden er 3 cm. Hvor lang er den andre siden?",
      "Et rektangel har areal 72 kvadratcentimeter. Den ene siden er 9 cm. Hvor lang er den andre siden?",
    ]);
  });
});
