// What the service gives for a fraction divided by a whole number (specs/074), for the fake API: instances, steps, judgements, and answers.
import type { AnswerDto, Identity, InstanceDto, SkillDto, StepDto, StepKind, ValidationResponse } from "../src/api/types";

const SKILL = "numbers.dividing-fractions-by-whole-numbers";
const NAME = { nb: "Dele en brøk på et helt tall", en: "Dividing a fraction by a whole number" };
const DEFINITIONS: Record<string, [number, number, number]> = {
  [`${SKILL}.fraction-share-small`]: [6, 7, 3], // 2/7
  [`${SKILL}.fraction-share-medium`]: [1, 9, 5], // 1/45
  [`${SKILL}.fraction-share-large`]: [3, 4, 2], // 3/8
};
const shared = (p: number, q: number): number => (q === 0 ? p : shared(q, p % q));

export const isFractionShareForm = (form: string | undefined) => form === "fraction-share";

/** The skill, whose practice starts on the one definition named. */
export const fractionShareSkill = (definition: string): SkillDto => ({
  id: SKILL,
  name: NAME,
  prerequisites: [],
  ladder: [{ definition, version: 1, description: NAME }],
  definitions: [`${definition}@1`],
});

export function fractionShareInstance(identity: Identity): InstanceDto | undefined {
  const known = DEFINITIONS[identity.definitionId];
  if (!known) return undefined;
  const [a, b, c] = known;
  return {
    identity,
    skill: SKILL,
    a,
    b,
    c,
    prompt: `${a}/${b} : ${c} = ?`,
    form: "fraction-share",
    representations: { help: ["shared-grid"], explanation: ["shared-grid"] },
    generator: { name: "fraction-share", version: 1 },
    validator: { name: "fraction-share-answer", version: 1 },
    lessons: [],
  };
}

/** FractionShare.Answer. */
const quotient = (a: number, b: number, c: number): [number, number] => (a % c === 0 ? [a / c, b] : [a, b * c]);

export const fractionShareAnswer = (a: number, b: number, c: number): AnswerDto["answer"] => ({ kind: "fraction", value: quotient(a, b, c)[0], denominator: quotient(a, b, c)[1] });

/** StepModels.SharedGrid. */
export function fractionShareSteps(a: number, b: number, c: number, kind: StepKind): StepDto[] {
  const [taken, n] = quotient(a, b, c);
  const x = `${taken}/${n}`;
  const g = shared(taken, n);
  const lowest = `${taken / g}/${n / g}`;
  const drawn = { columns: b, shaded: a, shares: c };
  const step = (index: number, visual: Record<string, unknown>, code: string, values: Record<string, string | number>): StepDto => ({
    kind,
    representation: "shared-grid",
    index,
    count: 3,
    reveals: "x" in visual,
    visual,
    text: { code: `explain.fractionShare.${code}`, values: { a, b, c, ...values } },
  });
  if (a % c === 0)
    return [step(0, drawn, "start", {}), step(1, { ...drawn, group: taken }, "share", { g: taken }), step(2, { ...drawn, group: taken, taken, x }, "solvedShared", { g: taken, x })];
  return [
    step(0, drawn, "start", {}),
    step(1, { ...drawn, all: n }, "cut", { n }),
    lowest === x ? step(2, { ...drawn, all: n, taken, x }, "solved", { n, x }) : step(2, { ...drawn, all: n, taken, x, lowest }, "solvedLowest", { n, x, y: lowest }),
  ];
}

/** FractionShare.Slip, with the answers the tests give; the slips themselves are tested in the service. */
export function judgeFractionShare(instance: InstanceDto, text: string, submissionId: string): ValidationResponse {
  const { a, b, c = 1, validator } = instance;
  const base = { validator, submissionId };
  const match = /^(-?\d+)(?:\s*[/⁄]\s*(\d+))?$/.exec(text.trim());
  const n = Number(match?.[1]);
  const d = match?.[2] === undefined ? 1 : Number(match[2]);
  if (!match || d === 0) return { ...base, status: "invalid-response", code: d === 0 ? "invalid.zeroDenominator" : "invalid.notAFraction", values: { text } };
  const v = match[2] === undefined ? `${n}` : `${n}/${d}`;
  const values = { a, b, c, v };
  const is = (top: number, bottom: number) => n * bottom === top * d;
  if (is(a, b * c)) return { ...base, status: "correct", code: "fshare.correct", values: { ...values, x: v } };
  const slip =
    n === quotient(a, b, c)[0] && d === 1 ? "count"
    : is(a * c, b) ? "multiplied"
    : is(a, b) ? "same"
    : n === a - c && d === b ? "subtracted"
    : n === a && d === b + c ? "added"
    : is(b * c, a) ? "flipped"
    : "generic";
  return { ...base, status: "incorrect", code: `fshare.${slip}`, values };
}
