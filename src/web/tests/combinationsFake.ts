// What the service gives for the number of combinations (specs/084), for the fake API. With two kinds of things, c is 1.
import { judgeWhole, type TopicFake } from "./topicFake";

export const combinations: TopicFake = {
  form: "combinations",
  skill: "statistics.counting-combinations",
  name: { nb: "Antall kombinasjoner", en: "Counting combinations" },
  questions: { "combinations-small": [4, 3, 1], "combinations-medium": [5, 7, 1], "combinations-large": [4, 3, 2] }, // 12, 35, and 24 ways
  prompt: ({ a, b, c }) => `ways(${a} sweaters, ${b} trousers${c > 1 ? `, ${c} hats` : ""})`,
  representation: "choice-grid",
  steps({ a, b, c }) {
    const p = a * b;
    if (c === 1) {
      const known = { first: a, second: b };
      return [[known, "explain.combo.startTwo", { a, b }], [{ ...known, each: b }, "explain.combo.eachTwo", { b }], [{ ...known, each: b, x: p }, "explain.combo.solvedTwo", { a, b, x: p }]];
    }
    const known = { first: a, second: b, third: c };
    return [[known, "explain.combo.startThree", { a, b }], [{ ...known, pair: p }, "explain.combo.pairThree", { a, b, p }], [{ ...known, pair: p, x: p * c }, "explain.combo.solvedThree", { c, p, x: p * c }]];
  },
  answer: ({ a, b, c }) => ({ kind: "integer", value: a * b * c }),
  judge: ({ a, b, c }, text) =>
    judgeWhole("combo", [], a * b * c, text, (v) =>
      v === (c === 1 ? a + b : a + b + c) ? "added"
      : v === a || v === b || (c > 1 && v === c) ? "one"
      : c > 1 && [a * b, a * c, b * c].includes(v) ? "pair"
      : c > 1 && [a * b + c, a * c + b, b * c + a].includes(v) ? "partly"
      : v === 2 * a * b * c ? "twice"
      : "generic",
    ),
};
