// What the service gives for a speed in another unit (specs/103), for the fake API: a in m/s when b is 1, and in km/h when it is 2.
import { judgeDecimal, type TopicFake } from "./topicFake";

const spaced = (n: number) => String(n).replace(/\B(?=(\d{3})+$)/g, "\u00a0");
const answerOf = ({ a, b }: { a: number; b: number }) => (b === 2 ? (a * 10) / 36 : (a * 36) / 10);
const metresOf = ({ a, b }: { a: number; b: number }) => a * (b === 2 ? 1000 : 3600);

export const speedUnit: TopicFake = {
  form: "speed-unit",
  skill: "numbers.speed-units",
  name: { nb: "Fart i km/t og m/s", en: "Speed in km/h and m/s" },
  questions: { "speed-unit-small": [7, 1], "speed-unit-medium": [30, 1], "speed-unit-large": [45, 2] }, // 25.2, 108, and 12.5
  prompt: ({ a, b }) => `speed(${a} ${b === 2 ? "km/h in m/s" : "m/s in km/h"})`,
  representation: "speed-table",
  steps(q) {
    const [a, s, metres, x] = [q.a, 3600, spaced(metresOf(q)), String(answerOf(q))];
    const all = { seconds: s, metres };
    return q.b === 2
      ? [
          [{ metres }, "explain.speedUnit.metres", { a, m: metres }],
          [all, "explain.speedUnit.hour", { s }],
          [{ ...all, x }, "explain.speedUnit.solvedMetres", { m: metres, s, x }],
        ]
      : [
          [{ seconds: s }, "explain.speedUnit.hour", { s }],
          [all, "explain.speedUnit.far", { a, s, m: metres }],
          [{ ...all, x }, "explain.speedUnit.solvedKilometres", { m: metres, x }],
        ];
  },
  answer: (q) => ({ kind: "decimal", value: Math.round(answerOf(q) * 100), denominator: 100 }),
  judge(q, text) {
    const { a, b } = q;
    const metres = metresOf(q);
    const by = (factor: number) => (b === 2 ? a / factor : a * factor);
    const { status, code, values } = judgeDecimal("speedunit", [], answerOf(q), text, (is) => {
      const near = (exact: number) => [1, 2, 3].some((places) => is(Math.round(exact * 10 ** places) / 10 ** places));
      return near(b === 2 ? a * 3.6 : a / 3.6) ? "way"
        : is(metres) ? "metres"
        : is(metres / 60) ? "minute"
        : is(a) ? "same"
        : near(by(3)) || near(by(4)) ? "about"
        : [0.01, 0.1, 10, 100].some((m) => is(answerOf(q) * m)) ? "point"
        : "generic";
    });
    return { status, code, values: status === "invalid-response" ? values : { ...values, a, b } };
  },
};
