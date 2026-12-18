// specs/028: units of length. Practice, the ladder as help, the lesson's visual, and the self-check. The service supplies
// every value and judges every answer; the app writes them.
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
  spokenQuestion,
  writtenQuestion,
} from "../src/components/math/MathExpr";
import { StepVisual } from "../src/components/math/StepVisual";
import { createFakeApi } from "./fakeApi";
import { lengthSkill } from "./lengthFake";

afterEach(() => {
  cleanup();
  window.localStorage.clear();
  window.history.replaceState(null, "", "/");
});

const SMALLER = "geometry.length-units.length-to-smaller"; // 3 m in cm
const LARGER = "geometry.length-units.length-to-larger"; // 400 cm in m

async function practise(definition: string, lang?: "en") {
  if (lang) window.localStorage.setItem("mathkx.language.v1", lang);
  const skill = lengthSkill(definition);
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

/** What the ladder shows: the marked units, as read aloud, the steps on the way, and the working under it. */
const ladder = (panel: HTMLElement) =>
  within(panel).queryByTestId("length-ladder")
    ? {
        marked: within(panel)
          .queryAllByTestId("length-marked")
          .map((u) => u.textContent),
        path: within(panel).queryAllByTestId("length-edge-on").length,
        working:
          within(panel).queryByTestId("length-working")?.textContent ?? null,
      }
    : undefined;

async function helpSteps(user: ReturnType<typeof userEvent.setup>) {
  await user.click(screen.getByTestId("toggle-help"));
  const panel = await screen.findByTestId("help-panel");
  const before = within(panel).queryByTestId("length-question")?.textContent;
  const steps: { text: string; ladder: ReturnType<typeof ladder> }[] = [];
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
      ladder: ladder(panel),
    });
  }
  return { before, steps };
}

describe("a question", () => {
  it("is written with symbols and read with the units in words", () => {
    expect(writtenQuestion("nb", "length-unit", 3, 1000, 10)).toBe(
      "Gjør om 3 m til cm.",
    );
    expect(writtenQuestion("en", "length-unit", 400, 10, 1000)).toBe(
      "Change 400 cm to m.",
    );
    expect(spokenQuestion("nb", "length-unit", 3, 1000, 10)).toBe(
      "Gjør om 3 meter til centimeter.",
    );
    expect(spokenQuestion("en", "length-unit", 1, 1000000, 1000)).toBe(
      "Change 1 kilometre to metres.",
    );
  });
});

describe("practice", () => {
  it("names the wrong way, and marks both units before the answer", async () => {
    const user = await practise(SMALLER);
    expect(screen.getByTestId("prompt").textContent).toContain(
      "Gjør om 3 m til cm.",
    );
    expect((await answer(user, "30")).textContent).toContain(
      "feil tall å gange eller dele med",
    );
    expect((await answer(user, "3")).textContent).toContain(
      "Tallet må endre seg",
    );
    const { before, steps } = await helpSteps(user);
    expect(before).toBe("Gjør om 3 m til cm."); // the question, before the first step
    expect(steps.map((s) => s.ladder)).toEqual([
      { marked: ["m, fra", "cm, til"], path: 0, working: null },
      { marked: ["m, fra", "cm, til"], path: 2, working: "3 · 100" }, // the number alone: 3 m · 100 would be 300 m (PR 109 review)
      {
        marked: ["m, fra", "cm, til"],
        path: 2,
        working: "3\u00a0m = 300\u00a0cm",
      },
    ]);
    expect(steps[1]?.text).toContain(
      "Det går 100 cm på 1\u00a0m. Du går ned trappa, så du ganger med 100.",
    );
    expect(steps[2]?.text).toContain(
      "3 · 100 = 300, så 3\u00a0m er 300\u00a0cm.",
    );
    expect((await answer(user, "300")).dataset.status).toBe("correct");
  });

  it("divides up the ladder, in English", async () => {
    const user = await practise(LARGER, "en");
    expect((await answer(user, "40000")).textContent).toContain(
      "wrong way on the ladder",
    );
    const { steps } = await helpSteps(user);
    expect(steps[1]?.ladder?.working).toBe("400 ÷ 100"); // the English division sign (PR 109 review)
    expect(steps[1]?.text).toContain(
      "There are 100 cm in 1\u00a0m. You go up the ladder, so you divide by 100.",
    );
    expect(steps[2]?.ladder?.working).toBe("400\u00a0cm = 4\u00a0m");
  });
});

describe("the lesson", () => {
  it("steps through an authored question", async () => {
    const api = createFakeApi();
    const user = userEvent.setup();
    render(
      <StepVisual
        type="length-unit"
        a={4000}
        b={1}
        c={1000}
        lang="nb"
        api={api}
      />,
    );
    const next = await screen.findByTestId("step-visual-next");
    expect(
      screen.getAllByTestId("length-marked").map((u) => u.textContent),
    ).toEqual(["m, til", "mm, fra"]); // its first step
    expect(screen.queryByTestId("length-working")).toBeNull();
    await user.click(next);
    expect(screen.getByTestId("length-working").textContent).toBe(
      "4000 : 1000",
    );
    expect(api.calls).toContain("getVisualSteps length-unit 4000 1 1000");
  });
});

describe("the self-check", () => {
  it("writes the questions in its summary", async () => {
    const skill = lengthSkill(SMALLER);
    const check: CheckDto = {
      id: "geometry.length-units.check",
      version: 1,
      skill: skill.id,
      title: { nb: "Lengdeenheter", en: "Units of length" },
      scope: { nb: "Lengdeenheter.", en: "Units of length." },
      questions: [
        { definition: SMALLER, version: 1, seed: "1" },
        { definition: LARGER, version: 1, seed: "1" },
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
    await user.type(screen.getByTestId("answer"), "300");
    await user.click(screen.getByTestId("check-save"));
    await waitFor(() =>
      expect(screen.getByTestId("prompt").textContent).toContain(
        "Gjør om 400 cm til m.",
      ),
    );
    await user.type(screen.getByTestId("answer"), "4");
    await user.click(screen.getByTestId("check-save"));
    const summary = await screen.findByTestId("check-summary");
    expect(summary.textContent).toContain("Gjør om 3 m til cm.");
    expect(summary.textContent).toContain("Gjør om 400 cm til m.");
  });
});
