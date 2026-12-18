// What the service gives for common factors and multiples (specs/025), for the fake API: instances, steps, judgements,
// and answers. A question is the greatest common factor or the least common multiple of a and b.
import type { Identity, InstanceDto, SkillDto, StepDto, StepKind, ValidationResponse } from "../src/api/types";
import { isCommonForm, type CommonForm } from "../src/components/math/CommonLists";

const DEFINITIONS: Record<string, [CommonForm, number, number]> = {
  "numbers.factors-and-multiples.common-factor": ["common-factor", 12, 18],
  "numbers.factors-and-multiples.common-multiple": ["common-multiple", 4, 6],
};

/** A skill whose practice starts on the one definition named. */
export const commonSkill = (definition: string): SkillDto => ({
  id: "numbers.factors-and-multiples",
  name: { nb: "Felles faktorer og multipler", en: "Common factors and multiples" },
  prerequisites: [],
  ladder: [{ definition, version: 1, description: { nb: "Felles faktorer og multipler", en: "Common factors and multiples" } }],
  definitions: [`${definition}@1`],
});

export { isCommonForm };

export function commonInstance(identity: Identity): InstanceDto | undefined {
  const known = DEFINITIONS[identity.definitionId];
  if (!known) return undefined;
  const [form, a, b] = known;
  return {
    identity,
    skill: "numbers.factors-and-multiples",
    a,
    b,
    prompt: `${form === "common-factor" ? "gcd" : "lcm"}(${a}, ${b})`,
    form,
    representations: { help: ["common-lists"], explanation: ["common-lists"] },
    generator: { name: form, version: 1 },
    validator: { name: `${form}-answer`, version: 1 },
    lessons: [],
  };
}

const gcd = (a: number, b: number): number => (b === 0 ? a : gcd(b, a % b));
const lcm = (a: number, b: number) => (a / gcd(a, b)) * b;
const answer = (form: CommonForm, a: number, b: number) => (form === "common-factor" ? gcd(a, b) : lcm(a, b));
const factors = (n: number) => Array.from({ length: n }, (_, i) => i + 1).filter((d) => n % d === 0);
const multiples = (n: number, count: number) => Array.from({ length: count }, (_, i) => n * (i + 1));

export const commonAnswer = ({ form, a, b }: Pick<InstanceDto, "form" | "a" | "b">) => answer(form as CommonForm, a, b);

/** StepModels.CommonLists. */
export function commonSteps(form: CommonForm, a: number, b: number, kind: StepKind): StepDto[] {
  const lists = form === "common-factor" ? [factors(a), factors(b)] : [multiples(a, b), multiples(b, a)];
  const x = answer(form, a, b);
  const common = (lists[0] ?? []).filter((n) => lists[1]?.includes(n));
  const word = form === "common-factor" ? "factors" : "multiples";
  const step = (index: number, reveals: boolean, visual: Record<string, unknown>, code: string, values: Record<string, number>): StepDto => ({
    kind,
    representation: "common-lists",
    index,
    count: 3,
    reveals,
    visual,
    text: { code, values },
  });
  return [
    step(0, false, { of: [a], lists: lists.slice(0, 1) }, `explain.commonLists.${word}Of`, { n: a }),
    step(1, false, { of: [a, b], lists }, `explain.commonLists.${word}Then`, { n: b }),
    step(2, true, { of: [a, b], lists, common, x }, form === "common-factor" ? "explain.commonLists.greatestFactor" : "explain.commonLists.leastMultiple", {
      a,
      b,
      x,
    }),
  ];
}

/** SignedAnswerValidator.Common. */
export function judgeCommon(instance: InstanceDto, text: string, submissionId: string): ValidationResponse {
  const { a, b, validator } = instance;
  const form = instance.form as CommonForm;
  const base = { validator, submissionId };
  const trimmed = text.trim().replace("−", "-");
  if (!/^-?\d+$/.test(trimmed)) return { ...base, status: "invalid-response", code: "invalid.notAnInteger", values: { text } };
  const v = Number(trimmed);
  const x = answer(form, a, b);
  const prefix = form === "common-factor" ? "gcd" : "lcm";
  const values = { a, b, v };
  if (v === x) return { ...base, status: "correct", code: `${prefix}.correct`, values: { ...values, x } };
  const named =
    form === "common-factor"
      ? v === lcm(a, b)
        ? "multiple"
        : v >= 1 && v < x && x % v === 0
          ? "notLargest"
          : "generic"
      : v === a * b
        ? "product"
        : v === gcd(a, b)
          ? "factor"
          : v > x && v % x === 0
            ? "notLeast"
            : "generic";
  return { ...base, status: "incorrect", code: `${prefix}.${named}`, values };
}
