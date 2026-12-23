// What the service gives for a whole number divided by a fraction (specs/075), for the fake API: instances, steps, judgements, and answers.
import type { AnswerDto, Identity, InstanceDto, SkillDto, StepDto, StepKind, ValidationResponse } from "../src/api/types";

const SKILL = "numbers.dividing-whole-numbers-by-fractions";
const NAME = { nb: "Dele et helt tall på en brøk", en: "Dividing a whole number by a fraction" };
const DEFINITIONS: Record<string, [number, number, number]> = {
  [`${SKILL}.whole-by-fraction-small`]: [3, 1, 4], // 12
  [`${SKILL}.whole-by-fraction-medium`]: [4, 2, 3], // 6
  [`${SKILL}.whole-by-fraction-large`]: [2, 3, 4], // 8/3
};
const shared = (p: number, q: number): number => (q === 0 ? p : shared(q, p % q));

export const isWholeByFractionForm = (form: string | undefined) => form === "whole-by-fraction";

/** The skill, whose practice starts on the one definition named. */
export const wholeByFractionSkill = (definition: string): SkillDto => ({
  id: SKILL,
  name: NAME,
  prerequisites: [],
  ladder: [{ definition, version: 1, description: NAME }],
  definitions: [`${definition}@1`],
});

export function wholeByFractionInstance(identity: Identity): InstanceDto | undefined {
  const known = DEFINITIONS[identity.definitionId];
  if (!known) return undefined;
  const [a, b, c] = known;
  return {
    identity,
    skill: SKILL,
    a,
    b,
    c,
    prompt: `${a} : ${b}/${c} = ?`,
    form: "whole-by-fraction",
    representations: { help: ["fit-bar"], explanation: ["fit-bar"] },
    generator: { name: "whole-by-fraction", version: 1 },
    validator: { name: "whole-by-fraction-answer", version: 1 },
    lessons: [],
  };
}

/** WholeByFraction.Answer. */
const quotient = (a: number, b: number, c: number): [number, number] => ((a * c) % b === 0 ? [(a * c) / b, 1] : [a * c, b]);
const written = (top: number, bottom: number) => (bottom === 1 ? `${top}` : `${top}/${bottom}`);

export const wholeByFractionAnswer = (a: number, b: number, c: number): AnswerDto["answer"] => {
  const [value, denominator] = quotient(a, b, c);
  return denominator === 1 ? { kind: "fraction", value } : { kind: "fraction", value, denominator };
};

/** StepModels.FitBar. */
export function wholeByFractionSteps(a: number, b: number, c: number, kind: StepKind): StepDto[] {
  const n = a * c;
  const [top, bottom] = quotient(a, b, c);
  const x = written(top, bottom);
  const g = shared(top, bottom);
  const lowest = written(top / g, bottom / g);
  const [t, r] = [Math.floor(n / b), n % b];
  const step = (index: number, visual: Record<string, unknown>, code: string, values: Record<string, string | number>): StepDto => ({
    kind,
    representation: "fit-bar",
    index,
    count: 3,
    reveals: "x" in visual,
    visual,
    text: { code: `explain.wholeByFraction.${code}`, values: { a, b, c, ...values } },
  });
  const cut = { wholes: a, parts: c, size: b };
  const solved = { ...cut, all: n, times: t, rest: r, x };
  return [
    step(0, { wholes: a }, "start", {}),
    b === 1 ? step(1, cut, "each", {}) : step(1, { ...cut, all: n }, "cut", { n }),
    b === 1 ? step(2, solved, "solvedUnit", { x })
    : r === 0 ? step(2, solved, "solvedWhole", { n, x })
    : lowest === x ? step(2, solved, "solved", { n, t, r, x })
    : step(2, { ...solved, lowest }, "solvedLowest", { n, t, r, x, y: lowest }),
  ];
}

/** WholeByFraction.Slip, with the answers the tests give; the slips themselves are tested in the service. */
export function judgeWholeByFraction(instance: InstanceDto, text: string, submissionId: string): ValidationResponse {
  const { a, b, c = 1, validator } = instance;
  const base = { validator, submissionId };
  const match = /^(-?\d+)(?:\s*[/⁄]\s*(\d+))?$/.exec(text.trim());
  const m = Number(match?.[1]);
  const d = match?.[2] === undefined ? 1 : Number(match[2]);
  if (!match || d === 0) return { ...base, status: "invalid-response", code: d === 0 ? "invalid.zeroDenominator" : "invalid.notAFraction", values: { text } };
  const v = match[2] === undefined ? `${m}` : `${m}/${d}`;
  const values = { a, b, c, v };
  const is = (top: number, bottom: number) => m * bottom === top * d;
  const n = a * c;
  const [t, r] = [Math.floor(n / b), n % b];
  if (is(n, b)) return { ...base, status: "correct", code: "wfrac.correct", values: { ...values, x: v } };
  const slip =
    b > 1 && is(n, 1) ? "parts"
    : is(a * b, c) ? "multiplied"
    : is(a, b) ? "numerator"
    : is(b, n) ? "flipped"
    : is(n - b, c) ? "subtracted"
    : r > 0 && is(t, 1) ? "wholes"
    : r > 0 && is(t * c + r, c) ? "remainder"
    : "generic";
  return { ...base, status: "incorrect", code: `wfrac.${slip}`, values };
}
