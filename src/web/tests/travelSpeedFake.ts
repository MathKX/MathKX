// What the service gives for the speed from a distance and a time (specs/081), for the fake API. The time, b, is in half hours.
import { decimalText } from "../src/components/math/Decimals";
import { isShort, judgeDecimal, type TopicFake } from "./topicFake";

export const travelSpeed: TopicFake = {
  form: "travel-speed",
  skill: "numbers.travel-speed",
  name: { nb: "Finn farten", en: "Find the speed" },
  questions: { "travel-speed-small": [180, 6], "travel-speed-medium": [360, 8], "travel-speed-large": [200, 5] }, // 60, 90, 80
  prompt: ({ a, b }) => `speed(${a} km, ${decimalText(50 * b)} h)`,
  representation: "road-speed",
  steps({ a, b }) {
    const t = decimalText(50 * b);
    const x = (2 * a) / b;
    const known = { distance: a, hours: t, whole: Math.floor(b / 2), half: b % 2 };
    if (b % 2 === 0) {
      return [
        [known, "explain.travelSpeed.start", { a, t }],
        [{ ...known, divide: b / 2 }, "explain.travelSpeed.divide", { a, t }],
        [{ ...known, divide: b / 2, speed: x, x }, "explain.travelSpeed.whole", { a, t, x }],
      ];
    }
    const each = a / b;
    return [
      [known, "explain.travelSpeed.start", { a, t }],
      [{ ...known, halves: b, each }, "explain.travelSpeed.halves", { a, t, n: b, r: each }],
      [{ ...known, halves: b, each, speed: x, x }, "explain.travelSpeed.half", { a, t, r: each, x }],
    ];
  },
  answer: ({ a, b }) => ({ kind: "decimal", value: (200 * a) / b, denominator: 100 }),
  judge({ a, b }, text) {
    const answer = (2 * a) / b;
    const hours = b / 2;
    const whole = Math.floor(hours);
    const half = whole !== hours;
    return judgeDecimal("kmh", ["km/t", "km/h"], answer, text, (is, v) =>
      half && is(answer / 2) ? "half"
      : half && (isShort(v, a / whole, 0) || isShort(v, a / (whole + 1), 0)) ? "rounded"
      : half && isShort(v, a / (whole + 0.3), 0) ? "minutes"
      : is(a * hours) ? "multiplied"
      : is(a - hours) ? "subtracted"
      : isShort(v, hours / a, 2) ? "swapped"
      : [0.01, 0.1, 10, 100].some((n) => is(answer * n)) ? "point"
      : "generic");
  },
};
