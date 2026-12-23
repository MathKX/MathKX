// What the service gives for a whole number times a fraction (specs/073), for the fake API: instances, steps, judgements, and answers.
import type { AnswerDto, Identity, InstanceDto, SkillDto, StepDto, StepKind, ValidationResponse } from "../src/api/types";

const SKILL = "numbers.fractions-times-whole-numbers";
const NAME = { nb: "Gange brøk med et helt tall", en: "Multiplying a fraction by a whole number" };
const DEFINITIONS: Record<string, [number, number, number]> = {
  [`${SKILL}.fraction-times-small`]: [4, 1, 5], // 4/5
  [`${SKILL}.fraction-times-medium`]: [3, 2, 5], // 6/5
  [`${SKILL}.fraction-times-large`]: [6, 3, 4], // 18/4 = 9/2
};
const shared = (p: number, q: number): number => (q === 0 ? p : shared(q, p % q));

export const isFractionTimesForm = (form: string | undefined) => form === "fraction-times";

/** The skill, whose practice starts on the one definition named. */
export const fractionTimesSkill = (definition: string): SkillDto => ({
  id: SKILL,
  name: NAME,
  prerequisites: [],
  ladder: [{ definition, version: 1, description: NAME }],
  definitions: [`${definition}@1`],
});

export function fractionTimesInstance(identity: Identity): InstanceDto | undefined {
  const known = DEFINITIONS[identity.definitionId];
  if (!known) return undefined;
  const [a, b, c] = known;
  return {
    identity,
    skill: SKILL,
    a,
    b,
    c,
    prompt: `${a} · ${b}/${c} = ?`,
    form: "fraction-times",
    representations: { help: ["repeated-bars"], explanation: ["repeated-bars"] },
    generator: { name: "fraction-times", version: 1 },
    validator: { name: "fraction-times-answer", version: 1 },
    lessons: [],
  };
}

export const fractionTimesAnswer = (a: number, b: number, c: number): AnswerDto["answer"] => ({ kind: "fraction", value: a * b, denominator: c });

/** StepModels.RepeatedBars. */
export function fractionTimesSteps(a: number, b: number, c: number, kind: StepKind): StepDto[] {
  const [product, n] = [`${a} · ${b}/${c}`, a * b];
  const x = `${n}/${c}`;
  const g = shared(n, c);
  const lowest = `${n / g}/${c / g}`;
  const drawn = { times: a, top: b, parts: c, product };
  const counted = { ...drawn, counts: Array.from({ length: a }, (_, i) => (i + 1) * b), count: n };
  const said = { a, b, c, n, d: product, x };
  const step = (index: number, visual: Record<string, unknown>, code: string, values: Record<string, string | number>): StepDto => ({
    kind,
    representation: "repeated-bars",
    index,
    count: 3,
    reveals: "x" in visual,
    visual,
    text: { code: `explain.fractionTimes.${code}`, values },
  });
  return [
    step(0, drawn, "start", { d: product, a, f: `${b}/${c}` }),
    step(1, counted, "count", { a, b, n }),
    lowest === x ? step(2, { ...counted, x }, "solved", said) : step(2, { ...counted, x, lowest }, "solvedLowest", { ...said, y: lowest }),
  ];
}

/** FractionTimes.Slip, with the answers the tests give; the slips themselves are tested in the service. */
export function judgeFractionTimes(instance: InstanceDto, text: string, submissionId: string): ValidationResponse {
  const { a, b, c = 1, validator } = instance;
  const base = { validator, submissionId };
  const match = /^(\d+)(?:\s*[/⁄]\s*(\d+))?$/.exec(text.trim());
  const n = Number(match?.[1]);
  const d = match?.[2] === undefined ? undefined : Number(match[2]);
  if (!match || d === 0) return { ...base, status: "invalid-response", code: d === 0 ? "invalid.zeroDenominator" : "invalid.notAFraction", values: { text } };
  const v = d === undefined ? `${n}` : `${n}/${d}`;
  const values = { a, b, c, v };
  const is = (top: number, bottom: number) => n * bottom === top * (d ?? 1);
  if (is(a * b, c)) return { ...base, status: "correct", code: "ftimes.correct", values: { ...values, x: v } };
  const slip =
    d === undefined && n === a * b ? "count"
    : is(b, c) ? "both"
    : is(b, a * c) ? "denominator"
    : n === a + b && d === c ? "added"
    : is(a * c + b, c) ? "sum"
    : is(c, a * b) ? "flipped"
    : "generic";
  return { ...base, status: "incorrect", code: `ftimes.${slip}`, values };
}
