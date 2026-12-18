// specs/030: units of volume. Practice, the ladder as help, the lesson's visual, and the self-check. The service supplies
// every value and judges every answer; the app writes them, with the symbols l, dl, cl, and ml.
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
  spokenQuestion,
  writtenQuestion,
} from "../src/components/math/MathExpr";
import { StepVisual } from "../src/components/math/StepVisual";
import { createFakeApi } from "./fakeApi";
import { volumeSkill } from "./volumeFake";

afterEach(() => {
  cleanup();
  window.localStorage.clear();
  window.history.replaceState(null, "", "/");
});

const SMALLER = "geometry.volume-units.volume-to-smaller"; // 3 l in dl
const LARGER = "geometry.volume-units.volume-to-larger"; // 400 cl in l

async function practise(definition: string, lang?: "en") {
  if (lang) window.localStorage.setItem("mathkx.language.v1", lang);
  const skill = volumeSkill(definition);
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

const ladder = (panel: HTMLElement) =>
  within(panel).queryByTestId("volume-ladder")
    ? {
        units: within(panel).getByTestId("volume-ladder").querySelectorAll("li")
          .length,
        marked: within(panel)
          .queryAllByTestId("volume-marked")
          .map((u) => u.textContent),
        path: within(panel).queryAllByTestId("volume-edge-on").length,
        working:
          within(panel).queryByTestId("volume-working")?.textContent ?? null,
      }
    : undefined;

async function helpSteps(user: ReturnType<typeof userEvent.setup>) {
  await user.click(screen.getByTestId("toggle-help"));
  const panel = await screen.findByTestId("help-panel");
  const before = within(panel).queryByTestId("volume-question")?.textContent;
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
  it("is written with the symbols and read with the units in words", () => {
    expect(writtenQuestion("nb", "volume-unit", 3, 1000, 100)).toBe(
      "Gjør om 3 l til dl.",
    );
    expect(writtenQuestion("en", "volume-unit", 400, 10, 1000)).toBe(
      "Change 400 cl to l.",
    );
    expect(spokenQuestion("nb", "volume-unit", 3, 1000, 100)).toBe(
      "Gjør om 3 liter til desiliter.",
    );
    expect(accessibleQuestion("en", "volume-unit", 1, 100, 1)).toBe(
      "Change 1 decilitre to millilitres.",
    );
  });
});

describe("practice", () => {
  it("names another factor, and marks both units before the answer", async () => {
    const user = await practise(SMALLER);
    expect(screen.getByTestId("prompt").textContent).toContain(
      "Gjør om 3 l til dl.",
    );
    expect((await answer(user, "300")).textContent).toContain(
      "Hvert trinn mellom ml, cl, dl og l er 10",
    );
    const { before, steps } = await helpSteps(user);
    expect(before).toBe("Gjør om 3 l til dl.");
    expect(steps.map((s) => s.ladder)).toEqual([
      { units: 4, marked: ["l, fra", "dl, til"], path: 0, working: null },
      { units: 4, marked: ["l, fra", "dl, til"], path: 1, working: "3 · 10" },
      {
        units: 4,
        marked: ["l, fra", "dl, til"],
        path: 1,
        working: "3\u00a0l = 30\u00a0dl",
      },
    ]);
    expect(steps[1]?.text).toContain(
      "Det går 10 dl på 1\u00a0l. Du går ned trappa, så du ganger med 10.",
    );
    expect((await answer(user, "30")).dataset.status).toBe("correct");
  });

  it("divides up the ladder, in English", async () => {
    const user = await practise(LARGER, "en");
    expect((await answer(user, "400000")).textContent).toContain(
      "wrong way on the ladder",
    );
    const { steps } = await helpSteps(user);
    expect(steps[1]?.ladder?.working).toBe("400 ÷ 100");
    expect(steps[2]?.ladder?.working).toBe("400\u00a0cl = 4\u00a0l");
  });
});

describe("the lesson", () => {
  it("steps through an authored question", async () => {
    const api = createFakeApi();
    const user = userEvent.setup();
    render(
      <StepVisual
        type="volume-unit"
        a={300}
        b={1}
        c={100}
        lang="nb"
        api={api}
      />,
    );
    const next = await screen.findByTestId("step-visual-next");
    expect(
      screen.getAllByTestId("volume-marked").map((u) => u.textContent),
    ).toEqual(["dl, til", "ml, fra"]);
    expect(screen.getByRole("list").getAttribute("aria-label")).toBe(
      "Trappa med volumenheter, fra l øverst til ml nederst",
    );
    await user.click(next);
    expect(screen.getByTestId("volume-working").textContent).toBe("300 : 100");
    expect(api.calls).toContain("getVisualSteps volume-unit 300 1 100");
  });
});

describe("the self-check", () => {
  it("writes the questions in its summary, the units said in words", async () => {
    const skill = volumeSkill(SMALLER);
    const check: CheckDto = {
      id: "geometry.volume-units.check",
      version: 1,
      skill: skill.id,
      title: { nb: "Volumenheter", en: "Units of volume" },
      scope: { nb: "Volumenheter.", en: "Units of volume." },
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
    await user.type(screen.getByTestId("answer"), "30");
    await user.click(screen.getByTestId("check-save"));
    await waitFor(() =>
      expect(screen.getByTestId("prompt").textContent).toContain(
        "Gjør om 400 cl til l.",
      ),
    );
    await user.type(screen.getByTestId("answer"), "4");
    await user.click(screen.getByTestId("check-save"));
    const summary = await screen.findByTestId("check-summary");
    expect(summary.textContent).toContain("Gjør om 3 l til dl.");
    expect(summary.textContent).toContain("Gjør om 3 liter til desiliter.");
  });
});

describe("the fake, as the service reads an answer", () => {
  it("takes an en dash as a minus and refuses a number past Int32", async () => {
    const user = await practise(SMALLER);
    expect((await answer(user, "–3")).dataset.status).toBe("incorrect");
    expect((await answer(user, "2147483648")).dataset.status).toBe(
      "invalid-response",
    );
  });
});

describe("help before its first step", () => {
  it("reads the question with the units in words", async () => {
    const user = await practise(LARGER, "en");
    await user.click(screen.getByTestId("toggle-help"));
    const panel = await screen.findByTestId("help-panel");
    const question = within(panel).getByTestId("volume-question").parentElement;
    expect(question?.querySelector(".mkx-visually-hidden")?.textContent).toBe(
      "Change 400 centilitres to litres.",
    );
    expect(
      within(panel).getByTestId("volume-question").getAttribute("aria-hidden"),
    ).toBe("true");
  });
});
