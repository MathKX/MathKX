// specs/035: the surface area of a box. Practice, the pairs of faces as help, the lesson's visual, and the self-check.
// The service supplies every value and judges every answer; the app draws the box, marks a face, and writes them.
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
import { pairKey } from "../src/state/selection";
import { createFakeApi } from "./fakeApi";
import { surfaceSkill } from "./surfaceFake";

afterEach(() => {
  cleanup();
  window.localStorage.clear();
  window.history.replaceState(null, "", "/");
});

const SMALL = "geometry.cuboid-surface-area.surface-small"; // 4 by 2 by 3
const LARGE = "geometry.cuboid-surface-area.surface-large"; // 8 by 2 by 7

async function practise(definition: string, lang?: "en") {
  if (lang) window.localStorage.setItem("mathkx.language.v1", lang);
  const skill = surfaceSkill(definition);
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

const figure = (root: HTMLElement) => ({
  face: within(root).queryByTestId("cuboid-face")?.dataset.face ?? null,
  working: within(root)
    .queryAllByRole("listitem")
    .map((item) => item.textContent),
});

async function helpSteps(user: ReturnType<typeof userEvent.setup>) {
  await user.click(screen.getByTestId("toggle-help"));
  const panel = await screen.findByTestId("help-panel");
  const steps: {
    text: string;
    figure: ReturnType<typeof figure>;
    description: string | null;
    all: string;
  }[] = [];
  for (let i = 0; i < 5; i++) {
    await user.click(within(panel).getByTestId("help-next"));
    const previous = steps.at(-1)?.text;
    await waitFor(() => {
      const text = within(panel).getByTestId("help-step-text").textContent;
      expect(text).toBeTruthy();
      expect(text).not.toBe(previous);
    });
    steps.push({
      text: within(panel).getByTestId("help-step-text").textContent ?? "",
      figure: figure(panel),
      description: within(panel)
        .getByTestId("cuboid-figure")
        .getAttribute("aria-label"),
      all: panel.textContent ?? "",
    });
  }
  return steps;
}

describe("a question", () => {
  it("is said in words, written for My work, and answered in cm²", () => {
    expect(spokenQuestion("nb", "cuboid-surface", 4, 2, 3)).toBe(
      "En boks er 4 cm lang, 2 cm bred og 3 cm høy. Hvor stor er overflaten i kvadratcentimeter?",
    );
    expect(spokenQuestion("en", "cuboid-surface", 4, 2, 3)).toBe(
      "A box is 4 cm long, 2 cm wide, and 3 cm high. What is its surface area in square centimetres?",
    );
    expect(writtenQuestion("nb", "cuboid-surface", 4, 2, 3)).toBe(
      "Overflaten av en boks på 4 cm × 2 cm × 3 cm",
    );
    expect(answerLabel("nb", "cuboid-surface")).toBe("Svar i cm²");
  });
});

describe("practice", () => {
  it("draws the box, marks one face of each pair in turn, and adds the pairs only on the last step", async () => {
    const user = await practise(SMALL);
    const prompt = screen.getByTestId("prompt");
    expect(
      within(prompt).getByTestId("cuboid-figure").getAttribute("aria-hidden"),
    ).toBe("true");
    expect(within(prompt).getByTestId("cuboid-length").textContent).toBe(
      "4 cm",
    );
    expect(within(prompt).queryByTestId("cuboid-face")).toBeNull();
    expect((await answer(user, "26")).textContent).toContain(
      "Det er arealet av tre sideflater, én fra hvert par.",
    );
    const steps = await helpSteps(user);
    expect(steps.map((s) => s.figure)).toEqual([
      { face: null, working: [] },
      { face: "top", working: ["4 · 2 = 8"] },
      { face: "front", working: ["4 · 2 = 8", "4 · 3 = 12"] },
      { face: "side", working: ["4 · 2 = 8", "4 · 3 = 12", "2 · 3 = 6"] },
      {
        face: null,
        working: [
          "4 · 2 = 8",
          "4 · 3 = 12",
          "2 · 3 = 6",
          "2 · 8 + 2 · 12 + 2 · 6 = 52 cm²",
        ],
      },
    ]);
    expect(steps[1]?.description).toBe(
      "En boks som er 4 cm lang, 2 cm bred og 3 cm høy, med en rute for hver kvadratcentimeter på sideflatene. Toppen er merket: 8 cm². Bunnen er like stor.",
    );
    expect(steps[3]?.description).toContain(
      "Enden til høyre er merket: 6 cm².",
    );
    steps.slice(0, 4).forEach((s) => expect(s.all).not.toContain("52"));
    expect(steps[4]?.description).toContain("Overflaten er 52 cm².");
    expect((await answer(user, "52 cm²")).dataset.status).toBe("correct");
  });

  it("names a face, a pair, and the volume", async () => {
    const user = await practise(SMALL);
    expect((await answer(user, "8")).textContent).toContain(
      "Det er arealet av én sideflate.",
    );
    expect((await answer(user, "16")).textContent).toContain(
      "Det er arealet av to like sideflater.",
    );
    expect((await answer(user, "24")).textContent).toContain(
      "Det er volumet av boksen.",
    );
  });

  it("names the volume and half the surface, in English", async () => {
    const user = await practise(LARGE, "en");
    expect((await answer(user, "112")).textContent).toContain(
      "That is the volume of the box.",
    );
    expect((await answer(user, "86")).textContent).toContain(
      "That is the area of three faces, one from each pair.",
    );
  });
});

describe("the lesson", () => {
  it("steps through an authored box, also one whose top and front have the same working", async () => {
    const api = createFakeApi();
    const user = userEvent.setup();
    render(
      <StepVisual
        type="cuboid-surface"
        a={3}
        b={2}
        c={2}
        lang="nb"
        api={api}
      />,
    );
    const next = await screen.findByTestId("step-visual-next");
    expect(screen.getByTestId("cuboid-figure").dataset.sides).toBe("3 2 2");
    await user.click(next);
    await user.click(next);
    expect(
      screen.getAllByRole("listitem").map((item) => item.textContent),
    ).toEqual(["3 · 2 = 6", "3 · 2 = 6"]);
    expect(api.calls).toContain("getVisualSteps cuboid-surface 3 2 2");
  });
});

describe("repeats", () => {
  it("are the same box whichever way it stands, apart from its volume", () => {
    expect(pairKey(4, 2, 3, undefined, "cuboid-surface")).toBe(
      pairKey(2, 3, 4, undefined, "cuboid-surface"),
    );
    expect(pairKey(2, 3, 4, undefined, "cuboid-surface")).not.toBe(
      pairKey(2, 3, 4, undefined, "cuboid-volume"),
    );
  });
});

describe("the self-check", () => {
  it("writes the questions in its summary", async () => {
    const skill = surfaceSkill(SMALL);
    const check: CheckDto = {
      id: "geometry.cuboid-surface-area.check",
      version: 1,
      skill: skill.id,
      title: { nb: "Overflaten av en boks", en: "The surface area of a box" },
      scope: { nb: "Overflate.", en: "Surface area." },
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
    await user.type(screen.getByTestId("answer"), "52");
    await user.click(screen.getByTestId("check-save"));
    await waitFor(() =>
      expect(
        within(screen.getByTestId("prompt")).getByTestId("cuboid-length")
          .textContent,
      ).toBe("8 cm"),
    );
    await user.type(screen.getByTestId("answer"), "172");
    await user.click(screen.getByTestId("check-save"));
    const summary = await screen.findByTestId("check-summary");
    expect(summary.textContent).toContain(
      "Overflaten av en boks på 4 cm × 2 cm × 3 cm",
    );
    expect(summary.textContent).toContain(
      "Overflaten av en boks på 8 cm × 2 cm × 7 cm",
    );
  });
});
