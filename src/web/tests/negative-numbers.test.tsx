// specs/015: adding and subtracting with numbers that may be negative. Practice with the number line as visual help, the
// lesson's explorer, and the self-check. The service supplies every stop and judges every answer; the app draws it.
import { cleanup, render, screen, waitFor, within } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { afterEach, describe, expect, it } from "vitest";
import type { CheckDto } from "../src/api/types";
import { App } from "../src/App";
import { NumberLineExplorer } from "../src/components/math/NumberLineExplorer";
import { StepVisual } from "../src/components/math/StepVisual";
import { translate } from "../src/i18n";
import { NumberLineStep } from "../src/components/math/NumberLine";
import { Notation } from "../src/lesson/MathNotation";
import { createFakeApi } from "./fakeApi";
import { NEGATIVE_SKILL, SIGNS_SKILL } from "./integerFake";

afterEach(() => {
  cleanup();
  window.localStorage.clear();
  window.history.replaceState(null, "", "/");
});

async function practise(skill: typeof NEGATIVE_SKILL, operands?: [number, number], lang: "nb" | "en" = "nb") {
  const api = createFakeApi({ skills: [skill], ...(operands ? { instanceOperands: operands } : {}) });
  render(<App api={api} initialPath={`/practice/${skill.id}`} />);
  const user = userEvent.setup();
  if (lang === "en") await user.click(screen.getByTestId("lang-en"));
  await screen.findByTestId("prompt");
  return user;
}

const answer = async (user: ReturnType<typeof userEvent.setup>, text: string) => {
  const field = screen.getByTestId("answer");
  await user.clear(field);
  await user.type(field, text);
  await user.click(screen.getByTestId("check"));
  return (await screen.findByTestId("result")).textContent;
};

const written = () => screen.getByTestId("prompt").querySelector("math")?.textContent?.replace(/\s+/g, "");
const lineLabel = (within_: HTMLElement) => within(within_).getByTestId("number-line").getAttribute("aria-label");

describe("numbers in texts", () => {
  it("have a minus sign, and brackets where the text asks for them", () => {
    expect(translate("nb", "record.integerSum", { a: -4, b: 6 })).toBe("−4 + 6");
    expect(translate("nb", "record.integerDifference", { a: 4, b: -2 })).toBe("4 − (−2)");
  });
});

describe("the number line", () => {
  const numbers = (container: HTMLElement) => [...container.querySelectorAll(".mkx-line__number")].map((t) => t.textContent);

  it("leaves out the number under the ring until the step that names it", () => {
    const walk = render(<NumberLineStep a={-3} state={{ stops: [-3, -4, -5], direction: "left" }} lang="en" />);
    expect(numbers(walk.container)).toEqual(["−10", "0", "5", "10"]);
    expect(walk.container.textContent).not.toContain("−5");
    expect(walk.container.querySelector("svg")?.getAttribute("aria-label")).toBe("Number line from negative 10 to 10. Start at negative 3. Move left 2.");
    walk.rerender(<NumberLineStep a={-3} state={{ stops: [-3, -4, -5], direction: "left", x: -5 }} lang="en" />);
    expect(screen.getByTestId("number-line-landing").textContent).toBe("−5");
    expect(walk.container.querySelector("svg")?.getAttribute("aria-label")).toContain("You land on negative 5.");
  });
});

describe("lesson mathematics", () => {
  it("sets a number's minus as a sign and a subtraction's as an operator", () => {
    const { container } = render(<Notation source="5 + (−3) = 5 − 3 − (−2)" display={false} lang="nb" />);
    const minuses = [...container.querySelectorAll("mo")].filter((mo) => mo.textContent === "−");
    expect(minuses.map((mo) => mo.getAttribute("form"))).toEqual(["prefix", null, null, "prefix"]);
  });
});

describe("practice of a + b and a − b", () => {
  it("asks 3 − 5, reads it aloud, and offers a keyboard with a minus sign", async () => {
    await practise(NEGATIVE_SKILL);
    expect(screen.getByTestId("prompt").dataset.form).toBe("integer-difference");
    expect(written()).toBe("3−5=?");
    expect(screen.getByTestId("prompt-spoken").textContent).toBe("3 minus 5. Hva blir det?");
    expect(screen.getByTestId("answer").getAttribute("inputmode")).toBe("text");
  });

  it("writes a negative second number in brackets and says it in words", async () => {
    await practise(SIGNS_SKILL, [-4, -3], "en");
    expect(written()).toBe("−4+(−3)=?");
    await waitFor(() => expect(screen.getByTestId("prompt-spoken").textContent).toBe("negative 4 plus negative 3. What is the result?"));
  });

  it("names the likely slip, then accepts a minus sign or a hyphen", async () => {
    const user = await practise(NEGATIVE_SKILL);
    expect(await answer(user, "2")).toContain("Se på fortegnet. 2 er på feil side av null.");
    expect(await answer(user, "8")).toContain("8 får du hvis du går feil vei fra 3.");
    expect(await answer(user, "-1")).toContain("Nesten. −1 er ett steg unna.");
    expect(await answer(user, "0")).toContain("Start på 3. Hvilken vei skal du gå");
    expect(await answer(user, "−2")).toContain("Riktig. 3 − 5 = −2.");
    expect(await answer(user, "-2")).toContain("Riktig. 3 − 5 = −2.");
  });

  it("walks the number line in visual help and names the landing place only on the last step", async () => {
    const user = await practise(SIGNS_SKILL);
    await user.click(screen.getByTestId("toggle-help"));
    const panel = await screen.findByTestId("help-panel");
    const next = async (text: string) => {
      await user.click(within(panel).getByTestId("help-next"));
      await waitFor(() => expect(panel.textContent).toContain(text));
    };

    await next("Start på 5.");
    expect(within(panel).queryAllByTestId("number-line-hop")).toHaveLength(0);
    expect(lineLabel(panel)).toBe("Tallinje fra minus 10 til 10. Start på 5.");

    await next("Å legge til −3 er det samme som å trekke fra 3, så gå 3 steg mot venstre.");
    expect(within(panel).getAllByTestId("number-line-hop")).toHaveLength(3);
    expect(lineLabel(panel)).toBe("Tallinje fra minus 10 til 10. Start på 5. 3 steg mot venstre.");
    expect(within(panel).queryByTestId("number-line-landing")).toBeNull();
    expect(within(panel).queryByTestId("help-revealed")).toBeNull();

    await next("Du havner på 2, så 5 + (−3) = 2.");
    expect(within(panel).getByTestId("number-line-landing").textContent).toBe("2");
    expect(lineLabel(panel)).toContain("Du havner på 2.");
    expect(within(panel).getByTestId("help-revealed")).toBeTruthy();
  });
});

describe("the lesson's number line", () => {
  it("moves one step at a time, writes the calculation so far, and starts again", async () => {
    render(<NumberLineExplorer start={1} lang="nb" api={createFakeApi()} />);
    const user = userEvent.setup();
    const equation = () => screen.getByTestId("line-equation").textContent?.replace(/\s+/g, "");
    await screen.findByTestId("number-line-explorer");
    expect(equation()).toBe("1");
    expect(screen.getByTestId("line-live").textContent).toBe("");

    await user.click(screen.getByTestId("line-left"));
    await user.click(screen.getByTestId("line-left"));
    expect(equation()).toBe("1−2=−1");
    expect(screen.getByTestId("line-live").textContent).toBe("Du har gått 2 steg mot venstre fra 1. Nå står du på minus 1.");
    expect(screen.getByTestId("line-sentence").textContent).toBe("Du har gått 2 steg mot venstre fra 1. Nå står du på −1.");
    expect(screen.getAllByTestId("number-line-hop")).toHaveLength(2);

    for (let i = 0; i < 3; i++) await user.click(screen.getByTestId("line-right"));
    expect(equation()).toBe("1+1=2");
    await user.click(screen.getByTestId("line-reset"));
    expect(equation()).toBe("1");
    expect(screen.getByTestId("line-reset")).toHaveProperty("disabled", true);
  });

  it("stops at the ends of the line", async () => {
    render(<NumberLineExplorer start={-10} lang="en" api={createFakeApi()} />);
    expect(await screen.findByTestId("line-left")).toHaveProperty("disabled", true);
    expect(screen.getByTestId("line-right")).toHaveProperty("disabled", false);
  });

  it("offers to try again when its places cannot be loaded", async () => {
    const api = createFakeApi();
    api.fail.add("getNumberLineExplorer");
    render(<NumberLineExplorer start={3} lang="en" api={api} />);
    const failed = await screen.findByTestId("visual-failed");
    api.fail.clear();
    await userEvent.setup().click(within(failed).getByRole("button"));
    expect(await screen.findByTestId("number-line-explorer")).toBeTruthy();
  });

  it("steps through a worked difference", async () => {
    render(<StepVisual type="number-line-difference" a={4} b={-2} lang="en" api={createFakeApi()} />);
    const user = userEvent.setup();
    await user.click(await screen.findByTestId("step-visual-next"));
    expect(screen.getByTestId("step-visual-text").textContent).toContain("Subtracting −2 is the same as adding 2, so move right 2.");
    await user.click(screen.getByTestId("step-visual-next"));
    expect(screen.getByTestId("step-visual-text").textContent).toContain("You land on 6, so 4 − (−2) = 6.");
  });
});

describe("the self-check", () => {
  it("asks each form on your own and writes it in the summary", async () => {
    const questions: [string, [number, number], string][] = [
      ["subtract-to-below-zero", [2, 4], "-2"],
      ["add-from-below-zero", [-5, 7], "-2"],
    ];
    const check: CheckDto = {
      id: "numbers.negative-numbers.check",
      version: 1,
      skill: NEGATIVE_SKILL.id,
      title: { nb: "Negative tall", en: "Negative numbers" },
      scope: { nb: "Regne under null", en: "Calculating below zero" },
      questions: questions.map(([name], i) => ({ definition: `${NEGATIVE_SKILL.id}.${name}`, version: 1, seed: String(i + 1) })),
    };
    const bySeed = Object.fromEntries(questions.map(([, pair], i) => [String(i + 1), pair]));
    render(<App api={createFakeApi({ skills: [NEGATIVE_SKILL], checks: [check], bySeed })} initialPath={`/checks/${check.id}`} />);
    const user = userEvent.setup();
    await user.click(await screen.findByTestId("check-start"));
    for (const [i, [, , text]] of questions.entries()) {
      await waitFor(() => expect(screen.getByTestId("check-position").textContent).toBe(`Oppgave ${i + 1} av 2`));
      expect(screen.getByTestId("answer").getAttribute("inputmode")).toBe("text");
      await user.type(screen.getByTestId("answer"), text);
      await user.click(screen.getByTestId("check-save"));
    }
    await screen.findByTestId("check-summary");
    expect(screen.getAllByTestId("check-expression").map((e) => e.textContent).sort()).toEqual(["2 − 4", "−5 + 7"]);
    const revisit = screen.getByTestId("check-group-revisit");
    expect((await within(revisit).findByTestId("check-correct-answer")).textContent).toContain("2");
  });
});
