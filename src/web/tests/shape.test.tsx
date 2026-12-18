// specs/018: area and perimeter. Practice with each figure, its visual help, the answer's unit, the lessons' explorers,
// and the self-check. The service supplies every number, also the parts and sides of an L-shape, and judges every
// answer; the app draws them.
import { cleanup, render, screen, waitFor, within } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { afterEach, describe, expect, it } from "vitest";
import type { CheckDto } from "../src/api/types";
import { App } from "../src/App";
import { spokenQuestion, writtenQuestion } from "../src/components/math/MathExpr";
import { RectangleExplorer } from "../src/components/math/RectangleExplorer";
import { LShape, SideRectangle, describeLShape } from "../src/components/math/ShapeFigures";
import { StepVisual } from "../src/components/math/StepVisual";
import { createFakeApi } from "./fakeApi";
import { shapeSkill } from "./shapeFake";

afterEach(() => {
  cleanup();
  window.localStorage.clear();
  window.history.replaceState(null, "", "/");
});

const AROUND = "geometry.perimeter.count-around"; // 5 by 3 squares
const PERIMETER = "geometry.perimeter.from-sides"; // 7 cm by 4 cm
const SQUARES = "geometry.area.count-squares"; // 6 by 4 squares
const AREA = "geometry.area.from-sides"; // 7 cm by 4 cm
const SPLIT = "geometry.area-perimeter.l-area"; // 7 by 5 without 2 by 1
const OUTLINE = "geometry.area-perimeter.l-perimeter"; // 7 by 5 without 4 by 3

async function practise(definition: string) {
  const skill = shapeSkill(definition);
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

/** Every number the figure writes, and what it says to a screen reader. */
const drawn = (panel: HTMLElement) => [...panel.querySelectorAll("svg text")].map((text) => text.textContent);
const label = (panel: HTMLElement) => within(panel).getByRole("img").getAttribute("aria-label");

/** Opens visual help and returns what each step draws and says. */
async function helpSteps(user: ReturnType<typeof userEvent.setup>, count: number) {
  await user.click(screen.getByTestId("toggle-help"));
  const panel = await screen.findByTestId("help-panel");
  const steps: { text: string; drawn: (string | null)[]; label: string | null }[] = [];
  for (let i = 0; i < count; i++) {
    await user.click(within(panel).getByTestId("help-next"));
    const before = steps.at(-1)?.text;
    await waitFor(() => {
      const text = within(panel).getByTestId("help-step-text").textContent;
      expect(text).toBeTruthy();
      expect(text).not.toBe(before);
    });
    steps.push({ text: within(panel).getByTestId("help-step-text").textContent ?? "", drawn: drawn(panel), label: label(panel) });
  }
  return { panel, steps };
}

describe("a question in words", () => {
  it("names the figure and what is asked, without the answer", () => {
    expect(spokenQuestion("nb", "grid-perimeter", 5, 3)).toBe(
      "Et rektangel på et rutenett der siden i en rute er 1. Det er 5 bredt og 3 høyt. Hva er omkretsen?",
    );
    expect(spokenQuestion("en", "side-area", 7, 4)).toBe("A rectangle 7 cm long and 4 cm high. What is the area?");
    expect(spokenQuestion("en", "l-area", 7, 5, 2, 1)).toContain("with a corner 2 wide and 1 high cut away at the top right"); // no "1 squares" (an L is often cut 1 high)
    expect(writtenQuestion("nb", "side-perimeter", 7, 4)).toBe("Omkretsen av et rektangel på 7 cm × 4 cm");
    expect(writtenQuestion("en", "l-perimeter", 7, 5, 4, 3)).toBe("The perimeter of an L of 7 × 5 squares without a corner of 4 × 3");
    for (const lang of ["nb", "en"] as const) {
      expect(spokenQuestion(lang, "grid-perimeter", 5, 3)).not.toContain("16");
      expect(spokenQuestion(lang, "grid-area", 6, 4)).not.toContain("24");
      expect(spokenQuestion(lang, "l-area", 7, 5, 2, 1)).not.toContain("33");
    }
  });
});

describe("practice", () => {
  it("counts the sides around a rectangle on a grid", async () => {
    const user = await practise(AROUND);
    const prompt = screen.getByTestId("prompt");
    const figure = within(prompt).getByTestId("grid-rectangle");
    expect(figure.querySelectorAll(".mkx-shape__square")).toHaveLength(15);
    expect(figure.getAttribute("aria-hidden")).toBe("true"); // the spoken question names it
    expect(prompt.textContent).toContain("Hva er omkretsen? Siden i en rute er 1.");
    expect(screen.getByText("Svar")).toBeTruthy();
    expect((await answer(user, "15")).textContent).toContain("15 er antall ruter, og det er arealet.");
    const { panel, steps } = await helpSteps(user, 3);
    expect(steps.map((s) => s.drawn)).toEqual([[], ["5", "3"], ["5", "3", "5", "3"]]);
    expect(steps[1]?.label).toContain("Bunnen er merket med 5, og siden til venstre med 3.");
    expect(steps.slice(0, 2).every((s) => !s.text.includes("16") && !s.label?.includes("16"))).toBe(true);
    expect(steps[2]?.label).toContain("Omkretsen er 16.");
    expect(within(panel).getAllByTestId("marked-sides")).toHaveLength(1);
    expect((await answer(user, "16")).dataset.status).toBe("correct");
  });

  it("works out a perimeter in cm, with or without the unit", async () => {
    const user = await practise(PERIMETER);
    expect(within(screen.getByTestId("prompt")).getByTestId("side-rectangle")).toBeTruthy();
    expect(screen.getByText("Svar i cm")).toBeTruthy();
    expect((await answer(user, "11")).textContent).toContain("11 er bare to av sidene.");
    const { steps } = await helpSteps(user, 3);
    expect(steps.map((s) => s.drawn)).toEqual([
      ["7 cm", "4 cm"],
      ["7 cm", "4 cm", "7 cm", "4 cm"],
      ["7 cm", "4 cm", "7 cm", "4 cm"],
    ]);
    expect((await answer(user, "22 cm")).dataset.status).toBe("correct");
  });

  it("counts the squares in rows, and tells the area from the perimeter", async () => {
    const user = await practise(SQUARES);
    expect((await answer(user, "20")).textContent).toContain("20 er omkretsen, veien rundt.");
    const { panel, steps } = await helpSteps(user, 3);
    expect(within(panel).getAllByTestId("row-dot")).toHaveLength(4);
    expect(steps[1]?.text).toContain("Rutene ligger i rader, 6 i hver rad. Tell radene: 4.");
    expect(steps[2]?.label).toContain("Arealet er 24 ruter.");
    expect((await answer(user, "24")).dataset.status).toBe("correct");
  });

  it("asks for an area in cm² and takes the unit in any of its spellings", async () => {
    const user = await practise(AREA);
    expect(screen.getByText("Svar i cm²")).toBeTruthy();
    expect((await answer(user, "22")).textContent).toContain("22 er omkretsen.");
    expect((await answer(user, "28 cm")).dataset.status).toBe("invalid-response");
    const { panel, steps } = await helpSteps(user, 3);
    expect(within(panel).getByTestId("unit-squares")).toBeTruthy();
    expect(steps[2]?.label).toContain("Arealet er 28 cm².");
    expect((await answer(user, "28 cm2")).dataset.status).toBe("correct");
  });

  it("cuts an L-shape in two rectangles, with the areas from the service", async () => {
    const user = await practise(SPLIT);
    const figure = within(screen.getByTestId("prompt")).getByTestId("l-shape");
    expect(figure.querySelectorAll(".mkx-shape__square")).toHaveLength(33);
    expect((await answer(user, "35")).textContent).toContain("35 er arealet av hele rektangelet.");
    const { panel, steps } = await helpSteps(user, 4);
    expect(within(panel).getByTestId("split-line")).toBeTruthy();
    expect(steps[2]?.drawn).toEqual(["28", "5"]);
    expect(steps[2]?.text).toContain("Det nederste er 7 bredt og 4 høyt: 4 × 7 = 28. Det øverste er 5 bredt og 1 høyt: 1 × 5 = 5.");
    expect(steps[2]?.label).toContain("Arealet av det nederste rektangelet er 28, og av det øverste 5.");
    expect(within(panel).getByTestId("top-part")).toBeTruthy();
    expect(steps.slice(0, 3).every((s) => !s.text.includes("33") && !s.label?.includes("33"))).toBe(true);
    expect(steps[3]?.text).toContain("Legg sammen: 28 + 5 = 33 ruter.");
    expect((await answer(user, "33")).dataset.status).toBe("correct");
  });

  it("goes around an L-shape, six sides long", async () => {
    const user = await practise(OUTLINE);
    expect((await answer(user, "23")).textContent).toContain("23 er et areal");
    const { steps } = await helpSteps(user, 3);
    expect(steps[1]?.drawn).toEqual(["7", "2", "4", "3", "3", "5"]);
    expect(steps[1]?.label).toContain("fra nede til venstre: 7, 2, 4, 3, 3 og 5.");
    expect(steps[2]?.text).toContain("7 + 2 + 4 + 3 + 3 + 5 = 24.");
    expect((await answer(user, "24")).dataset.status).toBe("correct");
  });

  it("keeps the question and the answer in My work", async () => {
    const user = await practise(AREA);
    await answer(user, "28 cm²");
    await user.click(screen.getByRole("link", { name: "Mitt arbeid" }));
    await user.click(await screen.findByTestId("progress-questions"));
    const item = await screen.findByTestId("record-item");
    expect(within(item).getByTestId("record-question").textContent).toBe("Arealet av et rektangel på 7 cm × 4 cm");
    expect(item.textContent).toContain("28");
  });
});

describe("the lessons' figures", () => {
  it("makes a rectangle wider or taller one square at a time, and says its perimeter", async () => {
    const api = createFakeApi();
    render(<RectangleExplorer measure="perimeter" width={4} height={3} lang="en" api={api} />);
    const user = userEvent.setup();
    const explorer = await screen.findByTestId("perimeter-explorer");
    expect(explorer.textContent).toContain("The rectangle is 4 wide and 3 high. Its perimeter is 4 + 3 + 4 + 3 = 14.");
    expect(api.calls).toContain("getRectangleExplorer perimeter 4 3");
    await user.click(screen.getByTestId("rectangle-wider"));
    await user.click(screen.getByTestId("rectangle-taller"));
    expect([explorer.dataset.width, explorer.dataset.height]).toEqual(["5", "4"]);
    expect(explorer.textContent).toContain("Its perimeter is 5 + 4 + 5 + 4 = 18.");
    expect(drawn(explorer)).toEqual(["5", "4", "5", "4"]);
    for (let i = 0; i < 3; i++) await user.click(screen.getByTestId("rectangle-lower"));
    expect(screen.getByTestId("rectangle-lower")).toHaveProperty("disabled", true);
    expect(screen.getByTestId("rectangle-taller")).toHaveProperty("disabled", false);
  });

  it("says an area as rows of squares, and stops at the edge of the grid", async () => {
    render(<RectangleExplorer measure="area" width={9} height={3} lang="nb" api={createFakeApi()} />);
    const user = userEvent.setup();
    const explorer = await screen.findByTestId("area-explorer");
    expect(explorer.textContent).toContain("Rektangelet er 9 bredt og 3 høyt. Arealet er 3 × 9 = 27.");
    await user.click(screen.getByTestId("rectangle-wider"));
    expect(screen.getByTestId("rectangle-wider")).toHaveProperty("disabled", true);
    expect(within(explorer).getAllByTestId("row-dot")).toHaveLength(3);
    expect(label(explorer)).toContain("Rader: 3. Ruter i hver rad: 10.");
  });

  it("offers to try again when an explorer cannot be loaded", async () => {
    const api = createFakeApi();
    api.fail.add("getRectangleExplorer");
    render(<RectangleExplorer measure="area" width={4} height={3} lang="nb" api={api} />);
    await screen.findByTestId("visual-failed");
    api.fail.clear();
    await userEvent.setup().click(screen.getByRole("button"));
    expect(await screen.findByTestId("area-explorer")).toBeTruthy();
  });

  it("steps through an authored L-shape with all four numbers", async () => {
    const api = createFakeApi();
    const user = userEvent.setup();
    render(<StepVisual type="l-perimeter" a={8} b={5} c={3} d={2} lang="en" api={api} />);
    await user.click(await screen.findByTestId("step-visual-next"));
    expect(screen.getByTestId("step-visual-text").textContent).toContain("8 along the bottom, 3 up, 3 in, 2 up, 5 along the top, and 5 down again.");
    expect(api.calls).toContain("getVisualSteps l-perimeter 8 5 3 2");
  });
});

describe("the figures (PR 99 review)", () => {
  it("keeps the two lengths at a small cut apart", () => {
    const { container } = render(<LShape width={5} height={4} cutWidth={1} cutHeight={1} mark="sides" sides={[5, 3, 1, 1, 4, 4]} />);
    const at = (testid: string) => Number(container.querySelector(`[data-testid="${testid}"]`)?.getAttribute("x"));
    expect(at("side-4")).toBeLessThan(4 * 28); // inside the figure, left of the cut's upright side
    expect(at("side-3")).toBeGreaterThan(4 * 28);
    expect(container.querySelector('[data-testid="side-4"]')?.classList.contains("mkx-shape__length--inside")).toBe(true);
  });

  it("draws a rectangle for its area to scale, so its squares are square", () => {
    const { container } = render(<SideRectangle width={10} height={2} squares toScale />);
    const face = container.querySelector(".mkx-shape__face");
    expect(Number(face?.getAttribute("width")) / Number(face?.getAttribute("height"))).toBe(5);
    const sketch = render(<SideRectangle width={10} height={2} />).container.querySelector(".mkx-shape__face");
    expect(Number(sketch?.getAttribute("width")) / Number(sketch?.getAttribute("height"))).toBe(2.5);
  });

  it("says the top part is hatched only when it is", () => {
    const shape = { width: 8, height: 5, cutWidth: 3, cutHeight: 2 };
    expect(describeLShape("nb", { ...shape, mark: "split" })).not.toContain("skravert");
    expect(describeLShape("nb", { ...shape, mark: "parts", bottom: 24, top: 10 })).toContain("Det øverste er skravert.");
  });
});

describe("the self-check", () => {
  it("writes the questions with their units and the correct answers", async () => {
    const skill = shapeSkill(AREA);
    const check: CheckDto = {
      id: "geometry.area.check",
      version: 1,
      skill: skill.id,
      title: { nb: "Areal", en: "Area" },
      scope: { nb: "Areal.", en: "Area." },
      questions: [
        { definition: SQUARES, version: 1, seed: "1" },
        { definition: AREA, version: 1, seed: "1" },
      ],
    };
    render(<App api={createFakeApi({ skills: [skill], checks: [check] })} initialPath={`/checks/${check.id}`} />);
    const user = userEvent.setup();
    await user.click(await screen.findByTestId("check-start"));
    await screen.findByTestId("independent-question");
    expect(screen.getByText("Svar")).toBeTruthy();
    await user.type(screen.getByTestId("answer"), "24");
    await user.click(screen.getByTestId("check-save"));
    await waitFor(() => expect(screen.getByTestId("prompt").dataset.form).toBe("side-area"));
    expect(screen.getByText("Svar i cm²")).toBeTruthy();
    await user.type(screen.getByTestId("answer"), "28 cm²");
    await user.click(screen.getByTestId("check-save"));
    const summary = await screen.findByTestId("check-summary");
    expect(summary.textContent).toContain("Arealet av et rektangel på 7 cm × 4 cm");
  });
});
