// What the service gives for a fraction as a mixed number (specs/071), for the fake API: instances, steps, judgements, and answers.
import type { AnswerDto, Identity, InstanceDto, SkillDto, StepDto, StepKind, ValidationResponse } from "../src/api/types";
import { mixedText } from "../src/components/math/Fraction";

const SKILL = "numbers.fractions-as-mixed-numbers";
const NAME = { nb: "Brøk som blandet tall", en: "Fractions as mixed numbers" };
const DEFINITIONS: Record<string, [number, number]> = {
  [`${SKILL}.fraction-mixed-small`]: [8, 5], // 1 3/5
  [`${SKILL}.fraction-mixed-medium`]: [11, 4], // 2 3/4
  [`${SKILL}.fraction-mixed-large`]: [57, 10], // 5 7/10
};

export const isFractionMixedForm = (form: string | undefined) => form === "fraction-mixed";

/** The skill, whose practice starts on the one definition named. */
export const fractionMixedSkill = (definition: string): SkillDto => ({
  id: SKILL,
  name: NAME,
  prerequisites: [],
  ladder: [{ definition, version: 1, description: NAME }],
  definitions: [`${definition}@1`],
});

export function fractionMixedInstance(identity: Identity): InstanceDto | undefined {
  const known = DEFINITIONS[identity.definitionId];
  if (!known) return undefined;
  const [a, b] = known;
  return {
    identity,
    skill: SKILL,
    a,
    b,
    prompt: `${a}/${b} = ?`,
    form: "fraction-mixed",
    representations: { help: ["whole-bars"], explanation: ["whole-bars"] },
    generator: { name: "fraction-mixed", version: 1 },
    validator: { name: "fraction-mixed-answer", version: 1 },
    lessons: [],
  };
}

export const fractionMixedAnswer = (a: number, b: number): AnswerDto["answer"] => ({ kind: "mixed", wholes: Math.floor(a / b), value: a % b, denominator: b });

/** StepModels.WholeBars. */
export function fractionMixedSteps(a: number, b: number, kind: StepKind): StepDto[] {
  const [wholes, top, fraction] = [Math.floor(a / b), a % b, `${a}/${b}`];
  const taken = wholes * b;
  const x = mixedText(wholes, top, b);
  const drawn = { coloured: a, parts: b, wholes, top, fraction };
  const step = (index: number, visual: Record<string, unknown>, code: string, values: Record<string, string | number>): StepDto => ({
    kind,
    representation: "whole-bars",
    index,
    count: 3,
    reveals: "x" in visual,
    visual,
    text: { code: `explain.fractionMixed.${code}`, values },
  });
  return [
    step(0, drawn, "start", { f: fraction, a, b }),
    step(1, { ...drawn, taken }, "wholes", { w: wholes, b, t: taken }),
    step(2, { ...drawn, taken, x }, "solved", { a, t: taken, r: top, p: `${top}/${b}`, f: fraction, x }),
  ];
}

/** MixedAnswerValidator, with the answers the tests give; the slips themselves are tested in the service. */
export function judgeFractionMixed(instance: InstanceDto, text: string, submissionId: string): ValidationResponse {
  const { a, b, validator } = instance;
  const base = { validator, submissionId };
  const match = /^(?:(\d+)\s+)?(\d+)\s*[/⁄]\s*(\d+)$|^(\d+)$/.exec(text.trim());
  const w = match?.[1] === undefined ? undefined : Number(match[1]);
  const top = Number(match?.[2] ?? match?.[4]);
  const d = match?.[3] === undefined ? undefined : Number(match[3]);
  const value = ((w ?? 0) * (d ?? 1) + top) / (d ?? 1);
  const is = (over: number, under: number) => Math.abs(value - over / under) < 1e-9;
  if (!match || d === 0 || (w === undefined && is(a, b))) return { ...base, status: "invalid-response", code: d === 0 ? "invalid.zeroDenominator" : "invalid.notAMixedNumber", values: { text } };
  const v = w !== undefined && d !== undefined ? mixedText(w, top, d) : d === undefined ? `${top}` : `${top}/${d}`;
  const values = { a, b, v };
  if (w !== undefined && d !== undefined && top < d && is(a, b)) return { ...base, status: "correct", code: "fmix.correct", values: { ...values, x: v } };
  const [wholes, rest] = [Math.floor(a / b), a % b];
  const slip =
    is(a, b) ? "improper"
    : is(rest, b) ? "rest"
    : is(wholes, 1) ? "wholes"
    : w === rest && top === wholes && d === b ? "swapped"
    : w === wholes && top === rest ? "parts"
    : w === wholes && d === b ? "remainder"
    : w !== undefined && d !== undefined && top * b === rest * d ? "count"
    : "generic";
  return { ...base, status: "incorrect", code: `fmix.${slip}`, values };
}
