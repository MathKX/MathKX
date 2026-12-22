// What the service gives for a fraction as a decimal (specs/065), for the fake API: instances, steps, judgements, and answers.
import type { AnswerDto, Identity, InstanceDto, SkillDto, StepDto, StepKind, ValidationResponse } from "../src/api/types";
import { decimalText } from "../src/components/math/Decimals";

const SKILL = "numbers.fractions-as-decimals";
const NAME = { nb: "Brøk som desimaltall", en: "Fractions as decimals" };
const DEFINITIONS: Record<string, [number, number]> = {
  [`${SKILL}.fraction-decimal-small`]: [2, 5], // 0.4
  [`${SKILL}.fraction-decimal-medium`]: [2, 4], // 0.50
  [`${SKILL}.fraction-decimal-large`]: [7, 4], // 1.75
};

export const isFractionDecimalForm = (form: string | undefined) => form === "fraction-decimal";

/** The skill, whose practice starts on the one definition named. */
export const fractionDecimalSkill = (definition: string): SkillDto => ({
  id: SKILL,
  name: NAME,
  prerequisites: [],
  ladder: [{ definition, version: 1, description: NAME }],
  definitions: [`${definition}@1`],
});

export function fractionDecimalInstance(identity: Identity): InstanceDto | undefined {
  const known = DEFINITIONS[identity.definitionId];
  if (!known) return undefined;
  const [a, b] = known;
  return {
    identity,
    skill: SKILL,
    a,
    b,
    prompt: `${a}/${b} = ?`,
    form: "fraction-decimal",
    representations: { help: ["decimal-square"], explanation: ["decimal-square"] },
    generator: { name: "fraction-decimal", version: 1 },
    validator: { name: "fraction-decimal-answer", version: 1 },
    lessons: [],
  };
}

export const fractionDecimalAnswer = (a: number, b: number): AnswerDto["answer"] => ({ kind: "decimal", value: (a * 100) / b, denominator: 100 });

/** StepModels.DecimalSquare. */
export function fractionDecimalSteps(a: number, b: number, kind: StepKind): StepDto[] {
  const cells = 10 % b === 0 ? 10 : 100;
  const squares = Math.floor(a / b) + 1;
  const [k, n] = [cells / b, (a * cells) / b];
  const x = (a / b).toFixed(cells === 10 ? 1 : 2);
  const shorter = decimalText((a * 100) / b);
  const isShort = shorter !== x;
  const drawn = { squares, parts: b, coloured: a };
  const unit = cells === 10 ? "Tenths" : "Hundredths";
  const step = (index: number, visual: Record<string, unknown>, code: string, values: Record<string, string | number>): StepDto => ({
    kind,
    representation: "decimal-square",
    index,
    count: 3,
    reveals: "x" in visual,
    visual,
    text: { code: `explain.fractionDecimal.${code}`, values },
  });
  return [
    step(0, drawn, squares === 1 ? "start" : "startMore", { a, b }),
    step(1, { ...drawn, cells }, `cut${k === 1 ? "Ready" : unit}`, { a, b, k }),
    step(2, { ...drawn, cells, count: n, x, ...(isShort ? { shorter } : {}) }, `solved${k === 1 ? "Ready" : unit}${isShort ? "Short" : ""}`, { a, b, k, n, x, ...(isShort ? { y: shorter } : {}) }),
  ];
}

/** DecimalAnswerValidator.Fraction, with the answers the tests give; the slips themselves are tested in the service. */
export function judgeFractionDecimal(instance: InstanceDto, text: string, submissionId: string): ValidationResponse {
  const { a, b, validator } = instance;
  const base = { validator, submissionId };
  const v = text.trim().replace(",", ".");
  if (!/^-?\d{1,12}(\.\d{1,6})?$/.test(v)) return { ...base, status: "invalid-response", code: "invalid.notADecimal", values: { text } };
  const values = { a, b, v };
  const is = (value: number) => Math.abs(Number(v) - value) < 1e-9;
  if (is(a / b)) return { ...base, status: "correct", code: "fdec.correct", values: { ...values, x: v } };
  const slip =
    is(Number(`${a}.${b}`)) || is(Number(`0.${a}${b}`)) ? "digits"
    : is(Number(`${Math.floor(a / b)}.${a % b}`)) ? "rest"
    : is(1 / b) ? "part"
    : is(b / a) ? "flipped"
    : is((a / b) * 100) || is((a / b) * 10) ? "point"
    : "generic";
  return { ...base, status: "incorrect", code: `fdec.${slip}`, values };
}
