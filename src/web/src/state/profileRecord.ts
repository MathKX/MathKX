// A signed-in learner's record, between the service and the store (specs/007 research R11): reading it into the guest
// record's shape, and saving the resume state, which is screen state and so is replaced, never appended.
import { ApiError, type CheckResumeDto, type PracticeApi, type PracticeStateDto, type ProfileRecordDto, type ProfileRunDto, type ScreenDto } from "../api/types";
import type { Lang } from "../i18n";
import { isUnfinished, partOf, type CheckRun } from "./checks";
import { hasSubmission, identityOf, sameQuestion, type Delivery } from "./observations";
import { derive } from "./outcomes";
import type { WriteQueue } from "./queue";
import type { Action, PersistedState, PracticeSession, Resumable, State } from "./store";

/** After the last keystroke (R11). */
export const DRAFT_PAUSE_MS = 1000;

const PRACTICE = "practice";

const screenOf = (s: ScreenDto): ScreenDto => ({ draft: s.draft, helpOpen: s.helpOpen, helpStep: s.helpStep, explanationOpen: s.explanationOpen, explanationStep: s.explanationStep });

/** A finished question's outcome as it was then: only the events counted at the finish (spec 005 contracts/session.md). */
export const outcomeAt = (delivery: Delivery, events: number) => derive({ ...delivery, events: delivery.events.slice(0, events) }).outcome;

/** The run as the store keeps it. */
export function runOf({ resume, resumeSeq: _seq, ...run }: ProfileRunDto): CheckRun {
  if (!resume) return { ...run, resume: null };
  const { shownResult, ...screen } = resume;
  return { ...run, resume: { ...screen, result: shownResult } };
}

function sessionOf(record: ProfileRecordDto): PracticeSession {
  const { current, last } = record.session;
  if (!last) return { current, last: null };
  const questions = last.questions.flatMap(({ id, repeat, events }) => {
    const delivery = record.deliveries.find((d) => d.id === id);
    const outcome = delivery ? outcomeAt(delivery, events) : "none";
    return outcome === "none" ? [] : [{ id, outcome, repeat, events }];
  });
  return { current, last: { finishedAt: last.finishedAt, questions } };
}

/**
 * The record from the service, with the question in progress resolved again: the record names it, and keeps neither its
 * lessons nor its steps' pictures. One that cannot be fetched now is left to be resumed; one that has changed is closed.
 */
export async function loadRecord(api: PracticeApi, learnerId: string, language: Lang): Promise<{ record: ProfileRecordDto; state: PersistedState }> {
  const record = await api.getRecord(learnerId);
  const state: PersistedState = {
    language,
    skillId: record.skillId,
    ladder: record.ladder,
    deliveries: record.deliveries,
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
    resumable: record.resumable,
    lessonViews: record.lessonViews,
    session: sessionOf(record),
    checkRuns: record.checkRuns.map(runOf),
  };
  const delivery = record.deliveries.find((d) => d.id === record.currentDeliveryId);
  if (!delivery) return { record, state };
  const identity = identityOf(delivery);
  let instance;
  try {
    instance = await api.getInstance(identity.definitionId, identity.version, identity.seed ?? null);
  } catch {
    const left: Resumable | null = hasSubmission(delivery) ? null : { deliveryId: delivery.id, ...screenOf(record) };
    return { record, state: { ...state, resumable: state.resumable ?? left } };
  }
  if (!sameQuestion(instance, delivery.instance)) return { record, state: { ...state, resumable: state.resumable?.deliveryId === delivery.id ? null : state.resumable } };
  const stepsUpTo = (kind: "help" | "explanation", last: number) =>
    Promise.all(Array.from({ length: last + 1 }, (_, i) => api.getStep(identity, kind, i))).catch(() => []); // they start over
  const [helpSteps, explanationSteps] = await Promise.all([stepsUpTo("help", record.helpStep), stepsUpTo("explanation", record.explanationStep)]);
  return {
    record,
    state: {
      ...state,
      ...screenOf(record),
      currentDeliveryId: delivery.id,
      instance,
      helpSteps,
      helpStep: helpSteps.length - 1,
      explanationSteps,
      explanationStep: explanationSteps.length - 1,
      result: record.shownResult,
    },
  };
}

/** What the service could not store, which a state must not name (contracts/api.md "The resume states"). */
export type Refused = Pick<WriteQueue, "isRefused">;

export function practiceStateOf(s: PersistedState, refused: Refused): PracticeStateDto {
  const stored = (id: string) => !refused.isRefused(id);
  const { current, pending } = s.ladder;
  const onScreen = s.currentDeliveryId !== null && stored(s.currentDeliveryId);
  const last = s.session.last;
  return {
    skillId: s.skillId,
    ladder: { current: current && { definition: current.definition, version: current.version }, pending: pending && { definition: pending.definition, version: pending.version, request: pending.request } },
    currentDeliveryId: onScreen ? s.currentDeliveryId : null,
    ...screenOf(s),
    shownSubmissionId: (onScreen && s.result?.submissionId) || null,
    resumable: s.resumable && stored(s.resumable.deliveryId) ? { deliveryId: s.resumable.deliveryId, ...screenOf(s.resumable) } : null,
    session: {
      current: s.session.current.filter(stored),
      last: last && {
        finishedAt: last.finishedAt,
        questions: last.questions.filter((q) => stored(q.id)).map((q) => ({ id: q.id, repeat: q.repeat })),
      },
    },
  };
}

/** The screen state of the run's current question, or null when there is none to keep: moving on clears it. */
export function checkResumeOf(run: CheckRun): CheckResumeDto | null {
  if (!isUnfinished(run) || !run.resume) return null;
  // An answer in the independent part shows no result before the summary (spec 006).
  const shown = partOf(run, run.position) === "supported" ? run.resume.result?.submissionId : undefined;
  return { position: run.position, ...screenOf(run.resume), shownSubmissionId: shown ?? null };
}

export interface ResumeSaver {
  /** Saves what `action` changed: a draft after a pause in typing, anything else at once. */
  changed(state: State, action: Action): void;
  /** Saves a draft still waiting for its pause: the page is being hidden, left, or signed out of. */
  flush(): void;
  /** The run was read from the service again. */
  adopt(run: ProfileRunDto): void;
  stop(): void;
}

interface Slot {
  /** The stored number this tab last saw. */
  seq: number;
  /** The last accepted state, or null while that is not known, and the last one asked for, as JSON. */
  saved: string | null;
  latest: string | null;
  waiting: { timer: ReturnType<typeof setTimeout>; send(): void } | null;
  /** The highest number the stored one can be, when the saves sent since `seq` was learnt have arrived. */
  highest: number;
}

/**
 * Keeps the resume state on the service (FR-024). Each save goes through the queue, after the writes it depends on, and
 * names the number it was made on. If something newer was stored meanwhile, this tab takes that number and saves again
 * while it still has something its last accepted save did not, so the device being typed on wins.
 */
export function createSaver(api: PracticeApi, queue: WriteQueue, loaded: { record: ProfileRecordDto; state: PersistedState }): ResumeSaver {
  const { learnerId } = loaded.record;
  const slots = new Map<string, Slot>();
  const slot = (key: string): Slot => {
    const known = slots.get(key);
    if (known) return known;
    const fresh: Slot = { seq: 0, saved: null, latest: null, waiting: null, highest: 0 };
    slots.set(key, fresh);
    return fresh;
  };
  const start = (key: string, seq: number, state: unknown) => {
    const json = state === null ? null : JSON.stringify(state);
    Object.assign(slot(key), { seq, highest: seq, saved: json, latest: json });
  };
  start(PRACTICE, loaded.record.practiceStateSeq, practiceStateOf(loaded.state, queue));
  for (const run of loaded.record.checkRuns) start(run.id, run.resumeSeq, checkResumeOf(runOf(run)));

  const cancel = (s: Slot) => {
    if (s.waiting) clearTimeout(s.waiting.timer);
    s.waiting = null;
  };

  const keep = (key: string, json: string, put: (seq: number, upToSeq?: number) => Promise<{ seq: number }>, { pause = false, stays = false }) => {
    const s = slot(key);
    if (json === s.latest) return;
    s.latest = json;
    cancel(s);
    const send = () => {
      cancel(s);
      queue.save(key, {
        stays,
        async send() {
          while (json !== s.saved) {
            s.saved = null; // the service may keep this one even if its answer is lost
            s.highest = Math.max(s.highest, s.seq + 1);
            try {
              s.seq = s.highest = (await put(s.seq)).seq;
              s.saved = json;
            } catch (error) {
              const stored = error instanceof ApiError && error.code === "stale-state" ? error.extensions.seq : undefined;
              if (typeof stored !== "number" || stored === s.seq) throw error;
              s.seq = s.highest = stored;
            }
          }
        },
        // Nobody will be here to read the stored number, so this one names all it can be. It is one request, because two
        // can arrive in the wrong order, and the last draft be refused on both.
        leave() {
          void put(s.seq, s.highest).catch(() => undefined);
          s.highest++;
        },
      });
    };
    if (pause) s.waiting = { timer: setTimeout(send, DRAFT_PAUSE_MS), send };
    else send();
  };

  return {
    changed(state, action) {
      const typed = action.type === "draft" || action.type === "checkDraft";
      // What the service has refused is known only when the save is sent. A finish is saved before anything after it is
      // recorded, because the service counts the finished questions' events then.
      const practice = JSON.stringify(practiceStateOf(state, queue));
      keep(PRACTICE, practice, (seq, upToSeq) => api.savePracticeState(learnerId, seq, practiceStateOf(state, queue), upToSeq), { pause: typed, stays: action.type === "finish" });
      for (const run of state.checkRuns) {
        if (!isUnfinished(run) && !slots.has(run.id)) continue;
        const resume = queue.isRefused(run.id) ? null : checkResumeOf(run);
        if (resume) {
          keep(run.id, JSON.stringify(resume), (seq, upToSeq) => api.saveCheckResume(learnerId, run.id, seq, resume, upToSeq), { pause: typed });
        } else {
          const s = slot(run.id);
          cancel(s); // the service clears it when the run moves on, finishes, or ends
          s.latest = null;
          s.saved = null;
        }
      }
    },
    flush: () => slots.forEach((s) => s.waiting?.send()),
    adopt: (run) => {
      cancel(slot(run.id));
      start(run.id, run.resumeSeq, checkResumeOf(runOf(run)));
    },
    stop: () => slots.forEach(cancel),
  };
}
