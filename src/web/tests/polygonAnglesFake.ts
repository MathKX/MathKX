// What the service gives for the angles of a polygon (specs/102), for the fake API: a sides, and in b what is asked for or known.
import { judgeWhole, type TopicFake } from "./topicFake";

const angles = ({ a, b }: { a: number; b: number }) => {
  const [t, s] = [a - 2, (a - 2) * 180];
  return { t, s, x: b === 0 ? s : b === 1 ? s / a : s - b };
};

export const polygonAngles: TopicFake = {
  form: "polygon-angles",
  skill: "geometry.polygon-angles",
  name: { nb: "Vinkler i mangekanter", en: "Angles in polygons" },
  questions: { "polygon-sum": [5, 0], "polygon-each": [8, 1], "polygon-last": [4, 290] }, // 540, 135, and 70 degrees
  prompt: ({ a, b }) => (b === 0 ? `polygon(${a} sides, sum)` : b === 1 ? `polygon(regular, ${a} sides, each)` : `polygon(${a} sides, last after ${b})`),
  representation: "polygon-fan",
  steps(q) {
    const { a, b } = q;
    const { t, s, x } = angles(q);
    const split = a === 4 ? "explain.poly.splitOne" : "explain.poly.split";
    const fan = { sides: a, triangles: t };
    if (b === 0) return [[fan, split, { a, t }], [{ ...fan, x }, "explain.poly.solvedSum", { t, x }]];
    return [
      [fan, split, { a, t }],
      [{ ...fan, altogether: s }, "explain.poly.sum", { t, s }],
      b === 1 ? [{ ...fan, altogether: s, x }, "explain.poly.solvedEach", { a, s, x }] : [{ ...fan, altogether: s, x }, "explain.poly.solvedLast", { b, s, x }],
    ];
  },
  answer: (q) => ({ kind: "integer", value: angles(q).x }),
  judge(q, text) {
    const { a, b } = q;
    const { t, s, x } = angles(q);
    const from = (v: number, sum: number) => (b === 0 ? v === sum : b === 1 ? v * a === sum : v === sum - b);
    const slip = (v: number) =>
      v === t ? "triangles"
      : b !== 0 && v === s ? "sum"
      : b > 1 && v === b ? "known"
      : b === 1 && from(v, 360) ? "outside"
      : b === 0 && v === 360 ? "turn"
      : from(v, a * 180) ? "all"
      : from(v, s + 180) || from(v, s - 180) ? "count"
      : b > 1 && v * a === s ? "even"
      : "generic";
    return judgeWhole("polygon", ["°", "grader", "degrees"], x, text, slip, { a, b });
  },
};
