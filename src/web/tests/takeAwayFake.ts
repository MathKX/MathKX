// What the service gives for subtraction within 20 (specs/093), for the fake API.
import { judgeWhole, type TopicFake } from "./topicFake";

const overTen = (a: number, b: number) => (a > 10 && a - b < 10 ? a - 10 : 0);

export const takeAway: TopicFake = {
  form: "take-away",
  skill: "numbers.subtraction-within-20",
  name: { nb: "Subtraksjon opp til 20", en: "Subtraction within 20" },
  questions: { "take-away-small": [7, 3], "take-away-medium": [17, 4], "take-away-large": [13, 5] }, // 4, 13, and 8
  prompt: ({ a, b }) => `${a} − ${b}`,
  representation: "counters-crossed",
  steps({ a, b }) {
    const [x, m] = [a - b, overTen(a, b)];
    if (m === 0) {
      return [
        [{ all: a, gone: 0 }, "explain.away.start", { a }],
        [{ all: a, gone: b }, "explain.away.take", { b }],
        [{ all: a, gone: b, x }, "explain.away.solved", { a, b, x }],
      ];
    }
    return [
      [{ all: a, gone: m }, "explain.away.toTen", { a, m }],
      [{ all: a, gone: b }, "explain.away.rest", { b, m, n: b - m }],
      [{ all: a, gone: b, x }, "explain.away.solvedFromTen", { a, b, n: b - m, x }],
    ];
  },
  answer: ({ a, b }) => ({ kind: "integer", value: a - b }),
  judge({ a, b }, text) {
    const [x, m] = [a - b, overTen(a, b)];
    return judgeWhole("away", [], x, text, (v) => (v === a + b ? "added" : m > 0 && v === 10 + b - m ? "ones" : Math.abs(v - x) === 1 ? "near" : "generic"), { a, b });
  },
};
