// What the service gives for expected numbers (specs/101), for the fake API: a red and b blue balls, and c draws.
import { judgeWhole, type TopicFake } from "./topicFake";

const draws = ({ a, b, c = 0 }: { a: number; b: number; c?: number }) => ({ c, n: a + b, k: c / (a + b), x: (a * c) / (a + b) });

export const expectedCount: TopicFake = {
  form: "expected-count",
  skill: "statistics.expected-number",
  name: { nb: "Forventet antall", en: "Expected number" },
  questions: { "expected-count-small": [3, 2, 50], "expected-count-medium": [2, 4, 180], "expected-count-large": [8, 12, 100] }, // 30, 60, and 40
  prompt: ({ a, b, c }) => `expected(${a} red, ${b} blue, ${c} draws)`,
  representation: "draws-bar",
  steps(q) {
    const { a } = q;
    const { c, n, k, x } = draws(q);
    const bar = { parts: n, marked: a };
    return [
      [bar, "explain.expect.share", { a, n, c }],
      [{ ...bar, each: k }, "explain.expect.part", { c, n, k }],
      [{ ...bar, each: k, x }, "explain.expect.solved", { a, k, x }],
    ];
  },
  answer: (q) => ({ kind: "integer", value: draws(q).x }),
  judge(q, text) {
    const { a, b } = q;
    const { c, k, x } = draws(q);
    const slip = (v: number) => (v === b * k ? "other" : v === k ? "part" : v * 2 === c ? "half" : v === a * c ? "times" : v * b === a * c ? "toOther" : v === a ? "balls" : "generic");
    return judgeWhole("expect", [], x, text, slip, { a, b });
  },
};
