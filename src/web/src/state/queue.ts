// The write queue of a signed-in learner's tab (specs/007 research R11): one ordered queue, in memory only. Writes go
// together, up to 50 at a time; an answer, and a save of the resume state, goes alone, after everything before it. What
// may pass later is tried again with the same IDs; what the service refuses is let go, so it holds up nothing else.
import { ApiError } from "../api/types";
import type { Write } from "./writes";

export const BATCH = 50;
export const RETRY_DELAYS = [1000, 2000, 4000, 8000];

interface WriteItem {
  type: "write";
  write: Write;
}
interface SubmissionItem {
  type: "submission";
  deliveryId: string;
  send(): Promise<unknown>;
  resolve(value: unknown): void;
  reject(error: unknown): void;
}
/** A replaceable save: a newer one with the same key takes the place of one that has not been sent, unless it `stays`. */
interface SaveItem extends Save {
  type: "save";
  key: string;
}
type Item = WriteItem | SubmissionItem | SaveItem;

export interface Save {
  send(): Promise<void>;
  /** Sends it without waiting for an answer, for `leave`. */
  leave(): void;
  stays?: boolean;
}

export interface Refusal {
  code: string;
  /** The delivery or run the refused write was about, if any. */
  about: string[];
}

export interface QueueOptions {
  sendWrites(writes: Write[]): Promise<void>;
  /** "Could not be saved", while what is first in the queue is being tried again. */
  onRetrying(retrying: boolean): void;
  /** Some work could not be saved, and is not tried again. Not called for a save the record has moved on from. */
  onRefused(refusal: Refusal): void;
  /** The session ended (401): the queue is paused, and keeps its writes. */
  onSignedOut(): void;
  /** Fetches a new anti-forgery token; false when the session is no longer this learner's. */
  renewToken(): Promise<boolean>;
}

export interface WriteQueue {
  add(writes: Write[]): void;
  /** Sends an answer alone, after the writes before it, and gives what the service answered. */
  submit<T>(deliveryId: string, send: () => Promise<T>): Promise<T>;
  save(key: string, save: Save): void;
  size(): number;
  /**
   * The page may be going away: tries again now, and sends what waits behind the request under way too, in order and
   * without waiting. It all stays in the queue, so a page that lives on sends it again; its IDs let that change nothing.
   */
  leave(): void;
  /** Waits for the queue to empty, at most `timeoutMs`; gives how many changes are left. */
  drain(timeoutMs: number): Promise<number>;
  pause(): void;
  resume(): void;
  /** Forgets everything: the learner signed out. */
  close(): void;
  /** Whether the service refused the delivery or run itself, so nothing about it can be saved. */
  isRefused(id: string): boolean;
}

/** A refused save with one of these is about what is gone, or was refused itself and told of then. */
const OBSOLETE = new Set(["not-current", "run-over", "unknown-run", "unknown-delivery"]);

const mayPass = (error: unknown) => !(error instanceof ApiError) || error.status === 0 || error.status >= 500 || error.status === 408 || error.status === 429;

/** The delivery and run a write is about. */
const idsOf = (write: Write): string[] => {
  switch (write.kind) {
    case "delivery":
      return write.checkRunId === undefined ? [write.id] : [write.id, write.checkRunId];
    case "event":
      return [write.deliveryId];
    case "check-run":
      return [write.id];
    case "check-run-change":
      return [write.runId];
    case "lesson-view":
      return [];
  }
};

export function createQueue(options: QueueOptions): WriteQueue {
  let items: Item[] = [];
  let busy = false;
  let underWay: Item[] = [];
  let paused = false;
  let failures = 0;
  let limit = BATCH;
  let timer: ReturnType<typeof setTimeout> | null = null;
  let waiting: (() => void)[] = [];
  const refused = new Set<string>();

  const wake = () => {
    if (items.length > 0 && !paused) return;
    const ready = waiting;
    waiting = [];
    ready.forEach((resolve) => resolve());
  };

  const stopTimer = () => {
    if (timer !== null) clearTimeout(timer);
    timer = null;
  };

  const setFailures = (n: number) => {
    const was = failures > 0;
    failures = n;
    if (was !== n > 0) options.onRetrying(n > 0);
  };

  const refuseAnswer = (item: SubmissionItem, code: string) => item.reject(new ApiError(422, code, "The answer was not recorded."));

  /** Lets a refused write go, and every later one about the same delivery or run (R11). */
  const letGo = (write: Write, code: string) => {
    const about = idsOf(write);
    const gone = new Set(about);
    if (write.kind === "delivery" || write.kind === "check-run") refused.add(write.id);
    const from = items.findIndex((i) => i.type === "write" && i.write === write);
    const dropped: Item[] = [];
    items = items.filter((item, index) => {
      if (index < from || item.type === "save") return true;
      const ids = item.type === "write" ? idsOf(item.write) : [item.deliveryId];
      if (index > from && !ids.some((id) => gone.has(id))) return true;
      if (item.type === "write" && item.write.kind === "delivery") {
        gone.add(item.write.id);
        refused.add(item.write.id);
      }
      dropped.push(item);
      return false;
    });
    for (const item of dropped) if (item.type === "submission") refuseAnswer(item, code);
    options.onRefused({ code, about });
  };

  /** What is sent together from `from` on: one item, or the writes there. */
  const together = (from: number): Item[] => {
    if (items[from]?.type !== "write") return items.slice(from, from + 1);
    const end = items.findIndex((i, index) => index > from && i.type !== "write");
    return items.slice(from, Math.min(from + limit, end < 0 ? items.length : end));
  };

  const sendFront = async (sent: Item[]): Promise<void> => {
    const [first] = sent;
    if (first?.type === "submission") first.resolve(await first.send());
    else if (first?.type === "save") await first.send();
    else await options.sendWrites(sent.flatMap((i) => (i.type === "write" ? [i.write] : [])));
  };

  /** What a failure means for the items that were sent. Returns whether to send again at once. */
  const onFailure = async (sent: Item[], error: unknown): Promise<boolean> => {
    if (sent.every((i) => !items.includes(i))) return true; // closed meanwhile
    if (error instanceof ApiError && error.status === 401) return signedOut();
    // The token is not the write's fault: with a new one for the same learner, the same write is tried again.
    const expired = error instanceof ApiError && error.code === "csrf";
    if (expired && !(await options.renewToken().catch(() => true))) return signedOut();
    if (expired || mayPass(error)) {
      const [save] = sent;
      if (save?.type === "save" && !save.stays && items.some((i) => i !== save && i.type === "save" && i.key === save.key)) items = items.filter((i) => i !== save); // a newer one follows
      setFailures(failures + 1);
      timer = setTimeout(() => {
        timer = null;
        void pump();
      }, RETRY_DELAYS[Math.min(failures, RETRY_DELAYS.length) - 1]);
      return false;
    }
    const { code, extensions } = error as ApiError;
    const [first] = sent;
    if (first?.type === "save") {
      items = items.filter((i) => i !== first);
      if (!OBSOLETE.has(code)) options.onRefused({ code, about: [] });
    } else if (first?.type === "submission") {
      items = items.filter((i) => i !== first);
      first.reject(error);
      options.onRefused({ code, about: [first.deliveryId] });
    } else {
      const writes = sent.flatMap((i) => (i.type === "write" ? [i.write] : []));
      const named = writes.find((w) => w.writeId === extensions.writeId) ?? (writes.length === 1 ? writes[0] : undefined);
      if (named) letGo(named, code);
      else limit = 1; // the answer names no write, so find it one at a time
    }
    setFailures(0);
    return true;
  };

  const signedOut = (): false => {
    paused = true;
    // An answer is the learner's to give again; everything else waits for them to sign in.
    const answers = items.filter((i) => i.type === "submission");
    items = items.filter((i) => i.type !== "submission");
    setFailures(0);
    answers.forEach((i) => i.reject(new ApiError(401, "signed-out", "Signed out.")));
    options.onSignedOut();
    return false;
  };

  const pump = async (): Promise<void> => {
    if (busy) return;
    busy = true;
    while (items.length > 0 && !paused && timer === null) {
      const sent = together(0);
      underWay = sent;
      try {
        await sendFront(sent); // the request starts in this turn: the page may be going away
        items = items.filter((i) => !sent.includes(i));
        setFailures(0);
      } catch (error) {
        if (!(await onFailure(sent, error))) break;
      }
      if (items.length === 0) limit = BATCH;
    }
    busy = false;
    underWay = [];
    wake();
  };

  return {
    add(writes) {
      for (const write of writes) {
        const ids = idsOf(write);
        if (!ids.some((id) => refused.has(id))) items.push({ type: "write", write });
        else if (write.kind === "delivery") refused.add(write.id); // said once already, when its run was refused
      }
      void pump();
    },
    submit<T>(deliveryId: string, send: () => Promise<T>) {
      return new Promise<T>((resolve, reject) => {
        const item: SubmissionItem = { type: "submission", deliveryId, send, resolve: (value) => resolve(value as T), reject };
        if (refused.has(deliveryId)) {
          refuseAnswer(item, "unknown-delivery");
          return;
        }
        items.push(item);
        void pump();
      });
    },
    save(key, save) {
      // One under way is left to finish; the newer one follows it.
      items = items.filter((item) => item.type !== "save" || item.key !== key || item.stays || underWay.includes(item));
      items.push({ ...save, type: "save", key });
      void pump();
    },
    size: () => items.length,
    leave() {
      if (paused) return;
      const before = underWay;
      stopTimer();
      void pump();
      for (let at = 0; at < items.length; ) {
        const next = together(at);
        at += next.length;
        const [first] = next;
        // A save tried again only now is left too: the service may have kept the one whose answer was lost.
        if (next.every((i) => (i.type === "save" ? before : underWay).includes(i))) continue;
        // Writes go with those under way before them, which may not have arrived.
        if (first?.type === "write") void options.sendWrites(next.flatMap((i) => (i.type === "write" ? [i.write] : []))).catch(() => undefined);
        else if (first?.type === "submission") void first.send().catch(() => undefined);
        else first?.leave();
      }
    },
    drain(timeoutMs) {
      stopTimer();
      void pump();
      if (items.length === 0 || paused) return Promise.resolve(items.length);
      return new Promise((resolve) => {
        const limitTimer = setTimeout(done, timeoutMs);
        function done() {
          clearTimeout(limitTimer);
          waiting = waiting.filter((w) => w !== done);
          resolve(items.length);
        }
        waiting.push(done);
      });
    },
    pause() {
      paused = true;
      stopTimer();
      wake();
    },
    resume() {
      paused = false;
      void pump();
    },
    close() {
      paused = true;
      stopTimer();
      items = [];
      failures = 0;
      wake();
    },
    isRefused: (id) => refused.has(id),
  };
}
