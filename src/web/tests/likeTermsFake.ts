// What the service gives for collecting like terms (specs/087), for the fake API. A negative c subtracts the last term.
import { judgeWhole, type TopicFake } from "./topicFake";

export const likeTerms: TopicFake = {
  form: "like-terms",
  skill: "algebra.like-terms",
  name: { nb: "Trekke sammen ledd", en: "Collecting like terms" },
  questions: { "like-terms-small": [3, 4, 5], "like-terms-medium": [9, 2, -5], "like-terms-large": [4, 5, -10] }, // 8, 4, and -6
  prompt: ({ a, b, c }) => `${a}x + ${b} ${c < 0 ? "-" : "+"} ${Math.abs(c)}x = ?x + ${b}`,
  representation: "x-tiles",
  steps({ a, b, c }) {
    const [size, x, n] = [Math.abs(c), a + c, Math.min(a, -c)];
    const [tiles, grouped] = [{ a, b, c }, { a, b, c, grouped: 1 }];
    const values = { a, b, c: size };
    return c > 0
      ? [[tiles, "explain.likeTerms.startPlus", values], [grouped, "explain.likeTerms.group", { b }], [{ ...grouped, x }, "explain.likeTerms.solvedPlus", { ...values, x }]]
      : [
          [tiles, "explain.likeTerms.startMinus", values],
          [grouped, "explain.likeTerms.group", { b }],
          [{ ...grouped, crossed: n }, "explain.likeTerms.pairs", { n }],
          [{ ...grouped, crossed: n, x }, "explain.likeTerms.solvedMinus", { ...values, x }],
        ];
  },
  answer: ({ a, c }) => ({ kind: "integer", value: a + c }),
  judge: ({ a, b, c }, text) =>
    judgeWhole("liketerms", [], a + c, text, (v) =>
      v === a + b + c ? "constant"
      : v === a * c || (c < 0 && v === -a * c) ? "multiplied"
      : v === a || v === c || (c < 0 && (v === -a || v === -c)) ? "one"
      : c < 0 && v === a - c ? "added"
      : c < 0 && v === -a - c ? "sign"
      : "generic",
    ),
};
