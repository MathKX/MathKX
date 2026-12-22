// specs/059: a fraction times a fraction. Practice, the rectangle as help, the lesson's visual, and the self-check. The
// service supplies every number and judges every answer; the app draws them.
import { cleanup, render, screen, waitFor, within } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { afterEach, describe, expect, it } from "vitest";
import type { CheckDto } from "../src/api/types";
import { App } from "../src/App";
import { accessibleQuestion, answerHint, answerInputMode, spokenQuestion, writtenQuestion } from "../src/components/math/MathExpr";
import { StepVisual } from "../src/components/math/StepVisual";
import { pairKey } from "../src/state/selection";
import { createFakeApi } from "./fakeApi";
import { productSkill } from "./productFake";

afterEach(() => {
  cleanup();
  window.localStorage.clear();
  window.history.replaceState(null, "", "/");
});

const SMALL = "numbers.multiplying-fractions.fraction-product-small"; // 1/4 · 1/6 = 1/24
const MEDIUM = "numbers.multiplying-fractions.fraction-product-medium"; // 1/8 · 4/5 = 4/40 = 1/10
const LARGE = "numbers.multiplying-fractions.fraction-product-large"; // 3/7 · 4/5 = 12/35

async function practise(definition: string, lang?: "en") {
  if (lang) window.localStorage.setItem("mathkx.language.v1", lang);
  const skill = productSkill(definition);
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

/** What the eye sees of a text with fractions in it, without the words a screen reader hears. */
const seen = (element: HTMLElement | null) => {
  if (!element) return null;
  const copy = element.cloneNode(true) as HTMLElement;
  copy.querySelectorAll(".mkx-visually-hidden").forEach((hidden) => hidden.remove());
  return copy.textContent;
};

async function helpSteps(user: ReturnType<typeof userEvent.setup>) {
  await user.click(screen.getByTestId("toggle-help"));
  const panel = await screen.findByTestId("help-panel");
  const steps: { text: string; grid: string | undefined; label: string | null; taken: number; solved: string | null }[] = [];
  for (let i = 0; i < 3; i++) {
    await user.click(within(panel).getByTestId("help-next"));
    const previous = steps.at(-1)?.text;
    await waitFor(() => expect(seen(within(panel).getByTestId("help-step-text"))).not.toBe(previous));
    const grid = within(panel).getByTestId("product-grid");
    steps.push({
      text: seen(within(panel).getByTestId("help-step-text")) ?? "",
      grid: grid.dataset.values,
      label: grid.getAttribute("aria-label"),
      taken: within(panel).queryAllByTestId("product-taken").length,
      solved: seen(within(panel).queryByTestId("product-solved")),
    });
  }
  return steps;
}

describe("a question", () => {
  it("reads both fractions as words and writes them with a slash", () => {
    expect(spokenQuestion("nb", "fraction-product", 2, 3, 4, 5)).toBe("2 tredeler ganger 4 femdeler. Hva blir det?");
    expect(spokenQuestion("en", "fraction-product", 2, 3, 4, 5)).toBe("2 thirds times 4 fifths. What is the result?");
    expect(writtenQuestion("nb", "fraction-product", 2, 3, 4, 5)).toBe("2/3 · 4/5");
    // My work's link says it in words, as for the other fraction calculations (PR 142 review).
    expect(accessibleQuestion("en", "fraction-product", 2, 3, 4, 5)).toBe("2 thirds times 4 fifths. What is the result?");
    expect(accessibleQuestion("nb", "unlike-fraction-sum", 1, 2, 1, 3)).toBe("1 halv pluss 1 tredel. Hva blir det?");
    expect(accessibleQuestion("nb", "fraction-difference", 5, 2, 8)).toContain("5 åttedeler minus 2 åttedeler");
    expect(answerInputMode("fraction-product")).toBe("text"); // a phone's digit pad may have no slash
    expect(answerHint("nb", "fraction-product")).toBeTruthy();
  });

  it("is the same in either order, and never the same as the sum", () => {
    expect(pairKey(1, 2, 1, 3, "fraction-product")).toBe(pairKey(1, 3, 1, 2, "fraction-product"));
    expect(pairKey(1, 2, 1, 3, "fraction-product")).not.toBe(pairKey(1, 2, 2, 3, "fraction-product"));
    expect(pairKey(1, 2, 1, 3, "fraction-product")).not.toBe(pairKey(1, 2, 1, 3, "unlike-fraction-sum"));
  });
});

describe("practice", () => {
  it("shades the first fraction, cuts it across, and takes the second only on the last step", async () => {
    const user = await practise(LARGE);
    expect(screen.getByTestId("prompt").querySelector("math")?.textContent).toBe("37·45=?");
    expect((await answer(user, "12/12")).textContent).toContain("Nevnerne skal også ganges.");
    const steps = await helpSteps(user);
    expect(steps.map((s) => [s.grid, s.taken, s.solved])).toEqual([
      ["7 3 1 0", 0, null],
      ["7 3 5 0", 0, null],
      ["7 3 5 4", 12, "3/7 · 4/5 = 12/35"],
    ]);
    expect(steps[1]?.text).toContain("7 · 5 = 35 like store ruter");
    expect(steps[2]?.text).toContain("3 · 4 = 12, av 35 i alt. Så 3/7 · 4/5 = 12/35.");
    expect(steps[0]?.label).toBe("Et rektangel delt i 7 like store kolonner. Farget: 3.");
    expect(steps[2]?.label).toContain("Farget og merket med prikk: 12.");
    expect((await answer(user, "24/70")).dataset.status).toBe("correct");
  });

  it("names the slips", async () => {
    const user = await practise(SMALL);
    for (const [text, feedback] of [
      ["24", "24 er et helt tall"],
      ["1/10", "Nevnerne skal også ganges."],
      ["2/10", "Du har lagt sammen tellerne og nevnerne."],
      ["10/24", "Det er summen av de to brøkene."],
      ["6/4", "Du har ganget på kryss"],
      ["3/24", "Ikke riktig ennå."],
    ] as const)
      expect((await answer(user, text)).textContent).toContain(feedback);
  });

  it("simplifies the answer when it can, in English", async () => {
    const user = await practise(MEDIUM, "en");
    await answer(user, "5/13");
    const steps = await helpSteps(user);
    expect(steps[2]?.solved).toBe("1/8 · 4/5 = 4/40 = 1/10");
    expect(steps[2]?.text).toContain("The fraction can be simplified: 4/40 = 1/10.");
    expect((await answer(user, "1/10")).dataset.status).toBe("correct");
  });
});

describe("my work", () => {
  it("names the question's link in words", async () => {
    const user = await practise(LARGE);
    await answer(user, "12/35");
    await user.click(screen.getByRole("link", { name: "Mitt arbeid" }));
    const link = (await screen.findAllByTestId("record-question"))[0]!;
    expect(link.closest("[aria-label]")?.getAttribute("aria-label") ?? link.getAttribute("aria-label")).toContain("3 sjudeler ganger 4 femdeler");
  });
});

describe("the lesson", () => {
  it("steps through an authored product", async () => {
    const api = createFakeApi();
    const user = userEvent.setup();
    render(<StepVisual type="fraction-product" a={2} b={3} c={4} d={5} lang="nb" api={api} />);
    const next = await screen.findByTestId("step-visual-next");
    await user.click(next);
    await user.click(next);
    expect(seen(screen.getByTestId("product-solved"))).toBe("2/3 · 4/5 = 8/15");
    expect(api.calls).toContain("getVisualSteps fraction-product 2 3 4 5");
  });
});

describe("the self-check", () => {
  it("writes the questions with both fractions in its summary", async () => {
    const skill = productSkill(SMALL);
    const check: CheckDto = {
      id: "numbers.multiplying-fractions.check",
      version: 1,
      skill: skill.id,
      title: { nb: "Gange brøker", en: "Multiplying fractions" },
      scope: { nb: "Gange brøker.", en: "Multiplying fractions." },
      questions: [
        { definition: SMALL, version: 1, seed: "1" },
        { definition: LARGE, version: 1, seed: "1" },
      ],
    };
    render(<App api={createFakeApi({ skills: [skill], checks: [check] })} initialPath={`/checks/${check.id}`} />);
    const user = userEvent.setup();
    await user.click(await screen.findByTestId("check-start"));
    await screen.findByTestId("independent-question");
    await user.type(screen.getByTestId("answer"), "1/24");
    await user.click(screen.getByTestId("check-save"));
    await waitFor(() => expect(screen.getByTestId("prompt").querySelector("math")?.textContent).toBe("37·45=?"));
    await user.type(screen.getByTestId("answer"), "12/35");
    await user.click(screen.getByTestId("check-save"));
    const summary = seen(await screen.findByTestId("check-summary"));
    expect(summary).toContain("1/4 · 1/6");
    expect(summary).toContain("3/7 · 4/5");
  });
});
