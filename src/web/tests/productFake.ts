// What the service gives for a fraction times a fraction (specs/059), for the fake API: instances, steps, judgements,
// and answers.
import type { AnswerDto, Identity, InstanceDto, SkillDto, StepDto, StepKind, ValidationResponse } from "../src/api/types";

type Numbers = [number, number, number, number];
const DEFINITIONS: Record<string, Numbers> = {
  "numbers.multiplying-fractions.fraction-product-small": [1, 4, 1, 6], // 1/24
  "numbers.multiplying-fractions.fraction-product-medium": [1, 8, 4, 5], // 4/40 = 1/10
  "numbers.multiplying-fractions.fraction-product-large": [3, 7, 4, 5], // 12/35
};

/** A skill whose practice starts on the one definition named. */
export const productSkill = (definition: string): SkillDto => ({
  id: "numbers.multiplying-fractions",
  name: { nb: "Gange brøker", en: "Multiplying fractions" },
  prerequisites: [],
  ladder: [{ definition, version: 1, description: { nb: "Gange brøker", en: "Multiplying fractions" } }],
  definitions: [`${definition}@1`],
});

export const isFractionProductForm = (form: string | undefined) => form === "fraction-product";

export function productInstance(identity: Identity): InstanceDto | undefined {
  const known = DEFINITIONS[identity.definitionId];
  if (!known) return undefined;
  const [a, b, c, d] = known;
  return {
    identity,
    skill: "numbers.multiplying-fractions",
    a,
    b,
    c,
    d,
    prompt: `${a}/${b} · ${c}/${d}`,
    form: "fraction-product",
    representations: { help: ["product-grid"], explanation: ["product-grid"] },
    generator: { name: "fraction-product", version: 1 },
    validator: { name: "fraction-product-answer", version: 1 },
    lessons: [],
  };
}

const gcd = (p: number, q: number): number => (q === 0 ? p : gcd(q, p % q));

export const productAnswer = ([a, b, c, d]: Numbers): AnswerDto["answer"] => ({ kind: "fraction", value: a * c, denominator: b * d });

/** StepModels.ProductGrid. */
export function productSteps([a, b, c, d]: Numbers, kind: StepKind): StepDto[] {
  const [taken, all] = [a * c, b * d];
  const shared = gcd(taken, all);
  const x = `${taken}/${all}`;
  const lowest = shared === 1 ? undefined : `${taken / shared}/${all / shared}`;
  const columns = { columns: b, shaded: a };
  const step = (index: number, visual: Record<string, unknown>, code: string, values: Record<string, number | string>): StepDto => ({
    kind,
    representation: "product-grid",
    index,
    count: 3,
    reveals: "x" in visual,
    visual,
    text: { code: `explain.fractionProduct.${code}`, values },
  });
  const solved = { a, b, c, d, n: all, e: taken, x };
  return [
    step(0, columns, "columns", { a, b }),
    step(1, { ...columns, rows: d, all }, "rows", { a, b, c, d, n: all }),
    step(
      2,
      { ...columns, rows: d, all, chosen: c, taken, x, ...(lowest ? { lowest } : {}) },
      lowest ? "solvedLowest" : "solved",
      lowest ? { ...solved, y: lowest } : solved,
    ),
  ];
}

/** FractionAnswerValidator.Product and FractionProduct.Slip. */
export function judgeFractionProduct(instance: InstanceDto, text: string, submissionId: string): ValidationResponse {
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
  if (is(a * c, b * d)) return { ...base, status: "correct", code: "fprod.correct", values: { ...values, x: v } };
  const slip =
    bottom === undefined
      ? "count"
      : top === a + c && bottom === b + d && a + c !== a * c
        ? "parts"
      : is(a * c, b + d) || (b === d && is(a * c, b))
        ? "denominators"
        : is(a + c, b + d)
          ? "parts"
          : is(a * d + c * b, b * d)
            ? "sum"
            : is(a * d, b * c) || is(b * c, a * d)
              ? "crossed"
              : "generic";
  return { ...base, status: "incorrect", code: `fprod.${slip}`, values };
}
