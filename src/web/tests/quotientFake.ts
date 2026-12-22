// What the service gives for a fraction divided by a fraction (specs/060), for the fake API: instances, steps,
// judgements, and answers.
import type { AnswerDto, Identity, InstanceDto, SkillDto, StepDto, StepKind, ValidationResponse } from "../src/api/types";

type Numbers = [number, number, number, number];
const DEFINITIONS: Record<string, Numbers> = {
  "numbers.dividing-fractions.fraction-quotient-small": [6, 7, 2, 7], // 6 : 2 = 3
  "numbers.dividing-fractions.fraction-quotient-medium": [1, 6, 1, 2], // 1 : 3 = 1/3
  "numbers.dividing-fractions.fraction-quotient-large": [5, 6, 3, 8], // 20 : 9 = 20/9
};

/** A skill whose practice starts on the one definition named. */
export const quotientSkill = (definition: string): SkillDto => ({
  id: "numbers.dividing-fractions",
  name: { nb: "Dele brøker", en: "Dividing fractions" },
  prerequisites: [],
  ladder: [{ definition, version: 1, description: { nb: "Dele brøker", en: "Dividing fractions" } }],
  definitions: [`${definition}@1`],
});

export const isFractionQuotientForm = (form: string | undefined) => form === "fraction-quotient";

export function quotientInstance(identity: Identity): InstanceDto | undefined {
  const known = DEFINITIONS[identity.definitionId];
  if (!known) return undefined;
  const [a, b, c, d] = known;
  return {
    identity,
    skill: "numbers.dividing-fractions",
    a,
    b,
    c,
    d,
    prompt: `${a}/${b} : ${c}/${d}`,
    form: "fraction-quotient",
    representations: { help: ["quotient-bars"], explanation: ["quotient-bars"] },
    generator: { name: "fraction-quotient", version: 1 },
    validator: { name: "fraction-quotient-answer", version: 1 },
    lessons: [],
  };
}

const gcd = (p: number, q: number): number => (q === 0 ? p : gcd(q, p % q));

/** UnlikeFractions.Rewritten. */
function rewritten([a, b, c, d]: Numbers) {
  const parts = (b * d) / gcd(b, d);
  return { parts, first: (a * parts) / b, second: (c * parts) / d };
}

export function quotientAnswer(numbers: Numbers): AnswerDto["answer"] {
  const { first, second } = rewritten(numbers);
  return first % second === 0 ? { kind: "fraction", value: first / second } : { kind: "fraction", value: first, denominator: second };
}

/** StepModels.QuotientBars. */
export function quotientSteps(numbers: Numbers, kind: StepKind): StepDto[] {
  const [a, b, c, d] = numbers;
  const { parts, first, second } = rewritten(numbers);
  const whole = first % second === 0;
  const x = whole ? `${first / second}` : `${first}/${second}`;
  const shared = gcd(first, second);
  const lowest = whole || shared === 1 ? undefined : `${first / shared}/${second / shared}`;
  const step = (index: number, visual: Record<string, unknown>, code: string, values: Record<string, number | string>): StepDto => ({
    kind,
    representation: "quotient-bars",
    index,
    count: 3,
    reveals: "x" in visual,
    visual,
    text: { code: `explain.fractionQuotient.${code}`, values },
  });
  const cut = { firstParts: parts, first, secondParts: parts, second, firstCut: parts / b, secondCut: parts / d };
  const counted = { a, b, c, d, n: parts, e: first, f: second };
  return [
    step(0, { firstParts: b, first: a, secondParts: d, second: c, firstCut: 1, secondCut: 1 }, "show", { a, b, c, d }),
    step(1, cut, b === d ? "same" : "cut", counted),
    step(
      2,
      { ...cut, times: Math.floor(first / second), rest: first % second, x, ...(lowest ? { lowest } : {}) },
      lowest ? "solvedLowest" : "solved",
      { ...counted, x, ...(lowest ? { y: lowest } : {}) },
    ),
  ];
}

/** FractionAnswerValidator.Quotient and FractionQuotient.Slip. */
export function judgeFractionQuotient(instance: InstanceDto, text: string, submissionId: string): ValidationResponse {
  const { a, b, c = 1, d = 2, validator } = instance;
  const base = { validator, submissionId };
  const match = /^(\d+)(?:\s*\/\s*(\d+))?$/.exec(text.trim());
  if (!match) return { ...base, status: "invalid-response", code: "invalid.notAFraction", values: { text } };
  const top = Number(match[1]);
  const bottom = match[2] === undefined ? undefined : Number(match[2]);
  if (bottom === 0) return { ...base, status: "invalid-response", code: "invalid.zeroDenominator", values: { text } };
  const v = bottom === undefined ? `${top}` : `${top}/${bottom}`;
  const values = { a, b, c, d, v };
  const is = (p: number, q: number) => top * q === p * (bottom ?? 1);
  const { parts, first, second } = rewritten([a, b, c, d]);
  if (is(first, second)) return { ...base, status: "correct", code: "fquot.correct", values: { ...values, x: v } };
  const slip = is(a * c, b * d) ? "product" : is(second, first) ? "flipped" : b !== d && is(a, c) ? "numerators" : is(first, second * parts) ? "kept" : "generic";
  return { ...base, status: "incorrect", code: `fquot.${slip}`, values };
}
