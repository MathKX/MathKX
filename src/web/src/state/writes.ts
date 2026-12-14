// What a signed-in learner's actions ask the service to record (specs/007 contracts/api.md "Write", research R10). Pure:
// the action, and the state before and after it, give exactly what a guest's record would have kept.
import type { Identity } from "../api/types";
import type { CheckQuestionRef, CheckRun } from "./checks";
import { identityOf, newId, type Delivery, type Event } from "./observations";
import type { Action, State } from "./store";

/** A learner's event that is not an answer: answers go through `POST /api/profile/submissions`, which judges them. */
export type QueuedEvent = Exclude<Event, { type: "submission" | "input-guidance" }>;

/** `writeId` is made once and kept through every retry, so the service applies a write once (FR-022). */
export type Write = { writeId: string } & (
  | {
      kind: "delivery";
      id: string;
      purpose: Delivery["purpose"];
      identity: Identity;
      startedAt: string;
      originLessonId?: string;
      repeatOf?: string;
      repeatReason?: "requested" | "exhausted";
      checkRunId?: string;
      position?: number;
    }
  | { kind: "event"; deliveryId: string; event: QueuedEvent }
  | { kind: "lesson-view"; lessonId: string; language: string; at: string }
  | { kind: "check-run"; id: string; checkId: string; checkVersion: number; skillId: string; questions: CheckQuestionRef[]; startedAt: string }
  | { kind: "check-run-change"; runId: string; position?: number; switchAt?: number; finishedAt?: string }
);

type Records = Pick<State, "deliveries" | "checkRuns">;

const isAnswer = (event: Event): event is Exclude<Event, QueuedEvent> => event.type === "submission" || event.type === "input-guidance";

function deliveryWrite(delivery: Delivery, run?: { id: string; position: number }): Write {
  const write: Write = { writeId: newId(), kind: "delivery", id: delivery.id, purpose: delivery.purpose, identity: identityOf(delivery), startedAt: delivery.startedAt };
  if (delivery.originLessonId !== undefined) write.originLessonId = delivery.originLessonId;
  if (delivery.repeatOf !== undefined) write.repeatOf = delivery.repeatOf;
  if (delivery.repeatReason !== undefined) write.repeatReason = delivery.repeatReason;
  if (run) {
    write.checkRunId = run.id;
    write.position = run.position;
  }
  return write;
}

const deliveriesOf = (s: Records): Delivery[] => [...s.deliveries, ...s.checkRuns.flatMap((r) => r.deliveries)];

/** An `event` write for each event a delivery gained, in order. */
function gainedEvents(before: Records, after: Records): Write[] {
  const earlier = new Map(deliveriesOf(before).map((d) => [d.id, d]));
  return deliveriesOf(after).flatMap((d) => {
    const old = earlier.get(d.id);
    if (!old || old === d) return [];
    return d.events.slice(old.events.length).flatMap((event): Write[] => (isAnswer(event) ? [] : [{ writeId: newId(), kind: "event", deliveryId: d.id, event }]));
  });
}

const runOf = (s: Records, runId: string): CheckRun | undefined => s.checkRuns.find((r) => r.id === runId);

export function writesFor(action: Action, before: State, after: State): Write[] {
  if (after === before) return [];
  switch (action.type) {
    case "question": {
      const known = new Set(before.deliveries.map((d) => d.id));
      // The question that was left closes first, then the new one begins; a resumed one has begun already.
      return [...gainedEvents(before, after), ...after.deliveries.filter((d) => !known.has(d.id)).map((d) => deliveryWrite(d))];
    }
    case "event":
    case "helpStep":
    case "explanationStep":
    case "checkStep":
    case "end":
    case "finish":
      return gainedEvents(before, after);
    case "lessonViewed":
      return [{ writeId: newId(), kind: "lesson-view", ...action.view }];
    case "checkStart": {
      // The service ends an unfinished run of the same skill itself (spec 006 FR-003).
      const { id, checkId, checkVersion, skillId, questions, startedAt } = action.run;
      return [{ writeId: newId(), kind: "check-run", id, checkId, checkVersion, skillId, questions, startedAt }];
    }
    case "checkInstance": {
      const reached = runOf(after, action.runId)?.deliveries[action.position - 1];
      const known = runOf(before, action.runId)?.deliveries[action.position - 1];
      return reached && !known ? [deliveryWrite(reached, { id: action.runId, position: action.position })] : [];
    }
    case "checkSwitch":
      return [{ writeId: newId(), kind: "check-run-change", runId: action.runId, switchAt: action.position }];
    case "checkEvent": {
      // An answer is recorded by its submission, and the service moves the run on with an independent one, or with
      // `skipped` (contracts/api.md "What moves a check run on"). Only the learner's own "Next question" or "See
      // summary" in the supported part moves it from here.
      if (action.event) return gainedEvents(before, after);
      const run = runOf(after, action.runId);
      if (!run || !action.advance) return [];
      return [{ writeId: newId(), kind: "check-run-change", runId: run.id, ...(run.finishedAt !== undefined ? { finishedAt: run.finishedAt } : { position: run.position }) }];
    }
    default:
      // `result` and `checkResult` were recorded by their submission; the rest is on the screen only.
      return [];
  }
}
