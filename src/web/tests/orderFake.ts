// What the service gives for the order of operations (specs/024), for the fake API: instances, steps, judgements, and
// answers. A question is a + b · c, a − b · c, or (a + b) · c.
import type { Identity, InstanceDto, SkillDto, StepDto, StepKind, ValidationResponse } from "../src/api/types";
import { isOrderForm, orderText, type OrderForm } from "../src/components/math/OrderSteps";

const DEFINITIONS: Record<string, [OrderForm, number, number, number]> = {
  "numbers.order-of-operations.plus-times": ["plus-times", 3, 4, 2], // 3 + 4 · 2
  "numbers.order-of-operations.minus-times": ["minus-times", 20, 4, 3], // 20 − 4 · 3
  "numbers.order-of-operations.brackets-times": ["brackets-times", 3, 4, 2], // (3 + 4) · 2
};

/** A skill whose practice starts on the one definition named. */
export const orderSkill = (definition: string): SkillDto => ({
  id: "numbers.order-of-operations",
  name: { nb: "Regnerekkefølge", en: "Order of operations" },
  prerequisites: [],
  ladder: [{ definition, version: 1, description: { nb: "Regnerekkefølge", en: "Order of operations" } }],
  definitions: [`${definition}@1`],
});

export { isOrderForm };

export function orderInstance(identity: Identity): InstanceDto | undefined {
  const known = DEFINITIONS[identity.definitionId];
  if (!known) return undefined;
  const [form, a, b, c] = known;
  return {
    identity,
    skill: "numbers.order-of-operations",
    a,
    b,
    c,
    prompt: orderText(form, a, b, c),
    form,
    representations: { help: ["order-steps"], explanation: ["order-steps"] },
    generator: { name: form, version: 1 },
    validator: { name: `${form}-answer`, version: 1 },
    lessons: [],
  };
}

const first = (form: OrderForm, a: number, b: number, c: number) => (form === "brackets-times" ? a + b : b * c);
const answer = (form: OrderForm, a: number, b: number, c: number) => (form === "plus-times" ? a + b * c : form === "minus-times" ? a - b * c : (a + b) * c);
const slip = (form: OrderForm, a: number, b: number, c: number) => (form === "plus-times" ? (a + b) * c : form === "minus-times" ? (a - b) * c : a + b * c);
const prefix = (form: OrderForm) => (form === "plus-times" ? "addtimes" : form === "minus-times" ? "subtimes" : "brackets");

export const orderAnswer = ({ form, a, b, c = 0 }: Pick<InstanceDto, "form" | "a" | "b" | "c">) => answer(form as OrderForm, a, b, c);

/** StepModels.OrderSteps. */
export function orderSteps(form: OrderForm, [a, b, c]: [number, number, number], kind: StepKind): StepDto[] {
  const p = first(form, a, b, c);
  const x = answer(form, a, b, c);
  const opening =
    form === "brackets-times"
      ? { code: "explain.orderSteps.bracketsFirst", values: { a, b, p } }
      : { code: "explain.orderSteps.timesFirst", values: { b, c, p } };
  const closing =
    form === "plus-times"
      ? { code: "explain.orderSteps.solvedPlus", values: { a, p, x } }
      : form === "minus-times"
        ? { code: "explain.orderSteps.solvedMinus", values: { a, p, x } }
        : { code: "explain.orderSteps.solvedTimes", values: { c, p, x } };
  return [
    { kind, representation: "order-steps", index: 0, count: 2, reveals: false, visual: { first: p }, text: opening },
    { kind, representation: "order-steps", index: 1, count: 2, reveals: true, visual: { first: p, x }, text: closing },
  ];
}

/** SignedAnswerValidator.Order. */
export function judgeOrder(instance: InstanceDto, text: string, submissionId: string): ValidationResponse {
  const { a, b, c = 0, validator } = instance;
  const form = instance.form as OrderForm;
  const base = { validator, submissionId };
  const trimmed = text.trim().replace("−", "-");
  if (!/^-?\d+$/.test(trimmed)) return { ...base, status: "invalid-response", code: "invalid.notAnInteger", values: { text } };
  const v = Number(trimmed);
  const x = answer(form, a, b, c);
  const values = { a, b, c, v };
  if (v === x) return { ...base, status: "correct", code: `${prefix(form)}.correct`, values: { ...values, x } };
  const named = v === slip(form, a, b, c) ? (form === "brackets-times" ? "ignored" : "leftToRight") : "generic";
  return { ...base, status: "incorrect", code: `${prefix(form)}.${named}`, values };
}
