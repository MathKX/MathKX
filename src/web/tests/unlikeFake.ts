// What the service gives for fractions with different denominators (specs/022), for the fake API: instances, steps,
// judgements, and answers.
import type { AnswerDto, Identity, InstanceDto, QuestionForm, SkillDto, StepDto, StepKind, ValidationResponse } from "../src/api/types";

type Unlike = "unlike-fraction-sum" | "unlike-fraction-difference";
const DEFINITIONS: Record<string, { form: Unlike; numbers: [number, number, number, number] }> = {
  "numbers.unlike-fractions.add-to-a-half": { form: "unlike-fraction-sum", numbers: [1, 2, 1, 4] },
  "numbers.unlike-fractions.add": { form: "unlike-fraction-sum", numbers: [1, 2, 1, 3] },
  "numbers.unlike-fractions.subtract": { form: "unlike-fraction-difference", numbers: [3, 4, 1, 6] },
};

/** A skill whose practice starts on the one definition named. */
export const unlikeSkill = (definition: string): SkillDto => ({
  id: "numbers.unlike-fractions",
  name: { nb: "Pluss og minus med ulike nevnere", en: "Adding and subtracting with different denominators" },
  prerequisites: [],
  ladder: [{ definition, version: 1, description: { nb: "Ulike nevnere", en: "Different denominators" } }],
  definitions: [`${definition}@1`],
});

export const isUnlikeForm = (form: string | undefined): form is Unlike => form === "unlike-fraction-sum" || form === "unlike-fraction-difference";

export function unlikeInstance(identity: Identity): InstanceDto | undefined {
  const known = DEFINITIONS[identity.definitionId];
  if (!known) return undefined;
  const [a, b, c, d] = known.numbers;
  return {
    identity,
    skill: "numbers.unlike-fractions",
    a,
    b,
    c,
    d,
    prompt: `${a}/${b} ${known.form === "unlike-fraction-sum" ? "+" : "−"} ${c}/${d}`,
    form: known.form,
    representations: { help: ["common-parts"], explanation: ["common-parts"] },
    generator: { name: known.form, version: 1 },
    validator: { name: `${known.form}-answer`, version: 1 },
    lessons: [],
  };
}

const gcd = (p: number, q: number): number => (q === 0 ? p : gcd(q, p % q));

/** UnlikeFractions.Rewritten: the common denominator, and both numerators written with it. */
const rewritten = (a: number, b: number, c: number, d: number) => {
  const parts = (b / gcd(b, d)) * d;
  return { parts, first: a * (parts / b), second: c * (parts / d) };
};

export function unlikeAnswer(form: QuestionForm, [a, b, c, d]: [number, number, number, number]): AnswerDto["answer"] {
  const { parts, first, second } = rewritten(a, b, c, d);
  return { kind: "fraction", value: form === "unlike-fraction-difference" ? first - second : first + second, denominator: parts };
}

/** StepModels.CommonParts. */
export function unlikeSteps(form: Unlike, [a, b, c, d]: [number, number, number, number], kind: StepKind): StepDto[] {
  const difference = form === "unlike-fraction-difference";
  const { parts, first, second } = rewritten(a, b, c, d);
  const x = `${difference ? first - second : first + second}/${parts}`;
  const raw = [
    {
      reveals: false,
      visual: { firstParts: b, firstColoured: a, secondParts: d, secondColoured: c, firstCut: 1, secondCut: 1 },
      text: { code: "explain.commonParts.show", values: { a, b, c, d } },
    },
    {
      reveals: false,
      visual: { firstParts: parts, firstColoured: first, secondParts: parts, secondColoured: second, firstCut: parts / b, secondCut: parts / d },
      text: { code: "explain.commonParts.cut", values: { a, b, c, d, n: parts, e: first, f: second } },
    },
    {
      reveals: true,
      visual: { parts, coloured: first, added: difference ? 0 : second, removed: difference ? second : 0, x },
      text: { code: `explain.commonParts.${difference ? "solvedDifference" : "solvedSum"}`, values: { a, b, c, d, n: parts, e: first, f: second, x } },
    },
  ];
  return raw.map((s, index) => ({ kind, representation: "common-parts", index, count: raw.length, ...s }));
}

/** FractionAnswerValidator.UnlikeSum and UnlikeDifference. */
export function judgeUnlike(instance: InstanceDto, text: string, submissionId: string): ValidationResponse {
  const { a, b, c = 1, d = 2, validator } = instance;
  const form = instance.form === "unlike-fraction-difference" ? "unlike-fraction-difference" : "unlike-fraction-sum";
  const prefix = form === "unlike-fraction-sum" ? "usum" : "udiff";
  const base = { validator, submissionId };
  const match = /^(\d+)(?:\s*\/\s*(\d+))?$/.exec(text.trim());
  if (!match) return { ...base, status: "invalid-response", code: "invalid.notAFraction", values: { text } };
  const top = Number(match[1]);
  const bottom = match[2] === undefined ? undefined : Number(match[2]);
  if (bottom === 0) return { ...base, status: "invalid-response", code: "invalid.zeroDenominator", values: { text } };
  const v = bottom === undefined ? `${top}` : `${top}/${bottom}`;
  const numbers = { a, b, c, d, v };
  const answer = unlikeAnswer(form, [a, b, c, d]);
  if (answer.kind === "fraction" && top * (answer.denominator ?? 1) === answer.value * (bottom ?? 1))
    return { ...base, status: "correct", code: `${prefix}.correct`, values: { ...numbers, x: v } };
  const numerator = form === "unlike-fraction-sum" ? a + c : Math.abs(a - c);
  const slip =
    bottom === undefined
      ? "count"
      : top === numerator && bottom === (form === "unlike-fraction-sum" ? b + d : Math.abs(b - d))
        ? "parts"
        : top === numerator && [b, d, rewritten(a, b, c, d).parts].includes(bottom)
          ? "numerators"
          : "generic";
  return { ...base, status: "incorrect", code: `${prefix}.${slip}`, values: numbers };
}
