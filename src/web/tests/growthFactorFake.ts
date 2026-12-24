// What the service gives for the growth factor of a change in percent (specs/090), for the fake API.
import { judgeDecimal, type TopicFake } from "./topicFake";

const after = (a: number, b: number) => (b === 2 ? 100 - a : 100 + a);

export const growthFactor: TopicFake = {
  form: "growth-factor",
  skill: "numbers.growth-factors",
  name: { nb: "Vekstfaktor", en: "Growth factors" },
  questions: { "growth-factor-small": [25, 1], "growth-factor-medium": [15, 2], "growth-factor-large": [4, 1] },
  prompt: ({ a, b }) => `growth(${b === 2 ? "-" : "+"}${a}%)`,
  representation: "growth-bar",
  steps({ a, b }) {
    const n = after(a, b);
    const x = String(n / 100);
    const way = b === 2 ? "Down" : "Up";
    return [
      [{ a, b }, `explain.growth.start${way}`, { a }],
      [{ a, b, after: n }, `explain.growth.after${way}`, { a, n }],
      [{ a, b, after: n, x }, "explain.growth.solved", { n, x }],
    ];
  },
  answer: ({ a, b }) => ({ kind: "decimal", value: after(a, b), denominator: 100 }),
  judge({ a, b }, text) {
    const n = after(a, b);
    const way = b === 2 ? -1 : 1;
    const { status, code, values } = judgeDecimal("growth", [], n / 100, text, (is) =>
      is(a) || is(a / 100) ? "part"
      : is((200 - n) / 100) ? "direction"
      : is(n) ? "percent"
      : (a < 10 && is(1 + (way * a) / 10)) || is(1 + (way * a) / 1000) ? "place"
      : [0.001, 0.1].some((m) => is(n * m)) ? "point"
      : "generic",
    );
    return { status, code, values: status === "invalid-response" ? values : { ...values, a, b } };
  },
};
