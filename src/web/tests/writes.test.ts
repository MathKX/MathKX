// What each action asks the service to record (specs/007 R10, FR-021; T047), driven through the store's own reducer.
import { describe, expect, it } from "vitest";
import type { InstanceDto, StepDto, ValidationResponse } from "../src/api/types";
import type { CheckRun } from "../src/state/checks";
import { emptyState, reducer, type Action, type State } from "../src/state/store";
import { writesFor, type Write } from "../src/state/writes";
import { at, correct, delivery, guidance } from "./records";

const signedIn: State = { ...emptyState, mode: "profile", learnerId: "MKX-7K3P9QXD" };

const instance: InstanceDto = {
  identity: { definitionId: "numbers.addition.within-10", version: 1, seed: "1" },
  skill: "numbers.addition-within-20",
  a: 4,
  b: 4,
  prompt: "4 + 4",
  representations: { help: ["groups"], explanation: ["groups"] },
  validator: { name: "integer-answer", version: 1 },
};
const result: ValidationResponse = { status: "correct", code: "correct", values: { v: 8 }, validator: { name: "integer-answer", version: 1 } };
const step = (kind: "help" | "explanation", reveals = false): StepDto => ({ kind, representation: "groups", index: 0, count: 2, reveals, visual: {}, text: { code: "explain.groups.show", values: {} } });

/** Plays the actions, and gives the writes of the last one, without their IDs. */
function last(state: State, ...actions: Action[]): unknown[] {
  let writes: Write[] = [];
  let now = state;
  for (const action of actions) {
    const after = reducer(now, action);
    writes = writesFor(action, now, after);
    now = after;
  }
  expect(writes.every((w) => w.writeId.length > 0 && w.writeId.length <= 64)).toBe(true);
  expect(new Set(writes.map((w) => w.writeId)).size).toBe(writes.length);
  return writes.map(({ writeId: _id, ...rest }) => rest);
}

const play = (state: State, ...actions: Action[]) => actions.reduce(reducer, state);
const question = (id: string, extra: Partial<Extract<Action, { type: "question" }>> = {}): Action => ({ type: "question", instance, delivery: { ...delivery({ id, startedAt: at(1) }), provenance: "own" }, ...extra });
const practising = play(signedIn, { type: "present" }, question("q1"));

const run: CheckRun = {
  id: "run",
  checkId: "numbers.addition.check-within-20",
  checkVersion: 1,
  skillId: "numbers.addition-within-20",
  questions: [
    { definitionId: "numbers.addition.within-10", version: 1, seed: "1" },
    { definitionId: "numbers.addition.within-10", version: 1, seed: "2" },
  ],
  deliveries: [],
  position: 1,
  switchAt: null,
  startedAt: at(1),
  resume: null,
};
const checkQuestion = (position: number): Action => ({ type: "checkInstance", runId: "run", position, instance, delivery: { ...delivery({ id: `c${position}`, startedAt: at(2) }), purpose: "check" } });
const checking = play(signedIn, { type: "checkStart", run, at: at(1) }, { type: "checkOpen", runId: "run" }, checkQuestion(1));
const supported = play(checking, { type: "checkSwitch", runId: "run", position: 1 });

describe("practice's writes", () => {
  it("queue a question when it is delivered, with its identity and where it came from", () => {
    expect(last(signedIn, question("q1"))).toEqual([
      { kind: "delivery", id: "q1", purpose: "practice", identity: { definitionId: "numbers.addition.within-10", version: 1, seed: "1" }, startedAt: at(1) },
    ]);
    const repeated = { ...delivery({ id: "q2", seed: null, repeatOf: "q1", repeatReason: "requested", startedAt: at(1) }), originLessonId: "number-bonds-to-ten" };
    expect(last(signedIn, { type: "question", instance, delivery: repeated })).toEqual([
      {
        kind: "delivery",
        id: "q2",
        purpose: "practice",
        identity: { definitionId: "numbers.addition.within-10", version: 1 },
        startedAt: at(1),
        originLessonId: "number-bonds-to-ten",
        repeatOf: "q1",
        repeatReason: "requested",
      },
    ]);
  });

  it("close the question that was left before the new one begins, with the change it applied first", () => {
    const applied = { definition: "numbers.addition.within-10", version: 1, request: "easier" } as const;
    expect(last(practising, question("q2", { applied }))).toEqual([
      { kind: "event", deliveryId: "q1", event: { type: "challenge-request", request: "easier", outcome: "applied" } },
      { kind: "event", deliveryId: "q1", event: { type: "skipped" } },
      expect.objectContaining({ kind: "delivery", id: "q2" }),
    ]);
  });

  it("queue no question again when it is resumed", () => {
    const left = play(practising, { type: "end" }, { type: "finish", at: at(3) });
    const known = left.deliveries[0]!;
    expect(last(left, { type: "question", instance, delivery: known, resumedFrom: left.resumable! })).toEqual([]);
  });

  it("queue each event, and a step's as many as it records", () => {
    expect(last(practising, { type: "event", event: { type: "support", kind: "visual-help-opened" } })).toEqual([{ kind: "event", deliveryId: "q1", event: { type: "support", kind: "visual-help-opened" } }]);
    expect(last(practising, { type: "help", open: true }, { type: "helpStep", step: step("help", true), deliveryId: "q1" })).toEqual([
      { kind: "event", deliveryId: "q1", event: { type: "support", kind: "help-step", step: 0, reveals: true } },
      { kind: "event", deliveryId: "q1", event: { type: "support", kind: "counting-complete" } },
    ]);
    expect(last(practising, { type: "explanation", open: true }, { type: "explanationStep", step: step("explanation"), deliveryId: "q1" })).toEqual([
      { kind: "event", deliveryId: "q1", event: { type: "support", kind: "explanation-step", step: 0, reveals: false } },
    ]);
    expect(last(practising, { type: "helpStep", step: step("help"), deliveryId: "q1" })).toEqual([]); // the panel is closed: not shown, not recorded
  });

  it("queue that the question was left, on leaving and on finishing", () => {
    const ended = [{ kind: "event", deliveryId: "q1", event: { type: "ended" } }];
    expect(last(practising, { type: "end" })).toEqual(ended);
    expect(last(practising, { type: "finish", at: at(3) })).toEqual(ended);
  });

  it("queue a lesson view", () => {
    const view = { lessonId: "number-bonds-to-ten", language: "nb", at: at(4) } as const;
    expect(last(signedIn, { type: "lessonViewed", view })).toEqual([{ kind: "lesson-view", ...view }]);
  });

  it("queue nothing for an answer, which its submission recorded, wherever it lands among the events", () => {
    expect(last(practising, { type: "result", result, event: correct(8), deliveryId: "q1", index: 0 })).toEqual([]);
    const helped: Action = { type: "event", event: { type: "support", kind: "visual-help-opened" } };
    expect(last(practising, helped, { type: "result", result, event: correct(8), deliveryId: "q1", index: 0 })).toEqual([]);
    expect(last(practising, { type: "result", result, event: guidance(), deliveryId: "q1", index: 0 })).toEqual([]);
  });

  it("queue nothing for what is only on the screen", () => {
    const screenOnly: Action[] = [
      { type: "draft", draft: "8" },
      { type: "help", open: true },
      { type: "explanation", open: true },
      { type: "notice", notice: { key: "practice.resumed" } },
      { type: "checking", checking: true, deliveryId: "q1" },
      { type: "pending", pending: { definition: "numbers.addition.within-10", version: 1, request: "easier" } },
      { type: "language", language: "en" },
      { type: "signOut", signOut: "working", everywhere: false },
    ];
    for (const action of screenOnly) expect(last(practising, action), action.type).toEqual([]);
  });
});

describe("a check's writes", () => {
  it("queue the run, and not the end of an earlier one, which the service sees to", () => {
    const { id, checkId, checkVersion, skillId, questions, startedAt } = run;
    expect(last(signedIn, { type: "checkStart", run, at: at(1) })).toEqual([{ kind: "check-run", id, checkId, checkVersion, skillId, questions, startedAt }]);
    expect(last(checking, { type: "checkStart", run: { ...run, id: "next" }, at: at(5) })).toHaveLength(1);
  });

  it("queue a question the first time it is shown, with its run and position, and not when it is opened again", () => {
    const started = play(signedIn, { type: "checkStart", run, at: at(1) }, { type: "checkOpen", runId: "run" });
    expect(last(started, checkQuestion(1))).toEqual([
      { kind: "delivery", id: "c1", purpose: "check", identity: { definitionId: "numbers.addition.within-10", version: 1, seed: "1" }, startedAt: at(2), checkRunId: "run", position: 1 },
    ]);
    expect(last(checking, { type: "checkLeave" }, { type: "checkOpen", runId: "run" }, checkQuestion(1))).toEqual([]);
  });

  it("queue nothing for an independent answer, which moves the run on by itself", () => {
    expect(last(checking, { type: "checkEvent", runId: "run", position: 1, event: correct(8), advance: true, at: at(3), index: 0 })).toEqual([]);
    expect(last(checking, { type: "checkEvent", runId: "run", position: 1, event: guidance(), advance: false, at: at(3), index: 0 })).toEqual([]);
  });

  it("queue only the event when a question is skipped", () => {
    expect(last(checking, { type: "checkEvent", runId: "run", position: 1, event: { type: "skipped" }, advance: true, at: at(3) })).toEqual([{ kind: "event", deliveryId: "c1", event: { type: "skipped" } }]);
  });

  it("queue the switch to supported practice once", () => {
    const toSupported: Action = { type: "checkSwitch", runId: "run", position: 1 };
    expect(last(checking, toSupported)).toEqual([{ kind: "check-run-change", runId: "run", switchAt: 1 }]);
    expect(last(checking, toSupported, toSupported)).toEqual([]);
  });

  it("queue the move on and the finish in the supported part, and its steps", () => {
    const answer: Action = { type: "checkResult", runId: "run", position: 1, event: correct(8), result, index: 0 };
    const next = (position: number): Action => ({ type: "checkEvent", runId: "run", position, event: null, advance: true, at: at(4) });
    expect(last(supported, answer)).toEqual([]);
    expect(last(supported, answer, next(1))).toEqual([{ kind: "check-run-change", runId: "run", position: 2 }]);
    expect(last(supported, answer, next(1), checkQuestion(2), next(2))).toEqual([{ kind: "check-run-change", runId: "run", finishedAt: at(4) }]);
    expect(last(supported, { type: "checkPanels", runId: "run", position: 1, panels: { helpOpen: true } }, { type: "checkStep", runId: "run", position: 1, kind: "help", step: step("help") })).toEqual([
      { kind: "event", deliveryId: "c1", event: { type: "support", kind: "help-step", step: 0, reveals: false } },
    ]);
  });

  it("queue a lesson detour's event on the check question", () => {
    expect(last(supported, { type: "event", event: { type: "support", kind: "lesson-opened" }, deliveryId: "c1" })).toEqual([{ kind: "event", deliveryId: "c1", event: { type: "support", kind: "lesson-opened" } }]);
  });

  it("queue nothing for what is only on the screen, or comes from the service", () => {
    expect(last(checking, { type: "checkDraft", runId: "run", draft: "8" })).toEqual([]);
    expect(last(supported, { type: "checkPanels", runId: "run", position: 1, panels: { helpOpen: true } })).toEqual([]);
    expect(last(checking, { type: "checkReload", run: { ...run, position: 2 } })).toEqual([]);
  });
});
