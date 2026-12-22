// specs/063: a decimal times a whole number or a decimal. Practice, the area as help, the lesson's visual, and the
// self-check. The service supplies every number and judges every answer.
import { cleanup, render, screen, waitFor, within } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { afterEach, describe, expect, it } from "vitest";
import type { CheckDto } from "../src/api/types";
import { App } from "../src/App";
import { answerHint, answerInputMode, spokenQuestion, writtenQuestion } from "../src/components/math/MathExpr";
import { StepVisual } from "../src/components/math/StepVisual";
import { decimalSkill } from "./decimalFake";
import { createFakeApi } from "./fakeApi";

afterEach(() => {
  cleanup();
  window.localStorage.clear();
  window.history.replaceState(null, "", "/");
});

const SMALL = "numbers.multiplying-decimals.decimal-product-small"; // 1.4 · 3 = 4.2
const MEDIUM = "numbers.multiplying-decimals.decimal-product-medium"; // 0.5 · 0.4 = 0.20
const LARGE = "numbers.multiplying-decimals.decimal-product-large"; // 1.3 · 1.7 = 2.21

async function practise(definition: string, lang?: "en") {
  if (lang) window.localStorage.setItem("mathkx.language.v1", lang);
  const skill = decimalSkill(definition);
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

/** Each step of the help: its words, whether the area is cut, how it is described, and its working. */
async function helpSteps(user: ReturnType<typeof userEvent.setup>) {
  await user.click(screen.getByTestId("toggle-help"));
  const panel = await screen.findByTestId("help-panel");
  const steps: { text: string; cut: boolean; label: string | null; working: string[] }[] = [];
  for (let i = 0; i < 3; i++) {
    await user.click(within(panel).getByTestId("help-next"));
    const previous = steps.at(-1)?.text;
    await waitFor(() => expect(within(panel).getByTestId("help-step-text").textContent).not.toBe(previous));
    steps.push({
      text: within(panel).getByTestId("help-step-text").textContent ?? "",
      cut: within(panel).queryByTestId("area-parts") !== null,
      label: within(panel).getByRole("img").getAttribute("aria-label"),
      working: [...(within(panel).queryByTestId("area-working")?.querySelectorAll("li") ?? [])].map((li) => li.textContent ?? ""),
    });
  }
  return { panel, steps };
}

describe("a question", () => {
  it("is written and read with each language's decimal mark, and a whole number without one", () => {
    expect(writtenQuestion("nb", "decimal-product", 40, 300)).toBe("0,4 · 3");
    expect(writtenQuestion("en", "decimal-product", 120, 70)).toBe("1.2 · 0.7");
    expect(spokenQuestion("nb", "decimal-product", 40, 300)).toBe("0,4 ganger 3. Hva blir det?");
    expect(answerInputMode("decimal-product")).toBe("decimal");
    expect(answerHint("nb", "decimal-product")).toBe("Skriv svaret med komma, slik: 40,25");
  });
});

describe("practice", () => {
  it("draws the rectangle, cuts it, and counts its parts only on the last step", async () => {
    const user = await practise(MEDIUM);
    expect(screen.getByTestId("prompt").querySelector("math")?.textContent).toBe("0,5·0,4=?");
    expect((await answer(user, "2")).textContent).toContain("Tideler ganger tideler blir hundredeler, ikke tideler.");
    const { panel, steps } = await helpSteps(user);
    const drawn = "Et rektangel som er 0,5 høyt og 0,4 bredt, på ruter med sider på 1.";
    expect(steps.map(({ cut, label, working }) => ({ cut, label, working }))).toEqual([
      { cut: false, label: drawn, working: [] },
      { cut: true, label: `${drawn} Det har 5 rader med 4 like store deler.`, working: [] },
      { cut: true, label: `${drawn} Det har 5 rader med 4 like store deler. Det er 20 deler, til sammen 0,20.`, working: ["Deler i alt: 5 · 4 = 20", "0,5 · 0,4 = 0,20 = 0,2"] },
    ]);
    expect(steps[0]?.text).toContain("0,5 er 5 tideler, og 0,4 er 4 tideler.");
    expect(steps[2]?.text).toContain("Nullen til slutt kan sløyfes: 0,20 = 0,2.");
    expect(["area-high", "area-wide"].map((id) => within(panel).getByTestId(id).textContent)).toEqual(["0,5", "0,4"]);
    expect((await answer(user, "0,2")).textContent).toContain("Riktig. 0,5 · 0,4 = 0,2.");
  });

  it("names the slips", async () => {
    const user = await practise(LARGE);
    for (const [text, feedback] of [
      ["3", "Du har lagt sammen tallene. Her skal du gange 1,3 med 1,7."],
      ["221", "kommaet står feil. Tenk etter omtrent hvor stort 1,3 · 1,7 må bli."],
      ["5", "Ikke riktig ennå. Regn som om kommaene ikke var der"],
    ] as const)
      expect((await answer(user, text)).textContent).toContain(feedback);
  });

  it("cuts only the height when the other number is whole, in English", async () => {
    const user = await practise(SMALL, "en");
    const { panel, steps } = await helpSteps(user);
    expect(steps[1]?.text).toContain("The rectangle has 14 rows of 3 strips.");
    expect(steps[2]?.working).toEqual(["Parts in all: 14 · 3 = 42", "1.4 · 3 = 4.2"]);
    // Two squares high and three wide: 21 lines across, and none down but the squares' own.
    const lines = within(panel).getByTestId("area-parts").getAttribute("d") ?? "";
    expect([lines.match(/H/g)?.length, lines.match(/V/g)]).toEqual([21, null]);
    expect(within(panel).getByTestId("area-wide").textContent).toBe("3");
  });
});

describe("the lesson", () => {
  it("steps through an authored product", async () => {
    const api = createFakeApi();
    const user = userEvent.setup();
    render(<StepVisual type="decimal-product" a={30} b={60} lang="nb" api={api} />);
    const next = await screen.findByTestId("step-visual-next");
    await user.click(next);
    await user.click(next);
    expect(screen.getByTestId("area-solved").textContent).toBe("0,3 · 0,6 = 0,18");
    expect(api.calls).toContain("getVisualSteps decimal-product 30 60");
  });
});

describe("the self-check", () => {
  it("gives the right answers with a comma in its summary", async () => {
    const skill = decimalSkill(SMALL);
    const check: CheckDto = {
      id: "numbers.multiplying-decimals.check",
      version: 1,
      skill: skill.id,
      title: { nb: "Gange desimaltall", en: "Multiplying decimals" },
      scope: { nb: "Gange desimaltall.", en: "Multiplying decimals." },
      questions: [{ definition: SMALL, version: 1, seed: "1" }],
    };
    render(<App api={createFakeApi({ skills: [skill], checks: [check] })} initialPath={`/checks/${check.id}`} />);
    const user = userEvent.setup();
    await user.click(await screen.findByTestId("check-start"));
    await screen.findByTestId("independent-question");
    await user.type(screen.getByTestId("answer"), "3,12");
    await user.click(screen.getByTestId("check-save"));
    expect((await screen.findByTestId("check-correct-answer")).textContent).toBe("Riktig svar: 4,2");
    expect(screen.getByTestId("check-summary").textContent).toContain("1,4 · 3");
  });
});
