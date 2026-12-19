// specs/034: the volume of a box. Practice, the layers as help, the lesson's visual, and the self-check. The service
// supplies every value and judges every answer; the app draws the box from its sides and writes them.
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
import { cuboidSkill } from "./cuboidFake";
import { createFakeApi } from "./fakeApi";

afterEach(() => {
  cleanup();
  window.localStorage.clear();
  window.history.replaceState(null, "", "/");
});

const SMALL = "geometry.cuboid-volume.cuboid-small"; // 4 by 2 by 3
const LARGE = "geometry.cuboid-volume.cuboid-large"; // 8 by 3 by 6

async function practise(definition: string, lang?: "en") {
  if (lang) window.localStorage.setItem("mathkx.language.v1", lang);
  const skill = cuboidSkill(definition);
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
  sides: within(root).queryByTestId("cuboid-figure")?.dataset.sides ?? null,
  layer: within(root).queryByTestId("cuboid-layer") !== null,
  working: within(root).queryByTestId("cuboid-working")?.textContent ?? null,
});

async function helpSteps(user: ReturnType<typeof userEvent.setup>) {
  await user.click(screen.getByTestId("toggle-help"));
  const panel = await screen.findByTestId("help-panel");
  const steps: {
    text: string;
    figure: ReturnType<typeof figure>;
    description: string | null;
  }[] = [];
  for (let i = 0; i < 3; i++) {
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
    });
  }
  return steps;
}

describe("a question", () => {
  it("is said in words, written for My work, and answered in cm³", () => {
    expect(spokenQuestion("nb", "cuboid-volume", 4, 2, 3)).toBe(
      "En boks er 4 cm lang, 2 cm bred og 3 cm høy. Hvor stort er volumet i kubikkcentimeter?",
    );
    expect(spokenQuestion("en", "cuboid-volume", 4, 2, 3)).toBe(
      "A box is 4 cm long, 2 cm wide, and 3 cm high. What is its volume in cubic centimetres?",
    );
    expect(writtenQuestion("nb", "cuboid-volume", 4, 2, 3)).toBe(
      "Volumet av en boks på 4 cm × 2 cm × 3 cm",
    );
    expect(answerLabel("nb", "cuboid-volume")).toBe("Svar i cm³");
  });
});

describe("practice", () => {
  it("draws the box, names one layer, and marks the bottom layer before it multiplies by the height", async () => {
    const user = await practise(SMALL);
    const prompt = screen.getByTestId("prompt");
    expect(
      within(prompt).getByTestId("cuboid-figure").getAttribute("aria-hidden"),
    ).toBe("true");
    expect(within(prompt).getByTestId("cuboid-length").textContent).toBe(
      "4 cm",
    );
    expect(within(prompt).getByTestId("cuboid-width").textContent).toBe("2 cm");
    expect(within(prompt).getByTestId("cuboid-height").textContent).toBe(
      "3 cm",
    );
    expect((await answer(user, "8")).textContent).toContain(
      "Det er arealet av én av sideflatene.",
    );
    const steps = await helpSteps(user);
    expect(steps.map((s) => s.figure)).toEqual([
      { sides: "4 2 3", layer: false, working: null },
      { sides: "4 2 3", layer: true, working: "4 · 2 = 8" },
      { sides: "4 2 3", layer: true, working: "8 · 3 = 24 cm³" },
    ]);
    expect(steps[0]?.description).toBe(
      "En boks som er 4 cm lang, 2 cm bred og 3 cm høy, delt i terninger på 1 cm³.",
    );
    expect(steps[2]?.description).toContain("Volumet er 24 cm³.");
    expect((await answer(user, "24")).dataset.status).toBe("correct");
  });

  it("names the sides added and the surface, in English", async () => {
    const user = await practise(LARGE, "en");
    expect((await answer(user, "17")).textContent).toContain(
      "That is the sum of the sides.",
    );
    expect((await answer(user, "180")).textContent).toContain(
      "That is the area of all six faces.",
    );
  });
});

describe("the lesson", () => {
  it("steps through an authored question", async () => {
    const api = createFakeApi();
    const user = userEvent.setup();
    render(
      <StepVisual type="cuboid-volume" a={3} b={2} c={2} lang="nb" api={api} />,
    );
    const next = await screen.findByTestId("step-visual-next");
    expect(screen.getByTestId("cuboid-figure").dataset.sides).toBe("3 2 2");
    await user.click(next);
    expect(screen.getByTestId("cuboid-working").textContent).toBe("3 · 2 = 6");
    expect(api.calls).toContain("getVisualSteps cuboid-volume 3 2 2");
  });
});

describe("a box one layer high", () => {
  it("marks its bottom layer but leaves the count, which is the answer, to the last step", async () => {
    const user = userEvent.setup();
    render(
      <StepVisual
        type="cuboid-volume"
        a={6}
        b={5}
        c={1}
        lang="nb"
        api={createFakeApi()}
      />,
    );
    const next = await screen.findByTestId("step-visual-next");
    await user.click(next);
    expect(screen.getByTestId("cuboid-layer")).toBeTruthy();
    expect(screen.queryByTestId("cuboid-working")).toBeNull();
    expect(screen.getByTestId("cuboid-figure").getAttribute("aria-label")).toBe(
      "En boks som er 6 cm lang, 5 cm bred og 1 cm høy, delt i terninger på 1 cm³. Bunnlaget er merket.",
    );
    expect(document.body.textContent).not.toContain("30");
    await user.click(next);
    expect(screen.getByTestId("cuboid-working").textContent).toBe(
      "30 · 1 = 30 cm³",
    );
  });
});

describe("repeats", () => {
  it("are the same box whichever way it stands", () => {
    expect(pairKey(4, 2, 3, undefined, "cuboid-volume")).toBe(
      pairKey(2, 3, 4, undefined, "cuboid-volume"),
    );
    expect(pairKey(4, 2, 3, undefined, "cuboid-volume")).not.toBe(
      pairKey(4, 2, 4, undefined, "cuboid-volume"),
    );
    expect(pairKey(2, 3, 4, undefined, "cuboid-volume")).not.toBe(
      pairKey(2, 3, 4, undefined, "mean"),
    );
  });
});

describe("the self-check", () => {
  it("writes the questions in its summary", async () => {
    const skill = cuboidSkill(SMALL);
    const check: CheckDto = {
      id: "geometry.cuboid-volume.check",
      version: 1,
      skill: skill.id,
      title: { nb: "Volum av en boks", en: "The volume of a box" },
      scope: { nb: "Volum.", en: "Volume." },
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
        within(screen.getByTestId("prompt")).getByTestId("cuboid-length")
          .textContent,
      ).toBe("8 cm"),
    );
    await user.type(screen.getByTestId("answer"), "144");
    await user.click(screen.getByTestId("check-save"));
    const summary = await screen.findByTestId("check-summary");
    expect(summary.textContent).toContain(
      "Volumet av en boks på 4 cm × 2 cm × 3 cm",
    );
    expect(summary.textContent).toContain(
      "Volumet av en boks på 8 cm × 3 cm × 6 cm",
    );
  });
});
