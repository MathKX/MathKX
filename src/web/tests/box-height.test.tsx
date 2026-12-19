// specs/042: the height of a box from its volume. Practice, the layers as help, the lesson's visual, and the
// self-check. The service supplies every value and judges every answer; the app draws the box from them.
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
import { boxHeightSkill } from "./boxHeightFake";

afterEach(() => {
  cleanup();
  window.localStorage.clear();
  window.history.replaceState(null, "", "/");
});

const SMALL = "geometry.box-height.box-height-small"; // 36 cm³, 3 by 3
const LARGE = "geometry.box-height.box-height-large"; // 504 cm³, 9 by 7

async function practise(definition: string, lang?: "en") {
  if (lang) window.localStorage.setItem("mathkx.language.v1", lang);
  const skill = boxHeightSkill(definition);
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
    sides: string | undefined;
    height: string | null;
    layer: boolean;
    working: string[];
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
    const figure = within(panel).getByTestId("cuboid-figure");
    steps.push({
      sides: figure.dataset.sides,
      height: within(panel).getByTestId("cuboid-height").textContent,
      layer: within(panel).queryByTestId("cuboid-layer") !== null,
      working: within(panel)
        .queryAllByRole("listitem")
        .map((li) => li.textContent ?? ""),
      text: within(panel).getByTestId("help-step-text").textContent ?? "",
      description: figure.getAttribute("aria-label"),
    });
  }
  return steps;
}

describe("a question", () => {
  it("is said in words, written with cm³, and answered in cm", () => {
    expect(spokenQuestion("nb", "box-height", 60, 5, 3)).toBe(
      "En boks har volum 60 kubikkcentimeter. Bunnen er 5 cm lang og 3 cm bred. Hvor høy er boksen?",
    );
    expect(accessibleQuestion("en", "box-height", 60, 5, 3)).toBe(
      "A box has a volume of 60 cubic centimetres. Its bottom is 5 cm long and 3 cm wide. How high is the box?",
    );
    expect(writtenQuestion("en", "box-height", 60, 5, 3)).toBe(
      "A box has a volume of 60 cm³. Its bottom is 5 cm long and 3 cm wide. How high is the box?",
    );
    expect(answerLabel("nb", "box-height")).toBe("Svar i cm");
  });
});

describe("practice", () => {
  it("shades the bottom layer, and draws the box to its height and names it only on the last step", async () => {
    const user = await practise(SMALL);
    expect((await answer(user, "9")).textContent).toContain(
      "Det er antallet terninger i bunnlaget.",
    );
    const steps = await helpSteps(user, 3);
    expect(
      steps.map(({ sides, height, layer, working }) => ({
        sides,
        height,
        layer,
        working,
      })),
    ).toEqual([
      { sides: "3 3 ?", height: "?", layer: false, working: [] },
      { sides: "3 3 ?", height: "?", layer: true, working: ["3 · 3 = 9"] },
      {
        sides: "3 3 4",
        height: "4 cm",
        layer: true,
        working: ["3 · 3 = 9", "36 : 9 = 4"],
      },
    ]);
    expect(steps[0]?.description).toBe(
      "En boks med volum 36\u00a0cm³. Bunnen er 3\u00a0cm lang og 3\u00a0cm bred, og høyden er ukjent.",
    );
    expect(steps[2]?.description).toBe(
      "En boks med volum 36\u00a0cm³. Bunnen er 3\u00a0cm lang og 3\u00a0cm bred. Det nederste laget er skyggelagt og har 9 terninger på 1\u00a0cm³. Det er 4 slike lag, så boksen er 4\u00a0cm høy.",
    );
    steps
      .slice(0, 2)
      .forEach((s) =>
        expect(`${s.text} ${s.description} ${s.working.join(" ")}`).not.toMatch(
          /\b4\b/,
        ),
      );
    expect((await answer(user, "4 cm")).dataset.status).toBe("correct");
  });

  it("names one side of the bottom, the volume less a layer, and a side given", async () => {
    const user = await practise(SMALL);
    expect((await answer(user, "12")).textContent).toContain(
      "Det er volumet delt på bare den ene siden av bunnen.",
    );
    expect((await answer(user, "27")).textContent).toContain(
      "Det er volumet minus bunnlaget.",
    );
    expect((await answer(user, "3")).textContent).toContain(
      "Det er en av sidene i bunnen.",
    );
  });

  it("writes the division with ÷ in English", async () => {
    const user = await practise(LARGE, "en");
    expect((await answer(user, "63")).textContent).toContain(
      "That is the number of cubes in the bottom layer.",
    );
    const steps = await helpSteps(user, 3);
    expect(steps[2]?.working).toEqual(["9 · 7 = 63", "504 ÷ 63 = 8"]);
    expect(steps[2]?.text).toContain(
      "504 ÷ 63 = 8, so there are 8 layers. The box is 8 cm high.",
    );
    expect((await answer(user, "8")).dataset.status).toBe("correct");
  });
});

describe("the lesson", () => {
  it("steps through an authored question", async () => {
    const api = createFakeApi();
    const user = userEvent.setup();
    render(
      <StepVisual type="box-height" a={60} b={5} c={3} lang="nb" api={api} />,
    );
    const next = await screen.findByTestId("step-visual-next");
    expect(screen.getByTestId("cuboid-figure").dataset.sides).toBe("5 3 ?");
    await user.click(next);
    await user.click(next);
    expect(screen.getByTestId("cuboid-figure").dataset.sides).toBe("5 3 4");
    expect(api.calls).toContain("getVisualSteps box-height 60 5 3");
  });
});

describe("the self-check", () => {
  it("writes the questions in its summary, and says the cubic centimetres", async () => {
    const skill = boxHeightSkill(SMALL);
    const check: CheckDto = {
      id: "geometry.box-height.check",
      version: 1,
      skill: skill.id,
      title: {
        nb: "Finn høyden fra volumet",
        en: "A box's height from its volume",
      },
      scope: { nb: "Bokser.", en: "Boxes." },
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
    await user.type(screen.getByTestId("answer"), "4");
    await user.click(screen.getByTestId("check-save"));
    await waitFor(() =>
      expect(screen.getByTestId("prompt").textContent).toContain(
        "En boks har volum 504",
      ),
    );
    await user.type(screen.getByTestId("answer"), "8");
    await user.click(screen.getByTestId("check-save"));
    const summary = await screen.findByTestId("check-summary");
    expect(summary.textContent).toContain(
      "En boks har volum 36\u00a0cm³. Bunnen er 3\u00a0cm lang og 3\u00a0cm bred. Hvor høy er boksen?",
    );
    expect(
      within(summary)
        .getAllByTestId("check-expression")
        .map((e) => e.querySelector(".mkx-visually-hidden")?.textContent),
    ).toEqual([
      "En boks har volum 36 kubikkcentimeter. Bunnen er 3 cm lang og 3 cm bred. Hvor høy er boksen?",
      "En boks har volum 504 kubikkcentimeter. Bunnen er 9 cm lang og 7 cm bred. Hvor høy er boksen?",
    ]);
  });
});
