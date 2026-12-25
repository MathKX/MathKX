// What the service gives for where a line crosses the x-axis (specs/104), for the fake API: the line is y = ax + b.
import { judgeWhole, type TopicFake } from "./topicFake";

const zeroOf = ({ a, b }: { a: number; b: number }) => -b / a;
const term = (a: number) => `${a < 0 ? "−" : ""}${Math.abs(a)}x`;

export const lineZero: TopicFake = {
  form: "line-zero",
  skill: "functions.line-zero",
  name: { nb: "Nullpunkt", en: "Where a line crosses the x-axis" },
  questions: { "line-zero-small": [2, -10], "line-zero-medium": [3, 12], "line-zero-large": [-2, 14] }, // 5, -4, and 7
  prompt: ({ a, b }) => `zero(y = ${a}x ${b < 0 ? "-" : "+"} ${Math.abs(b)})`,
  representation: "line-axes",
  steps(q) {
    const { a, b } = q;
    const [right, x] = [-b, zeroOf(q)];
    return [
      [{ a, b }, "explain.lineZero.start", { e: `${term(a)}\u00a0${b < 0 ? "−" : "+"}\u00a0${Math.abs(b)}` }],
      [{ a, b, right }, `explain.lineZero.${b < 0 ? "add" : "take"}`, { n: Math.abs(b), t: term(a), r: right }],
      [{ a, b, right, x }, "explain.lineZero.solved", { a, x }],
    ];
  },
  answer: (q) => ({ kind: "integer", value: zeroOf(q) }),
  judge(q, text) {
    const { a, b } = q;
    const slip = (v: number) => (v === b / a ? "sign" : v === b ? "intercept" : v === -b ? "undivided" : v === a ? "slope" : v === -b - a ? "minus" : "generic");
    return judgeWhole("zero", [], zeroOf(q), text, slip, { a, b });
  },
};
