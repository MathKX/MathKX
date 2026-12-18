// specs/029: units of time. Practice, the ladder as help, the lesson's visual, and the self-check. The service supplies
// every value and judges every answer; the app writes them, with the units in words.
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
import { timeSkill } from "./timeFake";

afterEach(() => {
  cleanup();
  window.localStorage.clear();
  window.history.replaceState(null, "", "/");
});

const SMALLER = "geometry.time-units.time-to-smaller"; // 3 hours in minutes
const LARGER = "geometry.time-units.time-to-larger"; // 48 hours in days

async function practise(definition: string, lang?: "en") {
  if (lang) window.localStorage.setItem("mathkx.language.v1", lang);
  const skill = timeSkill(definition);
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
  within(panel).queryByTestId("time-ladder")
    ? {
        marked: within(panel)
          .queryAllByTestId("time-marked")
          .map((u) => u.textContent),
        path: within(panel).queryAllByTestId("time-edge-on").length,
        working:
          within(panel).queryByTestId("time-working")?.textContent ?? null,
      }
    : undefined;

async function helpSteps(user: ReturnType<typeof userEvent.setup>) {
  await user.click(screen.getByTestId("toggle-help"));
  const panel = await screen.findByTestId("help-panel");
  const before = within(panel).queryByTestId("time-question")?.textContent;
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
  it("is written and read with the units in words, one or many", () => {
    expect(writtenQuestion("nb", "time-unit", 3, 3600, 60)).toBe(
      "Hvor mange minutter er 3 timer?",
    );
    expect(writtenQuestion("en", "time-unit", 48, 3600, 86400)).toBe(
      "How many days is 48 hours?",
    );
    expect(spokenQuestion("nb", "time-unit", 2, 86400, 3600)).toBe(
      "Hvor mange timer er 2 døgn?",
    );
  });
});

describe("practice", () => {
  it("names the slip of 100, and marks both units before the answer", async () => {
    const user = await practise(SMALLER);
    expect(screen.getByTestId("prompt").textContent).toContain(
      "Hvor mange minutter er 3 timer?",
    );
    expect((await answer(user, "300")).textContent).toContain(
      "Tid går ikke i tiere",
    );
    expect((await answer(user, "3")).textContent).toContain(
      "Tallet må endre seg",
    );
    const { before, steps } = await helpSteps(user);
    expect(before).toBe("Hvor mange minutter er 3 timer?"); // the question, before the first step
    expect(steps.map((s) => s.ladder)).toEqual([
      { marked: ["timer, fra", "minutter, til"], path: 0, working: null },
      { marked: ["timer, fra", "minutter, til"], path: 1, working: "3 · 60" },
      {
        marked: ["timer, fra", "minutter, til"],
        path: 1,
        working: "3\u00a0timer = 180\u00a0minutter",
      },
    ]);
    expect(steps[0]?.text).toContain("Finn timer og minutter på trappa.");
    expect(steps[1]?.text).toContain(
      "Det går 60 minutter på 1\u00a0time. Du går ned trappa, så du ganger med 60.",
    );
    expect(steps[2]?.text).toContain(
      "3 · 60 = 180, så 3\u00a0timer er 180\u00a0minutter.",
    );
    expect((await answer(user, "180")).dataset.status).toBe("correct");
  });

  it("divides up the ladder, in English", async () => {
    const user = await practise(LARGER, "en");
    expect((await answer(user, "1152")).textContent).toContain(
      "wrong way on the ladder",
    );
    const { steps } = await helpSteps(user);
    expect(steps[1]?.ladder?.working).toBe("48 ÷ 24");
    expect(steps[1]?.text).toContain(
      "There are 24 hours in 1\u00a0day. You go up the ladder, so you divide by 24.",
    );
    expect(steps[2]?.ladder?.working).toBe("48\u00a0hours = 2\u00a0days");
    expect(steps[2]?.text).toContain(
      "48 ÷ 24 = 2, so 48\u00a0hours is 2\u00a0days.",
    );
  });
});

describe("the lesson", () => {
  it("steps through an authored question", async () => {
    const api = createFakeApi();
    const user = userEvent.setup();
    render(
      <StepVisual type="time-unit" a={3} b={3600} c={60} lang="nb" api={api} />,
    );
    const next = await screen.findByTestId("step-visual-next");
    expect(
      screen.getAllByTestId("time-marked").map((u) => u.textContent),
    ).toEqual(["timer, fra", "minutter, til"]); // its first step
    expect(screen.queryByTestId("time-working")).toBeNull();
    await user.click(next);
    expect(screen.getByTestId("time-working").textContent).toBe("3 · 60");
    expect(api.calls).toContain("getVisualSteps time-unit 3 3600 60");
  });
});

describe("the self-check", () => {
  it("writes the questions in its summary", async () => {
    const skill = timeSkill(SMALLER);
    const check: CheckDto = {
      id: "geometry.time-units.check",
      version: 1,
      skill: skill.id,
      title: { nb: "Tidsenheter", en: "Units of time" },
      scope: { nb: "Tidsenheter.", en: "Units of time." },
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
    await user.type(screen.getByTestId("answer"), "180");
    await user.click(screen.getByTestId("check-save"));
    await waitFor(() =>
      expect(screen.getByTestId("prompt").textContent).toContain(
        "Hvor mange døgn er 48 timer?",
      ),
    );
    await user.type(screen.getByTestId("answer"), "2");
    await user.click(screen.getByTestId("check-save"));
    const summary = await screen.findByTestId("check-summary");
    expect(summary.textContent).toContain("Hvor mange minutter er 3 timer?");
    expect(summary.textContent).toContain("Hvor mange døgn er 48 timer?");
  });
});
