// What the service gives for the volume of a cylinder (specs/079), for the fake API.
import { decimalText } from "../src/components/math/Decimals";
import { judgeDecimal, type FakeStep, type TopicFake } from "./topicFake";

const radiusOf = (a: number, c: number) => (c === 2 ? a : a / 2);

export const cylinder: TopicFake = {
  form: "cylinder-volume",
  skill: "geometry.cylinder-volume",
  name: { nb: "Volumet av en sylinder", en: "The volume of a cylinder" },
  questions: { "cylinder-volume-small": [4, 5, 2], "cylinder-volume-medium": [7, 4, 2], "cylinder-volume-large": [6, 8, 1] }, // 251.2, 615.44, 226.08
  prompt: ({ a, b, c }) => `volume(cylinder, ${c === 2 ? "radius" : "diameter"} ${a}, height ${b})`,
  representation: "cylinder-base",
  steps({ a, b, c }) {
    const r = radiusOf(a, c);
    const g = decimalText(314 * r * r);
    const x = decimalText(314 * r * r * b);
    const known = c === 2 ? { height: b, radius: r } : { diameter: a, height: b, radius: r };
    const first: FakeStep[] =
      c === 2
        ? [[known, "explain.cylinder.startRadius", { a, b }]]
        : [
            [{ diameter: a, height: b }, "explain.cylinder.startDiameter", { a, b }],
            [known, "explain.cylinder.radius", { a, r }],
          ];
    return [...first, [{ ...known, bottom: g }, "explain.cylinder.bottom", { r, g }], [{ ...known, bottom: g, x }, "explain.cylinder.solved", { b, g, x }]];
  },
  answer: ({ a, b, c }) => ({ kind: "decimal", value: 314 * radiusOf(a, c) ** 2 * b, denominator: 100 }),
  judge({ a, b: h, c }, text) {
    const r = radiusOf(a, c);
    const cubes = r * r * h;
    return judgeDecimal("cyl", ["cm^3", "cm³", "cm3"], (314 * cubes) / 100, text, (is, v) =>
      is(6.28 * r * h) ? "side"
      : is(3.14 * r * h) ? "once"
      : is(12.56 * cubes) ? "diameter"
      : is(3.14 * r * r) ? "base"
      : is(cubes) ? "pi"
      : is(3 * cubes) ? "three"
      : is(3.14 * r * r + h) ? "added"
      : [0.0314, 0.314, 31.4, 314].some((n) => is(n * cubes)) ? "point"
      : (v >= 3.1 * cubes && v <= 3.15 * cubes) || is(Math.round(3.14 * cubes)) ? "near"
      : "generic");
  },
};
