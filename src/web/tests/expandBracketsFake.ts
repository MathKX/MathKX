// What the service gives for expanding brackets (specs/088), for the fake API. A negative c is subtracted in the brackets.
import { judgeWhole, type TopicFake } from "./topicFake";

export const expandBrackets: TopicFake = {
  form: "expand-brackets",
  skill: "algebra.expanding-brackets",
  name: { nb: "Gange inn i parenteser", en: "Expanding brackets" },
  questions: { "expand-brackets-small": [3, 1, 5], "expand-brackets-medium": [3, 2, -9], "expand-brackets-large": [-2, 4, -7] }, // 15, -27, and 14
  prompt: ({ a, b, c }) => `${a}(${b === 1 ? "" : b}x ${c < 0 ? "-" : "+"} ${Math.abs(c)})`,
  representation: "bracket-box",
  steps({ a, b, c }) {
    const [first, x] = [a * b, a * c];
    return [
      [{ a, b, c }, "explain.expandBrackets.start", { a }],
      [{ a, b, c, first }, b === 1 ? "explain.expandBrackets.firstOne" : "explain.expandBrackets.first", b === 1 ? { a, n: first } : { a, b, n: first }],
      [{ a, b, c, first, x }, x < 0 ? "explain.expandBrackets.solvedMinus" : "explain.expandBrackets.solvedPlus", { a, c, x, n: first, v: Math.abs(x) }],
    ];
  },
  answer: ({ a, c }) => ({ kind: "integer", value: a * c }),
  judge: ({ a, b, c }, text) =>
    judgeWhole("expand", [], a * c, text, (v) =>
      v === c ? "kept" : v === a + c ? "added" : v === -a * c ? "sign" : v === a * b ? "before" : v === a * b + a * c ? "collected" : "generic",
    ),
};
