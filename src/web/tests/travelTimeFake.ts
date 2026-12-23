// What the service gives for the time from a distance and a speed (specs/080), for the fake API.
import { decimalText } from "../src/components/math/Decimals";
import { isShort, judgeDecimal, type TopicFake } from "./topicFake";

export const travelTime: TopicFake = {
  form: "travel-time",
  skill: "numbers.travel-time",
  name: { nb: "Hvor lang tid tar turen?", en: "How long does the trip take?" },
  questions: { "travel-time-small": [180, 60], "travel-time-medium": [360, 90], "travel-time-large": [200, 80] }, // 3, 4, 2.5
  prompt: ({ a, b }) => `time(${a} km, ${b} km/h)`,
  representation: "road-hours",
  steps({ a, b }) {
    const known = { distance: a, speed: b };
    const whole = Math.floor(a / b);
    const rest = a % b;
    const x = decimalText((100 * a) / b);
    return [
      [known, "explain.travelTime.start", { a, b }],
      [{ ...known, hour: b }, "explain.travelTime.hour", { a, b }],
      rest === 0 ? [{ ...known, hour: b, whole, x }, "explain.travelTime.whole", { a, b, x }] : [{ ...known, hour: b, whole, rest, x }, "explain.travelTime.half", { a, b, w: whole, r: rest, x }],
    ];
  },
  answer: ({ a, b }) => ({ kind: "decimal", value: (100 * a) / b, denominator: 100 }),
  judge({ a, b }, text) {
    const answer = a / b;
    const whole = Math.floor(answer);
    const half = whole !== answer;
    return judgeDecimal("trip", ["timer", "hours", "time", "hour", "t", "h"], answer, text, (is, v) =>
      half && is(whole + 0.3) ? "minutes"
      : half && (is(whole) || is(whole + 1)) ? "rounded"
      : is(a * b) ? "multiplied"
      : is(a - b) ? "subtracted"
      : isShort(v, b / a, 2) ? "swapped"
      : [0.01, 0.1, 10, 100].some((n) => is(answer * n)) ? "point"
      : "generic");
  },
};
