// What the service gives for two equations with two unknowns (specs/092), for the fake API. A b below 0 stands for |b|x − y = d.
import { judgeWhole, type TopicFake } from "./topicFake";

const worked = ({ a, b, c = 0, d = 0 }: { a: number; b: number; c?: number; d?: number }) => {
  const [total, wrong] = b < 0 ? [c + d, c - d] : [c - d, c + d];
  const x = total / (a - b);
  return { count: a - b, total, wrong, x, y: c - a * x, c, d };
};

export const equationPair: TopicFake = {
  form: "equation-pair",
  skill: "algebra.equation-pairs",
  name: { nb: "To likninger med to ukjente", en: "Two equations with two unknowns" },
  questions: { "equation-pair-small": [1, -1, 10, 4], "equation-pair-medium": [2, -3, 11, 4], "equation-pair-large": [3, 1, 19, 9] }, // 7, 3, and 5
  prompt: (q) => {
    const x = (n: number) => `${n === 1 ? "" : n}x`;
    return `${x(q.a)} + y = ${worked(q).c}, ${x(Math.abs(q.b))} ${q.b < 0 ? "-" : "+"} y = ${worked(q).d}, x = ?`;
  },
  representation: "equation-columns",
  steps(q) {
    const { count, total, x } = worked(q);
    const add = q.b < 0;
    const combine = add ? "add" : "subtract";
    return [
      [{ combine }, `explain.pair.start${add ? "Add" : "Subtract"}`, {}],
      [{ combine, count, amount: total }, `explain.pair.${add ? "added" : "subtracted"}`, { m: count, n: total }],
      [{ combine, count, amount: total, x }, "explain.pair.solved", { m: count, n: total, x }],
    ];
  },
  answer: (q) => ({ kind: "integer", value: worked(q).x }),
  judge(q, text) {
    const { total, wrong, x, y, c, d } = worked(q);
    const is = (v: number, n: number, by: number) => by !== 0 && v * by === n;
    return judgeWhole("pair", [], x, text, (v) =>
      v === y ? "other"
      : v === total ? "undivided"
      : v === wrong || is(v, wrong, q.a + q.b) ? "wrongway"
      : is(v, c, q.a) || is(v, d, Math.abs(q.b)) ? "ignored"
      : "generic",
    );
  },
};
