// What the service gives for multiplying two two-digit numbers (specs/100), for the fake API.
import { judgeWhole, type TopicFake } from "./topicFake";

const split = ({ a, b }: { a: number; b: number }) => {
  const [m, n, k, l] = [a - (a % 10), a % 10, b - (b % 10), b % 10];
  return { m, n, k, l, parts: [m * k, n * k, m * l, n * l] as const };
};

export const longProduct: TopicFake = {
  form: "long-product",
  skill: "numbers.two-digit-times-two-digit",
  name: { nb: "Gange to tosifrede tall", en: "Multiplying two two-digit numbers" },
  questions: { "long-product-small": [23, 14], "long-product-medium": [24, 36], "long-product-large": [58, 42] }, // 322, 864, and 2436
  prompt: ({ a, b }) => `${a} · ${b}`,
  representation: "four-parts",
  steps(question) {
    const { a, b } = question;
    const { m, n, k, l, parts: [p, q, r, s] } = split(question);
    const [upper, lower, x] = [[p, q], [r, s], a * b];
    const split4 = { across: [m, n], down: [k, l] };
    return [
      [split4, "explain.longProd.split", { a, m, n, b, k, l }],
      [{ ...split4, upper }, "explain.longProd.tens", { m, n, k, p, q, b }],
      [{ ...split4, upper, lower }, "explain.longProd.ones", { m, n, l, r, s, b }],
      [{ ...split4, upper, lower, x }, "explain.longProd.solved", { p, q, r, s, x }],
    ];
  },
  answer: ({ a, b }) => ({ kind: "integer", value: a * b }),
  judge(question, text) {
    const { a, b } = question;
    const { k, l, parts } = split(question);
    const x = a * b;
    const some = Array.from({ length: 14 }, (_, i) => parts.reduce((sum, part, j) => sum + (((i + 1) >> j) & 1) * part, 0));
    const slip = (v: number) =>
      v === a + b ? "added"
      : v === parts[0] + parts[3] ? "corners"
      : v === a * k ? "part"
      : v === a * (k / 10 + l) ? "place"
      : some.includes(v) ? "part"
      : v === x - parts[0] + parts[0] / 10 ? "zeros"
      : [10, 100].includes(Math.abs(v - x)) ? "sum"
      : "generic";
    return judgeWhole("longprod", [], x, text, slip, { a, b });
  },
};
