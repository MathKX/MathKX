// specs/031: units of mass. Practice, the ladder as help, the lesson's visual, and the self-check. The service supplies
// every value and judges every answer; the app writes them, with the symbols t, kg, hg, and g.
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
import { massSkill } from "./massFake";

afterEach(() => {
  cleanup();
  window.localStorage.clear();
  window.history.replaceState(null, "", "/");
});

const SMALLER = "geometry.mass-units.mass-to-smaller"; // 3 kg in hg
const LARGER = "geometry.mass-units.mass-to-larger"; // 6000 g in kg

async function practise(definition: string, lang?: "en") {
  if (lang) window.localStorage.setItem("mathkx.language.v1", lang);
  const skill = massSkill(definition);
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
  within(panel).queryByTestId("mass-ladder")
    ? {
        edges: [
          ...within(panel)
            .getByTestId("mass-ladder")
            .querySelectorAll(".mkx-ladder__edge [aria-hidden]"),
        ].map((e) => e.textContent),
        marked: within(panel)
          .queryAllByTestId("mass-marked")
          .map((u) => u.textContent),
        path: within(panel).queryAllByTestId("mass-edge-on").length,
        working:
          within(panel).queryByTestId("mass-working")?.textContent ?? null,
      }
    : undefined;

async function helpSteps(user: ReturnType<typeof userEvent.setup>) {
  await user.click(screen.getByTestId("toggle-help"));
  const panel = await screen.findByTestId("help-panel");
  const before = within(panel).queryByTestId("mass-question")?.textContent;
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
    expect(writtenQuestion("nb", "mass-unit", 3, 1000, 100)).toBe(
      "Gjør om 3 kg til hg.",
    );
    expect(writtenQuestion("en", "mass-unit", 6000, 1, 1000)).toBe(
      "Change 6000 g to kg.",
    );
    expect(spokenQuestion("nb", "mass-unit", 3, 1000, 100)).toBe(
      "Gjør om 3 kilogram til hektogram.",
    );
    expect(accessibleQuestion("en", "mass-unit", 5, 1000000, 1000)).toBe(
      "Change 5 tonnes to kilograms.",
    );
  });
});

describe("practice", () => {
  it("names another factor, and shows the uneven steps of the ladder", async () => {
    const user = await practise(SMALLER);
    expect(screen.getByTestId("prompt").textContent).toContain(
      "Gjør om 3 kg til hg.",
    );
    expect((await answer(user, "300")).textContent).toContain(
      "Fra kg til hg er det 10",
    );
    const { before, steps } = await helpSteps(user);
    expect(before).toBe("Gjør om 3 kg til hg.");
    expect(steps.map((s) => s.ladder)).toEqual([
      {
        edges: ["· 1000", "· 10", "· 100"],
        marked: ["kg, fra", "hg, til"],
        path: 0,
        working: null,
      },
      {
        edges: ["· 1000", "· 10", "· 100"],
        marked: ["kg, fra", "hg, til"],
        path: 1,
        working: "3 · 10",
      },
      {
        edges: ["· 1000", "· 10", "· 100"],
        marked: ["kg, fra", "hg, til"],
        path: 1,
        working: "3\u00a0kg = 30\u00a0hg",
      },
    ]);
    expect(steps[1]?.text).toContain(
      "Det går 10 hg på 1\u00a0kg. Du går ned trappa, så du ganger med 10.",
    );
    expect((await answer(user, "30")).dataset.status).toBe("correct");
  });

  it("divides up the ladder over two steps, in English", async () => {
    const user = await practise(LARGER, "en");
    expect((await answer(user, "6000000")).textContent).toContain(
      "wrong way on the ladder",
    );
    const { steps } = await helpSteps(user);
    expect(steps[1]?.ladder?.path).toBe(2);
    expect(steps[1]?.ladder?.working).toBe("6000 ÷ 1000");
    expect(steps[2]?.ladder?.working).toBe("6000\u00a0g = 6\u00a0kg");
  });

  it("reads the question in words before the first step", async () => {
    const user = await practise(LARGER, "en");
    await user.click(screen.getByTestId("toggle-help"));
    const panel = await screen.findByTestId("help-panel");
    const question = within(panel).getByTestId("mass-question").parentElement;
    expect(question?.querySelector(".mkx-visually-hidden")?.textContent).toBe(
      "Change 6000 grams to kilograms.",
    );
  });
});

describe("the lesson", () => {
  it("steps through an authored question", async () => {
    const api = createFakeApi();
    const user = userEvent.setup();
    render(
      <StepVisual type="mass-unit" a={500} b={1} c={100} lang="nb" api={api} />,
    );
    const next = await screen.findByTestId("step-visual-next");
    expect(
      screen.getAllByTestId("mass-marked").map((u) => u.textContent),
    ).toEqual(["hg, til", "g, fra"]);
    expect(screen.getByRole("list").getAttribute("aria-label")).toBe(
      "Trappa med masseenheter, fra t øverst til g nederst",
    );
    await user.click(next);
    expect(screen.getByTestId("mass-working").textContent).toBe("500 : 100");
    expect(api.calls).toContain("getVisualSteps mass-unit 500 1 100");
  });
});

describe("the self-check", () => {
  it("writes the questions in its summary, the units said in words", async () => {
    const skill = massSkill(SMALLER);
    const check: CheckDto = {
      id: "geometry.mass-units.check",
      version: 1,
      skill: skill.id,
      title: { nb: "Masseenheter", en: "Units of mass" },
      scope: { nb: "Masseenheter.", en: "Units of mass." },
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
        "Gjør om 6000 g til kg.",
      ),
    );
    await user.type(screen.getByTestId("answer"), "6");
    await user.click(screen.getByTestId("check-save"));
    const summary = await screen.findByTestId("check-summary");
    expect(summary.textContent).toContain("Gjør om 3 kg til hg.");
    expect(summary.textContent).toContain("Gjør om 3 kilogram til hektogram.");
  });
});
