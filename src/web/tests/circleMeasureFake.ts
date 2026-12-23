// What the service gives for a circle's diameter or radius from its circumference (specs/078), for the fake API.
import { decimalText } from "../src/components/math/Decimals";
import { judgeDecimal, type FakeStep, type TopicFake } from "./topicFake";

const answerOf = (a: number, b: number) => a / 314 / b;

export const circleMeasure: TopicFake = {
  form: "circle-diameter",
  skill: "geometry.circle-diameter",
  name: { nb: "Finn diameteren fra omkretsen", en: "The diameter from the circumference" },
  questions: { "circle-diameter-small": [3140, 1], "circle-diameter-medium": [4710, 1], "circle-diameter-large": [2512, 2] }, // 10, 15, 4
  prompt: ({ a, b }) => `${b === 2 ? "radius" : "diameter"}(circle, circumference ${decimalText(a)})`,
  representation: "circle-measure",
  steps({ a, b }) {
    const around = decimalText(a);
    const d = a / 314;
    const known = { around, times: "3.14" };
    const start: FakeStep[] = [
      [{ around }, "explain.circleMeasure.start", { c: around }],
      [known, "explain.circleMeasure.times", { c: around }],
    ];
    return b === 1
      ? [...start, [{ ...known, diameter: d, x: d }, "explain.circleMeasure.solved", { c: around, d }]]
      : [...start, [{ ...known, diameter: d }, "explain.circleMeasure.diameter", { c: around, d }], [{ ...known, diameter: d, radius: d / 2, x: d / 2 }, "explain.circleMeasure.radius", { d, x: d / 2 }]];
  },
  answer: ({ a, b }) => ({ kind: "decimal", value: answerOf(a, b) * 100, denominator: 100 }),
  judge({ a, b }, text) {
    const answer = answerOf(a, b);
    const around = a / 100;
    return judgeDecimal("cdiam", ["cm"], answer, text, (is, v) =>
      is(b === 2 ? answer * 2 : answer / 2) ? "other"
      : is(around * 3.14) || is((around * 3.14) / b) ? "multiplied"
      : [around / 3, around / 3 / b].some((q) => [10, 100, 1000].some((n) => is(Math.round(q * n) / n) || is(Math.floor(q * n) / n))) ? "three"
      : is(around - 3.14) || is((around - 3.14) / b) ? "subtracted"
      : [0.01, 0.1, 10, 100].some((n) => is(answer * n)) ? "point"
      : v * 3.15 >= 3.14 * answer && v * 3.1 <= 3.14 * answer ? "near"
      : "generic");
  },
};
