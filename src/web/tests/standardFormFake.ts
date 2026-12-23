// What the service gives for numbers in standard form (specs/086), for the fake API.
import { judgeWhole, type TopicFake } from "./topicFake";

/** The number in front with its decimal mark moved, as the service writes it. */
const written = (a: number, b: number) => (b > 0 ? String(a * 10 ** (b - 1)).replace(/\B(?=(\d{3})+$)/g, "\u00a0") : (a / 10 ** (1 - b)).toFixed(1 - b).replace(/\.?0$/, ""));

export const standardForm: TopicFake = {
  form: "standard-form",
  skill: "numbers.standard-form",
  name: { nb: "Tall på standardform", en: "Numbers in standard form" },
  questions: { "standard-form-small": [45, 3, 1], "standard-form-medium": [32, 6, 2], "standard-form-large": [72, -4, 2] },
  prompt: ({ a, b, c }) => (c === 1 ? `${a / 10} · 10^${b}` : `${written(a, b)} = ${a / 10} · 10^n`),
  representation: "tens-ladder",
  steps({ a, b, c }) {
    const [first, number, times] = [written(a, 0), written(a, b), Math.abs(b)];
    const drawn = (shown: number) => ({ first, down: b < 0 ? 1 : 0, numbers: Array.from({ length: shown }, (_, i) => written(a, b < 0 ? -i : i)) });
    if (c === 1)
      return [
        [{ ...drawn(1), power: b }, "explain.standardForm.writeStart", { a: first, b }],
        [{ ...drawn(times), power: b, counted: 1 }, "explain.standardForm.writeTimes", {}],
        [{ ...drawn(times + 1), power: b, counted: 1, number, x: a * 10 ** (b - 1) }, "explain.standardForm.writeSolved", { b, v: number }],
      ];
    const way = b < 0 ? "small" : "find";
    return [
      [{ ...drawn(1), number }, `explain.standardForm.${way}Start`, { a: first, v: number }],
      [{ ...drawn(times + 1), number }, `explain.standardForm.${way}Times`, {}],
      [{ ...drawn(times + 1), number, counted: 1, power: b, x: b }, `explain.standardForm.${way}Solved`, { n: times, x: b }],
    ];
  },
  answer: ({ a, b, c }) => ({ kind: "integer", value: c === 1 ? a * 10 ** (b - 1) : b }),
  judge: ({ a, b, c }, text) => {
    const [x, count, decimal] = [c === 1 ? a * 10 ** (b - 1) : b, Math.abs(b), a % 10 !== 0];
    const digits = (n: number) => String(n).replace(/0+$/, "");
    return judgeWhole("stdform", [], x, text, (v) =>
      c === 1
        ? decimal && v === x * 10 ? "added" : v > 0 && digits(v) === digits(x) ? "place" : v === a * b || v * 10 === a * b ? "times" : v === 10 ** b ? "power" : "generic"
        : v === -b ? "sign"
        : (b > 0 ? decimal && v === count - 1 : Math.abs(v) === count - 1) ? "zeros"
        : b > 0 && v === count + 1 ? "digits"
        : b < 0 && decimal && Math.abs(v) === count + 1 ? "decimals"
        : "generic",
    );
  },
};
