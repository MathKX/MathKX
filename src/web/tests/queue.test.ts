// The write queue (specs/007 research R11; T048), with fake timers.
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import { ApiError } from "../src/api/types";
import { createQueue, type Refusal, type Save, type WriteQueue } from "../src/state/queue";
import type { Write } from "../src/state/writes";

let n = 0;
const event = (deliveryId: string): Write => ({ writeId: `w${++n}`, kind: "event", deliveryId, event: { type: "ended" } });
const question = (id: string, checkRunId?: string): Write => ({
  writeId: `w${++n}`,
  kind: "delivery",
  id,
  purpose: checkRunId ? "check" : "practice",
  identity: { definitionId: "d", version: 1 },
  startedAt: "2026-12-01T10:00:00.000Z",
  ...(checkRunId ? { checkRunId, position: 1 } : {}),
});
const run = (id: string): Write => ({ writeId: `w${++n}`, kind: "check-run", id, checkId: "c", checkVersion: 1, skillId: "s", questions: [], startedAt: "2026-12-01T10:00:00.000Z" });
const view = (): Write => ({ writeId: `w${++n}`, kind: "lesson-view", lessonId: "l", language: "nb", at: "2026-12-01T10:00:00.000Z" });
const idsOf = (writes: Write[]) => writes.map((w) => w.writeId);
const refusal = (write: Write, code = "invalid-write") => new ApiError(422, code, "Refused.", { writeId: write.writeId });

const saving = (send: () => Promise<void>, rest: Partial<Save> = {}): Save => ({ send, leave: () => undefined, ...rest });

/** Lets every promise that is ready settle, without moving the clock. */
const settle = () => vi.advanceTimersByTimeAsync(0);

describe("the write queue", () => {
  let sent: string[][];
  let answer: (writes: Write[]) => Promise<void>;
  let retrying: boolean[];
  let refused: Refusal[];
  let signedOut: number;
  let sameLearner: boolean;
  let queue: WriteQueue;

  beforeEach(() => {
    vi.useFakeTimers();
    sent = [];
    retrying = [];
    refused = [];
    signedOut = 0;
    sameLearner = true;
    answer = async () => undefined;
    queue = createQueue({
      sendWrites: (writes) => {
        sent.push(idsOf(writes));
        return answer(writes);
      },
      onRetrying: (value) => retrying.push(value),
      onRefused: (value) => refused.push(value),
      onSignedOut: () => signedOut++,
      renewToken: async () => sameLearner,
    });
  });
  afterEach(() => void vi.useRealTimers());

  it("sends at once, keeps the order, and sends what waited together, 50 at a time", async () => {
    const writes = Array.from({ length: 121 }, () => event("a"));
    queue.add(writes.slice(0, 1));
    expect(sent).toEqual([idsOf(writes.slice(0, 1))]); // in the same turn: the page may be going away
    for (const write of writes.slice(1)) queue.add([write]);
    await settle();

    expect(sent.map((batch) => batch.length)).toEqual([1, 50, 50, 20]);
    expect(sent.flat()).toEqual(idsOf(writes));
    expect(queue.size()).toBe(0);
  });

  it("sends an answer alone, after the writes before it and before those after it", async () => {
    const order: string[] = [];
    answer = async (writes) => void order.push(...idsOf(writes));
    const [first, second, third] = [event("a"), event("a"), event("a")];
    queue.add([first, second]);
    const result = queue.submit("a", async () => {
      order.push("answer");
      return "judged";
    });
    queue.add([third]);

    await expect(result).resolves.toBe("judged");
    await settle();
    expect(order).toEqual([first.writeId, second.writeId, "answer", third.writeId]);
  });

  it("tries again with the same IDs after 1, 2, 4, then every 8 seconds, and says so until it succeeds", async () => {
    const failures = [new ApiError(0, "unreachable", ""), new ApiError(503, "error", ""), new ApiError(408, "error", ""), new ApiError(429, "error", ""), new TypeError("fetch failed")];
    answer = async () => {
      const next = failures.shift();
      if (next) throw next;
    };
    const write = event("a");
    queue.add([write]);
    await settle();
    expect(retrying).toEqual([true]);

    for (const [tries, delay] of [1000, 2000, 4000, 8000, 8000].entries()) {
      await vi.advanceTimersByTimeAsync(delay - 1);
      expect(sent).toHaveLength(tries + 1);
      await vi.advanceTimersByTimeAsync(1);
      expect(sent).toHaveLength(tries + 2);
    }
    expect(sent.every((batch) => batch.join() === write.writeId)).toBe(true);
    expect(retrying).toEqual([true, false]);
    expect(refused).toEqual([]);
    expect(queue.size()).toBe(0);
  });

  it("tries an answer again with the same request", async () => {
    let tries = 0;
    const result = queue.submit("a", async () => {
      if (++tries < 3) throw new ApiError(0, "unreachable", "");
      return tries;
    });
    await vi.advanceTimersByTimeAsync(3000);
    await expect(result).resolves.toBe(3);
  });

  it("lets a refused write and the later ones about the same question go, says so once, and sends the rest", async () => {
    const [before, bad, sameQuestion, other, seen] = [event("a"), event("b"), event("b"), event("c"), view()];
    answer = async (writes) => {
      if (writes.includes(bad)) throw refusal(bad);
    };
    queue.add([before, bad, sameQuestion, other, seen]);
    await settle();

    expect(sent).toEqual([idsOf([before, bad, sameQuestion, other, seen]), idsOf([before, other, seen])]);
    expect(refused).toEqual([{ code: "invalid-write", about: ["b"] }]);
    expect(retrying).toEqual([]);
    expect(queue.isRefused("b")).toBe(false); // the question itself is stored
  });

  it("lets everything about a refused question or run go, now and later, its answers too", async () => {
    const [bad, inRun, onQuestion, other] = [run("r"), question("q", "r"), event("q"), event("a")];
    answer = async (writes) => {
      if (writes.includes(bad)) throw refusal(bad, "unknown-check");
    };
    queue.add([bad, inRun, onQuestion, other]);
    const answered = queue.submit("q", async () => "never sent");
    await expect(answered).rejects.toMatchObject({ status: 422 });
    await settle();
    queue.add([event("q"), question("q2", "r"), event("q2")]);
    await expect(queue.submit("q2", async () => "never sent")).rejects.toMatchObject({ status: 422 });
    await settle();

    expect(sent.at(-1)).toEqual([other.writeId]);
    expect(refused).toHaveLength(1);
    expect(queue.isRefused("q")).toBe(true);
    expect(queue.size()).toBe(0);
  });

  it("finds a refused write the answer does not name", async () => {
    const [good, bad, also] = [event("a"), event("b"), event("c")];
    answer = async (writes) => {
      if (writes.includes(bad)) throw new ApiError(413, "error", "");
    };
    queue.add([good, bad, also]);
    await settle();

    expect(sent).toEqual([idsOf([good, bad, also]), [good.writeId], [bad.writeId], [also.writeId]]);
    expect(refused).toEqual([{ code: "error", about: ["b"] }]);
  });

  it("rejects a refused answer and goes on", async () => {
    const result = queue.submit("a", async () => {
      throw new ApiError(422, "not-current", "");
    });
    const after = event("c");
    queue.add([after]);
    await expect(result).rejects.toMatchObject({ code: "not-current" });
    await settle();
    expect(refused).toEqual([{ code: "not-current", about: ["a"] }]);
    expect(sent).toEqual([[after.writeId]]);
  });

  it("stops on a 401, keeps the writes but not an answer, and goes on when the learner is back", async () => {
    let out = true;
    answer = async () => {
      if (out) throw new ApiError(401, "signed-out", "");
    };
    const write = event("a");
    queue.add([write]);
    const answered = expect(queue.submit("a", async () => "never sent")).rejects.toMatchObject({ status: 401 });
    await settle();
    await answered;
    await vi.advanceTimersByTimeAsync(60_000);
    expect(signedOut).toBe(1);
    expect(sent).toHaveLength(1);
    expect(queue.size()).toBe(1);

    out = false;
    queue.resume();
    await settle();
    expect(sent).toEqual([[write.writeId], [write.writeId]]);
    expect(queue.size()).toBe(0);
  });

  it("takes a new anti-forgery token and tries again, and stops when the session is another learner's", async () => {
    let expired = true;
    answer = async () => {
      if (expired) throw new ApiError(400, "csrf", "");
    };
    const write = event("a");
    queue.add([write]);
    await settle();
    expired = false;
    await vi.advanceTimersByTimeAsync(1000);
    expect(sent).toEqual([[write.writeId], [write.writeId]]);
    expect(refused).toEqual([]);

    expired = true;
    sameLearner = false;
    queue.add([event("a")]);
    await settle();
    expect(signedOut).toBe(1);
  });

  it("replaces a save that has not been sent, keeps it after the writes before it, and lets a refused one go quietly", async () => {
    const order: string[] = [];
    let release = () => undefined as void;
    answer = async (writes) => {
      order.push(...idsOf(writes));
      if (order.length === 1) await new Promise<void>((resolve) => (release = resolve));
    };
    const [first, second] = [event("a"), event("a")];
    queue.add([first]);
    queue.save("practice", saving(async () => void order.push("old")));
    queue.add([second]);
    queue.save("practice", saving(async () => {
      order.push("new");
      throw new ApiError(422, "not-current", "");
    }));
    release();
    await settle();

    expect(order).toEqual([first.writeId, second.writeId, "new"]);
    expect(refused).toEqual([]);
    expect(queue.size()).toBe(0);
  });

  it("keeps a save that stays, in its place, when a newer one follows, also when it has to be tried again", async () => {
    const order: string[] = [];
    let fails = 1;
    const write = event("a");
    queue.save("practice", saving(async () => {
      if (fails-- > 0) throw new ApiError(0, "unreachable", "");
      order.push("finish");
    }, { stays: true }));
    queue.add([write]);
    answer = async (writes) => void order.push(...idsOf(writes));
    queue.save("practice", saving(async () => void order.push("later")));
    await vi.advanceTimersByTimeAsync(1000);
    expect(order).toEqual(["finish", write.writeId, "later"]);
  });

  it("says so when a save is refused for what it holds, and not when the record has moved on from it", async () => {
    for (const code of ["not-current", "run-over", "unknown-run", "unknown-delivery", "invalid-state"]) {
      queue.save("practice", saving(async () => {
        throw new ApiError(422, code, "");
      }));
      await settle();
    }
    expect(refused).toEqual([{ code: "invalid-state", about: [] }]);
    expect(queue.size()).toBe(0);
  });

  it("sends what waits behind the request under way when the page may be going away, in one turn, and keeps it", async () => {
    const left: string[] = [];
    const waiting: (() => void)[] = [];
    answer = () => new Promise<void>((resolve) => waiting.push(resolve));
    const [first, second, third] = [event("a"), event("a"), event("a")];
    queue.add([first]);
    queue.add([second]);
    const result = queue.submit("a", async () => {
      left.push("answer");
      return "judged";
    });
    queue.add([third]);
    queue.save("practice", { send: async () => void left.push("save"), leave: () => void left.push("save, leaving") });

    queue.leave();
    // The write under way goes again, before the one that follows it: its ID keeps it from being applied twice.
    expect(sent).toEqual([[first.writeId], [first.writeId, second.writeId], [third.writeId]]);
    expect(left).toEqual(["answer", "save, leaving"]);
    expect(queue.size()).toBe(5);

    answer = async () => undefined;
    waiting.forEach((resolve) => resolve());
    await expect(result).resolves.toBe("judged");
    await settle();
    expect(left.at(-1)).toBe("save"); // the page lived on
    expect(queue.size()).toBe(0);
  });

  it("drains: waits for the queue to empty, or says how much is left when the time is up", async () => {
    await expect(queue.drain(5000)).resolves.toBe(0);

    let release = () => undefined as void;
    answer = () => new Promise<void>((resolve) => (release = resolve));
    queue.add([event("a")]);
    const emptied = queue.drain(5000);
    await vi.advanceTimersByTimeAsync(4000);
    release();
    await settle();
    await expect(emptied).resolves.toBe(0);

    answer = async () => {
      throw new ApiError(0, "unreachable", "");
    };
    queue.add([event("a"), event("b")]);
    const left = queue.drain(5000);
    await vi.advanceTimersByTimeAsync(5000);
    await expect(left).resolves.toBe(2);
  });

  it("sends nothing more once closed", async () => {
    answer = async () => {
      throw new ApiError(0, "unreachable", "");
    };
    queue.add([event("a")]);
    await settle();
    queue.close();
    await vi.advanceTimersByTimeAsync(60_000);
    expect(sent).toHaveLength(1);
    expect(queue.size()).toBe(0);
  });
});
