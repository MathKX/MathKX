// The session store: one reducer for language, the current question, draft, help and explanation state,
// the ladder position, and the record. A guest's record is persisted on every change through storage.ts; a signed-in
// learner's is held in memory only, loaded from the service and changed there through the write queue (specs/007 R10).
import { createContext, useCallback, useContext, useEffect, useLayoutEffect, useMemo, useRef, useState, type ReactNode } from "react";
import { ApiError, type InstanceDto, type LadderEntry, type PoolDto, type PracticeApi, type ProfileSettingsDto, type SetupAcceptedDto, type SetupOfferDto, type StepDto, type StepKind, type ValidationResponse, type WorkExport } from "../api/types";
import { newSeed, practiceApi } from "../api/client";
import type { Lang } from "../i18n";
import { derive, type Outcome } from "./outcomes";
import { createStorage, initialLanguage, saveLanguage, type Storage } from "./storage";
import { answerKindOf, answerValueOf, formOf, hasCorrect, hasSubmission, identityOf, newId, recordEvent, sameQuestion, type ChallengeRequest, type Delivery, type Event } from "./observations";
import { repeatKind, repeats, type RepeatKind } from "./progress";
import { choose, pairKey, recentWindow } from "./selection";
import { isUnfinished, partOf, type CheckResume, type CheckRun } from "./checks";
import { createSaver, loadRecord, outcomeAt, runOf, type ResumeSaver } from "./profileRecord";
import { createQueue, type Refusal, type WriteQueue } from "./queue";
import { writesFor } from "./writes";
import { guestRecordOf, workOf, type GuestWork } from "./guestWork";
import { matchRoute, useRouter } from "../router";

export interface DefinitionRef {
  definition: string;
  version: number;
}

export interface PendingChange extends DefinitionRef {
  request: "easier" | "harder";
}

/** The help and explanation steps a resumed question had reached, fetched again to show them. */
interface RestoredSteps {
  help: StepDto[];
  explanation: StepDto[];
}

export interface Resumable {
  deliveryId: string;
  draft: string;
  helpOpen: boolean;
  helpStep: number;
  explanationOpen: boolean;
  explanationStep: number;
}

/** One visit in which a lesson's content was shown (specs/004 contracts/lesson-views.md); never evidence about a skill. */
export interface LessonView {
  lessonId: string;
  language: Lang;
  at: string;
}

/** What survives a reload. */
export interface PersistedState {
  language: Lang;
  skillId: string | null;
  ladder: { entries: LadderEntry[]; current: DefinitionRef | null; pending: PendingChange | null };
  deliveries: Delivery[];
  currentDeliveryId: string | null;
  instance: InstanceDto | null;
  draft: string;
  helpOpen: boolean;
  helpSteps: StepDto[];
  helpStep: number; // index of the last fetched help step, -1 before the first
  explanationOpen: boolean;
  explanationSteps: StepDto[];
  explanationStep: number;
  result: ValidationResponse | null;
  resumable: Resumable | null;
  /** Added by specs/004 without a schema version change; a record written before it has none. No cap, like deliveries. */
  lessonViews: LessonView[];
  /** Added by specs/005 without a schema version change (contracts/session.md). */
  session: PracticeSession;
  /** Added by specs/006 without a schema version change: self-check runs, kept apart from practice's deliveries. */
  checkRuns: CheckRun[];
}

/** The questions worked in the current session, and a snapshot of the last finished one (specs/005). */
export interface PracticeSession {
  current: string[];
  last: {
    finishedAt: string;
    /** `events`: how many of the question's events here are from before the finish; only in a profile's record (specs/007 R11). */
    questions: { id: string; outcome: Exclude<Outcome, "none">; repeat: RepeatKind | null; events?: number }[];
  } | null;
}

/** A record written before specs/005 has no session: every question in it belongs to the first one. */
export const sessionOf = (value: Partial<PersistedState>): PracticeSession =>
  value.session ?? { current: (value.deliveries ?? []).map((d) => d.id), last: null };

/** What the check run page shows beside its run (specs/006 data-model "Check screen state"); never persisted. */
export interface CheckScreen {
  runId: string;
  /** The question at the run's position, once fetched; never a result. */
  instance: InstanceDto | null;
  helpSteps: StepDto[];
  explanationSteps: StepDto[];
  /** A save is under way. */
  checking: boolean;
  /** The run page is mounted. */
  presenting: boolean;
  /** Input guidance after an unreadable save, or "not saved" after a failed request. Never a result. */
  notice: { kind: "guidance"; code: string; text: string } | { kind: "unsaved" } | null;
  /** The question could not be loaded, or its identity now resolves to other operands than the recorded ones. */
  loadError: false | "failed" | "changed";
}

/**
 * Where the record lives (specs/007 contracts/app.md "Modes"), from `GET /api/session` at start. Until it answers,
 * `pending`, and the guest record is shown as before.
 */
export type Mode = "pending" | "unavailable" | "guest" | "profile";

export interface State extends PersistedState {
  mode: Mode;
  /** Whether the service sends email, so a profile can have a recovery address (specs/007 research R8). */
  emailOffered: boolean;
  /** The signed-in learner's ID; only in profile mode, and never stored. */
  learnerId: string | null;
  /**
   * A sign-out the service has not confirmed: under way, stopped because work is not saved (`unsaved`), or failed and to
   * be tried again. The record is hidden meanwhile.
   */
  signOut: "working" | "unsaved" | "failed" | null;
  /** The sign-out above is of every device, so trying it again is too. */
  everywhere: boolean;
  /** How many changes a sign-out stopped for. */
  unsaved: number;
  /** Signed in, but the record could not be loaded. */
  recordFailed: boolean;
  /** The tab was hidden, so the record is too until the service says whose session this is; `failed` when it did not answer. */
  cover: "checking" | "failed" | null;
  /** Saving is being tried again, or some work could not be saved at all (specs/007 R11). */
  saving: "retrying" | "dropped" | null;
  /** The address where the service said the session had ended, to return to after signing in again. */
  endedAt: string | null;
  /**
   * What is not known now that the session has ended: whether the other devices are signed out too (`others`), or whether
   * the service took the request to delete the profile (`deletion`).
   */
  unsure: "others" | "deletion" | null;
  /** The learner has just asked for the profile to be deleted, or a sign-in has just cancelled that (FR-031). */
  deletion: "requested" | "cancelled" | null;
  /** Signed in, and the browser still has guest work the learner has not been asked about (specs/007 FR-028). */
  guestWork: GuestWork | null;
  /** Setup has just made this profile, so its last steps go on although the learner is signed in (specs/007 US1). */
  created: boolean;
  /** How much of the guest work just added could not be. */
  leftOut: number;
  kept: boolean;
  checking: boolean;
  notice: { key: string; params?: Record<string, string | number> } | null;
  loadError: boolean;
  /** The practice view is mounted. A step is presented, and so recorded, only while it is and its panel is open. */
  presenting: boolean;
  check: CheckScreen | null;
}

const emptyResume = (): CheckResume => ({ draft: "", helpOpen: false, helpStep: -1, explanationOpen: false, explanationStep: -1, result: null });

const initialPersisted: PersistedState = {
  language: "nb",
  skillId: null,
  ladder: { entries: [], current: null, pending: null },
  deliveries: [],
  currentDeliveryId: null,
  instance: null,
  draft: "",
  helpOpen: false,
  helpSteps: [],
  helpStep: -1,
  explanationOpen: false,
  explanationSteps: [],
  explanationStep: -1,
  result: null,
  resumable: null,
  lessonViews: [],
  session: { current: [], last: null },
  checkRuns: [],
};

/** What a change of account leaves behind: nothing on screen, and no word about the last one's saving. */
const freshAccount = { check: null, checking: false, notice: null, loadError: false, presenting: false, learnerId: null, signOut: null, everywhere: false, unsaved: 0, recordFailed: false, cover: null, saving: null, endedAt: null, unsure: null, deletion: null, guestWork: null, created: false, leftOut: 0 } satisfies Partial<State>;

/** Before the session has said whose record this is. */
export const emptyState: State = { ...initialPersisted, ...freshAccount, mode: "pending", emailOffered: false, kept: false };

export type Action =
  | { type: "hydrate"; state: PersistedState; kept: boolean }
  | { type: "mode"; mode: "pending" | "unavailable" | "guest" }
  | { type: "emailOffered"; emailOffered: boolean }
  /** `record`: the learner's, from the service; null when it could not be loaded. */
  | { type: "signedIn"; learnerId: string; record: PersistedState | null; guestWork: GuestWork | null; created: boolean }
  | { type: "createdSeen" }
  /** The learner has decided about the browser's guest work, or puts it off. */
  | { type: "guestWorkSeen" }
  | { type: "leftOut"; leftOut: number }
  | { type: "signOut"; signOut: "working"; everywhere: boolean }
  | { type: "signOut"; signOut: "failed" }
  | { type: "signOut"; signOut: "unsaved"; unsaved: number }
  /** `endedAt`: the address, when the service ended the session rather than the learner. */
  | { type: "signedOut"; guest: PersistedState | null; kept: boolean; endedAt?: string; unsure?: State["unsure"] }
  | { type: "deletion"; deletion: State["deletion"] }
  | { type: "endedSeen" }
  | { type: "cover"; cover: State["cover"] }
  | { type: "saving"; saving: State["saving"] }
  /** A run as the service has it, after another tab moved it on. */
  | { type: "checkReload"; run: CheckRun }
  | { type: "language"; language: Lang }
  | { type: "kept"; kept: boolean }
  | { type: "ladder"; skillId: string; entries: LadderEntry[]; current: DefinitionRef }
  | { type: "question"; instance: InstanceDto; delivery: Delivery; resumedFrom?: Resumable; restored?: RestoredSteps; applied?: PendingChange; clearPending?: boolean }
  | { type: "draft"; draft: string }
  // Asynchronous responses carry the id of the delivery they were requested for. A response that arrives after
  // the learner moved on is recorded on that delivery and never changes the screen of the current one.
  | { type: "checking"; checking: boolean; deliveryId: string }
  // `index`: where among the delivery's events the answer was given; only in a profile, whose service keeps that order.
  | { type: "result"; result: ValidationResponse; event: Event; deliveryId: string; index?: number | undefined }
  | { type: "event"; event: Event; deliveryId?: string }
  | { type: "help"; open: boolean }
  // A step is recorded as support only when it is presented, so the reducer records it together with showing it.
  | { type: "helpStep"; step: StepDto; deliveryId: string }
  | { type: "explanation"; open: boolean }
  | { type: "explanationStep"; step: StepDto; deliveryId: string }
  | { type: "pending"; pending: PendingChange | null }
  | { type: "notice"; notice: State["notice"] }
  | { type: "loadError"; failed: boolean }
  | { type: "present" }
  | { type: "instanceLessons"; deliveryId: string; lessons: NonNullable<InstanceDto["lessons"]> }
  | { type: "end" }
  | { type: "finish"; at: string }
  | { type: "lessonViewed"; view: LessonView }
  | { type: "clear" }
  // Self-checks (specs/006 contracts/check-run.md). Each names its run, and the position it was requested for where
  // a response may arrive late; a stale one changes nothing.
  | { type: "checkStart"; run: CheckRun; at: string }
  | { type: "checkOpen"; runId: string }
  | { type: "checkLeave" }
  /** `restored`: a resumed supported question's steps, fetched again and shown without being recorded. */
  | { type: "checkInstance"; runId: string; position: number; instance: InstanceDto; delivery: Delivery; restored?: RestoredSteps }
  | { type: "checkLoadError"; runId: string; error: CheckScreen["loadError"] }
  | { type: "checkDraft"; runId: string; draft: string }
  | { type: "checkSaving"; runId: string; checking: boolean }
  | { type: "checkNotice"; runId: string; notice: CheckScreen["notice"] }
  /** Records the event, if any, on the delivery at `position`; `advance` then moves on, or finishes the run after the last question. */
  | { type: "checkEvent"; runId: string; position: number; event: Event | null; advance: boolean; at: string; index?: number | undefined }
  // The supported part (specs/006 contracts/check-run.md "Supported part").
  | { type: "checkSwitch"; runId: string; position: number }
  | { type: "checkPanels"; runId: string; position: number; panels: Partial<Pick<CheckResume, "helpOpen" | "explanationOpen">> }
  | { type: "checkResult"; runId: string; position: number; event: Event; result: ValidationResponse; index?: number | undefined }
  | { type: "checkStep"; runId: string; position: number; kind: StepKind; step: StepDto };

function updateRun(state: State, runId: string, fn: (run: CheckRun) => CheckRun): State {
  return { ...state, checkRuns: state.checkRuns.map((r) => (r.id === runId ? fn(r) : r)) };
}

const updateScreen = (state: State, runId: string, fn: (screen: CheckScreen) => CheckScreen): State =>
  state.check && state.check.runId === runId ? { ...state, check: fn(state.check) } : state;

/** The unfinished run whose question at `position` is on screen now, or null: a stale action changes nothing. */
function onScreen(state: State, runId: string, position: number): CheckRun | null {
  const run = state.checkRuns.find((r) => r.id === runId);
  return run && isUnfinished(run) && run.position === position && run.deliveries[position - 1] ? run : null;
}

const withDelivery = (run: CheckRun, position: number, fn: (d: Delivery) => Delivery): Delivery[] =>
  run.deliveries.map((d, i) => (i === position - 1 ? fn(d) : d));

function checkReducer(state: State, action: Extract<Action, { type: `check${string}` }>): State {
  switch (action.type) {
    case "checkStart": {
      // One unfinished run per skill: starting another ends it (FR-003).
      const ended = state.checkRuns.map((r) => (r.skillId === action.run.skillId && isUnfinished(r) ? { ...r, endedAt: action.at } : r));
      return { ...state, checkRuns: [...ended, action.run] };
    }
    case "checkOpen":
      return { ...state, check: { runId: action.runId, instance: null, helpSteps: [], explanationSteps: [], checking: false, presenting: true, notice: null, loadError: false } };
    case "checkLeave":
      return state.check ? { ...state, check: null } : state; // `resume` stays on the run
    case "checkInstance": {
      const run = state.checkRuns.find((r) => r.id === action.runId);
      if (!run || !state.check || state.check.runId !== action.runId || run.position !== action.position || !isUnfinished(run)) return state;
      // A question is reached once it is shown: its delivery joins the run at its index.
      let reached = run.deliveries.length >= action.position ? run : { ...run, deliveries: [...run.deliveries, action.delivery] };
      const restored = action.restored;
      // Steps that could not be fetched again start over, so the next step asked for is the next one shown.
      if (restored && reached.resume) reached = { ...reached, resume: { ...reached.resume, helpStep: restored.help.length - 1, explanationStep: restored.explanation.length - 1 } };
      return {
        ...updateRun(state, run.id, () => reached),
        check: { ...state.check, instance: action.instance, helpSteps: restored?.help ?? [], explanationSteps: restored?.explanation ?? [], loadError: false },
      };
    }
    case "checkSwitch": {
      // One way (FR-008): from this position on, the run is supported practice; the draft stays.
      const run = onScreen(state, action.runId, action.position);
      if (!run || run.switchAt !== null) return state;
      return updateScreen(updateRun(state, run.id, (r) => ({ ...r, switchAt: action.position })), run.id, (s) => ({ ...s, notice: null }));
    }
    case "checkPanels": {
      const run = onScreen(state, action.runId, action.position);
      if (!run) return state;
      return updateRun(state, run.id, (r) => ({ ...r, resume: { ...(r.resume ?? emptyResume()), ...action.panels } }));
    }
    case "checkResult": {
      const run = onScreen(state, action.runId, action.position);
      if (!run || partOf(run, action.position) !== "supported") return updateScreen(state, action.runId, (s) => ({ ...s, checking: false }));
      const next = updateRun(state, run.id, (r) => ({ ...r, deliveries: withDelivery(r, action.position, (d) => recordEvent(d, action.event, action.index)), resume: { ...(r.resume ?? emptyResume()), result: action.result } }));
      return updateScreen(next, run.id, (s) => ({ ...s, checking: false, notice: null }));
    }
    case "checkStep": {
      // Practice's rule through the same helper: a step is shown, and recorded, only while the view presents it.
      const run = onScreen(state, action.runId, action.position);
      const screen = state.check;
      if (!run || !screen || screen.runId !== run.id || partOf(run, action.position) !== "supported") return state;
      const resume = run.resume ?? emptyResume();
      const stepScreen: StepScreen = { ...resume, helpSteps: screen.helpSteps, explanationSteps: screen.explanationSteps };
      const shown = presentStep(stepScreen, run.deliveries[action.position - 1]!, screen.presenting, action.kind, action.step);
      if (!shown) return state;
      const s = shown.screen;
      const next = updateRun(state, run.id, (r) => ({ ...r, deliveries: withDelivery(r, action.position, () => shown.delivery), resume: { ...resume, helpStep: s.helpStep, explanationStep: s.explanationStep } }));
      return { ...next, check: { ...screen, helpSteps: s.helpSteps, explanationSteps: s.explanationSteps } };
    }
    case "checkLoadError":
      return updateScreen(state, action.runId, (s) => ({ ...s, loadError: action.error }));
    case "checkReload":
      return updateRun(state, action.run.id, () => action.run);
    case "checkDraft":
      return updateRun(state, action.runId, (r) => ({ ...r, resume: { ...(r.resume ?? emptyResume()), draft: action.draft } }));
    case "checkSaving":
      return updateScreen(state, action.runId, (s) => ({ ...s, checking: action.checking }));
    case "checkNotice":
      return updateScreen(state, action.runId, (s) => ({ ...s, notice: action.notice }));
    case "checkEvent": {
      const run = state.checkRuns.find((r) => r.id === action.runId);
      const target = run?.deliveries[action.position - 1];
      // Only the question on screen: an action that raced a move on (a second press before the render) changes nothing.
      if (!run || !target || !isUnfinished(run) || run.position !== action.position) return state;
      const event = action.event;
      const deliveries = event ? withDelivery(run, action.position, (d) => recordEvent(d, event, action.index)) : run.deliveries;
      if (!action.advance) return updateRun(state, run.id, (r) => ({ ...r, deliveries }));
      const last = action.position >= run.questions.length;
      const moved: CheckRun = last ? { ...run, deliveries, resume: null, finishedAt: action.at } : { ...run, deliveries, position: action.position + 1, resume: null };
      const next = updateRun(state, run.id, () => moved);
      return updateScreen(next, run.id, (s) => ({ ...s, instance: null, helpSteps: [], explanationSteps: [], checking: false, notice: null, loadError: false }));
    }
    default:
      return state;
  }
}

/** Changes the delivery with this ID, in practice's deliveries or in a check run's (a lesson detour from a check, R10). */
function updateDelivery(state: State, deliveryId: string | null | undefined, fn: (d: Delivery) => Delivery): State {
  if (!deliveryId) return state;
  if (!state.deliveries.some((d) => d.id === deliveryId) && state.checkRuns.some((r) => r.deliveries.some((d) => d.id === deliveryId))) {
    return { ...state, checkRuns: state.checkRuns.map((r) => (r.deliveries.some((d) => d.id === deliveryId) ? { ...r, deliveries: r.deliveries.map((d) => (d.id === deliveryId ? fn(d) : d)) } : r)) };
  }
  return { ...state, deliveries: state.deliveries.map((d) => (d.id === deliveryId ? fn(d) : d)) };
}

const updateCurrent = (state: State, fn: (d: Delivery) => Delivery): State => updateDelivery(state, state.currentDeliveryId, fn);

const isCurrent = (state: State, deliveryId: string) => state.currentDeliveryId === deliveryId;

/** Notices about the question they came with; the next question clears them. */
const questionNotices = new Set(["practice.poolExhausted", "practice.resumed"]);

/** A question's help and explanation panels as shown: practice's screen, and a supported check question's (specs/006). */
export interface StepScreen {
  helpOpen: boolean;
  helpSteps: StepDto[];
  helpStep: number;
  explanationOpen: boolean;
  explanationSteps: StepDto[];
  explanationStep: number;
}

/**
 * "A step is recorded only when it is shown" (spec 002): the step is shown, and recorded on the question's delivery,
 * only while the view presents the question with that panel open. Returns the new screen and delivery together, or
 * null when the step is not shown, so nothing is recorded either.
 */
export function presentStep<S extends StepScreen>(screen: S, delivery: Delivery, presenting: boolean, kind: StepKind, step: StepDto): { screen: S; delivery: Delivery } | null {
  if (!presenting) return null;
  if (kind === "help") {
    if (!screen.helpOpen) return null;
    const events: Event[] = [{ type: "support", kind: "help-step", step: step.index, reveals: step.reveals }];
    if (step.reveals && step.representation === "groups") events.push({ type: "support", kind: "counting-complete" });
    return { screen: { ...screen, helpSteps: [...screen.helpSteps.slice(0, step.index), step], helpStep: step.index }, delivery: events.reduce((d, event) => recordEvent(d, event), delivery) };
  }
  if (!screen.explanationOpen) return null;
  return {
    screen: { ...screen, explanationSteps: [...screen.explanationSteps.slice(0, step.index), step], explanationStep: step.index },
    delivery: recordEvent(delivery, { type: "support", kind: "explanation-step", step: step.index, reveals: step.reveals }),
  };
}

/** Practice's step cases: the step belongs to the current question, and is shown and recorded through `presentStep`. */
function practiceStep(state: State, deliveryId: string, kind: StepKind, step: StepDto): State {
  // Not presented (the learner moved on, closed the panel, or left the view): nothing shown, nothing recorded.
  const delivery = isCurrent(state, deliveryId) ? state.deliveries.find((d) => d.id === deliveryId) : undefined;
  const shown = delivery ? presentStep(state, delivery, state.presenting, kind, step) : null;
  if (!shown) return state;
  return { ...shown.screen, deliveries: state.deliveries.map((d) => (d.id === deliveryId ? shown.delivery : d)) };
}

/**
 * An answer given before the learner left its question or finished the session, whose result came after (specs/007 R11):
 * the question is then not left unanswered, and the finished session counts the answer, as the service's record does.
 */
function answered(state: State, { deliveryId, event, index }: Extract<Action, { type: "result" }>): State {
  const delivery = state.deliveries.find((d) => d.id === deliveryId);
  if (index === undefined || !delivery) return state;
  const last = state.session.last;
  const questions = last?.questions.flatMap((q) => {
    if (q.id !== deliveryId || q.events === undefined || q.events <= index) return [q];
    const outcome = outcomeAt(delivery, q.events + 1);
    return outcome === "none" ? [] : [{ ...q, outcome, events: q.events + 1 }];
  });
  return {
    ...state,
    session: last && questions ? { ...state.session, last: { ...last, questions } } : state.session,
    resumable: event.type === "submission" && state.resumable?.deliveryId === deliveryId ? null : state.resumable,
  };
}

export function reducer(state: State, action: Action): State {
  switch (action.type) {
    case "hydrate":
      return { ...state, ...action.state, lessonViews: action.state.lessonViews ?? [], session: sessionOf(action.state), checkRuns: action.state.checkRuns ?? [], kept: action.kept };
    case "language":
      return { ...state, language: action.language };
    case "mode":
      return state.mode === "profile" ? state : { ...state, mode: action.mode };
    case "emailOffered":
      return { ...state, emailOffered: action.emailOffered };
    case "signedIn":
      return { ...state, ...initialPersisted, ...(action.record ?? {}), language: state.language, ...freshAccount, mode: "profile", learnerId: action.learnerId, recordFailed: action.record === null, guestWork: action.guestWork, created: action.created || (state.learnerId === action.learnerId && state.created), leftOut: state.learnerId === action.learnerId ? state.leftOut : 0, deletion: state.learnerId === action.learnerId ? state.deletion : null };
    case "createdSeen":
      return { ...state, created: false };
    case "guestWorkSeen":
      return { ...state, guestWork: null };
    case "leftOut":
      return { ...state, leftOut: action.leftOut };
    case "signOut":
      return { ...state, signOut: action.signOut, everywhere: action.signOut === "working" ? action.everywhere : state.everywhere, unsaved: action.signOut === "unsaved" ? action.unsaved : 0 };
    case "signedOut":
      return {
        ...state,
        ...initialPersisted,
        ...(action.guest ?? {}),
        language: state.language,
        session: action.guest ? sessionOf(action.guest) : initialPersisted.session,
        checkRuns: action.guest?.checkRuns ?? [],
        lessonViews: action.guest?.lessonViews ?? [],
        ...freshAccount,
        kept: action.kept,
        mode: "guest",
        endedAt: action.endedAt ?? null,
        unsure: action.unsure ?? null,
      };
    case "deletion":
      return { ...state, deletion: action.deletion };
    case "endedSeen":
      return { ...state, endedAt: null };
    case "cover":
      return state.mode === "profile" ? { ...state, cover: action.cover } : state;
    case "saving":
      return state.saving === action.saving ? state : { ...state, saving: action.saving };
    case "kept":
      return { ...state, kept: action.kept };
    case "ladder":
      return { ...state, skillId: action.skillId, ladder: { entries: action.entries, current: action.current, pending: state.ladder.pending } };
    case "question": {
      // The applied challenge change, the clearing of the pending choice, and an explicit selection's ladder
      // position commit together with the question that was actually loaded; a failed load changes none of them.
      const applied = action.applied;
      const withApplied = applied
        ? updateCurrent(state, (d) => recordEvent(d, { type: "challenge-request", request: applied.request, outcome: "applied" }))
        : state;
      const previousClosed = updateCurrent(withApplied, (d) => (hasSubmission(d) ? d : recordEvent(d, { type: "skipped" })));
      const deliveries = previousClosed.deliveries.some((d) => d.id === action.delivery.id)
        ? previousClosed.deliveries
        : [...previousClosed.deliveries, action.delivery];
      const resumed = action.resumedFrom;
      // Delivered, resumed, or repeated: the question is worked in the current session (specs/005 FR-014).
      const current = previousClosed.session.current.includes(action.delivery.id) ? previousClosed.session.current : [...previousClosed.session.current, action.delivery.id];
      return {
        ...previousClosed,
        deliveries,
        session: { ...previousClosed.session, current },
        currentDeliveryId: action.delivery.id,
        instance: action.instance,
        draft: resumed?.draft ?? "",
        helpOpen: resumed?.helpOpen ?? false,
        // A resumed question shows the steps the learner had reached; they were recorded when first shown.
        helpSteps: action.restored?.help ?? [],
        helpStep: (action.restored?.help.length ?? 0) - 1,
        explanationOpen: resumed?.explanationOpen ?? false,
        explanationSteps: action.restored?.explanation ?? [],
        explanationStep: (action.restored?.explanation.length ?? 0) - 1,
        result: null,
        resumable: null,
        loadError: false,
        checking: false,
        ladder: {
          ...state.ladder,
          current: { definition: action.instance.identity.definitionId, version: action.instance.identity.version },
          pending: applied || action.clearPending ? null : state.ladder.pending,
        },
      };
    }
    case "draft":
      return { ...state, draft: action.draft };
    case "checking":
      return isCurrent(state, action.deliveryId) ? { ...state, checking: action.checking } : state;
    case "result": {
      const recorded = answered(updateDelivery(state, action.deliveryId, (d) => recordEvent(d, action.event, action.index)), action);
      if (!isCurrent(state, action.deliveryId)) return recorded; // a late answer to an earlier question
      return { ...recorded, result: action.result, checking: false, notice: null };
    }
    case "event":
      return updateDelivery(state, action.deliveryId ?? state.currentDeliveryId, (d) => recordEvent(d, action.event));
    case "help":
      return { ...state, helpOpen: action.open };
    case "helpStep":
      return practiceStep(state, action.deliveryId, "help", action.step);
    case "explanation":
      return { ...state, explanationOpen: action.open };
    case "explanationStep":
      return practiceStep(state, action.deliveryId, "explanation", action.step);
    case "pending":
      return { ...state, ladder: { ...state.ladder, pending: action.pending } };
    case "notice":
      return { ...state, notice: action.notice };
    case "loadError":
      return { ...state, loadError: action.failed };
    case "present":
      return state.presenting ? state : { ...state, presenting: true };
    case "instanceLessons":
      return isCurrent(state, action.deliveryId) && state.instance ? { ...state, instance: { ...state.instance, lessons: action.lessons } } : state;
    case "end": {
      if (!state.currentDeliveryId || !state.instance) return { ...state, presenting: false };
      const current = state.deliveries.find((d) => d.id === state.currentDeliveryId);
      const unanswered = current ? !hasSubmission(current) : false;
      const resumable: Resumable | null = unanswered
        ? { deliveryId: state.currentDeliveryId, draft: state.draft, helpOpen: state.helpOpen, helpStep: state.helpStep, explanationOpen: state.explanationOpen, explanationStep: state.explanationStep }
        : null;
      return { ...updateCurrent(state, (d) => recordEvent(d, { type: "ended" })), resumable, presenting: false };
    }
    case "finish": {
      // "Finish practice" (specs/005 contracts/session.md): close the question as leaving practice does (an
      // unanswered one stays resumable), snapshot the session's questions as they are now, release the question,
      // and start the next session. Repeats are judged against the whole record, not the session alone.
      const ended = reducer(state, { type: "end" });
      const resumableId = ended.resumable?.deliveryId ?? null;
      const ordered = repeats(ended.deliveries);
      const questions = ended.session.current.flatMap((id) => {
        const d = ended.deliveries.find((x) => x.id === id);
        const outcome = d ? derive(d, { resumable: id === resumableId }).outcome : "none";
        return d && outcome !== "none" ? [{ id, outcome, repeat: repeatKind(d, ordered), ...(state.mode === "profile" ? { events: d.events.length } : {}) }] : [];
      });
      return {
        ...ended,
        instance: null,
        currentDeliveryId: null,
        draft: "",
        helpOpen: false,
        helpSteps: [],
        helpStep: -1,
        explanationOpen: false,
        explanationSteps: [],
        explanationStep: -1,
        result: null,
        checking: false,
        session: { current: [], last: { finishedAt: action.at, questions } },
      };
    }
    case "lessonViewed":
      return { ...state, lessonViews: [...state.lessonViews, action.view] };
    case "clear":
      return { ...state, ...initialPersisted, language: state.language, check: null };
    case "checkStart":
    case "checkOpen":
    case "checkLeave":
    case "checkInstance":
    case "checkLoadError":
    case "checkReload":
    case "checkDraft":
    case "checkSaving":
    case "checkNotice":
    case "checkEvent":
    case "checkSwitch":
    case "checkPanels":
    case "checkResult":
    case "checkStep":
      return checkReducer(state, action);
    default:
      return state;
  }
}

export interface StoreApi {
  state: State;
  setLanguage(language: Lang): void;
  /** `originLessonId`: the lesson whose practice entry was chosen; it carries over through the practice run. */
  startPractice(skillId: string, preferred?: DefinitionRef, originLessonId?: string): Promise<void>;
  nextQuestion(request: "another" | "same"): Promise<void>;
  setDraft(draft: string): void;
  submit(): Promise<void>;
  toggleHelp(): Promise<void>;
  nextHelpStep(): Promise<void>;
  toggleExplanation(): Promise<void>;
  nextExplanationStep(): Promise<void>;
  requestChallenge(request: "easier" | "harder"): void;
  /** Records the lesson visit on the delivery it began with, once the lesson content is shown (specs/003). */
  lessonShown(visit: { deliveryId: string | null; detour: boolean; discloses: boolean; fromQuestion: boolean }): void;
  /** Records that a lesson's content was shown in a visit; the page calls it once per visit (specs/004). */
  lessonViewed(lessonId: string, language: Lang): void;
  /** "Show visual help instead": help opens through toggleHelp() when the practice view next presents this question. */
  showHelpInstead(): void;
  /** Re-resolves the current question when it was stored before instances carried their lessons; false on failure. */
  ensureInstanceLessons(): Promise<boolean>;
  /**
   * "Repeat this question" (specs/005 contracts/repeat.md): the delivery's identity again, as a new question with a
   * fresh state, moving practice to its skill when needed. Resolves to that skill, or null when it could not be
   * loaded or `signal` abandoned it.
   */
  repeatQuestion(deliveryId: string, signal?: AbortSignal): Promise<string | null>;
  endSession(): void;
  /** "Finish practice" (specs/005 contracts/session.md): ends the session and keeps its summary in `session.last`. */
  finishPractice(): void;
  clearRecord(): void;
  /** Signs in (specs/007 US2). Resolves to null, or to the error code the page shows. */
  signIn(learnerId: string, password: string, keep: boolean): Promise<string | null>;
  /** Step 1 of setup (specs/007 US1): the ID the learner will get, or the error code the page shows. Nothing is stored. */
  startSetup(): Promise<SetupOfferDto | string>;
  /** Accepts the password, and gives the recovery codes; or the error code, with a new offer when the ID was taken. */
  choosePassword(offer: string, password: string): Promise<SetupAcceptedDto | { code: string; offer?: SetupOfferDto }>;
  /**
   * Makes the profile and signs in to it, with the browser's guest work unless `withWork` is false. The work is removed
   * from the browser only once the service has it. Resolves to null, or to the error code the page shows.
   */
  createProfile(setup: { setupToken: string; learnerId: string; keep: boolean; withWork: boolean }): Promise<string | null>;
  /** Loads the signed-in learner's record again, after it failed. */
  retryRecord(): Promise<void>;
  /** Asks the service again whose session this is, after it did not answer. */
  uncover(): Promise<void>;
  /**
   * "Add it to the profile": imports the browser's guest work, removes it from the browser once the service has confirmed
   * it, and loads the record again. Resolves to null, or to why nothing was added; the guest work is then still there.
   */
  addGuestWork(): Promise<"too-large" | "failed" | null>;
  /** "Don't add it": removes the guest work from the browser. */
  discardGuestWork(): void;
  /** Leaves the guest work in the browser, to be asked about after the next sign-in or reload. */
  postponeGuestWork(): void;
  /** How much was left out has been read. */
  dismissLeftOut(): void;
  /** "Some of your work could not be saved" has been read. */
  dismissSaving(): void;
  /**
   * Signs out: waits for work to be saved, ends the session, forgets the profile's record, and gives the browser's guest
   * record back. False, and still signed in, when work is not saved after 5 seconds, unless `anyway`, or when the service
   * has not confirmed it. `everywhere` ends the profile's sessions on every device (FR-011).
   */
  signOut(anyway?: boolean, everywhere?: boolean): Promise<boolean>;
  /** Sets a new password with a recovery code (specs/007 US3). Resolves to null, or to the error code the page shows. */
  resetByCode(learnerId: string, recoveryCode: string, newPassword: string): Promise<string | null>;
  /** As `resetByCode`, with a code sent by email. */
  resetByEmail(learnerId: string, emailCode: string, newPassword: string): Promise<string | null>;
  /** Asks for a reset code by email. Null says that the service has the request, never that a code was sent (FR-014). */
  sendResetCode(learnerId: string): Promise<string | null>;
  /** Asks for the IDs that belong to an address, by email. Null says no more than for `sendResetCode` (FR-015). */
  sendForgottenIds(address: string): Promise<string | null>;
  /** The recovery address and the signed-in devices, or null when they could not be loaded. */
  loadSettings(): Promise<ProfileSettingsDto | null>;
  /** Resolves to "changed", to the error code the page shows, or to null when the learner was signed out meanwhile. */
  changePassword(currentPassword: string, newPassword: string): Promise<string | null>;
  /** The new codes, which only the page holds; or as `changePassword`. */
  newRecoveryCodes(password: string): Promise<readonly string[] | string | null>;
  /** Sends a code to a new recovery address; as `changePassword`, as are the three below. */
  requestEmail(address: string): Promise<string | null>;
  verifyEmail(code: string): Promise<string | null>;
  cancelPendingEmail(): Promise<string | null>;
  removeEmail(): Promise<string | null>;
  /** The learner's whole record as a file; or as `changePassword`, with "unsaved" when some work is not in it yet. */
  exportWork(): Promise<WorkExport | string | null>;
  /**
   * Asks for the profile to be deleted (FR-031). Once the service has confirmed it, the learner is signed out, at the
   * lessons, and told how to cancel it. Resolves to null then, or to the error code the page shows.
   */
  deleteProfile(password: string): Promise<string | null>;
  /** What was said about the deletion has been read. */
  dismissDeletion(): void;
  dismissNotice(): void;
  /**
   * "Start the check" (specs/006 contracts/check-run.md): the check's newest version, ending an unfinished run of the
   * same skill. Resolves to the new run's ID, or null when the check cannot be loaded. A start still under way when
   * `signal` aborts (the start screen is left) or the record is cleared creates nothing and resolves to null.
   */
  startCheck(checkId: string, signal?: AbortSignal): Promise<string | null>;
  /** The run page is mounted: presents the run and, while it is unfinished, loads the question at its position. */
  openRun(runId: string): Promise<void>;
  /** Fetches the current question again after a failed load. */
  retryCheckQuestion(): Promise<void>;
  setCheckDraft(draft: string): void;
  /** "Save answer" in the independent part: validates, records the only submission, and moves on, showing no result. */
  saveCheckAnswer(): Promise<void>;
  /** "Skip": records `skipped` and moves on. */
  skipCheckQuestion(): Promise<void>;
  /** The run page unmounts; the run keeps its `resume`. */
  leaveCheck(): void;
  /** "Switch to supported practice": `switchAt` becomes the current position, for good; the draft stays. */
  switchToSupported(): void;
  /** "Check answer" on a supported question: practice's submit, with feedback and retries. */
  submitCheckAnswer(): Promise<void>;
  /** Opens or closes a supported question's help or explanation; opening records it, as in practice. */
  toggleCheckPanel(kind: StepKind): void;
  /** Fetches the next help or explanation step; it is recorded only when shown. */
  nextCheckStep(kind: StepKind): Promise<void>;
  /** "Next question", or "See summary" on the last one: only after a submission. */
  nextCheckQuestion(): Promise<void>;
  /** "Show visual help instead" from a lesson's notice: help opens when the run page next shows that question. */
  showCheckHelpInstead(runId: string): void;
}

const StoreContext = createContext<StoreApi | null>(null);

export interface StoreProviderProps {
  children: ReactNode;
  api?: PracticeApi;
  storage?: Storage<PersistedState>;
}

/** Every tab of the app signs out together (specs/007 contracts/app.md "Modes"). */
export const SESSION_CHANNEL = "mathkx-session";
const SIGNED_OUT = "signed-out";
/** The browser's guest work was added to a profile or removed, so no tab may go on showing it, or save it again. */
const GUEST_WORK_GONE = "guest-work-gone";
/** How long signing out waits for work to be saved. */
const SIGN_OUT_WAIT_MS = 5000;
/** The run has moved on elsewhere, so what this tab shows of it is out of date. */
const MOVED_ON = new Set(["not-current", "run-over", "unknown-run"]);
/** Where the run is, as far as another tab or device has taken it. */
const placeOf = (run: CheckRun) => JSON.stringify([run.position, isUnfinished(run), run.deliveries.map((d) => d.id)]);

/** The signed-in learner's way to the service. After the session ends, it keeps what was not sent until they are back. */
interface Account {
  learnerId: string;
  queue: WriteQueue;
  /** Null until the record is loaded. */
  saver: ResumeSaver | null;
  /** Whether guest work in the browser is asked about, also when the record is loaded again. */
  ask: boolean;
}

/** The service said no to the confirmation of a setup, so no profile was made. */
const SETUP_REFUSALS = new Set(["setup-expired", "import-too-large", "invalid-write", "csrf"]);

/** The service said no to the deletion of a profile, so it is not asked for. */
const DELETION_REFUSALS = new Set(["no-match", "too-many-tries", "csrf"]);

const codeOf = (error: unknown): string => (error instanceof ApiError ? error.code : "unreachable");

/** Null when the service took the request, or the error code the page shows. */
const failureOf = (call: Promise<void>): Promise<string | null> =>
  call.then(
    () => null,
    (error: unknown) => (error instanceof ApiError ? error.code : "unreachable"),
  );

const persistedOf = (s: State): PersistedState => {
  const { mode: _mode, emailOffered: _emailOffered, learnerId: _learnerId, signOut: _signOut, everywhere: _everywhere, unsaved: _unsaved, recordFailed: _recordFailed, cover: _cover, saving: _saving, endedAt: _endedAt, unsure: _unsure, deletion: _deletion, guestWork: _guestWork, created: _created, leftOut: _leftOut, kept: _kept, checking: _checking, notice: _notice, loadError: _loadError, presenting: _presenting, check: _check, ...persisted } = s;
  return persisted;
};

export function StoreProvider({ children, api = practiceApi, storage }: StoreProviderProps) {
  const store = useMemo(() => storage ?? createStorage<PersistedState>(), [storage]);
  const [state, setState] = useState((): State => {
    const loaded = store.load();
    const value = loaded.value ?? {};
    return {
      ...emptyState,
      ...value,
      language: initialLanguage(loaded.value?.language),
      session: loaded.value ? sessionOf(loaded.value) : initialPersisted.session,
      checkRuns: loaded.value?.checkRuns ?? [],
      kept: loaded.kept,
    };
  });
  const checkToken = useRef(0); // the check's own load token: a check load never supersedes practice's, or the reverse
  const checkStarts = useRef(0); // a check start still under way belongs to the record it began in
  const latest = useRef(state); // the state after the last action, also before React has rendered it
  const account = useRef<Account | null>(null);
  const accountToken = useRef(0); // a record still on its way belongs to the sign-in that asked for it
  const deletionTry = useRef<{ of: Account; lost: boolean } | null>(null); // a request to delete the profile: under way, or its answer was lost
  const importTry = useRef<{ writeId: string; sent: string } | null>(null); // an import that may have been stored, though its answer was lost
  const pendingAnswers = useRef(new Set<string>()); // deliveries whose answer the service has not judged yet
  const dispatch = useCallback((action: Action) => {
    const before = latest.current;
    const after = reducer(before, action);
    if (after === before) return;
    latest.current = after;
    setState(after);
    const current = account.current;
    if (!current?.saver || before.mode !== "profile" || after.mode !== "profile") return;
    const writes = writesFor(action, before, after);
    if (writes.length > 0) current.queue.add(writes);
    current.saver.changed(after, action); // after the writes it depends on
  }, []);
  const { path, search, navigate } = useRouter();
  const address = path + search;
  const router = useRef({ address, navigate });
  router.current = { address, navigate };
  const loadToken = useRef(0); // only the most recent instance request may become the current question
  const practiceRun = useRef(0); // a practice start still under way belongs to the run it began in
  const pendingHelpOpen = useRef<string | null>(null); // "Show visual help instead", for this delivery
  const pendingCheckHelp = useRef<{ runId: string; position: number } | null>(null); // the same, for a supported check question
  /** A question or check still on its way belongs to the record it was asked for in. */
  const forgetLoads = useCallback(() => {
    loadToken.current++;
    practiceRun.current++;
    checkToken.current++;
    checkStarts.current++;
  }, []);

  // In the same step as the screen changes, so that nothing is shown that a page closed at once would lose.
  useLayoutEffect(() => {
    // Only a guest's record goes to browser storage (FR-010), and none before the session says whose this is.
    if (state.mode === "profile" || state.mode === "pending") return;
    const kept = store.save(persistedOf(state));
    if (kept !== state.kept) dispatch({ type: "kept", kept });
  }, [state, store, dispatch]);

  useEffect(() => saveLanguage(state.language), [state.language]);

  /**
   * The profile's record leaves this tab, and the browser's guest record is back. With `endedAt`, the service ended the
   * session: what was not sent stays in the queue, for the same learner only.
   */
  const forgetAccount = useCallback(
    (endedAt?: string, unsure: State["unsure"] = null) => {
      forgetLoads();
      accountToken.current++;
      pendingAnswers.current = new Set();
      account.current?.saver?.stop();
      if (endedAt === undefined) {
        account.current?.queue.close();
        account.current = null;
      }
      const guest = store.load();
      dispatch({ type: "signedOut", guest: guest.value, kept: guest.kept, ...(endedAt === undefined ? {} : { endedAt, unsure }) });
    },
    [dispatch, forgetLoads, store],
  );

  /** The service says nobody is signed in: the learner is told, and what was not sent waits for them (R11). */
  const sessionEnded = useCallback((unsure: State["unsure"] = deletionTry.current?.lost && deletionTry.current.of === account.current ? "deletion" : null) => {
    account.current?.queue.pause();
    account.current?.saver?.flush(); // a draft still waiting for its pause waits with the rest
    forgetAccount(latest.current.endedAt ?? router.current.address, unsure); // signing in again may fail the same way
  }, [forgetAccount]);

  // Set below; the queue outlives a render, and reaches the newest one through it.
  const onRefused = useRef<(refusal: Refusal) => void>(() => undefined);

  const newQueue = useCallback(
    (learnerId: string): WriteQueue =>
      createQueue({
        sendWrites: (writes) => api.sendWrites(learnerId, writes),
        onRetrying: (retrying) => {
          if (retrying) dispatch({ type: "saving", saving: "retrying" });
          else if (latest.current.saving === "retrying") dispatch({ type: "saving", saving: null });
        },
        onRefused: (refusal) => onRefused.current(refusal),
        onSignedOut: () => {
          if (account.current?.learnerId === learnerId && latest.current.mode === "profile") sessionEnded();
        },
        renewToken: async () => (await api.getSession()).learnerId === learnerId,
      }),
    [api, dispatch, sessionEnded],
  );

  /** Signed in as this learner: their record is loaded, after anything a session that ended had left unsent. */
  const openProfile = useCallback(
    async (learnerId: string, { created = false, ask = true }: { created?: boolean; ask?: boolean } = {}) => {
      forgetLoads();
      const token = ++accountToken.current;
      const held = account.current?.learnerId === learnerId ? account.current : null;
      if (!held) account.current?.queue.close();
      account.current?.saver?.stop();
      const opened: Account = { learnerId, queue: held?.queue ?? newQueue(learnerId), saver: null, ask };
      account.current = opened;
      try {
        if (held) {
          held.queue.resume();
          const unsent = await held.queue.drain(SIGN_OUT_WAIT_MS);
          if (token !== accountToken.current) return;
          // A record without the work still on its way would show an older draft, and the work would be missing from it:
          // "could not be fetched", and trying again waits for the rest.
          if (unsent > 0) throw (await api.getSession()).learnerId === learnerId ? new Error("unsent work") : new ApiError(401, "signed-out", "Signed out.");
        }
        const loaded = await loadRecord(api, learnerId, latest.current.language);
        if (token !== accountToken.current) return;
        opened.saver = createSaver(api, opened.queue, loaded);
        dispatch({ type: "signedIn", learnerId, record: loaded.state, guestWork: ask ? workOf(store.load().value) : null, created });
      } catch (error) {
        if (token !== accountToken.current) return;
        if (error instanceof ApiError && error.status === 401) sessionEnded();
        else dispatch({ type: "signedIn", learnerId, record: null, guestWork: null, created });
      }
    },
    [api, dispatch, forgetLoads, newQueue, sessionEnded, store],
  );

  // The mode, from the service (contracts/app.md "Modes"). Unreachable, the app is the guest app it was.
  useEffect(() => {
    let current = true;
    api.getSession().then(
      (session) => {
        if (!current) return;
        dispatch({ type: "emailOffered", emailOffered: session.emailOffered === true });
        if (session.profiles === "unavailable") dispatch({ type: "mode", mode: "unavailable" });
        else if (session.signedIn && session.learnerId) void openProfile(session.learnerId);
        else dispatch({ type: "mode", mode: "guest" });
      },
      () => current && dispatch({ type: "mode", mode: "unavailable" }),
    );
    return () => {
      current = false;
      accountToken.current++;
      account.current?.saver?.stop();
      account.current?.queue.close();
      account.current = null;
    };
  }, [api, dispatch, openProfile]);

  // Once the learner has gone on elsewhere, "You were signed out." has been read.
  useEffect(() => {
    if (state.endedAt !== null && address !== state.endedAt && path !== "/sign-in" && path !== "/sign-in/recover") dispatch({ type: "endedSeen" });
  }, [state.endedAt, address, path, dispatch]);

  // Once the learner has left setup, its address is a guest's again.
  useEffect(() => {
    if (state.created && matchRoute(path).name !== "setup") dispatch({ type: "createdSeen" });
  }, [state.created, path, dispatch]);

  const settleSession = useRef<() => Promise<void>>(() => Promise.resolve()); // `uncover`, set below
  const channel = useRef<BroadcastChannel | null>(null);
  useEffect(() => {
    if (typeof BroadcastChannel === "undefined") return;
    const opened = new BroadcastChannel(SESSION_CHANNEL);
    channel.current = opened;
    opened.onmessage = (message: MessageEvent<unknown>) => {
      if (message.data === GUEST_WORK_GONE) {
        const { mode, guestWork, endedAt } = latest.current;
        if (mode === "profile") {
          // Asked here too, and answered there. A hidden tab asks whose session it is when it is next seen.
          if (guestWork && document.visibilityState !== "hidden") void settleSession.current();
          return;
        }
        // What this tab had of the guest work goes too, or its next save would bring it back.
        forgetAccount(endedAt ?? undefined);
        if (mode === "pending") dispatch({ type: "mode", mode });
        else router.current.navigate("/");
        void api.getSession().then(
          (session) => {
            if (latest.current.mode === "profile") return;
            dispatch({ type: "emailOffered", emailOffered: session.emailOffered === true });
            if (session.profiles === "available" && session.signedIn && session.learnerId) void openProfile(session.learnerId);
            else dispatch({ type: "mode", mode: session.profiles === "available" ? "guest" : "unavailable" });
          },
          () => mode !== "guest" && dispatch({ type: "mode", mode: "unavailable" }),
        );
        return;
      }
      if (message.data !== SIGNED_OUT || account.current === null) return;
      forgetAccount();
      router.current.navigate("/");
      void api.getSession().catch(() => undefined); // this tab's anti-forgery token belonged to the session that ended
    };
    return () => {
      channel.current = null;
      opened.close();
    };
  }, [api, dispatch, forgetAccount, openProfile]);

  /** Only the newest question of whose session it is may show the record: the answer to an older one may be out of date. */
  const coverCheck = useRef(0);
  /** Shows the record again only to the learner whose it is (contracts/app.md "Modes"). */
  const uncover = useCallback(async () => {
    const check = ++coverCheck.current;
    const opened = account.current;
    if (!opened || latest.current.mode !== "profile" || latest.current.signOut !== null) return;
    dispatch({ type: "cover", cover: "checking" });
    let session;
    try {
      session = await api.getSession();
    } catch {
      if (check === coverCheck.current && account.current === opened) dispatch({ type: "cover", cover: "failed" });
      return;
    }
    if (check !== coverCheck.current || account.current !== opened || latest.current.mode !== "profile") return;
    if (session.signedIn && session.learnerId === opened.learnerId) {
      dispatch({ type: "cover", cover: null });
      // Asked about in another tab too, and answered there: the record has the work now, or the browser no longer does.
      if (latest.current.guestWork && !workOf(store.load().value)) await openProfile(opened.learnerId);
      return;
    }
    if (!session.signedIn && deletionTry.current?.of === opened) {
      sessionEnded("deletion"); // that may be what ended it
      return;
    }
    if (!session.signedIn && opened.queue.size() > 0) {
      sessionEnded(); // work that is not saved is never dropped without a word
      return;
    }
    forgetAccount();
    router.current.navigate("/");
    if (session.signedIn && session.learnerId) await openProfile(session.learnerId);
  }, [api, dispatch, forgetAccount, openProfile, sessionEnded, store]);
  settleSession.current = uncover;

  /**
   * A call about the account, for the learner signed in now. A refused anti-forgery token means that nothing was done, and
   * that another tab changed the session: if it is still theirs, the call is made once more with the new token.
   */
  const accountCall = useCallback(
    async <T,>(call: (learnerId: string) => Promise<T>): Promise<{ value: T } | { code: string } | null> => {
      const opened = account.current;
      if (!opened) return null;
      for (let again = false; ; again = true) {
        try {
          const value = await call(opened.learnerId);
          return account.current === opened ? { value } : null;
        } catch (error) {
          if (account.current !== opened) return null;
          if (!(error instanceof ApiError)) return { code: "unreachable" };
          if (error.status === 401) {
            sessionEnded();
            return null;
          }
          if (error.code !== "csrf" || again) return { code: error.code };
          await uncover();
          if (account.current !== opened) return null;
        }
      }
    },
    [sessionEnded, uncover],
  );
  /** An account call that only changes something: "changed", the error code the page shows, or null when signed out meanwhile. */
  const accountChange = useCallback(
    async (call: (learnerId: string) => Promise<void>): Promise<string | null> => {
      const answer = await accountCall(call);
      return answer === null ? null : "code" in answer ? answer.code : "changed";
    },
    [accountCall],
  );

  useEffect(() => {
    const save = () => {
      account.current?.saver?.flush();
      account.current?.queue.leave();
    };
    const onVisibility = () => {
      if (document.visibilityState === "hidden") {
        save();
        coverCheck.current++;
        dispatch({ type: "cover", cover: "checking" }); // already hidden when the tab is next seen
      } else void uncover();
    };
    const onPageShow = (event: PageTransitionEvent) => {
      if (event.persisted) void uncover();
    };
    document.addEventListener("visibilitychange", onVisibility);
    window.addEventListener("pagehide", save);
    window.addEventListener("pageshow", onPageShow);
    return () => {
      document.removeEventListener("visibilitychange", onVisibility);
      window.removeEventListener("pagehide", save);
      window.removeEventListener("pageshow", onPageShow);
    };
  }, [dispatch, uncover]);

  /**
   * Has an answer judged, and in a profile recorded by the same request, after everything queued before it (R10). `index`
   * is then its place among the delivery's events. A guest's answer is judged only, and the store records it.
   */
  const judge = useCallback(
    async (delivery: Delivery, originalText: string, submissionId: string): Promise<{ result: ValidationResponse; index: number | undefined }> => {
      const opened = latest.current.mode === "profile" ? account.current : null;
      if (!opened) return { result: await api.validate(identityOf(delivery), originalText, submissionId, answerKindOf(formOf(delivery.instance))), index: undefined };
      const pending = pendingAnswers.current;
      pending.add(delivery.id);
      try {
        const result = await opened.queue.submit(delivery.id, () => api.submitAnswer(opened.learnerId, delivery.id, submissionId, originalText));
        return { result: { ...result, submissionId }, index: delivery.events.length };
      } finally {
        pending.delete(delivery.id);
      }
    },
    [api],
  );

  const toDelivery = useCallback((instance: InstanceDto, originLessonId?: string, repeat?: Pick<Delivery, "repeatOf" | "repeatReason">, purpose: Delivery["purpose"] = "practice"): Delivery => {
    const d: Delivery["instance"] = {
      definitionId: instance.identity.definitionId,
      version: instance.identity.version,
      validatorName: instance.validator.name,
      validatorVersion: instance.validator.version,
      a: instance.a,
      b: instance.b,
    };
    if (instance.c !== undefined) d.c = instance.c;
    if (instance.d !== undefined) d.d = instance.d;
    if (instance.identity.seed !== undefined) d.seed = instance.identity.seed;
    if (instance.generator) d.generatorVersion = instance.generator.version;
    if (instance.form && instance.form !== "addition") d.form = instance.form;
    const delivery: Delivery = { id: newId(), instance: d, purpose, provenance: latest.current.mode === "profile" ? "own" : "guest", startedAt: new Date().toISOString(), events: [] };
    if (originLessonId) delivery.originLessonId = originLessonId;
    if (repeat?.repeatOf) delivery.repeatOf = repeat.repeatOf;
    if (repeat?.repeatReason) delivery.repeatReason = repeat.repeatReason;
    return delivery;
  }, []);

  /** A variation's pool, fetched at most once per visit; null when it cannot be loaded (questions are then delivered as before). */
  const pools = useRef(new Map<string, PoolDto>());
  const poolFor = useCallback(
    async (ref: DefinitionRef): Promise<PoolDto | null> => {
      const key = `${ref.definition}@${ref.version}`;
      const cached = pools.current.get(key);
      if (cached) return cached;
      try {
        const pool = await api.getPool(ref.definition, ref.version);
        pools.current.set(key, pool);
        return pool;
      } catch {
        return null;
      }
    },
    [api],
  );

  /**
   * Loads a fresh question; returns it when it became the current one, else null. `applied` is the pending change it
   * fulfils; `clearPending` drops a pending change an explicit selection supersedes. Both take effect only with the
   * question. `repeat` asks for that seed again, as a repeat on request of the delivery `of`, with no avoidance.
   * `signal` abandons the request: once it is aborted, nothing is recorded and no error is shown.
   */
  const load = useCallback(
    async (
      ref: DefinitionRef,
      fixed: boolean,
      commit: { applied?: PendingChange; clearPending?: boolean; origin?: string | null; repeat?: { of: string; seed: string | null }; signal?: AbortSignal | undefined } = {},
    ): Promise<InstanceDto | null> => {
      const token = ++loadToken.current;
      const stale = () => token !== loadToken.current || commit.signal?.aborted === true; // superseded or abandoned
      // The lesson that started this practice run carries over to every later question of the run (specs/003).
      const current = latest.current;
      const continued = current.deliveries.find((x) => x.id === current.currentDeliveryId)?.originLessonId;
      const origin = commit.origin === undefined ? continued : (commit.origin ?? undefined);
      const { origin: _origin, repeat: requested, signal: _signal, ...questionCommit } = commit;
      try {
        let instance = await api.getInstance(ref.definition, ref.version, requested ? requested.seed : fixed ? null : newSeed());
        if (stale()) return null;
        // specs/005: a question the learner did not choose avoids the variation's last eight, in either order.
        const window = recentWindow(latest.current.deliveries, ref.definition, ref.version);
        const recent = new Set(window.map((d) => pairKey(d.instance.a, d.instance.b, d.instance.c, d.instance.d)));
        let repeat: Pick<Delivery, "repeatOf" | "repeatReason"> | undefined;
        if (requested) {
          repeat = { repeatOf: requested.of, repeatReason: "requested" };
          // From a replay, practice moves to the question's skill and its ladder; the position follows the question.
          const now = latest.current;
          if (now.skillId !== instance.skill || !now.instance) {
            const skill = await api.getSkill(instance.skill);
            if (stale()) return null;
            dispatch({ type: "ladder", skillId: skill.id, entries: skill.ladder, current: ref });
            questionCommit.clearPending = true; // a pending change belonged to the practice that was left
          }
        } else if (recent.has(pairKey(instance.a, instance.b, instance.c, instance.d))) {
          const pool = await poolFor(ref);
          if (stale()) return null;
          const choice = pool ? choose({ seed: instance.identity.seed ?? null, a: instance.a, b: instance.b, c: instance.c, d: instance.d }, recent, pool.questions) : { kind: "fresh" as const };
          if (choice.kind === "chosen") {
            instance = await api.getInstance(ref.definition, ref.version, choice.seed); // the first draw is never shown or recorded
            if (stale()) return null;
          } else if (choice.kind === "exhausted") {
            const key = pairKey(instance.a, instance.b, instance.c, instance.d);
            repeat = { repeatReason: "exhausted", repeatOf: [...window].reverse().find((d) => pairKey(d.instance.a, d.instance.b, d.instance.c, d.instance.d) === key)!.id };
          }
        }
        dispatch({ type: "question", instance, delivery: toDelivery(instance, origin, repeat), ...questionCommit });
        if (repeat?.repeatReason === "exhausted") dispatch({ type: "notice", notice: { key: "practice.poolExhausted" } });
        else if (questionNotices.has(latest.current.notice?.key ?? "")) dispatch({ type: "notice", notice: null }); // true only of the question it came with
        return instance;
      } catch {
        if (!stale()) dispatch({ type: "loadError", failed: true });
        return null;
      }
    },
    [api, dispatch, toDelivery, poolFor],
  );

  /** Resumes the unanswered question; "cancelled" when a later request or a finish superseded it, "failed" on an error. */
  const resume = useCallback(
    async (resumable: Resumable): Promise<"resumed" | "cancelled" | "failed"> => {
      const delivery = latest.current.deliveries.find((d) => d.id === resumable.deliveryId);
      if (!delivery) return "failed";
      const token = ++loadToken.current;
      try {
        const identity = identityOf(delivery);
        const instance = await api.getInstance(identity.definitionId, identity.version, identity.seed ?? null);
        if (token !== loadToken.current) return "cancelled";
        // A profile's service refuses an answer to a question that is no longer the one that was delivered.
        if (latest.current.mode === "profile" && !sameQuestion(instance, delivery.instance)) return "failed";
        // Steps that cannot be fetched again start over rather than keep the question from resuming.
        const stepsUpTo = (kind: StepKind, last: number) =>
          Promise.all(Array.from({ length: last + 1 }, (_, i) => api.getStep(instance.identity, kind, i))).catch(() => []);
        const restored = { help: await stepsUpTo("help", resumable.helpStep), explanation: await stepsUpTo("explanation", resumable.explanationStep) };
        if (token !== loadToken.current) return "cancelled";
        dispatch({ type: "question", instance, delivery, resumedFrom: resumable, restored });
        dispatch({ type: "notice", notice: { key: "practice.resumed" } });
        if (pendingAnswers.current.has(delivery.id)) dispatch({ type: "checking", checking: true, deliveryId: delivery.id });
        return "resumed";
      } catch {
        return token !== loadToken.current ? "cancelled" : "failed";
      }
    },
    [api, dispatch],
  );

  // Opening help is recorded on this one path (spec 002), whether the learner pressed "Show visual help" or chose
  // "Show visual help instead" on a lesson's notice (specs/003 contracts/detour.md).
  const openHelp = useCallback(() => {
    dispatch({ type: "help", open: true });
    dispatch({ type: "event", event: { type: "support", kind: "visual-help-opened" } });
  }, [dispatch]);

  /** Carries out "Show visual help instead" once the practice view presents that same question; drops it otherwise. */
  const consumePendingHelp = useCallback(() => {
    const wanted = pendingHelpOpen.current;
    pendingHelpOpen.current = null;
    const current = latest.current;
    if (wanted && wanted === current.currentDeliveryId && !current.helpOpen && (current.instance?.representations.help.length ?? 0) > 0) openHelp();
  }, [openHelp]);

  const startPracticeOnly = useCallback(
    async (skillId: string, preferred?: DefinitionRef, originLessonId?: string) => {
      dispatch({ type: "present" }); // the practice view is mounted (its unmount dispatches "end")
      const current = latest.current;
      // An explicitly chosen variation (a lesson's practice button) that differs from the one in progress or
      // the one that would be resumed replaces it; the practice route itself passes no preference and resumes.
      const differsFrom = (ref: DefinitionRef | null | undefined) =>
        preferred !== undefined && (!ref || ref.definition !== preferred.definition || ref.version !== preferred.version);
      if (current.skillId === skillId && current.instance && current.currentDeliveryId) {
        if (!preferred || !differsFrom(current.ladder.current)) return; // already in progress
        // The ladder position and the dropped pending change commit with the loaded question; on failure the
        // question in progress and its ladder position stay as they were, and the selection can be retried.
        await load(preferred, false, { clearPending: true, origin: originLessonId ?? null });
        return;
      }
      const run = practiceRun.current;
      const skill = await api.getSkill(skillId);
      if (run !== practiceRun.current) return; // finished or cleared while the skill was on its way
      const first = preferred ?? (skill.ladder[0] ? { definition: skill.ladder[0].definition, version: skill.ladder[0].version } : null);
      if (!first) return;
      dispatch({ type: "ladder", skillId, entries: skill.ladder, current: first });
      const resumable = current.resumable;
      const resumableDelivery = resumable ? current.deliveries.find((d) => d.id === resumable.deliveryId) : undefined;
      // Only a question of this skill resumes here (PR 63 review): an unanswered addition question stays resumable
      // from addition practice, and is not shown under the equations ladder.
      const ofSkill = resumableDelivery ? skill.definitions.includes(`${resumableDelivery.instance.definitionId}@${resumableDelivery.instance.version}`) : false;
      const resumeFits = resumableDelivery ? ofSkill && !differsFrom({ definition: resumableDelivery.instance.definitionId, version: resumableDelivery.instance.version }) : false;
      if (resumable && resumeFits && (await resume(resumable)) !== "failed") return;
      if (run !== practiceRun.current) return;
      // A new practice run: its origin, or none. A pending change of another skill's practice is dropped with the
      // first question of this one (PR 63 review), as a selection's is.
      await load(first, false, { origin: originLessonId ?? null, clearPending: current.skillId !== null && current.skillId !== skillId });
    },
    [api, dispatch, load, resume],
  );

  /**
   * Fetches the question at `position` of the run (default: the one it is at). A run's question is always its listed
   * identity, never avoided. Callers that just moved the run on pass the new position: a question reached now has no
   * steps to restore.
   */
  const loadCheckQuestion = useCallback(async (runId: string, at?: number) => {
    const run = latest.current.checkRuns.find((r) => r.id === runId);
    if (!run || !isUnfinished(run)) return;
    const token = ++checkToken.current;
    const position = at ?? run.position;
    const question = run.questions[position - 1];
    if (!question) return;
    try {
      const instance = await api.getInstance(question.definitionId, question.version, question.seed ?? null);
      if (token !== checkToken.current) return;
      // A reached question is the one recorded: an identity that now resolves to another question, another form or
      // any other number, is not shown, so an answer can never be recorded against a question the learner did not see
      // (PR 53 and PR 68 reviews). The run and draft stay.
      const recorded = run.deliveries[position - 1];
      if (recorded && !sameQuestion(recorded.instance, instance)) {
        dispatch({ type: "checkLoadError", runId: run.id, error: "changed" });
        return;
      }
      // A resumed supported question shows the steps it had reached; they were recorded when first shown.
      const resume = at === undefined && partOf(run, position) === "supported" ? run.resume : null;
      let restored: RestoredSteps | undefined;
      if (resume) {
        const stepsUpTo = (kind: StepKind, last: number) =>
          Promise.all(Array.from({ length: last + 1 }, (_, i) => api.getStep(instance.identity, kind, i))).catch(() => []);
        restored = { help: await stepsUpTo("help", resume.helpStep), explanation: await stepsUpTo("explanation", resume.explanationStep) };
        if (token !== checkToken.current) return;
      }
      dispatch({ type: "checkInstance", runId: run.id, position, instance, delivery: run.deliveries[position - 1] ?? toDelivery(instance, undefined, undefined, "check"), ...(restored ? { restored } : {}) });
      if (recorded && pendingAnswers.current.has(recorded.id)) dispatch({ type: "checkSaving", runId: run.id, checking: true });
      const wanted = pendingCheckHelp.current;
      pendingCheckHelp.current = null;
      if (wanted?.runId === run.id && wanted.position === position && partOf(run, position) === "supported" && !resume?.helpOpen && instance.representations.help.length > 0) {
        dispatch({ type: "checkPanels", runId: run.id, position, panels: { helpOpen: true } });
        dispatch({ type: "checkEvent", runId: run.id, position, event: { type: "support", kind: "visual-help-opened" }, advance: false, at: new Date().toISOString() });
      }
    } catch {
      if (token === checkToken.current) dispatch({ type: "checkLoadError", runId: run.id, error: "failed" });
    }
  }, [api, dispatch, toDelivery]);

  // Some work could not be saved: the learner is told once. When another tab has moved the run on, this one shows it as
  // it now is, or everything done here would be refused too.
  onRefused.current = ({ code, about }) => {
    dispatch({ type: "saving", saving: "dropped" });
    const opened = account.current;
    const run = latest.current.checkRuns.find((r) => about.includes(r.id) || r.deliveries.some((d) => about.includes(d.id)));
    // `invalid-write`: another tab was first to a question, or moved the run on, unless the stored run is as it is here.
    if (!opened || !run || (!MOVED_ON.has(code) && code !== "invalid-write")) return;
    const here = placeOf({ ...run, deliveries: run.deliveries.filter((d) => !opened.queue.isRefused(d.id)) });
    void api.getRecord(opened.learnerId).then(
      (record) => {
        const stored = record.checkRuns.find((r) => r.id === run.id);
        if (account.current !== opened || !stored || (!MOVED_ON.has(code) && placeOf(runOf(stored)) === here)) return;
        opened.saver?.adopt(stored);
        dispatch({ type: "checkReload", run: runOf(stored) });
        if (latest.current.check?.runId !== run.id) return;
        dispatch({ type: "checkOpen", runId: run.id });
        void loadCheckQuestion(run.id);
      },
      () => undefined, // it stays as it was, and is right after a reload
    );
  };

  /** The shown run, its current position, and that position's delivery, while the run is unfinished. */
  const shownQuestion = useCallback(() => {
    const current = latest.current;
    const screen = current.check;
    const run = screen ? current.checkRuns.find((r) => r.id === screen.runId) : undefined;
    const delivery = run?.deliveries[run.position - 1];
    if (!screen || !run || !isUnfinished(run) || !screen.instance || !delivery) return null;
    return { screen, run, delivery, position: run.position };
  }, []);

  const value = useMemo<StoreApi>(
    () => ({
      state,
      setLanguage: (language) => dispatch({ type: "language", language }),
      async startPractice(skillId, preferred, originLessonId) {
        try {
          await startPracticeOnly(skillId, preferred, originLessonId);
        } finally {
          consumePendingHelp();
        }
      },
      async nextQuestion(request) {
        const current = latest.current;
        const pending = current.ladder.pending;
        if (request === "same" && pending) {
          dispatch({ type: "event", event: { type: "challenge-request", request: "same", outcome: "cleared" } });
          dispatch({ type: "pending", pending: null });
          dispatch({ type: "notice", notice: { key: "ladder.cleared" } });
        } else {
          dispatch({ type: "event", event: { type: "challenge-request", request, outcome: "requested" } });
        }
        // A pending change applies only on its own ladder: one left from another skill never loads here.
        const onLadder = pending ? current.ladder.entries.some((e) => e.definition === pending.definition && e.version === pending.version) : false;
        const applying = request === "another" && pending && onLadder ? pending : null;
        const target: DefinitionRef | null = applying ?? current.ladder.current;
        if (!target) return;
        await load(target, false, applying ? { applied: applying } : {}); // the applied event and the clearing commit with the question
      },
      setDraft: (draft) => dispatch({ type: "draft", draft }),
      async submit() {
        const current = latest.current;
        const deliveryId = current.currentDeliveryId;
        const delivery = current.deliveries.find((d) => d.id === deliveryId);
        if (!current.instance || !deliveryId || !delivery || current.checking) return;
        const submissionId = newId();
        dispatch({ type: "checking", checking: true, deliveryId });
        try {
          const { result, index } = await judge(delivery, current.draft, submissionId);
          const event: Event =
            result.status === "invalid-response"
              ? { type: "input-guidance", submissionId, originalText: current.draft, code: result.code }
              : { type: "submission", submissionId, originalText: current.draft, value: answerValueOf(result), status: result.status, code: result.code };
          dispatch({ type: "result", result, event, deliveryId, index });
        } catch {
          dispatch({ type: "checking", checking: false, deliveryId });
          if (current.mode === "profile") return; // the queue has tried again, and has said what became of it
          if (latest.current.currentDeliveryId === deliveryId) dispatch({ type: "notice", notice: { key: "practice.unreachable" } });
        }
      },
      async toggleHelp() {
        const current = latest.current;
        if (current.helpOpen) {
          dispatch({ type: "help", open: false });
          return;
        }
        openHelp();
      },
      async nextHelpStep() {
        const current = latest.current;
        const deliveryId = current.currentDeliveryId;
        if (!current.instance || !deliveryId) return;
        const index = current.helpStep + 1;
        if (current.helpSteps[0] && index >= current.helpSteps[0].count) return;
        const step = await api.getStep(current.instance.identity, "help", index);
        dispatch({ type: "helpStep", step, deliveryId }); // shown and recorded together, or neither
      },
      async toggleExplanation() {
        const current = latest.current;
        if (current.explanationOpen) {
          dispatch({ type: "explanation", open: false });
          return;
        }
        dispatch({ type: "explanation", open: true });
        dispatch({ type: "event", event: { type: "support", kind: "explanation-open" } });
      },
      async nextExplanationStep() {
        const current = latest.current;
        const deliveryId = current.currentDeliveryId;
        if (!current.instance || !deliveryId) return;
        const index = current.explanationStep + 1;
        if (current.explanationSteps[0] && index >= current.explanationSteps[0].count) return;
        const step = await api.getStep(current.instance.identity, "explanation", index);
        dispatch({ type: "explanationStep", step, deliveryId }); // shown and recorded together, or neither
      },
      requestChallenge(request) {
        const current = latest.current;
        const entries = current.ladder.entries;
        const position = entries.findIndex((e) => e.definition === current.ladder.current?.definition && e.version === current.ladder.current?.version);
        const target = entries[request === "easier" ? position - 1 : position + 1];
        if (position < 0 || !target) {
          dispatch({ type: "event", event: { type: "challenge-request", request, outcome: "unavailable" } });
          dispatch({ type: "notice", notice: { key: request === "easier" ? "ladder.noEasier" : "ladder.noHarder" } });
          return;
        }
        dispatch({ type: "event", event: { type: "challenge-request", request, outcome: "requested" } });
        dispatch({ type: "pending", pending: { definition: target.definition, version: target.version, request } });
        dispatch({ type: "notice", notice: null });
      },
      lessonShown({ deliveryId, detour, discloses, fromQuestion }) {
        const current = latest.current;
        // Practice's question, or a supported check question (`?from=check`, research R10).
        const delivery = deliveryId ? (current.deliveries.find((d) => d.id === deliveryId) ?? current.checkRuns.flatMap((r) => r.deliveries).find((d) => d.id === deliveryId)) : undefined;
        if (!delivery || !deliveryId) return;
        // The recording table of specs/003 contracts/detour.md: one event, only once the lesson is shown.
        const kind = detour ? (discloses ? "lesson-reveal" : "lesson-opened") : fromQuestion && hasCorrect(delivery) ? "lesson-opened" : null;
        if (kind) dispatch({ type: "event", event: { type: "support", kind }, deliveryId });
      },
      lessonViewed(lessonId, language) {
        dispatch({ type: "lessonViewed", view: { lessonId, language, at: new Date().toISOString() } });
      },
      showHelpInstead() {
        pendingHelpOpen.current = latest.current.currentDeliveryId;
      },
      async ensureInstanceLessons() {
        const current = latest.current;
        const deliveryId = current.currentDeliveryId;
        if (!current.instance || !deliveryId || current.instance.lessons) return true;
        const { definitionId, version, seed } = current.instance.identity;
        try {
          const instance = await api.getInstance(definitionId, version, seed ?? null);
          // Only a service that knows lessons answers with the field; never invent "no lessons" from its absence.
          if (!instance.lessons) return false;
          dispatch({ type: "instanceLessons", deliveryId, lessons: instance.lessons });
          return true;
        } catch {
          return false; // the caller keeps the lesson behind the notice rather than guess
        }
      },
      async repeatQuestion(deliveryId, signal) {
        const source = latest.current.deliveries.find((d) => d.id === deliveryId);
        if (!source) return null;
        const { definitionId, version, seed } = identityOf(source);
        const instance = await load({ definition: definitionId, version }, false, { repeat: { of: deliveryId, seed: seed ?? null }, signal });
        return instance ? instance.skill : null;
      },
      endSession() {
        if (latest.current.presenting) dispatch({ type: "end" }); // not for a record that was swapped in meanwhile
      },
      finishPractice() {
        loadToken.current++; // a question still on its way belongs to the finished session
        practiceRun.current++; // and so does a practice start still under way
        dispatch({ type: "finish", at: new Date().toISOString() });
      },
      clearRecord() {
        if (latest.current.mode === "profile") return; // the browser's record is the guest's, not this learner's to clear
        forgetLoads();
        store.clear();
        dispatch({ type: "clear" });
      },
      async signIn(learnerId, password, keep) {
        try {
          const result = await api.signIn(learnerId, password, keep);
          // Back to where the learner was when the service signed them out (contracts/app.md "Signed in"). The address may
          // name a question or a check of theirs, so another learner starts at the lessons.
          const back = account.current?.learnerId === result.learnerId ? latest.current.endedAt : null;
          await openProfile(result.learnerId);
          if (result.cancelledDeletion) dispatch({ type: "deletion", deletion: "cancelled" });
          router.current.navigate(back ?? "/");
          return null;
        } catch (error) {
          return error instanceof ApiError ? error.code : "unreachable";
        }
      },
      async startSetup() {
        try {
          return await api.startSetup();
        } catch (error) {
          return codeOf(error);
        }
      },
      async choosePassword(offer, password) {
        try {
          return await api.setPassword(offer, password);
        } catch (error) {
          const { offer: next, learnerId } = error instanceof ApiError ? error.extensions : {};
          return { code: codeOf(error), ...(typeof next === "string" && typeof learnerId === "string" ? { offer: { offer: next, learnerId } } : {}) };
        }
      },
      async createProfile({ setupToken, learnerId, keep, withWork }) {
        const guest = withWork ? store.load().value : null;
        const record = guest && workOf(guest) ? guestRecordOf(guest) : undefined;
        let leftOut = 0;
        let added = true;
        try {
          leftOut = (await api.confirmSetup(setupToken, keep, record)).import.leftOut;
        } catch (error) {
          const code = codeOf(error);
          if (SETUP_REFUSALS.has(code)) return code;
          // Only the answer may be lost: the profile is made if this browser is signed in to it.
          const session = await api.getSession().catch(() => null);
          if (!session?.signedIn || session.learnerId !== learnerId) return code;
          if (record) {
            // What became of the work was in the lost answer. Sent again, nothing is added twice, and the answer says it.
            importTry.current = { writeId: newId(), sent: JSON.stringify(record) };
            const again = await api.importGuest(learnerId, importTry.current.writeId, record).catch(() => null);
            added = again !== null; // if not, the work stays in the browser, and the learner is asked about it
            leftOut = again?.leftOut ?? 0;
          }
        }
        // Another tab can have added to the guest work since; what it added is then asked about.
        const now = store.load().value;
        if (record && added && now && JSON.stringify(guestRecordOf(now)) === JSON.stringify(record)) {
          store.clear();
          dispatch({ type: "clear" }); // this tab is still the guest's, and would save the work again
          channel.current?.postMessage(GUEST_WORK_GONE);
        }
        await openProfile(learnerId, { created: true, ask: withWork });
        if (leftOut > 0) dispatch({ type: "leftOut", leftOut });
        return null;
      },
      async retryRecord() {
        if (latest.current.learnerId) await openProfile(latest.current.learnerId, { ask: account.current?.ask ?? true });
      },
      uncover,
      async addGuestWork() {
        const opened = account.current;
        const guest = store.load().value;
        if (!opened || !guest) {
          dispatch({ type: "guestWorkSeen" }); // it is gone already
          return null;
        }
        const record = guestRecordOf(guest);
        const sent = JSON.stringify(record);
        if (importTry.current?.sent !== sent) importTry.current = { writeId: newId(), sent };
        const { writeId } = importTry.current;
        let result;
        try {
          result = await api.importGuest(opened.learnerId, writeId, record);
        } catch (error) {
          if (account.current !== opened) return null; // signed out meanwhile, and the guest work is the guest's again
          if (error instanceof ApiError && error.status === 401) {
            sessionEnded();
            return null;
          }
          if (error instanceof ApiError && error.code === "csrf") await uncover(); // another tab changed the session: a new token, if it is still theirs
          if (account.current !== opened) return null;
          return error instanceof ApiError && error.code === "import-too-large" ? "too-large" : "failed";
        }
        if (account.current !== opened) return null;
        // A tab that was still a guest's can have added to it since; what it added is then asked about.
        const now = store.load().value;
        if (now && JSON.stringify(guestRecordOf(now)) === sent) {
          store.clear();
          channel.current?.postMessage(GUEST_WORK_GONE);
        }
        importTry.current = null;
        dispatch({ type: "leftOut", leftOut: result.leftOut });
        await openProfile(opened.learnerId);
        return null;
      },
      discardGuestWork() {
        store.clear();
        channel.current?.postMessage(GUEST_WORK_GONE);
        dispatch({ type: "guestWorkSeen" });
      },
      postponeGuestWork: () => dispatch({ type: "guestWorkSeen" }),
      dismissLeftOut: () => dispatch({ type: "leftOut", leftOut: 0 }),
      dismissSaving: () => dispatch({ type: "saving", saving: null }),
      resetByCode: (learnerId, recoveryCode, newPassword) => failureOf(api.resetByCode(learnerId, recoveryCode, newPassword, latest.current.language)),
      resetByEmail: (learnerId, emailCode, newPassword) => failureOf(api.resetByEmail(learnerId, emailCode, newPassword, latest.current.language)),
      sendResetCode: (learnerId) => failureOf(api.sendResetCode(learnerId, latest.current.language)),
      sendForgottenIds: (address) => failureOf(api.sendForgottenIds(address, latest.current.language)),
      async loadSettings() {
        const opened = account.current;
        const answer = await accountCall(() => api.getSettings());
        if (!answer || !("value" in answer)) return null;
        if (answer.value.learnerId === opened?.learnerId) return answer.value;
        await uncover(); // another tab signed in someone else, and these are their devices
        return null;
      },
      changePassword: (currentPassword, newPassword) => accountChange((learnerId) => api.changePassword(learnerId, currentPassword, newPassword)),
      requestEmail: (address) => accountChange((learnerId) => api.requestEmail(learnerId, address, latest.current.language)),
      verifyEmail: (code) => accountChange((learnerId) => api.verifyEmail(learnerId, code)),
      cancelPendingEmail: () => accountChange((learnerId) => api.cancelPendingEmail(learnerId)),
      removeEmail: () => accountChange((learnerId) => api.removeEmail(learnerId)),
      async newRecoveryCodes(password) {
        const answer = await accountCall((learnerId) => api.newRecoveryCodes(learnerId, password));
        return answer === null ? null : "code" in answer ? answer.code : answer.value.recoveryCodes;
      },
      async exportWork() {
        const opened = account.current;
        if (!opened) return null;
        opened.saver?.flush();
        const unsaved = await opened.queue.drain(SIGN_OUT_WAIT_MS);
        if (account.current !== opened || latest.current.mode !== "profile") return null; // the session ended, and the learner was told
        if (unsaved > 0) return "unsaved";
        const answer = await accountCall((learnerId) => api.getExport(learnerId));
        return answer === null ? null : "code" in answer ? answer.code : answer.value;
      },
      async deleteProfile(password) {
        const opened = account.current;
        if (!opened) return null;
        // Saved first, because a sign-in within 7 days brings the record back. What cannot be saved does not stop the
        // learner from deleting it.
        opened.saver?.flush();
        await opened.queue.drain(SIGN_OUT_WAIT_MS);
        if (account.current !== opened || latest.current.mode !== "profile") return null;
        opened.queue.pause();
        const lostBefore = deletionTry.current?.of === opened && deletionTry.current.lost;
        deletionTry.current = { of: opened, lost: lostBefore };
        const answer = await accountChange((learnerId) => api.deleteProfile(learnerId, password));
        if (answer === "changed") {
          deletionTry.current = null;
          channel.current?.postMessage(SIGNED_OUT);
          forgetAccount();
          dispatch({ type: "deletion", deletion: "requested" });
          router.current.navigate("/");
          return null;
        }
        if (answer === null) return null; // signed out meanwhile
        if (DELETION_REFUSALS.has(answer)) deletionTry.current = null; // nothing was done, and this session is alive
        else {
          // Only the answer may be lost. A deletion ends every session, so whether this one is alive tells.
          deletionTry.current = { of: opened, lost: true };
          await uncover();
        }
        if (account.current !== opened || latest.current.mode !== "profile") return null;
        opened.queue.resume();
        return answer;
      },
      dismissDeletion: () => dispatch({ type: "deletion", deletion: null }),
      async signOut(anyway = false, everywhere = false) {
        const opened = account.current;
        if (!opened || latest.current.signOut === "working") return false;
        dispatch({ type: "signOut", signOut: "working", everywhere });
        opened.queue.resume();
        if (!anyway) {
          await new Promise((resolve) => setTimeout(resolve)); // the page is leaving, and records that it was left
          opened.saver?.flush();
          const unsaved = await opened.queue.drain(SIGN_OUT_WAIT_MS);
          if (account.current !== opened || latest.current.mode !== "profile") return false; // the session ended, and the learner was told
          if (unsaved > 0) {
            dispatch({ type: "signOut", signOut: "unsaved", unsaved });
            return false;
          }
        }
        opened.queue.pause();
        try {
          await (everywhere ? api.endAllSessions(opened.learnerId) : api.signOut(opened.learnerId));
        } catch {
          // The answer may be all that was lost, or the session may have ended elsewhere, so ask. Signed out is said only
          // when the service says it: on a shared device, the cookie would sign the next learner in to this profile.
          const session = await api.getSession().catch(() => null);
          if (!everywhere && account.current !== opened) return false; // signed out in another tab, which this one followed
          if (session === null || (session.signedIn && session.learnerId === opened.learnerId)) {
            opened.queue.resume();
            dispatch({ type: "signOut", signOut: "failed" });
            return false;
          }
          // This session is over, but nothing says that the request ended the ones on the other devices.
          if (everywhere) {
            sessionEnded("others");
            return false;
          }
          // Another tab signed in someone else. They are not the one who asked to be signed out.
          if (session.signedIn && session.learnerId) {
            forgetAccount();
            router.current.navigate("/");
            await openProfile(session.learnerId);
            return false;
          }
        }
        channel.current?.postMessage(SIGNED_OUT);
        forgetAccount();
        return true;
      },
      dismissNotice: () => dispatch({ type: "notice", notice: null }),
      async startCheck(checkId, signal) {
        const token = ++checkStarts.current;
        let check;
        try {
          check = (await api.getChecks()).find((c) => c.id === checkId);
        } catch {
          return null;
        }
        // Left or cleared while the list was on its way: no run is created, and no older one is ended (PR 53 review).
        if (token !== checkStarts.current || signal?.aborted) return null;
        if (!check || check.questions.length === 0) return null;
        const at = new Date().toISOString();
        const run: CheckRun = {
          id: newId(),
          checkId: check.id,
          checkVersion: check.version,
          skillId: check.skill,
          questions: check.questions.map((q) => (q.seed === undefined ? { definitionId: q.definition, version: q.version } : { definitionId: q.definition, version: q.version, seed: q.seed })),
          deliveries: [],
          position: 1,
          switchAt: null,
          startedAt: at,
          resume: null,
        };
        dispatch({ type: "checkStart", run, at });
        return run.id;
      },
      async openRun(runId) {
        dispatch({ type: "checkOpen", runId });
        await loadCheckQuestion(runId);
      },
      async retryCheckQuestion() {
        const screen = latest.current.check;
        if (!screen) return;
        dispatch({ type: "checkLoadError", runId: screen.runId, error: false });
        await loadCheckQuestion(screen.runId);
      },
      setCheckDraft(draft) {
        const screen = latest.current.check;
        if (screen) dispatch({ type: "checkDraft", runId: screen.runId, draft });
      },
      async saveCheckAnswer() {
        const shown = shownQuestion();
        if (!shown || shown.screen.checking) return;
        const { run, position, delivery, screen } = shown;
        const draft = run.resume?.draft ?? "";
        const submissionId = newId();
        const token = checkToken.current;
        const inProfile = latest.current.mode === "profile";
        dispatch({ type: "checkSaving", runId: run.id, checking: true });
        dispatch({ type: "checkNotice", runId: run.id, notice: null });
        let result: ValidationResponse;
        let index: number | undefined;
        try {
          ({ result, index } = await judge(delivery, draft, submissionId));
        } catch {
          if (token !== checkToken.current && !inProfile) return;
          // Not saved: nothing is recorded, and the draft stays to save again.
          dispatch({ type: "checkSaving", runId: run.id, checking: false });
          if (inProfile) return; // the queue has tried again, and has said what became of it
          dispatch({ type: "checkNotice", runId: run.id, notice: { kind: "unsaved" } });
          return;
        }
        // A response to a screen that is gone (the page left, the record cleared, another question loaded) belongs to
        // none: nothing is recorded or loaded, and the question on screen now keeps its own state (PR 53 review). In a
        // profile the service has recorded it and moved the run on, so the run here does too, whatever is on screen.
        if (token !== checkToken.current && !inProfile) return;
        const at = new Date().toISOString();
        if (result.status === "invalid-response") {
          dispatch({ type: "checkEvent", runId: run.id, position, event: { type: "input-guidance", submissionId, originalText: draft, code: result.code }, advance: false, at, index });
          dispatch({ type: "checkSaving", runId: run.id, checking: false });
          dispatch({ type: "checkNotice", runId: run.id, notice: { kind: "guidance", code: result.code, text: draft } });
          return;
        }
        // The question's only submission; the response itself never reaches the screen.
        const event: Event = { type: "submission", submissionId, originalText: draft, value: answerValueOf(result), status: result.status, code: result.code };
        dispatch({ type: "checkEvent", runId: run.id, position, event, advance: true, at, index });
        if (position < run.questions.length && latest.current.check?.runId === run.id) await loadCheckQuestion(run.id, position + 1);
      },
      async skipCheckQuestion() {
        const shown = shownQuestion();
        if (!shown || shown.screen.checking) return;
        const { run, position } = shown;
        if (partOf(run, position) === "supported" && hasSubmission(shown.delivery)) return; // after an answer, only "Next question"
        dispatch({ type: "checkEvent", runId: run.id, position, event: { type: "skipped" }, advance: true, at: new Date().toISOString() });
        if (position < run.questions.length) await loadCheckQuestion(run.id, position + 1);
      },
      leaveCheck() {
        checkToken.current++; // a question still on its way belongs to the page being left
        dispatch({ type: "checkLeave" });
      },
      switchToSupported() {
        const shown = shownQuestion();
        if (!shown || shown.screen.checking || shown.run.switchAt !== null) return;
        dispatch({ type: "checkSwitch", runId: shown.run.id, position: shown.position });
      },
      async submitCheckAnswer() {
        const shown = shownQuestion();
        if (!shown || shown.screen.checking || partOf(shown.run, shown.position) !== "supported") return;
        const { run, position, delivery } = shown;
        const draft = run.resume?.draft ?? "";
        const submissionId = newId();
        const token = checkToken.current;
        const inProfile = latest.current.mode === "profile";
        dispatch({ type: "checkSaving", runId: run.id, checking: true });
        let result: ValidationResponse;
        let index: number | undefined;
        try {
          ({ result, index } = await judge(delivery, draft, submissionId));
        } catch {
          if (token !== checkToken.current && !inProfile) return;
          dispatch({ type: "checkSaving", runId: run.id, checking: false });
          if (inProfile) return; // the queue has tried again, and has said what became of it
          dispatch({ type: "checkNotice", runId: run.id, notice: { kind: "unsaved" } });
          return;
        }
        // A response to a screen that is gone (the page left, the record cleared, another question loaded) belongs to
        // none: nothing is recorded or loaded, and the question on screen now keeps its own state (PR 53 review). In a
        // profile the service has recorded it, so it is recorded here too.
        if (token !== checkToken.current && !inProfile) return;
        const event: Event =
          result.status === "invalid-response"
            ? { type: "input-guidance", submissionId, originalText: draft, code: result.code }
            : { type: "submission", submissionId, originalText: draft, value: answerValueOf(result), status: result.status, code: result.code };
        dispatch({ type: "checkResult", runId: run.id, position, event, result, index });
      },
      toggleCheckPanel(kind) {
        const shown = shownQuestion();
        if (!shown || partOf(shown.run, shown.position) !== "supported") return;
        const { run, position } = shown;
        const resume = run.resume ?? emptyResume();
        const open = kind === "help" ? resume.helpOpen : resume.explanationOpen;
        dispatch({ type: "checkPanels", runId: run.id, position, panels: kind === "help" ? { helpOpen: !open } : { explanationOpen: !open } });
        if (open) return;
        // Opening is recorded on this one path, as in practice (spec 002).
        const event: Event = { type: "support", kind: kind === "help" ? "visual-help-opened" : "explanation-open" };
        dispatch({ type: "checkEvent", runId: run.id, position, event, advance: false, at: new Date().toISOString() });
      },
      async nextCheckStep(kind) {
        const shown = shownQuestion();
        const instance = shown?.screen.instance;
        if (!shown || !instance || partOf(shown.run, shown.position) !== "supported") return;
        const { run, position, screen } = shown;
        const resume = run.resume ?? emptyResume();
        const index = (kind === "help" ? resume.helpStep : resume.explanationStep) + 1;
        const steps = kind === "help" ? screen.helpSteps : screen.explanationSteps;
        if (steps[0] && index >= steps[0].count) return;
        const token = checkToken.current;
        let step: StepDto;
        try {
          step = await api.getStep(instance.identity, kind, index);
        } catch {
          return; // nothing shown, nothing recorded
        }
        if (token !== checkToken.current) return; // asked for on a screen that is gone
        dispatch({ type: "checkStep", runId: run.id, position, kind, step }); // shown and recorded together, or neither
      },
      async nextCheckQuestion() {
        const shown = shownQuestion();
        if (!shown || shown.screen.checking || partOf(shown.run, shown.position) !== "supported" || !hasSubmission(shown.delivery)) return;
        const { run, position } = shown;
        dispatch({ type: "checkEvent", runId: run.id, position, event: null, advance: true, at: new Date().toISOString() });
        if (position < run.questions.length) await loadCheckQuestion(run.id, position + 1);
      },
      showCheckHelpInstead(runId) {
        const run = latest.current.checkRuns.find((r) => r.id === runId);
        pendingCheckHelp.current = run ? { runId, position: run.position } : null;
      },
    }),
    [api, dispatch, load, state, store, startPracticeOnly, consumePendingHelp, openHelp, loadCheckQuestion, shownQuestion, forgetLoads, forgetAccount, openProfile, sessionEnded, uncover, accountCall, accountChange, judge],
  );

  return <StoreContext.Provider value={value}>{children}</StoreContext.Provider>;
}

export function useStore(): StoreApi {
  const store = useContext(StoreContext);
  if (!store) throw new Error("useStore must be used inside StoreProvider");
  return store;
}

export const challengeRequestOf = (request: ChallengeRequest) => request;
