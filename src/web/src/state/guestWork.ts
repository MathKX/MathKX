// The guest work a browser holds when a learner signs in (specs/007 FR-028, contracts/app.md "Guest work on sign-in").
import type { GuestRecordDto } from "../api/types";
import { sessionOf, type PersistedState } from "./store";

/** How much there is, as the prompt says it: a check counts once, and a lesson once however often it was opened. */
export interface GuestWork {
  questions: number;
  checks: number;
  lessons: number;
}

/** Browser storage can hold anything, and what is wrong there must not keep a learner from their profile. */
const listOf = <T extends object>(stored: T[] | undefined): T[] => (Array.isArray(stored) ? stored.filter((item) => typeof item === "object" && item !== null) : []);

/** Null when there is nothing to ask about. */
export function workOf(guest: PersistedState | null): GuestWork | null {
  const work = {
    questions: listOf(guest?.deliveries).length,
    checks: listOf(guest?.checkRuns).length,
    lessons: new Set(listOf(guest?.lessonViews).map((v) => v.lessonId)).size,
  };
  return work.questions + work.checks + work.lessons > 0 ? work : null;
}

/** What the service reads of the record. The question's steps and pictures are content, and the language is the browser's. */
export const guestRecordOf = (guest: PersistedState): GuestRecordDto => ({
  skillId: guest.skillId,
  ladder: { current: guest.ladder?.current ?? null, pending: guest.ladder?.pending ?? null },
  currentDeliveryId: guest.currentDeliveryId,
  draft: guest.draft,
  helpOpen: guest.helpOpen,
  helpStep: guest.helpStep,
  explanationOpen: guest.explanationOpen,
  explanationStep: guest.explanationStep,
  result: guest.result,
  resumable: guest.resumable,
  session: sessionOf({ ...guest, deliveries: listOf(guest.deliveries) }),
  deliveries: listOf(guest.deliveries),
  // A record from before specs 004 and 006 has none.
  lessonViews: listOf(guest.lessonViews),
  checkRuns: listOf(guest.checkRuns),
});
