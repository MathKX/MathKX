// What the service gives for a + b and a − b with numbers that may be negative (specs/015), for the fake API. An
// operation and its operands decide everything, so another topic with these forms needs only an entry in DEFINITIONS.
import type { Identity, InstanceDto, NumberLineExplorerDto, SkillDto, StepDto, StepKind, ValidationResponse } from "../src/api/types";
import { formatNumber } from "../src/i18n";

type Operation = "sum" | "difference";

const DEFINITIONS: Record<string, { operation: Operation; pair: [number, number]; skill: string }> = {
  "numbers.negative-numbers.subtract-to-below-zero": { operation: "difference", pair: [3, 5], skill: "numbers.negative-numbers" },
  "numbers.negative-numbers.add-from-below-zero": { operation: "sum", pair: [-4, 6], skill: "numbers.negative-numbers" },
  "numbers.negative-numbers.subtract-from-below-zero": { operation: "difference", pair: [-3, 2], skill: "numbers.negative-numbers" },
  "numbers.adding-negative-numbers.add-a-negative": { operation: "sum", pair: [5, -3], skill: "numbers.adding-negative-numbers" },
  "numbers.adding-negative-numbers.subtract-a-negative": { operation: "difference", pair: [4, -2], skill: "numbers.adding-negative-numbers" },
};

const skill = (id: string, nb: string, en: string, definitions: string[]): SkillDto => ({
  id,
  name: { nb, en },
  prerequisites: [],
  ladder: definitions.map((definition) => ({ definition: `${id}.${definition}`, version: 1, description: { nb: definition, en: definition } })),
  definitions: definitions.map((definition) => `${id}.${definition}@1`),
});

export const NEGATIVE_SKILL = skill("numbers.negative-numbers", "Negative tall", "Negative numbers", ["subtract-to-below-zero", "add-from-below-zero", "subtract-from-below-zero"]);
export const SIGNS_SKILL = skill("numbers.adding-negative-numbers", "Pluss og minus med negative tall", "Adding and subtracting negative numbers", ["add-a-negative", "subtract-a-negative"]);

const calculate = (operation: Operation, a: number, b: number) => (operation === "sum" ? a + b : a - b);
export const operationOf = (instance: InstanceDto): Operation | undefined => (instance.form === "integer-sum" ? "sum" : instance.form === "integer-difference" ? "difference" : undefined);
export const integerAnswer = (instance: InstanceDto) => calculate(operationOf(instance) ?? "sum", instance.a, instance.b);

export function integerInstance(identity: Identity, operands?: [number, number]): InstanceDto | undefined {
  const known = DEFINITIONS[identity.definitionId];
  if (!known) return undefined;
  const [a, b] = operands ?? known.pair;
  return {
    identity,
    skill: known.skill,
    a,
    b,
    prompt: `${formatNumber(a)} ${known.operation === "sum" ? "+" : "−"} ${b < 0 ? `(${formatNumber(b)})` : b}`,
    form: `integer-${known.operation}`,
    representations: { help: ["number-line"], explanation: ["number-line"] },
    generator: { name: `integer-${known.operation}`, version: 1 },
    validator: { name: `integer-${known.operation}-answer`, version: 1 },
    lessons: [],
  };
}

/** StepModels.NumberLine: the start, the steps, then the landing place. */
export function integerSteps(operation: Operation, a: number, b: number, kind: StepKind): StepDto[] {
  const x = calculate(operation, a, b);
  const n = Math.abs(x - a);
  const direction = x < a ? "left" : "right";
  const stops = Array.from({ length: n + 1 }, (_, i) => (x < a ? a - i : a + i));
  const walk = `explain.numberLine.${operation === "sum" ? "plus" : "minus"}${b < 0 ? "Negative" : ""}`;
  return [
    { reveals: false, visual: { stops: [a] }, text: { code: "explain.numberLine.show", values: { a } } },
    { reveals: false, visual: { stops, direction }, text: { code: walk, values: { b, n } } },
    { reveals: true, visual: { stops, direction, x }, text: { code: operation === "sum" ? "explain.numberLine.solvedSum" : "explain.numberLine.solvedDifference", values: { a, b, x } } },
  ].map((s, index) => ({ kind, representation: "number-line", index, count: 3, ...s }));
}

/** IntegerPairAnswerValidator, in its precedence. */
export function judgeInteger(instance: InstanceDto, operation: Operation, v: number, submissionId: string): ValidationResponse {
  const { a, b, validator } = instance;
  const prefix = operation === "sum" ? "sum" : "diff";
  const x = calculate(operation, a, b);
  if (v === x) return { status: "correct", code: `${prefix}.correct`, values: { a, b, v, x }, validator, submissionId };
  const slip = v === -x ? "sign" : v === calculate(operation, a, -b) ? "direction" : v === calculate(operation, Math.abs(a), Math.abs(b)) ? "droppedSign" : Math.abs(v - x) === 1 ? "offByOne" : "generic";
  return { status: "incorrect", code: `${prefix}.${slip}`, values: { a, b, v }, validator, submissionId };
}

export const numberLine = (start: number): NumberLineExplorerDto => ({
  type: "number-line-explorer",
  start,
  states: Array.from({ length: 21 }, (_, i) => {
    const position = i - 10;
    return { position, steps: Math.abs(position - start), direction: position === start ? "none" : position < start ? "left" : "right" };
  }),
});
