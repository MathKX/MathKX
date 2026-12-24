// What the service gives for an amount after several years of growth (specs/091), for the fake API.
import { isShort, judgeDecimal, type TopicFake } from "./topicFake";

const after = (a: number, b: number, years: number) => (a * (100 + b) ** years) / 100 ** years;
const written = (n: number) => (n < 10000 ? String(n) : String(n).replace(/\B(?=(\d{3})+$)/g, "\u00a0"));

export const repeatedGrowth: TopicFake = {
  form: "repeated-growth",
  skill: "numbers.repeated-growth",
  name: { nb: "Vekst over flere år", en: "Growth over several years" },
  questions: { "repeated-growth-small": [2000, 5, 2], "repeated-growth-medium": [4000, 10, 3], "repeated-growth-large": [200000, -10, 2] },
  prompt: ({ a, b, c }) => `growth(${a} kr, ${b < 0 ? "" : "+"}${b}%, ${c} years)`,
  representation: "growth-years",
  steps({ a, b, c }) {
    const f = String((100 + b) / 100);
    const amounts = Array.from({ length: c + 1 }, (_, i) => after(a, b, i));
    const x = after(a, b, c);
    return [
      [{ factor: f, amounts: [a] }, `explain.regrow.start${b < 0 ? "Down" : "Up"}`, { p: Math.abs(b), f }],
      [{ factor: f, amounts: amounts.slice(0, c) }, ...(c === 2 ? (["explain.regrow.first", { f, a: written(a), v: written(after(a, b, 1)) }] as const) : (["explain.regrow.both", { f }] as const))],
      [{ factor: f, amounts, x }, "explain.regrow.solved", { f, a: written(after(a, b, c - 1)), n: c, x: written(x) }],
    ];
  },
  answer: ({ a, b, c }) => ({ kind: "decimal", value: after(a, b, c) * 100, denominator: 100 }),
  judge({ a, b, c }, text) {
    const x = after(a, b, c);
    const result = judgeDecimal("regrow", ["kroner", "kr.", "kr"], x, text, (_, value) => {
      const near = (exact: number) => isShort(value, exact, 0);
      return near(after(a, b, 1)) || near(after(a, b, c - 1)) || near(after(a, b, c + 1)) ? "years"
        : near(a + (a * b * c) / 100) ? "simple"
        : near(Math.abs(x - a)) ? "change"
        : near(after(a, -b, c)) ? "direction"
        : near(after(a, b, 1) * c) ? "times"
        : Math.abs(b) < 10 && near(after(a, b * 10, c)) ? "place"
        : "generic";
    });
    return result.status === "correct" ? { ...result, values: { ...result.values, x: written(x) } } : result;
  },
};
