// specs/013: a self-check of equations. The check screens and the summary draw each question in its own form, and the
// summary matches answers and explanations by every number of the question.
import { cleanup, render, screen, waitFor, within } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { afterEach, describe, expect, it } from "vitest";
import type { CheckDto } from "../src/api/types";
import { App } from "../src/App";
import { BOTH_SIDES_SKILL, createFakeApi, SKILL } from "./fakeApi";

const CHECK: CheckDto = {
  id: "algebra.both-sides.check",
  version: 1,
  skill: BOTH_SIDES_SKILL.id,
  title: { nb: "Likninger med x på begge sider", en: "Equations with x on both sides" },
  scope: { nb: "Likninger som 3x + 5 = x + 11", en: "Equations like 3x + 5 = x + 11" },
  questions: ["8", "3", "7", "2"].map((seed) => ({ definition: "algebra.both-sides.within-20", version: 1, seed })),
};

// With c = 1 and d = 1: 3x + 1 = x + 7 (x = 3), 4x + 1 = x + 13 (x = 4), 4x + 1 = x + 10 (x = 3), 3x + 1 = x + 5 (x = 2).
const api = () =>
  createFakeApi({
    skills: [SKILL, BOTH_SIDES_SKILL],
    checks: [CHECK],
    instanceC: 1,
    instanceD: 1,
    bySeed: { "8": [3, 7], "3": [4, 13], "7": [4, 10], "2": [3, 5] },
  });

afterEach(() => {
  cleanup();
  window.localStorage.clear();
  window.history.replaceState(null, "", "/");
});

async function answer(user: ReturnType<typeof userEvent.setup>, text: string) {
  const before = screen.getByTestId("check-position").textContent;
  const field = screen.getByTestId("answer");
  await user.clear(field);
  await user.type(field, text);
  await user.click(screen.getByTestId("check-save"));
  return before;
}

describe("an equation check (specs/013)", () => {
  it("asks each equation as practice does and sums it up as My work writes it", async () => {
    render(<App api={api()} initialPath={`/checks/${CHECK.id}`} />);
    const user = userEvent.setup();
    await user.click(screen.getByTestId("lang-en"));
    await user.click(await screen.findByTestId("check-start"));

    // One box on the right is written and read as x (specs/012 edge cases).
    const prompt = await screen.findByTestId("prompt");
    expect(prompt.getAttribute("data-form")).toBe("both-sides");
    expect(within(prompt).getByTestId("prompt-spoken").textContent).toBe("3 times x plus 1 equals x plus 7. What is x?");
    expect(prompt.querySelector("math")?.textContent?.replace(/\s+/g, "")).toBe("3x+1=x+7");

    let before = await answer(user, "3");
    await waitFor(() => expect(screen.getByTestId("check-position").textContent).not.toBe(before));
    expect(screen.getByTestId("prompt-spoken").textContent).toBe("4 times x plus 1 equals x plus 13. What is x?");
    before = await answer(user, "9");
    await waitFor(() => expect(screen.getByTestId("check-position").textContent).not.toBe(before));
    before = screen.getByTestId("check-position").textContent;
    await user.click(screen.getByTestId("check-skip"));
    await waitFor(() => expect(screen.getByTestId("check-position").textContent).not.toBe(before));
    await answer(user, "2");

    await screen.findByTestId("check-summary");
    const expressions = () => screen.getAllByTestId("check-expression").map((e) => e.textContent);
    expect(expressions()).toEqual(expect.arrayContaining(["3x + 1 = x + 7", "4x + 1 = x + 13", "4x + 1 = x + 10", "3x + 1 = x + 5"]));

    // The service's answers name the same numbers, so the correct x and the explanation are offered.
    const revisit = within(screen.getByTestId("check-group-revisit")).getByTestId("check-question");
    expect(within(revisit).getByTestId("check-expression").textContent).toBe("4x + 1 = x + 13");
    expect((await within(revisit).findByTestId("check-correct-answer")).textContent).toBe("Correct answer: 4");
    expect(await within(revisit).findByTestId("check-explanation-toggle")).toBeTruthy();
    const skipped = within(screen.getByTestId("check-group-skipped")).getByTestId("check-question");
    expect((await within(skipped).findByTestId("check-correct-answer")).textContent).toBe("Correct answer: 3");
  });

  it("shows neither answer nor explanation when content now gives another equation", async () => {
    // Skip every question, so each answer comes from the service.
    render(<App api={api()} initialPath={`/checks/${CHECK.id}`} />);
    const user = userEvent.setup();
    await user.click(screen.getByTestId("lang-en"));
    await user.click(await screen.findByTestId("check-start"));
    await screen.findByTestId("prompt");
    for (let i = 0; i < 4; i++) {
      const before = screen.getByTestId("check-position").textContent;
      await user.click(screen.getByTestId("check-skip"));
      if (i < 3) await waitFor(() => expect(screen.getByTestId("check-position").textContent).not.toBe(before));
    }
    await screen.findByTestId("check-summary");
    const run = JSON.parse(window.localStorage.getItem("mathkx.guest.v1") ?? "{}").value.checkRuns[0];
    cleanup();

    // The same run read against content whose c changed: a and b agree, c does not, so nothing is matched.
    render(<App api={createFakeApi({ skills: [SKILL, BOTH_SIDES_SKILL], checks: [CHECK], instanceC: 2, instanceD: 1, bySeed: { "8": [3, 7], "3": [4, 13], "7": [4, 10], "2": [3, 5] } })} initialPath={`/checks/${CHECK.id}/${run.id}`} />);
    await screen.findByTestId("check-summary");
    await waitFor(() => expect(screen.getAllByTestId("check-answer-unavailable")).toHaveLength(4));
    await waitFor(() => expect(screen.getAllByTestId("check-explanation-unavailable")).toHaveLength(4));
  });

  // PR 68 review: a resumed question is the recorded one, form and every number, not only a and b.
  it("does not resume a question whose identity now gives another equation with the same a and b", async () => {
    const first = render(<App api={api()} initialPath={`/checks/${CHECK.id}`} />);
    const user = userEvent.setup();
    await user.click(screen.getByTestId("lang-en"));
    await user.click(await screen.findByTestId("check-start"));
    await screen.findByTestId("prompt");
    await user.type(screen.getByTestId("answer"), "2");
    const run = JSON.parse(window.localStorage.getItem("mathkx.guest.v1") ?? "{}").value.checkRuns[0];
    first.unmount();

    // 3x + 1 = x + 7 now resolves to 3x + 3 = x + 7, whose x is 2: nothing may be saved against the question shown before.
    const changed = createFakeApi({ skills: [SKILL, BOTH_SIDES_SKILL], checks: [CHECK], instanceC: 3, instanceD: 1, bySeed: { "8": [3, 7], "3": [4, 13], "7": [4, 10], "2": [3, 5] } });
    render(<App api={changed} initialPath={`/checks/${CHECK.id}/${run.id}`} />);
    expect((await screen.findByTestId("check-load-error")).textContent).toBe("Question 1 cannot be shown just now.");
    for (const id of ["prompt", "answer", "check-save"]) expect(screen.queryByTestId(id), id).toBeNull();
    expect(changed.calls.filter((c) => c.startsWith("validate"))).toEqual([]);
  });

  // PR 68 review: a supported check question's way back from its lesson names the equation, not a + b.
  it("writes and reads the equation in the lesson's way back to a supported check question", async () => {
    const lessonApi = createFakeApi({
      skills: [SKILL, BOTH_SIDES_SKILL],
      checks: [CHECK],
      instanceC: 1,
      instanceD: 1,
      bySeed: { "8": [3, 7], "3": [4, 13], "7": [4, 10], "2": [3, 5] },
      lessonPractice: [{ definition: "algebra.both-sides.within-20", version: 1, skill: BOTH_SIDES_SKILL.id }],
    });
    render(<App api={lessonApi} initialPath={`/checks/${CHECK.id}`} />);
    const user = userEvent.setup();
    await user.click(screen.getByTestId("lang-en"));
    await user.click(await screen.findByTestId("check-start"));
    await screen.findByTestId("prompt");
    await user.click(screen.getByTestId("check-need-help"));
    await user.click(await screen.findByTestId("check-switch-yes"));
    await user.click(await screen.findByTestId("to-lesson"));

    const back = await screen.findByTestId("return-to-question");
    expect(back.textContent?.replace(/\s+/g, "")).toContain("3x+1=x+7");
    expect(within(back).getByTestId("return-spoken").textContent).toContain("3 times x plus 1 equals x plus 7");
  });
});

// PR 68 review: 4x = 16 and x + 4 = 16 share their numbers, so the summary matches the form too.
describe("a one-step check whose content now gives another form (PR 68 review)", () => {
  const TIMES: CheckDto = {
    id: "algebra.one-step.check",
    version: 1,
    skill: "algebra.one-step-equations",
    title: { nb: "Likninger med ett steg", en: "One-step equations" },
    scope: { nb: "Likninger som x + 3 = 9 og 4x = 16", en: "Equations like x + 3 = 9 and 4x = 16" },
    questions: ["1", "2", "3", "4"].map((seed) => ({ definition: "algebra.one-step.times", version: 1, seed })),
  };
  const bySeed: Record<string, [number, number]> = { "1": [4, 16], "2": [3, 9], "3": [2, 8], "4": [5, 15] };

  it("shows neither answer nor explanation for 4x = 16 once its identity gives x + 4 = 16", async () => {
    render(<App api={createFakeApi({ checks: [TIMES], bySeed })} initialPath={`/checks/${TIMES.id}`} />);
    const user = userEvent.setup();
    await user.click(screen.getByTestId("lang-en"));
    await user.click(await screen.findByTestId("check-start"));
    await screen.findByTestId("prompt");
    for (let i = 0; i < 4; i++) {
      const before = screen.getByTestId("check-position").textContent;
      await user.click(screen.getByTestId("check-skip"));
      if (i < 3) await waitFor(() => expect(screen.getByTestId("check-position").textContent).not.toBe(before));
    }
    await screen.findByTestId("check-summary");
    expect(screen.getAllByTestId("check-expression").map((e) => e.textContent)).toEqual(expect.arrayContaining(["4x = 16"]));
    await waitFor(() => expect(screen.getAllByTestId("check-correct-answer")).toHaveLength(4));
    const run = JSON.parse(window.localStorage.getItem("mathkx.guest.v1") ?? "{}").value.checkRuns[0];
    cleanup();

    render(<App api={createFakeApi({ checks: [TIMES], bySeed, instanceForm: "unknown-addend" })} initialPath={`/checks/${TIMES.id}/${run.id}`} />);
    await screen.findByTestId("check-summary");
    expect(screen.getAllByTestId("check-expression").map((e) => e.textContent)).toEqual(expect.arrayContaining(["4x = 16"]));
    await waitFor(() => expect(screen.getAllByTestId("check-answer-unavailable")).toHaveLength(4));
    await waitFor(() => expect(screen.getAllByTestId("check-explanation-unavailable")).toHaveLength(4));
    expect(screen.queryByTestId("check-correct-answer")).toBeNull();
  });
});
