// specs/014: the missing part that makes ten, a + ? = 10. Practice with the ten-frame as visual help, and the self-check
// for "Number bonds to ten". The service supplies every frame and judges every answer; the app draws what it is given.
import { cleanup, render, screen, waitFor, within } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { afterEach, describe, expect, it } from "vitest";
import type { CheckDto } from "../src/api/types";
import { App } from "../src/App";
import { BONDS_SKILL, PILOT_CHECK, SKILL, createFakeApi } from "./fakeApi";

afterEach(() => {
  cleanup();
  window.localStorage.clear();
  window.history.replaceState(null, "", "/");
});

const cells = (panel: HTMLElement) => [...within(panel).getByTestId("ten-frame").querySelectorAll("li")].map((li) => li.className.replace("mkx-cell mkx-cell--", ""));

async function practise(lang: "nb" | "en" = "nb") {
  const api = createFakeApi({ skills: [SKILL, BONDS_SKILL] });
  render(<App api={api} initialPath="/practice/numbers.number-bonds-to-ten" />);
  const user = userEvent.setup();
  if (lang === "en") await user.click(screen.getByTestId("lang-en"));
  await screen.findByTestId("prompt");
  return { api, user };
}

const answer = async (user: ReturnType<typeof userEvent.setup>, text: string) => {
  const field = screen.getByTestId("answer");
  await user.clear(field);
  await user.type(field, text);
  await user.click(screen.getByTestId("check"));
  return screen.findByTestId("result");
};

describe("practice of a + ? = 10", () => {
  it("asks 7 + ? = 10, reads it aloud, and is the skill's one rung", async () => {
    await practise();
    const prompt = screen.getByTestId("prompt");
    expect(prompt.dataset.form).toBe("missing-part");
    expect(prompt.querySelector("math")?.textContent?.replace(/\s+/g, "")).toBe("7+?=10");
    expect(within(prompt).getByTestId("prompt-spoken").textContent).toBe("7 pluss hva blir 10?");
    expect(screen.getByTestId("ladder-current").textContent).toBe("Nå: Hva mangler til 10? Finn tiervennen.");
  });

  it("reads it aloud in English too", async () => {
    await practise("en");
    await waitFor(() => expect(screen.getByTestId("prompt-spoken").textContent).toBe("7 plus what makes 10?"));
  });

  it("names the likely mistake, then confirms the partner", async () => {
    const { user } = await practise();
    expect((await answer(user, "10")).textContent).toContain("10 er hele tallet.");
    expect((await answer(user, "17")).textContent).toContain("17 er 7 + 10.");
    expect((await answer(user, "7")).textContent).toContain("7 er tallet du fikk.");
    expect((await answer(user, "4")).textContent).toContain("Nesten. 7 + 4 er én unna 10.");
    expect((await answer(user, "6")).textContent).toContain("fyll de tomme rutene i tierrammen");
    await answer(user, "3");
    await waitFor(() => expect(screen.getByTestId("result").getAttribute("data-status")).toBe("correct"));
    expect(screen.getByTestId("result").textContent).toContain("Riktig. 7 + 3 = 10, så 7 og 3 blir 10 sammen.");
  });

  it("fills the ten-frame step by step in visual help, naming the partner only on the last step", async () => {
    const { user } = await practise();
    await user.click(screen.getByTestId("toggle-help"));
    const panel = await screen.findByTestId("help-panel");
    await within(panel).findByTestId("ten-frame-step");

    await user.click(within(panel).getByTestId("help-next"));
    expect((await within(panel).findByTestId("help-step-text")).textContent).toContain("Tierrammen har 7 fylte ruter. En full ramme har 10.");
    expect(cells(panel)).toEqual(["a", "a", "a", "a", "a", "a", "a", "empty", "empty", "empty"]);
    // The frame's label names the part, never how many spaces are empty.
    expect(within(panel).getByTestId("ten-frame").getAttribute("aria-label")).toBe("Tierramme med 7 fylte ruter");

    await user.click(within(panel).getByTestId("help-next"));
    await waitFor(() => expect(cells(panel)).toEqual(["a", "a", "a", "a", "a", "a", "a", "b", "b", "b"]));
    expect(within(panel).getByTestId("help-step-text").textContent).toContain("Fyll hver tomme rute med en ny brikke");
    expect(within(panel).getByTestId("ten-frame").getAttribute("aria-label")).toBe("Tierramme med 7 fylte ruter, og de tomme rutene fylt med nye brikker");
    // Each cell tells the new counters from the part, so a screen reader can count them as the eye does (PR 69 review).
    const spoken = [...within(panel).getByTestId("ten-frame").querySelectorAll("li")].map((li) => li.textContent);
    expect(spoken.slice(6)).toEqual(["7: fylt", "8: ny brikke", "9: ny brikke", "10: ny brikke"]);
    expect(within(panel).queryByTestId("help-revealed")).toBeNull();
    expect(panel.textContent).not.toMatch(/7 \+ 3/);

    await user.click(within(panel).getByTestId("help-next"));
    await within(panel).findByTestId("help-revealed");
    expect(within(panel).getByTestId("help-step-text").textContent).toContain("3 ruter var tomme, så 7 + 3 = 10.");
    expect(within(panel).queryByTestId("help-next")).toBeNull();
  });

  it("has no filling step on a full frame", async () => {
    window.localStorage.clear();
    render(<App api={createFakeApi({ skills: [SKILL, BONDS_SKILL], pairs: { "numbers.number-bonds.missing-part": [10, 10] } })} initialPath="/practice/numbers.number-bonds-to-ten" />);
    const user = userEvent.setup();
    await screen.findByTestId("prompt");
    await user.click(screen.getByTestId("toggle-help"));
    const panel = await screen.findByTestId("help-panel");
    await user.click(await within(panel).findByTestId("help-next"));
    expect((await within(panel).findByTestId("help-step-text")).textContent).toContain("Steg 1 av 2");
    await user.click(within(panel).getByTestId("help-next"));
    expect((await within(panel).findByTestId("help-step-text")).textContent).toContain("0 ruter var tomme, så 10 + 0 = 10.");
  });
});

describe("the number bonds check (specs/014 FR-005)", () => {
  const CHECK: CheckDto = {
    id: "numbers.number-bonds.check",
    version: 1,
    skill: BONDS_SKILL.id,
    title: { nb: "Tiervenner", en: "Number bonds to ten" },
    scope: { nb: "Hva som mangler til 10, som i 7 + ? = 10", en: "What is missing to make 10, as in 7 + ? = 10" },
    questions: ["15", "3", "1", "7"].map((seed) => ({ definition: "numbers.number-bonds.missing-part", version: 1, seed })),
  };

  it("is named on the lesson, which now has a check for each of its two skills", async () => {
    render(<App api={createFakeApi({ skills: [SKILL, BONDS_SKILL], checks: [PILOT_CHECK, CHECK] })} initialPath="/lessons/number-bonds-to-ten" />);
    await userEvent.setup().click(screen.getByTestId("lang-en"));
    expect((await screen.findByTestId(`check-entry-${CHECK.id}`)).textContent).toBe("Check my understanding: Number bonds to ten");
    expect(screen.getByTestId(`check-entry-${PILOT_CHECK.id}`).textContent).toBe("Check my understanding: Number bonds and addition");
  });

  it("asks four bonds on your own and writes them in the summary as a + ? = 10", async () => {
    const api = createFakeApi({ skills: [SKILL, BONDS_SKILL], checks: [CHECK], bySeed: { "15": [7, 10], "3": [4, 10], "1": [9, 10], "7": [2, 10] } });
    render(<App api={api} initialPath={`/checks/${CHECK.id}`} />);
    const user = userEvent.setup();
    await user.click(screen.getByTestId("lang-en"));
    await user.click(await screen.findByTestId("check-start"));

    const spoken: string[] = [];
    for (const [i, text] of ["3", "5", "1", "8"].entries()) {
      const prompt = await screen.findByTestId("prompt");
      await waitFor(() => expect(screen.getByTestId("check-position").textContent).toBe(`Question ${i + 1} of 4`));
      expect(prompt.dataset.form).toBe("missing-part");
      spoken.push(screen.getByTestId("prompt-spoken").textContent ?? "");
      const field = screen.getByTestId("answer");
      await user.clear(field);
      await user.type(field, text);
      await user.click(screen.getByTestId("check-save"));
    }
    expect(spoken).toEqual(["7 plus what makes 10?", "4 plus what makes 10?", "9 plus what makes 10?", "2 plus what makes 10?"]);

    await screen.findByTestId("check-summary");
    expect(screen.getAllByTestId("check-expression").map((e) => e.textContent)).toEqual(expect.arrayContaining(["7 + ? = 10", "4 + ? = 10", "9 + ? = 10", "2 + ? = 10"]));
    const revisit = within(screen.getByTestId("check-group-revisit")).getByTestId("check-question");
    expect(within(revisit).getByTestId("check-expression").textContent).toBe("4 + ? = 10");
    expect((await within(revisit).findByTestId("check-correct-answer")).textContent).toBe("Correct answer: 6");
  });
});
