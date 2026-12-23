// What the service gives for a number outside brackets (specs/089), for the fake API. A negative b is subtracted.
import { judgeWhole, type TopicFake } from "./topicFake";

const factors = (n: number) => Array.from({ length: n }, (_, i) => i + 1).filter((d) => n % d === 0);
const shared = (a: number, b: number) => factors(a).filter((d) => b % d === 0);
const greatest = (a: number, b: number) => Math.max(...shared(a, b));

export const factorOut: TopicFake = {
  form: "factor-out",
  skill: "algebra.factorizing",
  name: { nb: "Sette utenfor en parentes", en: "Factorizing" },
  questions: { "factor-out-small": [6, 10], "factor-out-medium": [12, 18], "factor-out-large": [20, -12] }, // 2, 6, and 4
  prompt: ({ a, b }) => `${a}x ${b < 0 ? "-" : "+"} ${Math.abs(b)}`,
  representation: "factor-box",
  steps({ a, b }) {
    const [n, x] = [Math.abs(b), greatest(a, b)];
    const listed = { a, b, of: [a, n], lists: [factors(a), factors(n)] };
    return [
      [{ a, b }, "explain.factorOut.start", { a, n }],
      [listed, "explain.factorOut.lists", { a, n }],
      [{ ...listed, common: shared(a, b), first: a / x, last: b / x, x }, "explain.factorOut.solved", { x }],
    ];
  },
  answer: ({ a, b }) => ({ kind: "integer", value: greatest(a, b) }),
  judge({ a, b }, text) {
    const x = greatest(a, b);
    return judgeWhole("outside", [], x, text, (v) =>
      v === -x ? "sign" : v >= 1 && x % v === 0 ? "smaller" : v === a + b ? "collected" : v > 1 && (a % v === 0 || b % v === 0) ? "oneSide" : "generic",
    );
  },
};
