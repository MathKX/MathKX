// specs/036: the area of a triangle. Practice, the rectangle and its halves as help, the lesson's visual, and the
// self-check. The service supplies every value and judges every answer; the app draws the triangle and writes them.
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
import { triangleAreaSkill } from "./triangleAreaFake";

afterEach(() => {
  cleanup();
  window.localStorage.clear();
  window.history.replaceState(null, "", "/");
});

const SMALL = "geometry.triangle-area.triangle-small"; // base 6, height 4
const LARGE = "geometry.triangle-area.triangle-large"; // base 12, height 9

async function practise(definition: string, lang?: "en") {
  if (lang) window.localStorage.setItem("mathkx.language.v1", lang);
  const skill = triangleAreaSkill(definition);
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
  rectangle: within(root).queryByTestId("triangle-area-rectangle") !== null,
  halves: within(root).queryByTestId("triangle-area-halves") !== null,
  working:
    within(root).queryByTestId("triangle-area-working")?.textContent ?? null,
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
        .getByTestId("triangle-area-figure")
        .getAttribute("aria-label"),
      all: panel.textContent ?? "",
    });
  }
  return steps;
}

describe("a question", () => {
  it("is said in words, written for My work, and answered in cm²", () => {
    expect(spokenQuestion("nb", "triangle-area", 6, 4)).toBe(
      "En trekant har grunnlinje 6 cm og høyde 4 cm. Hvor stort er arealet i kvadratcentimeter?",
    );
    expect(spokenQuestion("en", "triangle-area", 6, 4)).toBe(
      "A triangle has a base of 6 cm and a height of 4 cm. What is its area in square centimetres?",
    );
    expect(writtenQuestion("nb", "triangle-area", 6, 4)).toBe(
      "Arealet av en trekant med grunnlinje 6 cm og høyde 4 cm",
    );
    expect(answerLabel("nb", "triangle-area")).toBe("Svar i cm²");
  });
});

describe("practice", () => {
  it("draws the triangle, then the rectangle around it, its halves, and the area only on the last step", async () => {
    const user = await practise(SMALL);
    const prompt = screen.getByTestId("prompt");
    const question = within(prompt).getByTestId("triangle-area-figure");
    expect(question.getAttribute("aria-hidden")).toBe("true");
    expect(question.dataset.sides).toBe("6 4 2");
    expect(within(prompt).getByTestId("triangle-area-base").textContent).toBe(
      "6 cm",
    );
    expect(
      within(prompt).getByTestId("triangle-area-height-label").textContent,
    ).toBe("4 cm");
    expect((await answer(user, "24")).textContent).toContain(
      "Det er arealet av hele rektangelet rundt trekanten.",
    );
    const steps = await helpSteps(user);
    expect(steps.map((s) => s.figure)).toEqual([
      { rectangle: false, halves: false, working: null },
      { rectangle: true, halves: false, working: "6 · 4 = 24 cm²" },
      { rectangle: true, halves: true, working: "6 · 4 = 24 cm²" },
      { rectangle: true, halves: false, working: "6 · 4 : 2 = 12 cm²" },
    ]);
    expect(steps[1]?.description).toBe(
      "En trekant med grunnlinje 6 cm og høyde 4 cm på et rutenett med en rute for hver kvadratcentimeter. Høyden er stiplet fra grunnlinjen opp til det øverste hjørnet. Et rektangel på 6 cm × 4 cm er tegnet rundt trekanten: 24 cm².",
    );
    expect(steps[2]?.description).toContain(
      "I hver del er den ene halvdelen inni trekanten og den andre utenfor, skyggelagt.",
    );
    steps.slice(0, 3).forEach((s) => expect(s.all).not.toContain("12"));
    expect(steps[3]?.description).toContain("Arealet av trekanten er 12 cm².");
    expect((await answer(user, "12 cm²")).dataset.status).toBe("correct");
  });

  it("names the base and the height added", async () => {
    const user = await practise(SMALL);
    expect((await answer(user, "10")).textContent).toContain(
      "Det er grunnlinjen og høyden lagt sammen.",
    );
    expect((await answer(user, "11")).textContent).toContain(
      "Gang grunnlinjen med høyden, og del på 2.",
    );
  });

  it("names the whole rectangle, in English", async () => {
    const user = await practise(LARGE, "en");
    expect((await answer(user, "108")).textContent).toContain(
      "That is the area of the whole rectangle around the triangle.",
    );
    expect((await answer(user, "54")).dataset.status).toBe("correct");
  });
});

describe("the lesson", () => {
  it("steps through an authored triangle", async () => {
    const api = createFakeApi();
    const user = userEvent.setup();
    render(<StepVisual type="triangle-area" a={5} b={6} lang="nb" api={api} />);
    const next = await screen.findByTestId("step-visual-next");
    expect(screen.getByTestId("triangle-area-figure").dataset.sides).toBe(
      "5 6 1",
    );
    await user.click(next);
    expect(screen.getByTestId("triangle-area-working").textContent).toBe(
      "5 · 6 = 30 cm²",
    );
    expect(api.calls).toContain("getVisualSteps triangle-area 5 6");
  });

  it("writes the division as English does, with ÷ (PR 117 review)", async () => {
    const user = userEvent.setup();
    render(
      <StepVisual
        type="triangle-area"
        a={5}
        b={6}
        lang="en"
        api={createFakeApi()}
      />,
    );
    const next = await screen.findByTestId("step-visual-next");
    for (let i = 0; i < 3; i++) await user.click(next);
    expect(screen.getByTestId("triangle-area-working").textContent).toBe(
      "5 · 6 ÷ 2 = 15 cm²",
    );
  });
});

describe("the self-check", () => {
  it("writes the questions in its summary", async () => {
    const skill = triangleAreaSkill(SMALL);
    const check: CheckDto = {
      id: "geometry.triangle-area.check",
      version: 1,
      skill: skill.id,
      title: { nb: "Arealet av en trekant", en: "The area of a triangle" },
      scope: { nb: "Trekant.", en: "Triangle." },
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
    await user.type(screen.getByTestId("answer"), "12");
    await user.click(screen.getByTestId("check-save"));
    await waitFor(() =>
      expect(
        within(screen.getByTestId("prompt")).getByTestId("triangle-area-base")
          .textContent,
      ).toBe("12 cm"),
    );
    await user.type(screen.getByTestId("answer"), "54");
    await user.click(screen.getByTestId("check-save"));
    const summary = await screen.findByTestId("check-summary");
    expect(summary.textContent).toContain(
      "Arealet av en trekant med grunnlinje 6 cm og høyde 4 cm",
    );
    expect(summary.textContent).toContain(
      "Arealet av en trekant med grunnlinje 12 cm og høyde 9 cm",
    );
  });
});
