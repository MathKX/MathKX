// What the service gives for adding two-digit numbers (specs/094), for the fake API.
import { judgeWhole, type TopicFake } from "./topicFake";

const parts = ({ a, b }: { a: number; b: number }) => {
  const ones = (a % 10) + (b % 10);
  return { x: a + b, ones, tens: a + b - ones };
};

export const twoDigitSum: TopicFake = {
  form: "two-digit-sum",
  skill: "numbers.adding-two-digit-numbers",
  name: { nb: "Legge sammen tosifrede tall", en: "Adding two-digit numbers" },
  questions: { "two-digit-sum-small": [24, 35], "two-digit-sum-medium": [38, 45], "two-digit-sum-large": [67, 58] }, // 59, 83, and 125
  prompt: ({ a, b }) => `${a} + ${b}`,
  representation: "tens-and-ones",
  steps(q) {
    const { x, tens, ones } = parts(q);
    return [
      [{ tens }, "explain.twoSum.tens", { m: q.a - (q.a % 10), n: q.b - (q.b % 10), t: tens }],
      [{ tens, ones }, "explain.twoSum.ones", { m: q.a % 10, n: q.b % 10, e: ones }],
      [{ tens, ones, x }, "explain.twoSum.solved", { t: tens, e: ones, x }],
    ];
  },
  answer: (q) => ({ kind: "integer", value: parts(q).x }),
  judge(q, text) {
    const { x, tens, ones } = parts(q);
    const { a, b } = q;
    return judgeWhole("twosum", [], x, text, (v) =>
      ones >= 10 && v === x - 10 ? "carry"
      : ones >= 10 && v === tens * 10 + ones ? "joined"
      : [tens, ones, x - (a % 10), x - (b % 10), a + (b % 10), b + (a % 10)].includes(v) ? "part"
      : v === Math.abs(a - b) ? "subtracted"
      : Math.abs(v - x) === 1 ? "near"
      : "generic",
    );
  },
};
