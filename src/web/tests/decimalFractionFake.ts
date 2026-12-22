// What the service gives for a decimal as a fraction (specs/066), for the fake API: instances, steps, judgements, and answers.
import type { AnswerDto, Identity, InstanceDto, SkillDto, StepDto, StepKind, ValidationResponse } from "../src/api/types";
import { decimalText } from "../src/components/math/Decimals";

const SKILL = "numbers.decimals-as-fractions";
const NAME = { nb: "Desimaltall som brøk", en: "Decimals as fractions" };
const DEFINITIONS: Record<string, [number, number]> = {
  [`${SKILL}.decimal-fraction-small`]: [3, 10], // 0.3
  [`${SKILL}.decimal-fraction-medium`]: [35, 100], // 0.35
  [`${SKILL}.decimal-fraction-large`]: [16, 10], // 1.6
};

export const isDecimalFractionForm = (form: string | undefined) => form === "decimal-fraction";

/** The skill, whose practice starts on the one definition named. */
export const decimalFractionSkill = (definition: string): SkillDto => ({
  id: SKILL,
  name: NAME,
  prerequisites: [],
  ladder: [{ definition, version: 1, description: NAME }],
  definitions: [`${definition}@1`],
});

export function decimalFractionInstance(identity: Identity): InstanceDto | undefined {
  const known = DEFINITIONS[identity.definitionId];
  if (!known) return undefined;
  const [a, b] = known;
  return {
    identity,
    skill: SKILL,
    a,
    b,
    prompt: `${decimalText(a, b)} = ?`,
    form: "decimal-fraction",
    representations: { help: ["place-square"], explanation: ["place-square"] },
    generator: { name: "decimal-fraction", version: 1 },
    validator: { name: "decimal-fraction-answer", version: 1 },
    lessons: [],
  };
}

export const decimalFractionAnswer = (a: number, b: number): AnswerDto["answer"] => ({ kind: "fraction", value: a, denominator: b });

const gcd = (a: number, b: number): number => (b === 0 ? a : gcd(b, a % b));

/** StepModels.PlaceSquare. */
export function decimalFractionSteps(a: number, b: number, kind: StepKind): StepDto[] {
  const d = decimalText(a, b);
  const shared = gcd(a, b);
  const [x, y] = [`${a}/${b}`, `${a / shared}/${b / shared}`];
  const drawn = { squares: Math.floor(a / b) + 1, parts: b, coloured: a, decimal: d };
  const unit = b === 10 ? "Tenths" : "Hundredths";
  const step = (index: number, visual: Record<string, unknown>, code: string, values: Record<string, string | number>): StepDto => ({
    kind,
    representation: "place-square",
    index,
    count: 3,
    reveals: "x" in visual,
    visual,
    text: { code: `explain.decimalFraction.${code}`, values },
  });
  return [
    step(0, drawn, a < b ? "start" : "startMore", { d }),
    step(1, { ...drawn, cells: b }, `cut${unit}`, { d }),
    step(2, { ...drawn, cells: b, x, ...(shared > 1 ? { lowest: y } : {}) }, `solved${unit}${shared > 1 ? "Lowest" : ""}`, { n: a, d, x, ...(shared > 1 ? { y } : {}) }),
  ];
}

/** FractionAnswerValidator.Decimal, with the answers the tests give; the slips themselves are tested in the service. */
export function judgeDecimalFraction(instance: InstanceDto, text: string, submissionId: string): ValidationResponse {
  const { a, b, validator } = instance;
  const base = { validator, submissionId };
  const written = /^(-?\d{1,9})(?:\/(\d{1,9}))?$/.exec(text.trim());
  if (!written) return { ...base, status: "invalid-response", code: "invalid.notAFraction", values: { text } };
  const [p, d] = [Number(written[1]), written[2] === undefined ? undefined : Number(written[2])];
  if (d === 0) return { ...base, status: "invalid-response", code: "invalid.zeroDenominator", values: { text } };
  const values = { a: decimalText(a, b), b, v: written[0] };
  const is = (top: number, bottom: number) => p * bottom === top * (d ?? 1);
  if (is(a, b)) return { ...base, status: "correct", code: "dfrac.correct", values: { ...values, x: written[0] } };
  const [wholes, rest] = [Math.floor(a / b), a % b];
  const slip =
    d === undefined ? "count"
    : d === rest && (p === wholes || (wholes === 0 && p === 1)) ? "digits"
    : b === 100 && wholes === 0 && p === Math.floor(a / 10) && d === a % 10 ? "digits"
    : wholes > 0 && is(rest, b) ? "whole"
    : is(b, a) ? "flipped"
    : is(a * 10, b) || is(a, b * 10) ? "place"
    : "generic";
  return { ...base, status: "incorrect", code: `dfrac.${slip}`, values };
}
