// specs/019: powers, square roots, and Pythagoras. Practice with each figure, its visual help, the answer's unit, the
// lessons' square explorer, and the self-check. The service supplies every number, also each product and each square's
// area, and judges every answer; the app draws them.
import { cleanup, render, screen, waitFor, within } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { afterEach, describe, expect, it } from "vitest";
import type { CheckDto } from "../src/api/types";
import { App } from "../src/App";
import { spokenQuestion, writtenQuestion } from "../src/components/math/MathExpr";
import { RightTriangle } from "../src/components/math/PowerFigures";
import { SquareExplorer } from "../src/components/math/SquareExplorer";
import { StepVisual } from "../src/components/math/StepVisual";
import { createFakeApi } from "./fakeApi";
import { powerSkill } from "./powerFake";

afterEach(() => {
  cleanup();
  window.localStorage.clear();
  window.history.replaceState(null, "", "/");
});

const SQUARE = "numbers.powers.square-numbers"; // 7^2
const POWER = "numbers.powers.powers"; // 3^4
const ROOT = "numbers.square-roots.of-square-numbers"; // √36
const HYPOTENUSE = "geometry.pythagorean-theorem.hypotenuse"; // legs of 6 cm and 8 cm
const LEG = "geometry.pythagorean-theorem.leg"; // a leg of 5 cm and a hypotenuse of 13 cm

async function practise(definition: string) {
  const skill = powerSkill(definition);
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

/** Every number the figure writes. */
const drawn = (panel: HTMLElement) => [...panel.querySelectorAll("svg text")].map((text) => text.textContent);

/** Opens visual help and returns what each step says, and the panel. */
async function helpSteps(user: ReturnType<typeof userEvent.setup>, count: number, look: (panel: HTMLElement) => unknown = drawn) {
  await user.click(screen.getByTestId("toggle-help"));
  const panel = await screen.findByTestId("help-panel");
  const steps: { text: string; seen: unknown }[] = [];
  for (let i = 0; i < count; i++) {
    await user.click(within(panel).getByTestId("help-next"));
    const before = steps.at(-1)?.text;
    await waitFor(() => {
      const text = within(panel).getByTestId("help-step-text").textContent;
      expect(text).toBeTruthy();
      expect(text).not.toBe(before);
    });
    steps.push({ text: within(panel).getByTestId("help-step-text").textContent ?? "", seen: look(panel) });
  }
  return { panel, steps };
}

describe("a question in words", () => {
  it("names the power, the root, or the triangle, without the answer", () => {
    expect(spokenQuestion("nb", "power", 3, 4)).toBe("3 opphøyd i 4. Hva blir det?");
    expect(spokenQuestion("en", "square-number", 7, 2)).toBe("7 to the power of 2. What is it?");
    expect(spokenQuestion("nb", "square-root", 36, 2)).toBe("Kvadratroten av 36. Hva blir det?");
    expect(spokenQuestion("en", "hypotenuse", 6, 8)).toBe("A right triangle whose legs are 6 cm and 8 cm. How long is the hypotenuse?");
    expect(spokenQuestion("nb", "leg", 5, 13)).toBe("En rettvinklet trekant der den ene kateten er 5 cm og hypotenusen 13 cm. Hvor lang er den andre kateten?");
    expect(writtenQuestion("nb", "square-root", 36, 2)).toBe("Kvadratroten av 36");
    expect(writtenQuestion("en", "leg", 5, 13)).toBe("The leg when the other is 5 cm and the hypotenuse 13 cm");
    for (const lang of ["nb", "en"] as const) {
      expect(spokenQuestion(lang, "power", 3, 4)).not.toContain("81");
      expect(spokenQuestion(lang, "hypotenuse", 6, 8)).not.toContain("10");
      expect(spokenQuestion(lang, "leg", 5, 13)).not.toContain("12");
    }
  });
});

describe("practice", () => {
  it("writes a square number as a power and draws it as a square on the grid", async () => {
    const user = await practise(SQUARE);
    const prompt = screen.getByTestId("prompt");
    expect(prompt.querySelector("msup")?.textContent).toBe("72");
    expect(screen.getByText("Svar")).toBeTruthy();
    expect((await answer(user, "14")).textContent).toContain("14 er 7 × 2.");
    const { panel, steps } = await helpSteps(user, 3);
    expect(within(panel).getByTestId("grid-rectangle").querySelectorAll(".mkx-shape__square")).toHaveLength(49);
    expect(within(panel).getAllByTestId("row-dot")).toHaveLength(7);
    expect(steps.slice(0, 2).every((s) => !s.text.includes("49"))).toBe(true);
    expect(steps[2]?.text).toContain("7 × 7 = 49");
    expect((await answer(user, "49")).dataset.status).toBe("correct");
  });

  it("multiplies a power out one factor at a time", async () => {
    const user = await practise(POWER);
    expect(screen.getByTestId("prompt").querySelector("msup")?.textContent).toBe("34");
    expect((await answer(user, "12")).textContent).toContain("12 er 3 × 4.");
    expect((await answer(user, "64")).textContent).toContain("64 er 4 opphøyd i 3.");
    const factors = (panel: HTMLElement) => within(panel).getByTestId("factor-row").getAttribute("data-factors"); // MathML has no dataset in jsdom
    const { steps } = await helpSteps(user, 4, factors);
    expect(steps.map((s) => s.seen)).toEqual(["3 3 3 3", "9 3 3", "27 3", "81"]);
    expect(steps[1]?.text).toContain("Gang sammen de to første: 3 × 3 = 9.");
    expect((await answer(user, "81")).dataset.status).toBe("correct");
  });

  it("finds a square root as the side of a square, and tells it from half", async () => {
    const user = await practise(ROOT);
    const prompt = screen.getByTestId("prompt");
    expect(prompt.querySelector("msqrt")?.textContent).toBe("36");
    expect((await answer(user, "18")).textContent).toContain("18 er halvparten av 36.");
    expect((await answer(user, "-6")).textContent).toContain("det positive tallet som ganget med seg selv blir 36"); // −6 · −6 is 36 too (PR 100 review)
    const label = (panel: HTMLElement) => [
      within(panel).getByRole("img").getAttribute("aria-label"),
      panel.querySelectorAll('[data-testid="row-list"] li').length,
    ];
    const { steps } = await helpSteps(user, 3, label);
    expect(steps.map((s) => (s.seen as unknown[])[1])).toEqual([0, 6, 6]); // a screen reader counts the rows the step asks for (PR 100 review)
    for (const s of steps) s.seen = (s.seen as unknown[])[0];
    expect(steps[0]?.seen).toBe("Kvadrat på rutenett med 36 ruter.");
    expect(steps.slice(0, 2).every((s) => !String(s.seen).includes("Siden er"))).toBe(true);
    expect(steps[2]?.seen).toContain("Siden er 6.");
    expect((await answer(user, "6")).dataset.status).toBe("correct");
  });

  it("finds the hypotenuse with a square on each side, in cm", async () => {
    const user = await practise(HYPOTENUSE);
    const figure = within(screen.getByTestId("prompt")).getByTestId("right-triangle");
    expect(figure.getAttribute("aria-hidden")).toBe("true"); // the spoken question names it
    expect(drawn(screen.getByTestId("prompt"))).toEqual(["6 cm", "8 cm", "?"]);
    expect(screen.getByText("Svar i cm")).toBeTruthy();
    expect((await answer(user, "100")).textContent).toContain("100 er arealet av kvadratet på hypotenusen.");
    expect((await answer(user, "2")).textContent).toContain("2 er den ene kateten minus den andre."); // reachable (PR 100 review)
    const { panel, steps } = await helpSteps(user, 4);
    expect(steps.map((s) => s.seen)).toEqual([
      ["6 cm", "8 cm", "?"],
      ["36", "64", "6 cm", "8 cm", "?"],
      ["36", "64", "100", "6 cm", "8 cm", "?"],
      ["36", "64", "100", "6 cm", "8 cm", "10 cm"],
    ]);
    expect(within(panel).getByRole("img").getAttribute("aria-label")).toContain("Kvadratet på hypotenusen har arealet 100. Siden som manglet, er 10 cm.");
    expect((await answer(user, "10 cm")).dataset.status).toBe("correct");
  });

  it("finds a leg from the hypotenuse, and draws the help to scale", async () => {
    const user = await practise(LEG);
    const question = within(screen.getByTestId("prompt")).getByTestId("right-triangle");
    expect(question.dataset.sketch).toBe("true"); // the question alone gives no size for the missing leg
    expect(question.dataset.up).toBe("");
    expect((await answer(user, "8")).textContent).toContain("8 er 13 − 5.");
    const { panel, steps } = await helpSteps(user, 3);
    const figure = within(panel).getByTestId("right-triangle");
    expect(figure.dataset.sketch).toBe("false");
    expect(figure.dataset.up).toBe(""); // its size is drawn, never written
    expect(steps.map((s) => s.seen)).toEqual([
      ["5 cm", "?", "13 cm"],
      ["25", "169", "5 cm", "?", "13 cm"],
      ["25", "144", "169", "5 cm", "?", "13 cm"],
    ]);
    expect(steps.every((s) => !s.text.includes(" 12"))).toBe(true);
    expect((await answer(user, "12")).dataset.status).toBe("correct");
  });
});

describe("before the first help step (PR 100 review)", () => {
  it("shows the question itself, not a step's figure with numbers it has not got", async () => {
    for (const [definition, check] of [
      [POWER, (panel: HTMLElement) => expect(panel.querySelector('[data-testid="power-question"] msup')?.textContent).toBe("34")],
      [ROOT, (panel: HTMLElement) => expect(panel.querySelector('[data-testid="power-question"] msqrt')?.textContent).toBe("36")],
      [LEG, (panel: HTMLElement) => expect(drawn(panel)).toEqual(["5 cm", "?", "13 cm"])],
      [HYPOTENUSE, (panel: HTMLElement) => expect(drawn(panel)).toEqual(["6 cm", "8 cm", "?"])],
    ] as const) {
      const user = await practise(definition);
      await user.click(screen.getByTestId("toggle-help"));
      const panel = await screen.findByTestId("help-panel");
      check(panel);
      expect(within(panel).queryByTestId("factor-row")).toBeNull();
      expect(within(panel).queryByTestId("grid-rectangle")).toBeNull();
      cleanup();
      window.localStorage.clear();
      window.history.replaceState(null, "", "/");
    }
  });
});

describe("the figures", () => {
  it("draws the squares on a triangle to scale, so their areas agree with their sizes", () => {
    const { container } = render(<RightTriangle across={5} up={12} long={13} find="up" mark="all" acrossSquare={25} upSquare={144} longSquare={169} room />);
    const side = (testid: string) => {
      const points = (container.querySelector(`[data-testid="${testid}"]`)?.getAttribute("points") ?? "").split(" ").map((p) => p.split(",").map(Number));
      const [[x1 = 0, y1 = 0] = [], [x2 = 0, y2 = 0] = []] = points;
      return Math.hypot(x2 - x1, y2 - y1);
    };
    expect(side("square-up") / side("square-across")).toBeCloseTo(12 / 5);
    expect(side("square-long") / side("square-across")).toBeCloseTo(13 / 5);
  });

  it("keeps a lone question mark upright and turns a length along its side", () => {
    const { container } = render(<RightTriangle across={6} up={8} find="long" />);
    expect(container.querySelector('[data-testid="side-long"]')?.getAttribute("transform")).toBeNull();
    expect(container.querySelector('[data-testid="side-up"]')?.getAttribute("transform")).toContain("rotate(-90");
  });
});

describe("the lessons", () => {
  it("make a square larger and smaller, and say its side, area, and root", async () => {
    const api = createFakeApi();
    render(<SquareExplorer side={3} lang="nb" api={api} />);
    const user = userEvent.setup();
    const explorer = await screen.findByTestId("square-explorer");
    expect(explorer.textContent).toContain("Kvadratet er 3 bredt og 3 høyt. Arealet er 3 × 3 = 9. Kvadratroten av 9 er 3.");
    expect(api.calls).toContain("getSquareExplorer 3");
    await user.click(screen.getByTestId("square-larger"));
    expect(explorer.dataset.side).toBe("4");
    expect(explorer.textContent).toContain("Kvadratroten av 16 er 4.");
    expect(within(explorer).getAllByTestId("row-dot")).toHaveLength(4);
    for (let i = 0; i < 3; i++) await user.click(screen.getByTestId("square-smaller"));
    expect(explorer.dataset.side).toBe("1");
    expect(screen.getByTestId("square-smaller")).toHaveProperty("disabled", true);
  });

  it("offers to try again when the explorer cannot be loaded", async () => {
    const api = createFakeApi();
    api.fail.add("getSquareExplorer");
    render(<SquareExplorer side={3} lang="nb" api={api} />);
    await screen.findByTestId("visual-failed");
    api.fail.clear();
    await userEvent.setup().click(screen.getByRole("button"));
    expect(await screen.findByTestId("square-explorer")).toBeTruthy();
  });

  it("steps through an authored triangle", async () => {
    const api = createFakeApi();
    const user = userEvent.setup();
    render(<StepVisual type="hypotenuse" a={3} b={4} lang="en" api={api} />);
    await user.click(await screen.findByTestId("step-visual-next"));
    expect(screen.getByTestId("step-visual-text").textContent).toContain("Draw a square on each side you know: 3 × 3 = 9 and 4 × 4 = 16.");
    expect(api.calls).toContain("getVisualSteps hypotenuse 3 4");
  });
});

describe("the self-check", () => {
  it("writes the questions and the correct answers", async () => {
    const skill = powerSkill(SQUARE);
    const check: CheckDto = {
      id: "numbers.powers.check",
      version: 1,
      skill: skill.id,
      title: { nb: "Potenser", en: "Powers" },
      scope: { nb: "Potenser.", en: "Powers." },
      questions: [
        { definition: SQUARE, version: 1, seed: "1" },
        { definition: HYPOTENUSE, version: 1, seed: "1" },
      ],
    };
    render(<App api={createFakeApi({ skills: [skill], checks: [check] })} initialPath={`/checks/${check.id}`} />);
    const user = userEvent.setup();
    await user.click(await screen.findByTestId("check-start"));
    await screen.findByTestId("independent-question");
    expect(screen.getByText("Svar")).toBeTruthy();
    await user.type(screen.getByTestId("answer"), "49");
    await user.click(screen.getByTestId("check-save"));
    await waitFor(() => expect(screen.getByTestId("prompt").dataset.form).toBe("hypotenuse"));
    expect(screen.getByText("Svar i cm")).toBeTruthy();
    await user.type(screen.getByTestId("answer"), "10 cm");
    await user.click(screen.getByTestId("check-save"));
    const summary = await screen.findByTestId("check-summary");
    expect(summary.textContent).toContain("7 opphøyd i 2");
    expect(summary.textContent).toContain("Hypotenusen når katetene er 6 cm og 8 cm");
  });
});
