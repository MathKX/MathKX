// What the service gives for sides of similar triangles (specs/099), for the fake API.
import { judgeWhole, type TopicFake } from "./topicFake";

const pair = ({ a, b, c = 0 }: { a: number; b: number; c?: number }) => ({ c, x: (b * c) / a, k: Math.max(a, c) / Math.min(a, c) });

export const similarTriangles: TopicFake = {
  form: "similar-triangles",
  skill: "geometry.similar-triangles",
  name: { nb: "Formlike trekanter", en: "Similar triangles" },
  questions: { "similar-triangles-small": [4, 6, 12], "similar-triangles-medium": [20, 12, 5], "similar-triangles-large": [8, 10, 12] }, // 18, 3, and 15
  prompt: ({ a, b, c }) => `similar(${a}, ${b}, ${c})`,
  representation: "similar-pair",
  steps(q) {
    const { a, b } = q;
    const { c, x, k } = pair(q);
    const [sides, times, way] = [{ a, b, c }, String(k), c > a ? "Up" : "Down"];
    return [
      [sides, "explain.similar.pair", { a, c }],
      [{ ...sides, times }, `explain.similar.times${way}`, { a, c, k: times }],
      [{ ...sides, times, x }, `explain.similar.solved${way}`, { b, k: times, x }],
    ];
  },
  answer: (q) => ({ kind: "integer", value: pair(q).x }),
  judge(q, text) {
    const { a, b } = q;
    const { c, x, k } = pair(q);
    const slip = (v: number) =>
      v === b + c - a ? "added"
      : v === k ? "factor"
      : v * c === b * a ? "direction"
      : [a, b, c].includes(v) ? "given"
      : v === b * c ? "product"
      : "generic";
    return judgeWhole("similar", ["cm"], x, text, slip, { a, b });
  },
};
