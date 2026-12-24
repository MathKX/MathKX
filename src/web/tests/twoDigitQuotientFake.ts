// What the service gives for dividing larger numbers (specs/098), for the fake API.
import { judgeWhole, type TopicFake } from "./topicFake";

const parts = ({ a, b }: { a: number; b: number }) => {
  const x = a / b;
  const ones = x % 10;
  return { x, ones, tens: x - ones };
};

export const twoDigitQuotient: TopicFake = {
  form: "two-digit-quotient",
  skill: "numbers.dividing-larger-numbers",
  name: { nb: "Dele større tall", en: "Dividing larger numbers" },
  questions: { "two-digit-quotient-small": [48, 4], "two-digit-quotient-medium": [96, 4], "two-digit-quotient-large": [156, 4] }, // 12, 24, and 39
  prompt: ({ a, b }) => `${a} : ${b}`,
  representation: "split-quotient",
  steps(q) {
    const { x, ones, tens } = parts(q);
    const { a, b } = q;
    const held = { large: tens * b, small: ones * b };
    return [
      [held, "explain.twoQuot.split", { a, m: tens * b, n: ones * b, b }],
      [{ ...held, tens }, "explain.twoQuot.tens", { m: tens * b, b, t: tens }],
      [{ ...held, tens, ones }, "explain.twoQuot.ones", { m: ones * b, b, e: ones }],
      [{ ...held, tens, ones, x }, "explain.twoQuot.solved", { t: tens, e: ones, x }],
    ];
  },
  answer: (q) => ({ kind: "integer", value: parts(q).x }),
  judge(q, text) {
    const { x, ones, tens } = parts(q);
    const slip = (v: number) =>
      v === q.a * q.b ? "times"
      : v === tens || v === ones ? "part"
      : Math.floor(q.a / 10) % q.b > 0 && v === tens + Math.floor((q.a % 10) / q.b) ? "regroup"
      : v === tens * 10 + ones ? "joined"
      : Math.abs(v - x) === 10 ? "ten"
      : Math.abs(v - x) === 1 ? "near"
      : "generic";
    return judgeWhole("twoquot", [], x, text, slip, { a: q.a, b: q.b });
  },
};
