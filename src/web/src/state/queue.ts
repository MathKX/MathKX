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
/** A replaceable save: a newer one with the same key takes the place of one that has not been sent. */
interface SaveItem {
  type: "save";
  key: string;
  send(): Promise<void>;
}
type Item = WriteItem | SubmissionItem | SaveItem;

export interface Refusal {
  code: string;
  /** The delivery or run the refused write was about, if any. */
  about: string[];
}

export interface QueueOptions {
  sendWrites(writes: Write[]): Promise<void>;
  /** "Could not be saved", while what is first in the queue is being tried again. */
  onRetrying(retrying: boolean): void;
  /** Some work could not be saved, and is not tried again. Never called for a save. */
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
  save(key: string, send: () => Promise<void>): void;
  size(): number;
  /** Tries again now, rather than at the next delay. */
  flush(): void;
  /** Waits for the queue to empty, at most `timeoutMs`; gives how many changes are left. */
  drain(timeoutMs: number): Promise<number>;
  pause(): void;
  resume(): void;
  /** Forgets everything: the learner signed out. */
  close(): void;
  /** Whether the service refused the delivery or run itself, so nothing about it can be saved. */
  isRefused(id: string): boolean;
  /** How many of the delivery's events were refused: the service has that many fewer. */
  refusedEvents(deliveryId: string): number;
}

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
  let paused = false;
  let failures = 0;
  let limit = BATCH;
  let timer: ReturnType<typeof setTimeout> | null = null;
  let waiting: (() => void)[] = [];
  const refused = new Set<string>();
  const refusedEvents = new Map<string, number>();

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
    for (const item of dropped) {
      if (item.type === "submission") refuseAnswer(item, code);
      else if (item.type === "write" && item.write.kind === "event") refusedEvents.set(item.write.deliveryId, (refusedEvents.get(item.write.deliveryId) ?? 0) + 1);
    }
    options.onRefused({ code, about });
  };

  /** The first item, or the run of writes at the front. */
  const front = (): Item[] => {
    if (items[0]?.type !== "write") return items.slice(0, 1);
    const end = items.findIndex((i) => i.type !== "write");
    return items.slice(0, Math.min(limit, end < 0 ? items.length : end));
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
      if (save?.type === "save" && items.some((i) => i !== save && i.type === "save" && i.key === save.key)) items = items.filter((i) => i !== save); // a newer one follows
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
      items = items.filter((i) => i !== first); // screen state only, and the service has moved on from it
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
      const sent = front();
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
    save(key, send) {
      // One under way is left to finish; the newer one follows it.
      items = items.filter((item, index) => item.type !== "save" || item.key !== key || (index === 0 && busy));
      items.push({ type: "save", key, send });
      void pump();
    },
    size: () => items.length,
    flush() {
      stopTimer();
      void pump();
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
    refusedEvents: (deliveryId) => refusedEvents.get(deliveryId) ?? 0,
  };
}
