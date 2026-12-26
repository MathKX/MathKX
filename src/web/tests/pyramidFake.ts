// What the service gives for the volume of a pyramid (specs/107), for the fake API: c high, on a rectangle a long and b wide.
import { judgeWhole, type TopicFake } from "./topicFake";

const box = ({ a, b, c }: { a: number; b: number; c?: number }) => a * b * (c ?? 0);

export const pyramid: TopicFake = {
  form: "pyramid-volume",
  skill: "geometry.pyramid-volume",
  name: { nb: "Volum av en pyramide", en: "The volume of a pyramid" },
  questions: { "pyramid-square": [5, 5, 6], "pyramid-rectangle": [6, 4, 9], "pyramid-any-height": [9, 4, 7] }, // 50, 72, and 84
  prompt: ({ a, b, c }) => `pyramid(${a}, ${b}, ${c})`,
  representation: "pyramid-box",
  steps(q) {
    const { a, b, c } = q;
    const [base, all] = [a * b, box(q)];
    return [
      [{ base }, "explain.pyramid.base", { a, b, g: base }],
      [{ base, box: all }, "explain.pyramid.box", { g: base, c, p: all }],
      [{ base, box: all, x: all / 3 }, "explain.pyramid.solved", { p: all, x: all / 3 }],
    ];
  },
  answer: (q) => ({ kind: "integer", value: box(q) / 3 }),
  judge(q, text) {
    const { a, b, c } = q;
    const slip = (v: number) => (v === box(q) ? "box" : v * 2 === box(q) ? "half" : v === a * b ? "base" : v === a + b + c ? "added" : "generic");
    return judgeWhole("pyramid", ["cm³", "cm3", "cm^3"], box(q) / 3, text, slip, { a, b, c });
  },
};
