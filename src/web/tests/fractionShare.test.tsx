// specs/074: a fraction divided by a whole number. Practice, the rectangle as help, the lesson's visual, and the self-check. The service
// supplies every number and judges every answer.
import { cleanup, render, screen, waitFor, within } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { afterEach, describe, expect, it } from "vitest";
import type { CheckDto } from "../src/api/types";
import { App } from "../src/App";
import { accessibleQuestion, answerHint, answerInputMode, spokenQuestion, writtenQuestion } from "../src/components/math/MathExpr";
import { StepVisual } from "../src/components/math/StepVisual";
import { fractionShareSkill } from "./fractionShareFake";
import { createFakeApi } from "./fakeApi";

afterEach(() => {
  cleanup();
  window.localStorage.clear();
  window.history.replaceState(null, "", "/");
});

const SMALL = "numbers.dividing-fractions-by-whole-numbers.fraction-share-small"; // 6/7 : 3 = 2/7
const MEDIUM = "numbers.dividing-fractions-by-whole-numbers.fraction-share-medium"; // 1/9 : 5 = 1/45
const LARGE = "numbers.dividing-fractions-by-whole-numbers.fraction-share-large"; // 3/4 : 2 = 3/8

async function practise(definition: string, lang?: "en") {
  if (lang) window.localStorage.setItem("mathkx.language.v1", lang);
  const skill = fractionShareSkill(definition);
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

/** Each step of the help: its words, how many parts are marked, how it is described, and its working. */
async function helpSteps(user: ReturnType<typeof userEvent.setup>) {
  await user.click(screen.getByTestId("toggle-help"));
  const panel = await screen.findByTestId("help-panel");
  const steps: { text: string; marked: number; label: string | null; working: string[] }[] = [];
  for (let i = 0; i < 3; i++) {
    await user.click(within(panel).getByTestId("help-next"));
    const previous = steps.at(-1)?.text;
    await waitFor(() => expect(within(panel).getByTestId("help-step-text").textContent).not.toBe(previous));
    steps.push({
      text: within(panel).getByTestId("help-step-text").textContent ?? "",
      marked: within(panel).queryAllByTestId("product-taken").length,
      label: within(panel).getByRole("img").getAttribute("aria-label"),
      working: [...(within(panel).queryByTestId("shared-solved")?.querySelectorAll(".mkx-cuboid__total") ?? [])].map((part) => part.textContent ?? ""),
    });
  }
  return { panel, steps };
}

describe("a question", () => {
  it("is written with the language’s own division sign, and says the fraction in words", () => {
    expect(writtenQuestion("nb", "fraction-share", 3, 4, 2)).toBe("3/4 : 2");
    expect(writtenQuestion("en", "fraction-share", 3, 4, 2)).toBe("3/4 ÷ 2");
    expect(spokenQuestion("nb", "fraction-share", 3, 4, 2)).toBe("3 firedeler delt på 2. Hva blir det?");
    expect(accessibleQuestion("en", "fraction-share", 3, 4, 2)).toContain("3 quarters divided by 2");
    expect(answerInputMode("fraction-share")).toBe("text"); // a digit pad may have no slash
    expect(answerHint("nb", "fraction-share")).toBe("Skriv brøken med skråstrek: teller/nevner");
  });
});

describe("practice", () => {
  it("cuts the parts when they cannot be shared, and names the quotient only on the last step", async () => {
    const user = await practise(LARGE);
    expect(screen.getByTestId("prompt").querySelector("math")?.textContent).toBe("34:2=?");
    const { panel, steps } = await helpSteps(user);
    const drawn = "Et rektangel delt i 4 like store kolonner. Farget: 3.";
    const cut = `${drawn} Delt på tvers i 2 rader, så det er 8 like store ruter.`;
    expect(steps.map(({ marked, label }) => ({ marked, label }))).toEqual([
      { marked: 0, label: drawn },
      { marked: 0, label: cut },
      { marked: 3, label: `${cut} Én rad er 1 halv av rektangelet. Farget og merket med prikk: 3. Det er 3 åttedeler av rektangelet.` },
    ]);
    // Each fraction is written for the eye and said in words.
    expect(steps.map(({ working }) => working)).toEqual([[], [], ["3/43 firedeler : 2", "= 3/83 åttedeler"]]);
    expect(steps[1]?.text).toContain("4 · 2 = 8 like store ruter");
    expect(within(panel).queryByTestId("product-groups")).toBeNull();
    expect((await answer(user, "3/8")).textContent).toContain("Riktig.");
  });

  it("shares the parts as they are when it can", async () => {
    const user = await practise(SMALL);
    const { panel, steps } = await helpSteps(user);
    expect(steps.map(({ marked }) => marked)).toEqual([0, 0, 2]);
    expect(steps[1]?.label).toBe("Et rektangel delt i 7 like store kolonner. Farget: 6. De fargede kolonnene er delt likt på 3. Kolonner til hver: 2.");
    expect(steps[1]?.text).toContain("6 : 3 = 2.");
    expect(steps[2]?.working).toEqual(["6/76 sjudeler : 3", "= 2/72 sjudeler"]);
    expect(within(panel).getByTestId("product-groups")).toBeTruthy();
    expect((await answer(user, "6/21")).textContent).toContain("Riktig.");
  });

  it("divides a fraction with 1 above the line", async () => {
    const user = await practise(MEDIUM);
    expect(screen.getByTestId("prompt").querySelector("math")?.textContent).toBe("19:5=?");
    expect(spokenQuestion("nb", "fraction-share", 1, 9, 5)).toBe("1 nidel delt på 5. Hva blir det?");
    const { steps } = await helpSteps(user);
    expect(steps.map(({ marked }) => marked)).toEqual([0, 0, 1]);
    expect(steps[2]?.text).toContain("Hver får det fargede i én rad: 1 av de 45 rutene.");
    expect((await answer(user, "-4/9")).textContent).toContain("Du har trukket 5 fra telleren.");
    expect((await answer(user, "1/45")).textContent).toContain("Riktig.");
  });

  it("names the slips", async () => {
    const user = await practise(LARGE);
    for (const [text, feedback] of [
      ["3", "er bare et antall deler."],
      ["6/4", "Du har ganget med 2."],
      ["6/8", "er like mye som"],
      ["1/4", "Du har trukket 2 fra telleren."],
      ["3/6", "Du har lagt 2 til nevneren."],
      ["8/3", "Brøken er snudd."],
      ["5/8", "Kan 3 deles likt på 2"],
    ] as const)
      expect((await answer(user, text)).textContent).toContain(feedback);
  });

  it("says the figure and the working in English", async () => {
    const user = await practise(LARGE, "en");
    await user.click(screen.getByTestId("toggle-help"));
    expect((await screen.findByTestId("product-grid")).getAttribute("aria-label")).toBe("A rectangle cut into 4 equal columns. Shaded: 3.");
    expect(screen.queryByTestId("shared-working")).toBeNull();
    await user.click(screen.getByTestId("toggle-help"));
    const { steps } = await helpSteps(user);
    expect(steps[2]?.working).toEqual(["3/43 quarters ÷ 2", "= 3/83 eighths"]);
    expect(steps[2]?.label).toContain("One row is 1 half of the rectangle.");
  });
});

describe("the lesson", () => {
  it("steps through an authored fraction, and gives the quotient in lowest terms too", async () => {
    const api = createFakeApi();
    const user = userEvent.setup();
    render(<StepVisual type="fraction-share" a={2} b={5} c={4} lang="nb" api={api} />);
    const next = await screen.findByTestId("step-visual-next");
    await user.click(next);
    await user.click(next);
    expect([...screen.getByTestId("shared-solved").querySelectorAll(".mkx-cuboid__total")].map((part) => part.textContent)).toEqual(["2/52 femdeler : 4", "= 2/202 delt på 20", "= 1/101 tidel"]);
    expect(api.calls).toContain("getVisualSteps fraction-share 2 5 4");
  });
});

describe("the self-check", () => {
  it("gives the right answer, and the learner’s own, in its summary", async () => {
    const skill = fractionShareSkill(SMALL);
    const check: CheckDto = {
      id: "numbers.dividing-fractions-by-whole-numbers.check",
      version: 1,
      skill: skill.id,
      title: { nb: "Dele en brøk på et helt tall", en: "Dividing a fraction by a whole number" },
      scope: { nb: "Dele brøker på hele tall.", en: "Dividing fractions by whole numbers." },
      questions: [{ definition: SMALL, version: 1, seed: "1" }],
    };
    render(<App api={createFakeApi({ skills: [skill], checks: [check] })} initialPath={`/checks/${check.id}`} />);
    const user = userEvent.setup();
    await user.click(await screen.findByTestId("check-start"));
    await screen.findByTestId("independent-question");
    await user.type(screen.getByTestId("answer"), "3/7");
    await user.click(screen.getByTestId("check-save"));
    expect((await screen.findByTestId("check-correct-answer")).textContent).toContain("2/72 sjudeler");
    expect(screen.getByTestId("check-summary").textContent).toContain("6/76 sjudeler : 3");
    expect(screen.getByTestId("check-your-answer").textContent).toContain("3/73 sjudeler");
  });
});
