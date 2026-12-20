// specs/050: the area of a trapezoid. Practice, a copy turned upside down to make a parallelogram as help, the lesson's
// visual, and the self-check. The service supplies every value and judges every answer; the app draws the figure and
// writes them.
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
import { trapezoidAreaSkill } from "./trapezoidAreaFake";

afterEach(() => {
  cleanup();
  window.localStorage.clear();
  window.history.replaceState(null, "", "/");
});

const SMALL = "geometry.trapezoid-area.trapezoid-small"; // 6 and 2, height 4
const LARGE = "geometry.trapezoid-area.trapezoid-large"; // 12 and 5, height 6

async function practise(definition: string, lang?: "en") {
  if (lang) window.localStorage.setItem("mathkx.language.v1", lang);
  const skill = trapezoidAreaSkill(definition);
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
  copy: within(root).queryByTestId("trapezoid-area-copy") !== null,
  working:
    within(root).queryByTestId("trapezoid-area-working")?.textContent ?? null,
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
        .getByTestId("trapezoid-area-figure")
        .getAttribute("aria-label"),
      all: panel.textContent ?? "",
    });
  }
  return steps;
}

describe("a question", () => {
  it("is said in words, written for My work, and answered in cm²", () => {
    expect(spokenQuestion("nb", "trapezoid-area", 6, 2, 4)).toBe(
      "Et trapes har parallelle sider 6 cm og 2 cm og høyde 4 cm. Hvor stort er arealet i kvadratcentimeter?",
    );
    expect(spokenQuestion("en", "trapezoid-area", 6, 2, 4)).toBe(
      "A trapezoid has parallel sides of 6 cm and 2 cm and a height of 4 cm. What is its area in square centimetres?",
    );
    expect(writtenQuestion("nb", "trapezoid-area", 6, 2, 4)).toBe(
      "Arealet av et trapes med parallelle sider 6 cm og 2 cm og høyde 4 cm",
    );
    expect(answerLabel("nb", "trapezoid-area")).toBe("Svar i cm²");
  });
});

describe("practice", () => {
  it("draws the trapezoid, then a copy beside it, the parallelogram's area, and the area only on the last step", async () => {
    const user = await practise(SMALL);
    const prompt = screen.getByTestId("prompt");
    const question = within(prompt).getByTestId("trapezoid-area-figure");
    expect(question.getAttribute("aria-hidden")).toBe("true");
    expect(question.dataset.sides).toBe("6 2 4 2");
    expect(within(prompt).getByTestId("trapezoid-area-bottom").textContent).toBe(
      "6 cm",
    );
    expect(within(prompt).getByTestId("trapezoid-area-top").textContent).toBe(
      "2 cm",
    );
    expect(
      within(prompt).getByTestId("trapezoid-area-height-label").textContent,
    ).toBe("4 cm");
    expect((await answer(user, "32")).textContent).toContain(
      "Det er hele parallellogrammet, to trapeser.",
    );
    const steps = await helpSteps(user);
    expect(steps.map((s) => s.figure)).toEqual([
      { copy: false, working: null },
      { copy: true, working: "6 + 2 = 8 cm" },
      { copy: true, working: "8 · 4 = 32 cm²" },
      { copy: false, working: "32 : 2 = 16 cm²" },
    ]);
    expect(steps[1]?.description).toBe(
      "Et trapes med parallelle sider 6 cm nederst og 2 cm øverst og høyde 4 cm på et rutenett med en rute for hver kvadratcentimeter. Høyden er stiplet fra den øverste siden ned til grunnlinjen. En kopi av trapeset ligger opp ned ved siden av, skyggelagt og stiplet. Sammen er de et parallellogram med grunnlinje 6 cm + 2 cm = 8 cm.",
    );
    expect(steps[2]?.description).toContain(
      "Parallellogrammet har arealet 32 cm².",
    );
    steps.slice(0, 3).forEach((s) => expect(s.all).not.toContain("16"));
    expect(steps[3]?.description).toContain("Arealet av trapeset er 16 cm².");
    expect((await answer(user, "16 cm²")).dataset.status).toBe("correct");
  });

  it("names one side times the height, and the sides' mean without the height", async () => {
    const user = await practise(SMALL);
    expect((await answer(user, "24")).textContent).toContain(
      "Det er bare den ene parallelle siden ganget med høyden.",
    );
    expect((await answer(user, "4")).textContent).toContain(
      "uten høyden. Gang også med høyden.",
    );
    expect((await answer(user, "15")).textContent).toContain(
      "Legg sammen de parallelle sidene, gang med høyden, og del på 2.",
    );
  });

  it("names the whole parallelogram, in English", async () => {
    const user = await practise(LARGE, "en");
    expect((await answer(user, "102")).textContent).toContain(
      "That is the whole parallelogram, two trapezoids.",
    );
    expect((await answer(user, "51")).dataset.status).toBe("correct");
  });
});

describe("the lesson", () => {
  it("steps through an authored trapezoid", async () => {
    const api = createFakeApi();
    const user = userEvent.setup();
    render(
      <StepVisual type="trapezoid-area" a={7} b={3} c={4} lang="nb" api={api} />,
    );
    const next = await screen.findByTestId("step-visual-next");
    expect(screen.getByTestId("trapezoid-area-figure").dataset.sides).toBe(
      "7 3 4 2",
    );
    for (let i = 0; i < 3; i++) await user.click(next);
    expect(screen.getByTestId("trapezoid-area-working").textContent).toBe(
      "40 : 2 = 20 cm²",
    );
    expect(api.calls).toContain("getVisualSteps trapezoid-area 7 3 4");
  });

  it("writes the division as English does, with ÷", async () => {
    const user = userEvent.setup();
    render(
      <StepVisual
        type="trapezoid-area"
        a={7}
        b={3}
        c={4}
        lang="en"
        api={createFakeApi()}
      />,
    );
    const next = await screen.findByTestId("step-visual-next");
    for (let i = 0; i < 3; i++) await user.click(next);
    expect(screen.getByTestId("trapezoid-area-working").textContent).toBe(
      "40 ÷ 2 = 20 cm²",
    );
  });
});

describe("the self-check", () => {
  it("writes the questions in its summary", async () => {
    const skill = trapezoidAreaSkill(SMALL);
    const check: CheckDto = {
      id: "geometry.trapezoid-area.check",
      version: 1,
      skill: skill.id,
      title: { nb: "Arealet av et trapes", en: "The area of a trapezoid" },
      scope: { nb: "Trapes.", en: "Trapezoid." },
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
    await user.type(screen.getByTestId("answer"), "16");
    await user.click(screen.getByTestId("check-save"));
    await waitFor(() =>
      expect(
        within(screen.getByTestId("prompt")).getByTestId("trapezoid-area-bottom")
          .textContent,
      ).toBe("12 cm"),
    );
    await user.type(screen.getByTestId("answer"), "51");
    await user.click(screen.getByTestId("check-save"));
    const summary = await screen.findByTestId("check-summary");
    expect(summary.textContent).toContain(
      "Arealet av et trapes med parallelle sider 6 cm og 2 cm og høyde 4 cm",
    );
    expect(summary.textContent).toContain(
      "Arealet av et trapes med parallelle sider 12 cm og 5 cm og høyde 6 cm",
    );
  });
});
