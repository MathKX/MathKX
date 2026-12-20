// specs/052: the distance from a speed and a time. Practice, the road as help, the lesson's visual, and the
// self-check. The service supplies every value and judges every answer; the app draws the road from them.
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
import { distanceSkill } from "./distanceFake";

afterEach(() => {
  cleanup();
  window.localStorage.clear();
  window.history.replaceState(null, "", "/");
});

const SMALL = "numbers.speed-distance.distance-small"; // 40 km/h for 3 hours
const MEDIUM = "numbers.speed-distance.distance-medium"; // 60 km/h for 4 hours
const LARGE = "numbers.speed-distance.distance-large"; // 120 km/h for 8 hours

async function practise(definition: string, lang?: "en") {
  if (lang) window.localStorage.setItem("mathkx.language.v1", lang);
  const skill = distanceSkill(definition);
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

const road = (root: HTMLElement) => ({
  speed: within(root).getByTestId("distance-speed").textContent,
  parts: within(root).getAllByTestId("distance-part").length,
  hours: within(root).getAllByTestId("distance-hour").map((h) => h.textContent),
  km: within(root).queryAllByTestId("distance-km").map((k) => k.textContent),
  x: within(root).queryByTestId("distance-x")?.textContent ?? null,
  working: within(root).queryByTestId("distance-working")?.textContent ?? null,
});

async function helpSteps(user: ReturnType<typeof userEvent.setup>) {
  await user.click(screen.getByTestId("toggle-help"));
  const panel = await screen.findByTestId("help-panel");
  const steps: {
    road: ReturnType<typeof road>;
    text: string;
    description: string | null;
    all: string;
  }[] = [];
  for (let i = 0; i < 3; i++) {
    await user.click(within(panel).getByTestId("help-next"));
    const previous = steps.at(-1)?.text;
    await waitFor(() =>
      expect(within(panel).getByTestId("help-step-text").textContent).not.toBe(
        previous,
      ),
    );
    steps.push({
      road: road(panel),
      text: within(panel).getByTestId("help-step-text").textContent ?? "",
      description: within(panel)
        .getByTestId("distance-road")
        .getAttribute("aria-label"),
      all: panel.textContent ?? "",
    });
  }
  return steps;
}

describe("a question", () => {
  it("is said and written in words, and answered in km", () => {
    expect(spokenQuestion("nb", "distance", 60, 3)).toBe(
      "En bil kjører med farten 60 kilometer i timen i 3 timer. Hvor langt kjører bilen?",
    );
    expect(spokenQuestion("en", "distance", 60, 3)).toBe(
      "A car drives at 60 kilometres per hour for 3 hours. How far does the car go?",
    );
    expect(writtenQuestion("nb", "distance", 60, 3)).toBe(
      "En bil kjører med farten 60 km/t i 3 timer. Hvor langt kjører bilen?",
    );
    expect(accessibleQuestion("nb", "distance", 60, 3)).toBe(
      "En bil kjører med farten 60 kilometer i timen i 3 timer. Hvor langt kjører bilen?",
    );
    expect(answerLabel("nb", "distance")).toBe("Svar i km");
  });
});

describe("practice", () => {
  it("cuts the road into hours, gives each hour's kilometres, and the distance only on the last step", async () => {
    const user = await practise(SMALL);
    expect((await answer(user, "40")).textContent).toContain(
      "Det er hvor langt bilen kjører på én time.",
    );
    const steps = await helpSteps(user);
    const hours = ["0 t", "1 t", "2 t", "3 t"];
    expect(steps.map((s) => s.road)).toEqual([
      { speed: "40 km/t", parts: 3, hours, km: [], x: null, working: null },
      { speed: "40 km/t", parts: 3, hours, km: ["40km", "40km", "40km"], x: null, working: null },
      { speed: "40 km/t", parts: 3, hours, km: ["40km", "40km", "40km"], x: "120 km", working: "40 · 3 = 120\u00a0km" },
    ]);
    steps.slice(0, 2).forEach((s) => expect(s.all).not.toContain("120"));
    expect(steps[0]?.description).toBe(
      "En vei delt i 3 like deler, én for hver time. Bilen kjører med farten 40 km/t.",
    );
    expect(steps[1]?.description).toContain("Hver del er 40 km.");
    expect(steps[2]?.description).toContain("Hele veien er 120 km.");
    expect((await answer(user, "120 km")).dataset.status).toBe("correct");
  });

  it("names the speed and the hours added, and the speed divided by the hours", async () => {
    const user = await practise(MEDIUM);
    expect((await answer(user, "64")).textContent).toContain(
      "Det er farten og timene lagt sammen.",
    );
    expect((await answer(user, "15")).textContent).toContain(
      "Det er farten delt på timene.",
    );
    expect((await answer(user, "250")).textContent).toContain(
      "Gang farten med antall timer.",
    );
    expect((await answer(user, "240 kilometer")).dataset.status).toBe("correct");
  });

  it("writes the hours as h in English, on the longest road", async () => {
    const user = await practise(LARGE, "en");
    expect((await answer(user, "128")).textContent).toContain(
      "That is the speed and the hours added.",
    );
    const steps = await helpSteps(user);
    expect(steps[0]?.road.speed).toBe("120 km/h");
    expect(steps[0]?.road.hours.at(-1)).toBe("8 h");
    expect(steps[1]?.text).toContain(
      "Each part is 120 km, so you multiply the speed by the number of hours: 120\u00a0·\u00a08.",
    );
    expect(steps[2]?.text).toContain("The distance is 120\u00a0·\u00a08 = 960\u00a0km.");
    expect((await answer(user, "960")).dataset.status).toBe("correct");
  });
});

describe("the lesson", () => {
  it("steps through an authored question", async () => {
    const api = createFakeApi();
    const user = userEvent.setup();
    render(<StepVisual type="distance" a={60} b={3} lang="nb" api={api} />);
    const next = await screen.findByTestId("step-visual-next");
    expect(screen.getByTestId("distance-road").dataset.values).toBe("60 3");
    await user.click(next);
    expect(screen.getAllByTestId("distance-km")).toHaveLength(3);
    expect(api.calls).toContain("getVisualSteps distance 60 3");
  });
});

describe("the self-check", () => {
  it("writes the questions in its summary, and says the speed in words", async () => {
    const skill = distanceSkill(SMALL);
    const check: CheckDto = {
      id: "numbers.speed-distance.check",
      version: 1,
      skill: skill.id,
      title: { nb: "Fart og strekning", en: "Speed and distance" },
      scope: { nb: "Lenger.", en: "Further." },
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
    await user.type(screen.getByTestId("answer"), "43");
    await user.click(screen.getByTestId("check-save"));
    await waitFor(() =>
      expect(screen.getByTestId("prompt").textContent).toContain(
        "farten 120 km/t i 8 timer",
      ),
    );
    await user.type(screen.getByTestId("answer"), "960");
    await user.click(screen.getByTestId("check-save"));
    const summary = await screen.findByTestId("check-summary");
    expect(summary.textContent).toContain(
      "En bil kjører med farten 40 km/t i 3 timer. Hvor langt kjører bilen?",
    );
    expect(summary.textContent).toContain("120");
    expect(
      within(summary)
        .getAllByTestId("check-expression")
        .map((e) => e.querySelector(".mkx-visually-hidden")?.textContent),
    ).toEqual([
      // The summary groups its questions, the one answered right first.
      "En bil kjører med farten 120 kilometer i timen i 8 timer. Hvor langt kjører bilen?",
      "En bil kjører med farten 40 kilometer i timen i 3 timer. Hvor langt kjører bilen?",
    ]);
  });
});
