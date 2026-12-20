// specs/049: the area of a parallelogram. Practice, the triangle moved to make a rectangle as help, the lesson's visual,
// and the self-check. The service supplies every value and judges every answer; the app draws the figure and writes them.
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
import { parallelogramAreaSkill } from "./parallelogramAreaFake";

afterEach(() => {
  cleanup();
  window.localStorage.clear();
  window.history.replaceState(null, "", "/");
});

const SMALL = "geometry.parallelogram-area.parallelogram-small"; // base 6, height 4
const LARGE = "geometry.parallelogram-area.parallelogram-large"; // base 12, height 5

async function practise(definition: string, lang?: "en") {
  if (lang) window.localStorage.setItem("mathkx.language.v1", lang);
  const skill = parallelogramAreaSkill(definition);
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
  cut: within(root).queryByTestId("parallelogram-area-cut") !== null,
  moved: within(root).queryByTestId("parallelogram-area-moved") !== null,
  seam: within(root).queryByTestId("parallelogram-area-seam") !== null,
  working:
    within(root).queryByTestId("parallelogram-area-working")?.textContent ?? null,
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
  for (let i = 0; i < 4; i++) {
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
        .getByTestId("parallelogram-area-figure")
        .getAttribute("aria-label"),
      all: panel.textContent ?? "",
    });
  }
  return steps;
}

describe("a question", () => {
  it("is said in words, written for My work, and answered in cm²", () => {
    expect(spokenQuestion("nb", "parallelogram-area", 6, 4)).toBe(
      "Et parallellogram har grunnlinje 6 cm og høyde 4 cm. Hvor stort er arealet i kvadratcentimeter?",
    );
    expect(spokenQuestion("en", "parallelogram-area", 6, 4)).toBe(
      "A parallelogram has a base of 6 cm and a height of 4 cm. What is its area in square centimetres?",
    );
    expect(writtenQuestion("nb", "parallelogram-area", 6, 4)).toBe(
      "Arealet av et parallellogram med grunnlinje 6 cm og høyde 4 cm",
    );
    expect(answerLabel("nb", "parallelogram-area")).toBe("Svar i cm²");
  });
});

describe("practice", () => {
  it("draws the parallelogram, then cuts the triangle, moves it, and names the area only on the last step", async () => {
    const user = await practise(SMALL);
    const prompt = screen.getByTestId("prompt");
    const question = within(prompt).getByTestId("parallelogram-area-figure");
    expect(question.getAttribute("aria-hidden")).toBe("true");
    expect(question.dataset.sides).toBe("6 4 2");
    expect(within(prompt).getByTestId("parallelogram-area-base").textContent).toBe(
      "6 cm",
    );
    expect(
      within(prompt).getByTestId("parallelogram-area-height-label").textContent,
    ).toBe("4 cm");
    expect((await answer(user, "12")).textContent).toContain(
      "Det er halvparten av arealet, som for en trekant.",
    );
    const steps = await helpSteps(user);
    expect(steps.map((s) => s.figure)).toEqual([
      { cut: false, moved: false, seam: false, working: null },
      { cut: true, moved: false, seam: false, working: null },
      { cut: false, moved: true, seam: true, working: null },
      { cut: false, moved: true, seam: true, working: "6 · 4 = 24 cm²" },
    ]);
    expect(steps[1]?.description).toBe(
      "Et parallellogram med grunnlinje 6 cm og høyde 4 cm på et rutenett med en rute for hver kvadratcentimeter. Høyden er stiplet fra det øverste hjørnet til venstre ned til grunnlinjen. Trekanten til venstre for høyden er skyggelagt.",
    );
    expect(steps[2]?.description).toContain(
      "Trekanten er flyttet over til høyre side, og figuren er nå et rektangel på 6 cm × 4 cm.",
    );
    steps.slice(0, 3).forEach((s) => expect(s.all).not.toContain("24"));
    expect(steps[3]?.description).toContain("Arealet av parallellogrammet er 24 cm².");
    expect((await answer(user, "24 cm²")).dataset.status).toBe("correct");
  });

  it("names the base and the height added", async () => {
    const user = await practise(SMALL);
    expect((await answer(user, "10")).textContent).toContain(
      "Det er grunnlinjen og høyden lagt sammen.",
    );
    expect((await answer(user, "11")).textContent).toContain(
      "Gang grunnlinjen med høyden.",
    );
  });

  it("names half the area, in English", async () => {
    const user = await practise(LARGE, "en");
    expect((await answer(user, "30")).textContent).toContain(
      "That is half the area, as for a triangle.",
    );
    expect((await answer(user, "60")).dataset.status).toBe("correct");
  });
});

describe("the lesson", () => {
  it("steps through an authored parallelogram", async () => {
    const api = createFakeApi();
    const user = userEvent.setup();
    render(<StepVisual type="parallelogram-area" a={7} b={3} lang="nb" api={api} />);
    const next = await screen.findByTestId("step-visual-next");
    expect(screen.getByTestId("parallelogram-area-figure").dataset.sides).toBe(
      "7 3 2",
    );
    for (let i = 0; i < 3; i++) await user.click(next);
    expect(screen.getByTestId("parallelogram-area-working").textContent).toBe(
      "7 · 3 = 21 cm²",
    );
    expect(api.calls).toContain("getVisualSteps parallelogram-area 7 3");
  });
});

describe("the self-check", () => {
  it("writes the questions in its summary", async () => {
    const skill = parallelogramAreaSkill(SMALL);
    const check: CheckDto = {
      id: "geometry.parallelogram-area.check",
      version: 1,
      skill: skill.id,
      title: { nb: "Arealet av et parallellogram", en: "The area of a parallelogram" },
      scope: { nb: "Parallellogram.", en: "Parallelogram." },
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
    await user.type(screen.getByTestId("answer"), "24");
    await user.click(screen.getByTestId("check-save"));
    await waitFor(() =>
      expect(
        within(screen.getByTestId("prompt")).getByTestId("parallelogram-area-base")
          .textContent,
      ).toBe("12 cm"),
    );
    await user.type(screen.getByTestId("answer"), "60");
    await user.click(screen.getByTestId("check-save"));
    const summary = await screen.findByTestId("check-summary");
    expect(summary.textContent).toContain(
      "Arealet av et parallellogram med grunnlinje 6 cm og høyde 4 cm",
    );
    expect(summary.textContent).toContain(
      "Arealet av et parallellogram med grunnlinje 12 cm og høyde 5 cm",
    );
  });
});
