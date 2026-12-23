// What the service gives for the area of a circle (specs/077), for the fake API.
import { decimalText } from "../src/components/math/Decimals";
import { judgeDecimal, type FakeStep, type TopicFake } from "./topicFake";

const radiusOf = (a: number, b: number) => (b === 2 ? a : a / 2);

export const circleArea: TopicFake = {
  form: "circle-area",
  skill: "geometry.circle-area",
  name: { nb: "Arealet av en sirkel", en: "The area of a circle" },
  questions: { "circle-area-small": [3, 2], "circle-area-medium": [11, 2], "circle-area-large": [8, 1] }, // 28.26, 379.94, 50.24
  prompt: ({ a, b }) => `area(circle, ${b === 2 ? "radius" : "diameter"} ${a})`,
  representation: "circle-sectors",
  steps({ a, b }) {
    const r = radiusOf(a, b);
    const half = decimalText(314 * r);
    const x = decimalText(314 * r * r);
    const known = b === 2 ? { radius: r } : { diameter: a, radius: r };
    const first: FakeStep[] =
      b === 2
        ? [[known, "explain.circleArea.startRadius", { a }]]
        : [
            [{ diameter: a }, "explain.circleArea.startDiameter", { a }],
            [known, "explain.circleArea.radius", { a, r }],
          ];
    return [...first, [{ ...known, half }, "explain.circleArea.sectors", { r, h: half }], [{ ...known, half, x }, "explain.circleArea.solved", { r, h: half, x }]];
  },
  answer: ({ a, b }) => ({ kind: "decimal", value: 314 * radiusOf(a, b) ** 2, denominator: 100 }),
  judge({ a, b }, text) {
    const r = radiusOf(a, b);
    return judgeDecimal("carea", ["cm^2", "cm²", "cm2"], (314 * r * r) / 100, text, (is, v) =>
      is(6.28 * r) ? "circumference"
      : is(3.14 * r) ? "once"
      : is(12.56 * r * r) ? "diameter"
      : is(r * r) ? "pi"
      : is(3 * r * r) ? "three"
      : is(31.4 * r * r) || is(0.314 * r * r) ? "point"
      : (v >= 3.1 * r * r && v <= 3.15 * r * r) || is(Math.round(3.14 * r * r)) ? "near"
      : "generic");
  },
};
