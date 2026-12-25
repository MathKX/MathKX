// What the service gives for division with a remainder (specs/097), for the fake API.
import { judgeWhole, type TopicFake } from "./topicFake";

const parts = ({ a, b }: { a: number; b: number }) => ({ x: a % b, groups: Math.floor(a / b), used: a - (a % b) });

export const divisionRemainder: TopicFake = {
  form: "division-remainder",
  skill: "numbers.division-with-remainder",
  name: { nb: "Deling med rest", en: "Division with a remainder" },
  questions: { "division-remainder-small": [17, 5], "division-remainder-medium": [38, 7], "division-remainder-large": [47, 3] }, // 2, 3, and 2
  prompt: ({ a, b }) => `remainder(${a}, ${b})`,
  representation: "remainder-bar",
  steps(q) {
    const { x, groups, used } = parts(q);
    const { a, b } = q;
    return [
      [{ a, b }, "explain.remainder.start", { a, b }],
      [{ a, b, groups, used }, "explain.remainder.groups", { n: groups, b, u: used, m: used + b }],
      [{ a, b, groups, used, x }, "explain.remainder.solved", { a, u: used, x }],
    ];
  },
  answer: (q) => ({ kind: "integer", value: parts(q).x }),
  judge(q, text) {
    const { x, groups, used } = parts(q);
    const slip = (v: number) => (v === groups ? "count" : v === used ? "used" : v >= q.b ? "large" : v === 0 ? "none" : v === q.b - x ? "missing" : "generic");
    return judgeWhole("rem", [], x, text, slip, { a: q.a, b: q.b });
  },
};
