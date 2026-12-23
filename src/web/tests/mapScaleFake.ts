// What the service gives for the scale of a map or a drawing (specs/082), for the fake API.
import { decimalText, spacedNumber } from "../src/components/math/Decimals";
import { judgeDecimal, type FakeStep, type TopicFake } from "./topicFake";

const PAPER = 2;
/** What 1 cm on paper is in reality, in hundredths of the unit: m for a drawing and km for a map. */
const perCm = (b: number) => (b < 1000 ? b : b / 1000);
const onPaper = (a: number, b: number, c: number) => (c === PAPER ? (100 * a) / b : a);

export const mapScale: TopicFake = {
  form: "map-scale",
  skill: "numbers.map-scale",
  name: { nb: "Målestokk", en: "Map scale" },
  questions: { "map-scale-small": [7, 200, 1], "map-scale-medium": [6, 50000, 1], "map-scale-large": [2250, 25000, 2] }, // 14 m, 3 km, 9 cm
  prompt: ({ a, b, c }) => (c === PAPER ? `paper(real ${a} m, scale 1:${b})` : `real(paper ${a} cm, scale 1:${b})`),
  representation: "scale-ruler",
  steps({ a, b, c }) {
    const plan = b < 1000;
    const kind = plan ? "Plan" : "Map";
    const scale = spacedNumber(b);
    const each = decimalText(perCm(b));
    const paper = onPaper(a, b, c);
    const real = decimalText(perCm(b) * paper);
    const known = { scale, plan: plan ? 1 : 0, unit: plan ? "m" : "km", ...(c === PAPER ? { real } : { paper }) };
    const last: FakeStep =
      c === PAPER
        ? [{ ...known, each, paper, x: paper }, `explain.mapScale.paper${kind}`, { r: real, k: each, x: paper }]
        : [{ ...known, each, real, x: real }, `explain.mapScale.real${kind}`, { a: paper, k: each, x: real }];
    return [[known, `explain.mapScale.start${kind}`, { s: scale }], [{ ...known, each }, `explain.mapScale.each${kind}`, { s: scale, k: each, ...(plan ? {} : { m: spacedNumber(b / 100) }) }], last];
  },
  answer: ({ a, b, c }) => ({ kind: "decimal", value: onPaper(a, b, c) * (c === PAPER ? 100 : perCm(b)), denominator: 100 }),
  judge({ a, b, c }, text) {
    const each = perCm(b) / 100;
    const paper = onPaper(a, b, c);
    const real = paper * each;
    const answer = c === PAPER ? paper : real;
    return judgeDecimal("scale", [], answer, text, (is) => {
      const smaller = is(paper * b) || (b >= 1000 && is(real * 1000));
      return c !== PAPER && smaller ? "unit"
        : c !== PAPER && is(paper / each) ? "divided"
        : c !== PAPER && is(paper + each) ? "added"
        : c === PAPER && (smaller || is(real)) ? "real"
        : c === PAPER && is(real * each) ? "multiplied"
        : is(each) ? "one"
        : [0.01, 0.1, 10, 100].some((n) => is(answer * n)) ? "point"
        : "generic";
    });
  },
};
