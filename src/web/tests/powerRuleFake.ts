// What the service gives for powers multiplied or divided (specs/085), for the fake API. A negative c divides.
import { judgeWhole, type TopicFake } from "./topicFake";

export const powerRule: TopicFake = {
  form: "power-rule",
  skill: "numbers.power-rules",
  name: { nb: "Gange og dele potenser", en: "Multiplying and dividing powers" },
  questions: { "power-rule-small": [2, 3, 4], "power-rule-medium": [3, 7, 3], "power-rule-large": [5, 6, -2] }, // 7, 10, and 4
  prompt: ({ a, b, c }) => (c < 0 ? `${a}^${b} : ${a}^${-c}` : `${a}^${b} · ${a}^${c}`),
  representation: "factor-rows",
  steps({ a, b, c }) {
    const [n, x] = [Math.abs(c), b + c];
    const rows = { base: a, first: b, second: n, divide: c < 0 ? 1 : 0 };
    return c < 0
      ? [[rows, "explain.powerRule.startOver", { a }], [{ ...rows, crossed: n }, "explain.powerRule.crossOver", { a, n }], [{ ...rows, crossed: n, x }, "explain.powerRule.solvedOver", { b, n, x }]]
      : [[rows, "explain.powerRule.startTimes", { a }], [{ ...rows, counted: 1 }, "explain.powerRule.countTimes", { b, n }], [{ ...rows, counted: 1, x }, "explain.powerRule.solvedTimes", { b, n, x }]];
  },
  answer: ({ b, c }) => ({ kind: "integer", value: b + c }),
  judge: ({ a, b, c }, text) =>
    judgeWhole("powrule", [], b + c, text, (v) =>
      c > 0 && v === b * c ? "multiplied"
      : c > 0 && Math.abs(v) === Math.abs(b - c) ? "subtracted"
      : c < 0 && v === b / -c ? "divided"
      : c < 0 && v === b - c ? "added"
      : v === b || v === Math.abs(c) ? "one"
      : v === a ** (b + c) ? "value"
      : "generic",
    ),
};
