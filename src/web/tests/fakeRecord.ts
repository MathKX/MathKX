// The profile's record as the service keeps it (specs/007 contracts/api.md "The record"), in memory, for component tests.
// It applies writes once by their ID, judges answers through the fake API, moves check runs on, and keeps the resume
// states by number, as RecordWriter and ResumeStates do. The service's own rules are tested in the backend.
import {
  ApiError,
  type CheckResumeDto,
  type GuestRecordDto,
  type Identity,
  type ImportResultDto,
  type InstanceDto,
  type LadderEntry,
  type PracticeStateDto,
  type ProfileRecordDto,
  type ValidationResponse,
} from "../src/api/types";
import type { CheckQuestionRef } from "../src/state/checks";
import { answerValueOf, type Delivery, type Event } from "../src/state/observations";
import type { Write } from "../src/state/writes";

interface StoredRun {
  id: string;
  checkId: string;
  checkVersion: number;
  skillId: string;
  questions: CheckQuestionRef[];
  deliveries: Delivery[];
  position: number;
  switchAt: number | null;
  startedAt: string;
  finishedAt?: string;
  endedAt?: string;
  resume: CheckResumeDto | null;
  resumeSeq: number;
}

/** As saved, with the events of a finished session's questions counted. */
type StoredPractice = Omit<PracticeStateDto, "session"> & Pick<ProfileRecordDto, "session">;

export interface FakeRecord {
  deliveries: Delivery[];
  lessonViews: ProfileRecordDto["lessonViews"];
  checkRuns: StoredRun[];
  practice: { state: StoredPractice; seq: number } | null;
  /** Refuse a write with this code, as the service would; the batch is then not applied. */
  refuse: ((write: Write) => string | undefined) | null;
  read(): Omit<ProfileRecordDto, "learnerId">;
  write(writes: Write[]): void;
  /** Adds the record's items, marked as guest work, and takes over its screen. `leaveOut` of them are refused. */
  importGuest(writeId: string, guest: GuestRecordDto): ImportResultDto;
  leaveOut: number;
  submit(deliveryId: string, submissionId: string, originalText: string, judge: (identity: Identity) => Promise<ValidationResponse>): Promise<ValidationResponse>;
  savePractice(baseSeq: number, state: PracticeStateDto, upToSeq?: number): { seq: number };
  saveResume(runId: string, baseSeq: number, resume: CheckResumeDto, upToSeq?: number): { seq: number };
}

export function createFakeRecord(resolve: (identity: Identity) => InstanceDto, ladderOf: (skillId: string) => LadderEntry[]): FakeRecord {
  const applied = new Set<string>();
  const imports = new Map<string, ImportResultDto>();
  const responses = new Map<string, ValidationResponse>();
  const refused = (code: string, extensions: Record<string, unknown> = {}) => new ApiError(422, code, "Refused.", extensions);
  const all = () => [...record.deliveries, ...record.checkRuns.flatMap((r) => r.deliveries)];
  const runOfDelivery = (id: string) => record.checkRuns.find((r) => r.deliveries.some((d) => d.id === id));
  const isOver = (run: StoredRun) => run.finishedAt !== undefined || run.endedAt !== undefined;

  /** The question is the run's current one, or the code that says why it takes nothing more. */
  const closed = (deliveryId: string): string | undefined => {
    const run = runOfDelivery(deliveryId);
    if (!run) return undefined;
    if (isOver(run)) return "run-over";
    return run.deliveries[run.position - 1]?.id === deliveryId ? undefined : "not-current";
  };
  const moveOn = (run: StoredRun) => {
    run.resume = null;
    if (run.position >= run.questions.length) run.finishedAt = new Date().toISOString();
    else run.position++;
  };

  const apply = (write: Write): string | undefined => {
    switch (write.kind) {
      case "delivery": {
        const instance = resolve(write.identity);
        const delivery: Delivery = {
          id: write.id,
          instance: {
            definitionId: write.identity.definitionId,
            version: write.identity.version,
            ...(write.identity.seed === undefined ? {} : { seed: write.identity.seed }),
            validatorName: instance.validator.name,
            validatorVersion: instance.validator.version,
            a: instance.a,
            b: instance.b,
            ...(instance.c === undefined ? {} : { c: instance.c }),
            ...(instance.d === undefined ? {} : { d: instance.d }),
            ...(instance.form && instance.form !== "addition" ? { form: instance.form } : {}),
          },
          purpose: write.purpose,
          provenance: "own",
          startedAt: write.startedAt,
          events: [],
          ...(write.originLessonId ? { originLessonId: write.originLessonId } : {}),
          ...(write.repeatOf ? { repeatOf: write.repeatOf } : {}),
          ...(write.repeatReason ? { repeatReason: write.repeatReason } : {}),
        };
        if (write.checkRunId === undefined) {
          record.deliveries.push(delivery);
          return undefined;
        }
        const run = record.checkRuns.find((r) => r.id === write.checkRunId);
        if (!run) return "unknown-run";
        if (isOver(run)) return "run-over";
        if (write.position !== run.position || run.deliveries.length !== run.position - 1) return "invalid-write";
        run.deliveries.push(delivery);
        return undefined;
      }
      case "event": {
        const delivery = all().find((d) => d.id === write.deliveryId);
        if (!delivery) return "unknown-delivery";
        const code = closed(write.deliveryId);
        if (code) return code;
        delivery.events = [...delivery.events, write.event];
        const run = runOfDelivery(write.deliveryId);
        if (run && write.event.type === "skipped") moveOn(run);
        return undefined;
      }
      case "lesson-view":
        record.lessonViews.push({ lessonId: write.lessonId, language: write.language as "nb" | "en", at: write.at });
        return undefined;
      case "check-run":
        for (const run of record.checkRuns) {
          if (run.skillId !== write.skillId || isOver(run)) continue;
          run.endedAt = write.startedAt;
          run.resume = null;
        }
        record.checkRuns.push({
          id: write.id,
          checkId: write.checkId,
          checkVersion: write.checkVersion,
          skillId: write.skillId,
          questions: write.questions,
          deliveries: [],
          position: 1,
          switchAt: null,
          startedAt: write.startedAt,
          resume: null,
          resumeSeq: 0,
        });
        return undefined;
      case "check-run-change": {
        const run = record.checkRuns.find((r) => r.id === write.runId);
        if (!run) return "unknown-run";
        if (isOver(run)) return "run-over";
        if (write.switchAt !== undefined) run.switchAt ??= write.switchAt;
        if (write.finishedAt !== undefined || (write.position !== undefined && write.position > run.position)) {
          if (!run.deliveries[run.position - 1]?.events.some((e) => e.type === "submission")) return "invalid-write";
          moveOn(run);
        }
        return undefined;
      }
    }
  };

  const shown = (submissionId: string | null) => (submissionId === null ? null : (responses.get(submissionId) ?? null));

  const record: FakeRecord = {
    deliveries: [],
    lessonViews: [],
    checkRuns: [],
    practice: null,
    refuse: null,
    leaveOut: 0,
    importGuest(writeId, guest) {
      const stored = imports.get(writeId);
      if (stored) return stored;
      const asGuests = (d: Delivery): Delivery => ({ ...d, provenance: "guest-import" });
      const added = guest.deliveries.slice(record.leaveOut);
      record.deliveries.push(...added.map(asGuests));
      record.lessonViews.push(...guest.lessonViews);
      for (const { resume, ...run } of guest.checkRuns) {
        const { result, ...screen } = resume ?? { result: null };
        record.checkRuns.push({ ...run, deliveries: run.deliveries.map(asGuests), resume: "draft" in screen ? { ...screen, position: run.position, shownSubmissionId: result?.submissionId ?? null } : null, resumeSeq: 0 });
      }
      const screen = { draft: guest.draft, helpOpen: guest.helpOpen, helpStep: guest.helpStep, explanationOpen: guest.explanationOpen, explanationStep: guest.explanationStep };
      record.practice ??= { state: { ...screen, skillId: guest.skillId, ladder: guest.ladder, currentDeliveryId: guest.currentDeliveryId, shownSubmissionId: null, resumable: guest.resumable, session: { current: guest.session.current, last: null } }, seq: 1 };
      const result = { added: added.length + guest.lessonViews.length + guest.checkRuns.length, leftOut: record.leaveOut };
      imports.set(writeId, result);
      return result;
    },
    read() {
      const state = record.practice?.state;
      return structuredClone({
        practiceStateSeq: record.practice?.seq ?? 0,
        skillId: state?.skillId ?? null,
        ladder: { entries: state?.skillId ? ladderOf(state.skillId) : [], current: state?.ladder.current ?? null, pending: state?.ladder.pending ?? null },
        currentDeliveryId: state?.currentDeliveryId ?? null,
        draft: state?.draft ?? "",
        helpOpen: state?.helpOpen ?? false,
        helpStep: state?.helpStep ?? -1,
        explanationOpen: state?.explanationOpen ?? false,
        explanationStep: state?.explanationStep ?? -1,
        shownResult: shown(state?.shownSubmissionId ?? null),
        resumable: state?.resumable ?? null,
        session: state?.session ?? { current: [], last: null },
        deliveries: record.deliveries,
        lessonViews: record.lessonViews,
        checkRuns: record.checkRuns.map(({ resume, ...run }) => {
          if (!resume) return { ...run, resume: null };
          const { shownSubmissionId, position, ...screen } = resume;
          const supported = run.switchAt !== null && position >= run.switchAt;
          return { ...run, resume: { ...screen, shownResult: supported ? shown(shownSubmissionId) : null } };
        }),
      });
    },
    write(writes) {
      const before = structuredClone({ deliveries: record.deliveries, lessonViews: record.lessonViews, checkRuns: record.checkRuns });
      for (const write of writes) {
        if (applied.has(write.writeId)) continue;
        const code = record.refuse?.(write) ?? apply(write);
        if (code !== undefined) {
          Object.assign(record, before);
          throw refused(code, { writeId: write.writeId });
        }
      }
      for (const write of writes) applied.add(write.writeId);
    },
    async submit(deliveryId, submissionId, originalText, judge) {
      const stored = responses.get(submissionId);
      if (stored) return stored;
      const delivery = all().find((d) => d.id === deliveryId);
      if (!delivery) throw refused("unknown-delivery");
      const code = closed(deliveryId);
      if (code) throw refused(code);
      const { definitionId, version, seed } = delivery.instance;
      const response = { ...(await judge(seed === undefined ? { definitionId, version } : { definitionId, version, seed })), submissionId };
      responses.set(submissionId, response);
      const event: Event =
        response.status === "invalid-response"
          ? { type: "input-guidance", submissionId, originalText, code: response.code }
          : { type: "submission", submissionId, originalText, value: answerValueOf(response), status: response.status, code: response.code };
      delivery.events = [...delivery.events, event];
      const run = runOfDelivery(deliveryId);
      if (run && event.type === "submission" && (run.switchAt === null || run.position < run.switchAt)) moveOn(run);
      return response;
    },
    savePractice(baseSeq, state, upToSeq = baseSeq) {
      const seq = record.practice?.seq ?? 0;
      if (seq < baseSeq || seq > upToSeq) throw new ApiError(409, "stale-state", "Stale.", { seq });
      const finished = state.session.last?.questions ?? [];
      const named = [...state.session.current, state.currentDeliveryId, state.resumable?.deliveryId, ...finished.map((q) => q.id)].filter((id): id is string => typeof id === "string");
      if (named.some((id) => !record.deliveries.some((d) => d.id === id))) throw refused("unknown-delivery");
      if (state.draft.length > 1000) throw refused("invalid-state");
      const { last } = state.session;
      const before = record.practice?.state.session.last;
      const counted = (q: (typeof finished)[number]) => {
        const known = before && before.finishedAt === last?.finishedAt ? before.questions.find((k) => k.id === q.id) : undefined;
        return { ...q, events: known?.events ?? record.deliveries.find((d) => d.id === q.id)!.events.length };
      };
      record.practice = { state: structuredClone({ ...state, session: { ...state.session, last: last && { ...last, questions: last.questions.map(counted) } } }), seq: seq + 1 };
      return { seq: seq + 1 };
    },
    saveResume(runId, baseSeq, resume, upToSeq = baseSeq) {
      const run = record.checkRuns.find((r) => r.id === runId);
      if (!run) throw refused("unknown-run");
      if (isOver(run)) throw refused("run-over");
      if (resume.position !== run.position) throw refused("not-current");
      if (run.resumeSeq < baseSeq || run.resumeSeq > upToSeq) throw new ApiError(409, "stale-state", "Stale.", { seq: run.resumeSeq });
      run.resume = structuredClone(resume);
      return { seq: ++run.resumeSeq };
    },
  };
  return record;
}
