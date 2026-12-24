// What the service gives for subtracting two-digit numbers (specs/095), for the fake API.
import { judgeWhole, type TopicFake } from "./topicFake";

const parts = ({ a, b }: { a: number; b: number }) => {
  const [ones, down] = [b % 10, a % 10];
  return { x: a - b, ones, down, missing: Math.max(0, ones - down), low: a - b + ones };
};

export const twoDigitDifference: TopicFake = {
  form: "two-digit-difference",
  skill: "numbers.subtracting-two-digit-numbers",
  name: { nb: "Trekke fra tosifrede tall", en: "Subtracting two-digit numbers" },
  questions: { "two-digit-difference-small": [57, 23], "two-digit-difference-medium": [52, 28], "two-digit-difference-large": [125, 58] }, // 34, 24, and 67
  prompt: ({ a, b }) => `${a} − ${b}`,
  representation: "jumps-back",
  steps(q) {
    const { x, ones, down, missing, low } = parts(q);
    const tens = [{ low }, "explain.twoDiff.tens", { a: q.a, n: q.b - ones, m: low }] as const;
    if (missing === 0 || down === 0) return [[...tens], [{ low, x }, "explain.twoDiff.solved", { m: low, n: ones, x }]];
    const ten = low - down;
    return [
      [...tens],
      [{ low, ten }, "explain.twoDiff.toTen", { e: ones, m: low, n: down, t: ten }],
      [{ low, ten, x }, "explain.twoDiff.solvedFromTen", { t: ten, n: missing, x }],
    ];
  },
  answer: (q) => ({ kind: "integer", value: parts(q).x }),
  judge(q, text) {
    const { x, ones, missing, low } = parts(q);
    const slip = (v: number) =>
      v === q.a + q.b ? "added"
      : Math.abs(v - x) === 10 ? "ten"
      : v === low || v === q.a - ones ? "part"
      : missing > 0 && v === x + 2 * missing ? "ones"
      : Math.abs(v - x) === 1 ? "near"
      : "generic";
    return judgeWhole("twodiff", [], x, text, slip, { a: q.a, b: q.b });
  },
};
