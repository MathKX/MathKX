// What the service gives for the interest on an amount (specs/083), for the fake API.
import { isShort, judgeDecimal, type FakeStep, type TopicFake } from "./topicFake";

/** Months as equal parts of a year. */
const PARTS: Record<number, [taken: number, parts: number]> = { 3: [1, 4], 4: [1, 3], 6: [1, 2], 8: [2, 3], 9: [3, 4] };
const yearly = (a: number, b: number) => (a / 100) * b;

export const simpleInterest: TopicFake = {
  form: "simple-interest",
  skill: "numbers.simple-interest",
  name: { nb: "Renter", en: "Interest" },
  questions: { "simple-interest-small": [800, 5, 48], "simple-interest-medium": [2000, 4, 36], "simple-interest-large": [3000, 6, 8] }, // 160, 240, and 120 kr
  prompt: ({ a, b, c }) => `interest(${a} kr, ${b}%, ${c} months)`,
  representation: "interest-bar",
  steps({ a, b, c }) {
    const y = yearly(a, b);
    const x = (y * c) / 12;
    const second = { a, b, o: a / 100, y };
    if (c >= 12) {
      const known = { amount: a, rate: b, years: c / 12 };
      return [[known, "explain.interest.startYears", { a, b }], [{ ...known, year: y }, "explain.interest.year", second], [{ ...known, year: y, x }, "explain.interest.years", { n: c / 12, y, x }]];
    }
    const [p, q] = PARTS[c] ?? [1, 1];
    const known = { amount: a, rate: b, months: c, parts: q, taken: p };
    const last: FakeStep = p === 1 ? [{ ...known, year: y, x }, "explain.interest.part", { n: c, q, y, x }] : [{ ...known, year: y, each: y / q, x }, "explain.interest.parts", { n: c, p, q, y, x }];
    return [[known, "explain.interest.startMonths", { a, b, n: c }], [{ ...known, year: y }, "explain.interest.year", second], last];
  },
  answer: ({ a, b, c }) => ({ kind: "decimal", value: (yearly(a, b) * c * 100) / 12, denominator: 100 }),
  judge({ a, b, c }, text) {
    const y = yearly(a, b);
    const x = (y * c) / 12;
    const years = c >= 12;
    return judgeDecimal("interest", ["kroner", "kr.", "kr"], x, text, (is, value) =>
      is(y) ? "year"
      : is(a + x) ? "total"
      : years && isShort(value, a * (1 + b / 100) ** (c / 12) - a, 0) ? "compound"
      : !years && is(y * c) ? "months"
      : !years && is((y * c) / 10) ? "tenths"
      : isShort(value, (b * c) / 12, 2) ? "rate"
      : is(100 * x) ? "hundred"
      : [0.01, 0.1, 10].some((n) => is(x * n)) ? "point"
      : "generic",
    );
  },
};
