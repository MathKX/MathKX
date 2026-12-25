// What the service gives for multiplying two-digit numbers (specs/096), for the fake API.
import { judgeWhole, type TopicFake } from "./topicFake";

const parts = ({ a, b }: { a: number; b: number }) => {
  const down = a % 10;
  return { x: a * b, down, ones: down * b, tens: (a - down) * b };
};

export const twoDigitProduct: TopicFake = {
  form: "two-digit-product",
  skill: "numbers.multiplying-two-digit-numbers",
  name: { nb: "Gange tosifrede tall", en: "Multiplying two-digit numbers" },
  questions: { "two-digit-product-small": [12, 4], "two-digit-product-medium": [23, 4], "two-digit-product-large": [67, 8] }, // 48, 92, and 536
  prompt: ({ a, b }) => `${a} · ${b}`,
  representation: "split-rectangle",
  steps(q) {
    const { x, down, ones, tens } = parts(q);
    return [
      [{ tens }, "explain.twoProd.tens", { m: q.a - down, b: q.b, t: tens }],
      [{ tens, ones }, "explain.twoProd.ones", { m: down, b: q.b, e: ones }],
      [{ tens, ones, x }, "explain.twoProd.solved", { t: tens, e: ones, x }],
    ];
  },
  answer: (q) => ({ kind: "integer", value: parts(q).x }),
  judge(q, text) {
    const { x, down, ones, tens } = parts(q);
    const slip = (v: number) =>
      v === q.a + q.b ? "added"
      : ones >= 10 && v === tens + (ones % 10) ? "carry"
      : ones >= 10 && [tens * 10 + ones, tens * 100 + ones].includes(v) ? "joined"
      : [tens, ones, tens + down, q.a - down + ones].includes(v) ? "part"
      : Math.abs(v - x) === q.a ? "once"
      : "generic";
    return judgeWhole("twoprod", [], x, text, slip, { a: q.a, b: q.b });
  },
};
