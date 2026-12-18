// What the service gives for multiplying and dividing negative numbers (specs/021), for the fake API: instances, steps,
// and judgements.
import type { Identity, InstanceDto, QuestionForm, SkillDto, StepDto, StepKind, ValidationResponse } from "../src/api/types";

const DEFINITIONS: Record<string, { form: QuestionForm; numbers: [number, number] }> = {
  "numbers.integer-operations.times-a-negative": { form: "signed-product", numbers: [3, -4] },
  "numbers.integer-operations.negative-times": { form: "signed-product", numbers: [-3, -4] },
  "numbers.integer-operations.divide-negatives": { form: "signed-quotient", numbers: [-12, 3] },
};
const REPRESENTATION: Partial<Record<QuestionForm, string>> = { "signed-product": "sign-pattern", "signed-quotient": "sign-rule" };
const PREFIX: Partial<Record<QuestionForm, string>> = { "signed-product": "negtimes", "signed-quotient": "negdivide" };

/** A skill whose practice starts on the one definition named. */
export const signedSkill = (definition: string): SkillDto => ({
  id: "numbers.integer-operations",
  name: { nb: "Gange og dele med negative tall", en: "Multiplying and dividing negative numbers" },
  prerequisites: [],
  ladder: [{ definition, version: 1, description: { nb: "Negative tall", en: "Negative numbers" } }],
  definitions: [`${definition}@1`],
});

export const isSignedForm = (form: string | undefined): form is QuestionForm => form !== undefined && form in REPRESENTATION;

const signed = (n: number) => String(n).replace("-", "−");
const bracketed = (n: number) => (n < 0 ? `(${signed(n)})` : signed(n));

export function signedInstance(identity: Identity): InstanceDto | undefined {
  const known = DEFINITIONS[identity.definitionId];
  if (!known) return undefined;
  const { form } = known;
  const [a, b] = known.numbers;
  const representation = REPRESENTATION[form] ?? "";
  return {
    identity,
    skill: "numbers.integer-operations",
    a,
    b,
    prompt: `${signed(a)} ${form === "signed-quotient" ? ":" : "·"} ${bracketed(b)}`,
    form,
    representations: { help: [representation], explanation: [representation] },
    generator: { name: form, version: 1 },
    validator: { name: `${form}-answer`, version: 1 },
    lessons: [],
  };
}

export const signedAnswer = ({ form, a, b }: Pick<InstanceDto, "form" | "a" | "b">): number => (form === "signed-quotient" ? a / b : a * b);

/** SignedArithmetic.Pattern: the negative factor counts down from 2 to itself; the first one when both are negative. */
const pattern = (a: number, b: number) => Array.from({ length: 2 - (a < 0 ? a : b) + 1 }, (_, i) => 2 - i).map((k) => (a < 0 ? [k, b, k * b] : [a, k, a * k]));

/** StepModels.SignPattern and SignRule. */
export function signedSteps(form: QuestionForm, [a, b]: [number, number], kind: StepKind): StepDto[] {
  const x = signedAnswer({ form, a, b });
  const step = (visual: Record<string, unknown>, code: string, values: Record<string, number>) => ({
    reveals: "x" in visual,
    visual,
    text: { code: `explain.${code}`, values },
  });
  let raw;
  if (form === "signed-product") {
    const rows = pattern(a, b);
    const change = a < 0 ? -b : -a;
    raw = [
      step({ rows: rows.slice(0, 3), mark: "known" }, a < 0 ? "signPattern.showFirst" : "signPattern.showSecond", { a, b }),
      step({ rows: rows.slice(0, -1), mark: "pattern" }, change < 0 ? "signPattern.smaller" : "signPattern.larger", { n: Math.abs(change) }),
      step({ rows, mark: "pattern", x }, "signPattern.solved", { a, b, x }),
    ];
  } else {
    const sign = (n: number) => (n < 0 ? "negative" : "positive");
    const marked = { mark: "cell", answer: sign(x), divisor: sign(b) };
    raw = [
      step({ mark: "none" }, "signRule.show", { a, b }),
      step(marked, x < 0 ? "signRule.negative" : "signRule.positive", { a, b }),
      step({ ...marked, x }, "signRule.solved", { a, b, x }),
    ];
  }
  return raw.map((s, index) => ({ kind, representation: REPRESENTATION[form] ?? "", index, count: raw.length, ...s }));
}

/** SignedAnswerValidator. */
export function judgeSigned(instance: InstanceDto, text: string, submissionId: string): ValidationResponse {
  const { a, b, validator } = instance;
  const form = instance.form ?? "addition";
  const base = { validator, submissionId };
  const prefix = PREFIX[form];
  const digits = text.trim().replace(/^[−–]/, "-");
  if (!/^-?\d+$/.test(digits)) return { ...base, status: "invalid-response", code: "invalid.notAnInteger", values: { text } };
  const v = Number(digits);
  const x = signedAnswer(instance);
  const numbers = { a, b, v };
  const slip = (code: string): ValidationResponse => ({ ...base, status: "incorrect", code: `${prefix}.${code}`, values: numbers });
  if (v === x) return { ...base, status: "correct", code: `${prefix}.correct`, values: { ...numbers, x } };
  if (v === -x) return slip("sign");
  if (form === "signed-product" && v === a + b) return slip("added");
  if (form === "signed-product" && (Math.abs(v - x) === Math.abs(a) || Math.abs(v - x) === Math.abs(b))) return slip("factor");
  if (form === "signed-quotient" && v === a * b) return slip("multiplied");
  if (form === "signed-quotient" && v === b) return slip("divisor");
  return slip("generic");
}
