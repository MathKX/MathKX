// Guest observations (specs/002 contracts/observations.md): one delivery per resolved instance, ordered events.
import type { AnswerKind, Identity, QuestionForm, ValidationResponse, ValidationStatus } from "../api/types";

export type SupportKind =
  | "visual-help-opened"
  | "help-step"
  | "counting"
  | "counting-complete"
  | "explanation-open"
  | "explanation-step"
  | "lesson-opened"
  | "lesson-reveal"
  | "answer-reveal";

export type ChallengeRequest = "easier" | "harder" | "another" | "same";
export type ChallengeOutcome = "requested" | "applied" | "cleared" | "unavailable";

/** An answer as the service read it: a whole number, a fraction as the learner wrote it, "6/8" (specs/016), or a decimal with a point, "1.25" (specs/061). */
export type AnswerValue = number | string;

export type Event =
  | { type: "submission"; submissionId: string; originalText: string; value: AnswerValue; status: Exclude<ValidationStatus, "invalid-response">; code: string }
  | { type: "input-guidance"; submissionId: string; originalText: string; code: string }
  | { type: "support"; kind: SupportKind; step?: number; reveals?: boolean }
  | { type: "challenge-request"; request: ChallengeRequest; outcome: ChallengeOutcome }
  | { type: "skipped" }
  | { type: "ended" };

export interface DeliveryInstance {
  definitionId: string;
  version: number;
  seed?: string;
  generatorVersion?: number;
  validatorName: string;
  validatorVersion: number;
  a: number;
  b: number;
  /** The third number of ax + c = b (specs/011) and ax + c = dx + b (specs/012); absent for every other form. */
  c?: number;
  /** The boxes on the right of ax + c = dx + b (specs/012); absent for every other form. */
  d?: number;
  /** The question form (specs/009); absent on deliveries recorded before it, which are all addition. */
  form?: QuestionForm;
}

export interface Delivery {
  id: string;
  instance: DeliveryInstance;
  /** A check delivery lives only inside its run (specs/006), never in the record's `deliveries`. */
  purpose: "practice" | "check";
  /** Where the work was done (specs/007): as a guest, signed in, or as a guest before it was added to a profile. Every reader counts them alike; "My work" marks the last one. */
  provenance: "guest" | "own" | "guest-import";
  startedAt: string;
  events: Event[];
  /** The lesson whose practice entry started this practice run (specs/003); navigation context, never evidence. */
  originLessonId?: string;
  /** The delivery this one repeats (specs/005): chosen by the learner, or forced by an exhausted pool. */
  repeatOf?: string;
  repeatReason?: "requested" | "exhausted";
}

/** Instances stored before spec 009 carry no form; they are all addition. */
export const formOf = (instance: { form?: QuestionForm | undefined }): QuestionForm => instance.form ?? "addition";

const FRACTION_ANSWERS: ReadonlySet<QuestionForm> = new Set<QuestionForm>(["fraction-part", "fraction-point", "fraction-sum", "fraction-difference", "unlike-fraction-sum", "unlike-fraction-difference", "probability", "fraction-product", "fraction-quotient", "decimal-fraction", "mixed-fraction", "simplify-fraction", "fraction-times", "fraction-share", "whole-by-fraction"]);

/** What a form asks the learner to write; a/b = ?/c asks for the whole number above the line. */
export const answerKindOf = (form: QuestionForm): AnswerKind => (FRACTION_ANSWERS.has(form) ? "fraction" : form === "decimal-sum" || form === "decimal-difference" || form === "decimal-product" || form === "decimal-quotient" || form === "decimal-shift" || form === "place-quotient" || form === "decimal-round" || form === "fraction-decimal" || form === "circle-circumference" || form === "speed-unit" || form === "repeated-growth" || form === "growth-factor" || form === "simple-interest" || form === "map-scale" || form === "travel-speed" || form === "travel-time" || form === "cylinder-volume" || form === "circle-diameter" || form === "circle-area" ? "decimal" : form === "fraction-mixed" ? "mixed" : "integer");

/** Several answers in a row; a decimal comma inside them would be lost among commas between them (specs/061 FR-008). */
export const listAnswers = (form: QuestionForm, answers: string[]) => answers.join(answerKindOf(form) === "decimal" ? "; " : ", ");

/** The value a judged answer is recorded with. */
export const answerValueOf = (result: ValidationResponse): AnswerValue => (typeof result.values.v === "string" ? result.values.v : Number(result.values.v));

/** A question as shown: its form and every number (specs/011, 012). */
export interface ShownQuestion {
  form?: QuestionForm | undefined;
  a: number;
  b: number;
  c?: number | undefined;
  d?: number | undefined;
}

/**
 * The same question: the same form and every number. `4x = 16` and `x + 4 = 16` share their numbers, and
 * `3x + 1 = x + 7` and `3x + 3 = x + 7` share a and b, so neither alone tells one question from another (PR 68 review).
 * A record without a form is addition, so older records still match.
 */
export const sameQuestion = (x: ShownQuestion, y: ShownQuestion) =>
  formOf(x) === formOf(y) && x.a === y.a && x.b === y.b && x.c === y.c && x.d === y.d;

export const identityOf = (d: Delivery): Identity => {
  const identity: Identity = { definitionId: d.instance.definitionId, version: d.instance.version };
  if (d.instance.seed !== undefined) identity.seed = d.instance.seed;
  return identity;
};

export function newId(): string {
  return typeof crypto.randomUUID === "function" ? crypto.randomUUID() : `${Date.now()}-${Math.random().toString(16).slice(2)}`;
}

/**
 * Appends an event; a submission or input-guidance event whose submissionId already exists is dropped. `at` puts an
 * answer where it was given, before what was recorded while it was on its way (specs/007: the service's order).
 */
export function recordEvent(delivery: Delivery, event: Event, at = delivery.events.length): Delivery {
  if (event.type === "submission" || event.type === "input-guidance") {
    const duplicate = delivery.events.some((e) => (e.type === "submission" || e.type === "input-guidance") && e.submissionId === event.submissionId);
    if (duplicate) return delivery;
  }
  return { ...delivery, events: [...delivery.events.slice(0, at), event, ...delivery.events.slice(at)] };
}

export const hasSubmission = (d: Delivery) => d.events.some((e) => e.type === "submission");

export const hasCorrect = (d: Delivery) => d.events.some((e) => e.type === "submission" && e.status === "correct");

/**
 * The question a lesson visit can be a detour from (specs/003 contracts/detour.md "Terms"): the current delivery
 * while it has no correct submission and was not skipped. Wider than `resumable`, which needs no submission at all.
 */
export function currentQuestion(deliveries: readonly Delivery[], currentDeliveryId: string | null): Delivery | null {
  const d = currentDeliveryId ? deliveries.find((x) => x.id === currentDeliveryId) : undefined;
  if (!d || hasCorrect(d) || d.events.some((e) => e.type === "skipped")) return null;
  return d;
}
