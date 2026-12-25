// What the service gives for units of area (specs/106), for the fake API: the area a in the unit b, written in the unit c, each unit by
// the side of its square in millimetres.
import { judgeWhole, type TopicFake } from "./topicFake";

const SIDES: Record<number, string> = { 1: "mm", 10: "cm", 100: "dm", 1000: "m" };
const written = (n: number) => (n < 10000 ? String(n) : String(n).replace(/\B(?=(\d{3})+$)/g, "\u00a0"));
const sideOf = ({ b, c }: { b: number; c: number }) => Math.max(b, c) / Math.min(b, c);
const answerOf = (q: { a: number; b: number; c: number }) => (q.b > q.c ? q.a * sideOf(q) ** 2 : q.a / sideOf(q) ** 2);

export const areaUnit: TopicFake = {
  form: "area-unit",
  skill: "geometry.area-units",
  name: { nb: "Arealenheter", en: "Units of area" },
  questions: { "area-to-smaller": [4, 100, 10], "area-to-larger": [600, 1, 10], "area-two-steps": [30000, 10, 1000], "area-two-steps-down": [2, 1000, 10] }, // 400, 6, 3, and 20 000
  prompt: ({ a, b, c }) => `areaunit(${a}, ${b}, ${c})`,
  representation: "area-grid",
  steps(q) {
    const { a, b, c } = q;
    const [side, x] = [sideOf(q), answerOf(q)];
    const squares = side ** 2;
    const units = { big: SIDES[Math.max(b, c)] ?? "", small: SIDES[Math.min(b, c)] ?? "" };
    return [
      [{ side }, "explain.areaUnit.start", { ...units, f: side }],
      [{ side, squares }, "explain.areaUnit.fill", { ...units, f: side, n: written(squares) }],
      [{ side, squares, x }, `explain.areaUnit.${b > c ? "times" : "divided"}`, { ...units, a: written(a), n: written(squares), x: written(x) }],
    ];
  },
  answer: (q) => ({ kind: "integer", value: answerOf(q) }),
  judge(q, text) {
    const { a, b, c } = q;
    const down = b > c;
    const zeros = (more: number, number: number) => more > number && /^10+$/.test(String(more / number));
    const slip = (v: number) => (v === a ? "same" : v === (down ? a * sideOf(q) : a / sideOf(q)) ? "length" : zeros(v, a) ? (down ? "factor" : "way") : zeros(a, v) ? (down ? "way" : "factor") : "generic");
    return judgeWhole("areaunit", [], answerOf(q), text.replace(/(\d)\s(?=\d{3})/g, "$1"), slip, { a, b, c });
  },
};
