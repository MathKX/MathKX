// The front page (specs/105): areas, search, marks, and where the learner left off.
import { render, screen, within } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import { App } from "../src/App";
import type { LessonSummary } from "../src/api/types";
import { byArea, leftOff, marks, search, type LeftOffRecord } from "../src/state/lessonList";
import { createFakeApi } from "./fakeApi";
import { beforeThisFeature, correct, CROSSING, delivery, WITHIN_TEN } from "./records";

const NUMBERS = { id: "whole-numbers", name: { nb: "Hele tall", en: "Whole numbers" } };
const PERCENT = { id: "percent", name: { nb: "Prosent", en: "Percent" } };
const lesson = (id: string, nb: string, en: string, area = NUMBERS, more: Partial<LessonSummary> = {}): LessonSummary => ({ id, version: 1, status: "draft", skills: ["s"], titles: { nb, en }, practice: [], area, ...more });

const SKILL = "numbers.addition-within-20";
const LIST = [
  lesson("number-bonds-to-ten", "Tiervenner", "Number bonds to ten", NUMBERS, { status: "pilot", practice: [WITHIN_TEN, CROSSING].map((definition) => ({ definition, version: 1, skill: SKILL })) }),
  lesson("place-value", "Plassverdi", "Place value"),
  lesson("percent", "Hva er prosent?", "What is a percent?", PERCENT),
  lesson("discount", "Prisavslag", "Discounts", PERCENT),
];

describe("the lesson list's data", () => {
  it("puts the lessons under their areas and keeps the service's order", () => {
    expect(byArea(LIST).map((a) => [a.id, a.lessons.map((l) => l.id)])).toEqual([
      ["whole-numbers", ["number-bonds-to-ten", "place-value"]],
      ["percent", ["percent", "discount"]],
    ]);
  });

  it.each([
    ["PLASS", "nb", ["place-value"]],
    ["  hva   prosent ", "nb", ["percent"]],
    ["prosent", "nb", ["percent", "discount"]], // the area's name counts
    ["prosent", "en", []],
    ["discount", "en", ["discount"]],
    ["brøk", "nb", []],
  ] as const)("finds %s in %s", (query, lang, ids) => {
    expect(search(LIST, query, lang).map((l) => l.id)).toEqual(ids);
  });

  it("marks a lesson as practised only when one of its questions was answered", () => {
    const shown = delivery({ definitionId: WITHIN_TEN });
    expect(marks(LIST, [shown], []).size).toBe(0);
    expect([...marks(LIST, [shown], [{ lessonId: "discount", language: "nb", at: "2026-12-25T10:00:00.000Z" }])]).toEqual([["discount", "opened"]]);
    expect([...marks(LIST, [delivery({ definitionId: CROSSING, events: [correct(8)] })], [{ lessonId: "number-bonds-to-ten", language: "nb", at: "2026-12-25T10:00:00.000Z" }])]).toEqual([["number-bonds-to-ten", "practised"]]);
  });

  describe("where the learner left off", () => {
    const record = (more: Partial<LeftOffRecord>): LeftOffRecord => ({ skillId: null, currentDeliveryId: null, resumable: null, deliveries: [], lessonViews: [], ...more });
    const question = delivery({ id: "q", startedAt: "2026-12-25T09:00:00.000Z" });
    const seen = (lessonId: string, at: string) => ({ lessonId, language: "nb" as const, at });

    it("is nowhere for a new learner, or when the lesson is gone", () => {
      expect(leftOff(LIST, record({}))).toBeNull();
      expect(leftOff(LIST, record({ lessonViews: [seen("retired", "2026-12-25T10:00:00.000Z")] }))).toBeNull();
      expect(leftOff(LIST, record({ skillId: SKILL, currentDeliveryId: "q", deliveries: [delivery({ id: "q", definitionId: "gone" })] }))).toBeNull();
    });

    it("is the open practice, also when a lesson was opened later", () => {
      const open = { skillId: SKILL, deliveries: [question], lessonViews: [seen("discount", "2026-12-25T10:00:00.000Z")] };
      for (const at of [{ currentDeliveryId: "q" }, { resumable: { deliveryId: "q" } }]) {
        expect(leftOff(LIST, record({ ...open, ...at }))).toMatchObject({ kind: "practice", to: `/practice/${SKILL}`, lesson: { id: "number-bonds-to-ten" } });
      }
    });

    it("is the latest lesson, by a question or a view, once practice is finished", () => {
      const finished = { skillId: SKILL, deliveries: [question] };
      expect(leftOff(LIST, record(finished))).toMatchObject({ kind: "lesson", to: "/lessons/number-bonds-to-ten" });
      expect(leftOff(LIST, record({ ...finished, lessonViews: [seen("percent", "2026-12-25T08:00:00.000Z")] }))).toMatchObject({ lesson: { id: "number-bonds-to-ten" } });
      expect(leftOff(LIST, record({ ...finished, lessonViews: [seen("percent", "2026-12-25T10:00:00.000Z")] }))).toMatchObject({ kind: "lesson", to: "/lessons/percent" });
    });

    it("names the lesson the practice was started from when several have the question", () => {
      const twice = [...LIST, lesson("more-addition", "Mer pluss", "More addition", NUMBERS, { practice: [{ definition: WITHIN_TEN, version: 1, skill: SKILL }] })];
      expect(leftOff(twice, record({ deliveries: [{ ...question, originLessonId: "more-addition" }] }))?.lesson.id).toBe("more-addition");
    });
  });
});

describe("the front page", () => {
  beforeEach(() => window.localStorage.clear());
  afterEach(() => {
    window.localStorage.clear();
    vi.unstubAllGlobals();
  });
  const narrow = () => vi.stubGlobal("matchMedia", () => ({ matches: false, addEventListener: () => undefined, removeEventListener: () => undefined }));
  const store = (more: object) => window.localStorage.setItem("mathkx.guest.v1", JSON.stringify({ schema: 1, value: { ...beforeThisFeature(), language: "nb", ...more } }));
  async function open(getLessons: () => Promise<LessonSummary[]> = async () => LIST) {
    render(<App api={{ ...createFakeApi(), getLessons }} initialPath="/" />);
    await screen.findByTestId("lesson-list");
    return userEvent.setup();
  }
  const area = async (id: string) => (await screen.findAllByTestId("lesson-area")).find((a) => a.dataset.area === id)!;

  it("shows the areas open on a wide screen, says once that lessons are drafts, and marks the one that is not", async () => {
    await open();
    const numbers = await area("whole-numbers");
    expect(within(numbers).getByRole("heading", { level: 2 }).textContent).toBe("Hele tall 2 leksjoner");
    expect(within(numbers).getAllByRole("link").map((l) => l.textContent)).toEqual(["Tiervenner", "Plassverdi"]);
    expect(screen.getByTestId("lesson-list-drafts").textContent).toContain("utkast");
    expect(screen.queryByText("Utkast")).toBeNull();
    expect(within(numbers).getAllByText("Pilot")).toHaveLength(1);
    expect(screen.queryByTestId("left-off")).toBeNull();
  });

  it("starts closed on a narrow screen, opens one area, and keeps it open after a visit to a lesson", async () => {
    narrow();
    const user = await open();
    const toggle = within(await area("percent")).getByRole("button", { name: "Prosent 2 leksjoner" });
    expect(toggle.getAttribute("aria-expanded")).toBe("false");
    expect(screen.queryByRole("link", { name: "Prisavslag" })).toBeNull();
    await user.click(toggle);
    expect(toggle.getAttribute("aria-expanded")).toBe("true");
    await user.click(screen.getByRole("link", { name: "Prisavslag" }));
    await user.click(screen.getByRole("link", { name: "Leksjoner" }));
    expect(await screen.findByRole("link", { name: "Prisavslag" })).toBeTruthy();
    expect(screen.queryByRole("link", { name: "Plassverdi" })).toBeNull();
  });

  it("searches as the learner types, also in closed areas, says how many it found, and clears back to the areas", async () => {
    narrow();
    const user = await open();
    const field = await screen.findByLabelText("Søk i leksjonene");
    await user.type(field, "prosent");
    expect(screen.getAllByTestId("lesson-row").map((r) => r.dataset.lesson)).toEqual(["percent", "discount"]);
    expect(screen.getByTestId("lesson-found").textContent).toBe("2 leksjoner passer til søket.");
    const percent = screen.getByRole("button", { name: "Prosent 2 leksjoner" }); // can be closed in the search too
    await user.click(percent);
    expect(percent.getAttribute("aria-expanded")).toBe("false");
    expect(screen.queryByRole("link", { name: "Prisavslag" })).toBeNull();
    await user.type(field, "x");
    expect(screen.queryAllByTestId("lesson-area")).toHaveLength(0);
    expect(screen.getByTestId("lesson-found").textContent).toContain("«prosentx»");
    await user.click(screen.getByTestId("lesson-search-clear"));
    expect(document.activeElement).toBe(field);
    expect(screen.getAllByTestId("lesson-area")).toHaveLength(2);
    expect(screen.queryByRole("link", { name: "Prisavslag" })).toBeNull();
  });

  it("offers a returning learner the way back, and marks what they have done without judging it", async () => {
    store({ skillId: SKILL, currentDeliveryId: "q", deliveries: [delivery({ id: "q", events: [correct(8)] })], lessonViews: [{ lessonId: "discount", language: "nb", at: "2026-10-24T09:00:00.000Z" }] });
    await open();
    const back = await screen.findByTestId("left-off-link");
    expect(back.textContent).toBe("Øv videre: Tiervenner");
    expect(back.getAttribute("href")).toBe(`/practice/${SKILL}`);
    expect(screen.getAllByTestId("lesson-mark").map((m) => m.textContent)).toEqual(["Øvd", "Åpnet"]);
    expect(screen.getByRole("link", { name: "Tiervenner" })).toBeTruthy(); // the mark is outside the link's name
  });

  it("keeps an area closed in a search after a visit to a lesson, and forgets it with the next search", async () => {
    const user = await open();
    await user.type(await screen.findByLabelText("Søk i leksjonene"), "p");
    await user.click(screen.getByRole("button", { name: /^Hele tall/ }));
    await user.click(screen.getByRole("link", { name: "Prisavslag" }));
    await user.click(within(screen.getByRole("navigation")).getByRole("link", { name: "Leksjoner" }));
    expect((await screen.findByRole("button", { name: /^Hele tall/ })).getAttribute("aria-expanded")).toBe("false");
    await user.type(screen.getByTestId("lesson-search"), "l");
    expect(screen.getByRole("link", { name: "Plassverdi" })).toBeTruthy();
  });

  it("forgets the search and the open areas when a guest clears their work", async () => {
    narrow();
    store({});
    const user = await open();
    await user.click(await screen.findByRole("button", { name: /^Prosent/ }));
    await user.type(screen.getByTestId("lesson-search"), "pris");
    await user.click(screen.getByRole("link", { name: "Mitt arbeid" }));
    await user.click(await screen.findByTestId("clear"));
    await user.click(screen.getByTestId("confirm-clear"));
    await user.click(within(screen.getByRole("navigation")).getByRole("link", { name: "Leksjoner" }));
    expect(((await screen.findByTestId("lesson-search")) as HTMLInputElement).value).toBe("");
    expect(screen.queryAllByRole("link", { name: "Prisavslag" })).toHaveLength(0);
  });

  it("says when the lessons cannot be loaded, and tries again", async () => {
    const getLessons = vi.fn().mockRejectedValueOnce(new Error("unreachable")).mockResolvedValue(LIST);
    const user = await open(getLessons);
    await user.click(within(await screen.findByTestId("lesson-list-failed")).getByRole("button", { name: "Prøv igjen" }));
    expect(await screen.findAllByTestId("lesson-area")).toHaveLength(2);
  });

  it("shows the lesson's own status in the lesson", async () => {
    render(<App api={createFakeApi()} initialPath="/lessons/number-bonds-to-ten" />);
    expect((await screen.findByTestId("lesson-status")).textContent).toMatch(/Utkast|Pilot/);
  });
});
