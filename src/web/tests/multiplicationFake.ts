// What the service gives for multiplication and division (specs/020), for the fake API: instances, steps, and judgements.
import type { Identity, InstanceDto, QuestionForm, SkillDto, StepDto, StepKind, ValidationResponse } from "../src/api/types";

const DEFINITIONS: Record<string, { form: QuestionForm; numbers: [number, number] }> = {
  "numbers.multiplication.equal-groups": { form: "groups-of", numbers: [4, 3] },
  "numbers.multiplication.small-times": { form: "times", numbers: [4, 5] },
  "numbers.multiplication-tables.times-tables": { form: "times", numbers: [7, 8] },
  "numbers.division.divide-small": { form: "quotient", numbers: [12, 3] },
  "numbers.division.divide": { form: "quotient", numbers: [56, 8] },
};
const REPRESENTATION: Partial<Record<QuestionForm, string>> = {
  "groups-of": "equal-groups",
  times: "times-array",
  quotient: "division-array",
};
const PREFIX: Partial<Record<QuestionForm, string>> = { "groups-of": "groups", times: "times", quotient: "quotient" };

/** A skill whose practice starts on the one definition named. */
export const multiplicationSkill = (definition: string): SkillDto => {
  const id = definition.slice(0, definition.lastIndexOf("."));
  return {
    id,
    name: { nb: "Ganging", en: "Multiplication" },
    prerequisites: [],
    ladder: [{ definition, version: 1, description: { nb: "Ganging", en: "Multiplication" } }],
    definitions: [`${definition}@1`],
  };
};

export const isMultiplicationForm = (form: string | undefined): form is QuestionForm => form !== undefined && form in REPRESENTATION;

export function multiplicationInstance(identity: Identity): InstanceDto | undefined {
  const known = DEFINITIONS[identity.definitionId];
  if (!known) return undefined;
  const { form } = known;
  const [a, b] = known.numbers;
  const representation = REPRESENTATION[form] ?? "";
  return {
    identity,
    skill: identity.definitionId.slice(0, identity.definitionId.lastIndexOf(".")),
    a,
    b,
    prompt: form === "quotient" ? `${a} : ${b}` : `${a} · ${b}`,
    form,
    representations: { help: [representation], explanation: [representation] },
    generator: { name: form === "quotient" ? "quotient" : "product", version: 1 },
    validator: { name: `${form}-answer`, version: 1 },
    lessons: [],
  };
}

export const multiplicationAnswer = ({ form, a, b }: Pick<InstanceDto, "form" | "a" | "b">): number => (form === "quotient" ? a / b : a * b);

const totals = (rows: number, size: number) => Array.from({ length: rows }, (_, i) => (i + 1) * size);

/** StepModels.EqualGroups, TimesArray, and DivisionArray. */
export function multiplicationSteps(form: QuestionForm, [a, b]: [number, number], kind: StepKind): StepDto[] {
  const x = multiplicationAnswer({ form, a, b });
  const step = (visual: Record<string, unknown>, code: string, values: Record<string, number>) => ({
    reveals: "x" in visual,
    visual,
    text: { code: `explain.${code}`, values },
  });
  const steps = () => {
    switch (form) {
      case "groups-of": {
        const groups = (mark: string) => ({ groups: a, size: b, mark });
        return [
          step(groups("none"), "equalGroups.show", { a, b }),
          step(groups("groups"), "equalGroups.count", { a, b }),
          step({ ...groups("groups"), totals: totals(a, b), x }, "equalGroups.solved", { a, b, x }),
        ];
      }
      case "times": {
        const grid = (mark: string) => ({ width: b, height: a, mark });
        return [
          step(grid("none"), "times.show", { a, b }),
          step(grid("rows"), "times.rows", { a, b }),
          step({ ...grid("rows"), totals: totals(a, b), x }, "times.solved", { a, b, x }),
        ];
      }
      default: {
        const grid = (mark: string) => ({ width: b, height: x, mark });
        return [
          step(grid("none"), "quotient.show", { a, b }),
          step(grid("rows"), "quotient.count", { a, b }),
          step({ ...grid("rows"), totals: totals(x, b), x }, "quotient.solved", { a, b, x }),
        ];
      }
    }
  };
  const raw = steps();
  return raw.map((s, index) => ({ kind, representation: REPRESENTATION[form] ?? "", index, count: raw.length, ...s }));
}

/** MultiplicationAnswerValidator, for the slips the tests ask about; every other wrong answer is generic. */
export function judgeMultiplication(instance: InstanceDto, text: string, submissionId: string): ValidationResponse {
  const { a, b, validator } = instance;
  const form = instance.form ?? "addition";
  const base = { validator, submissionId };
  const prefix = PREFIX[form];
  const digits = text.trim();
  if (!/^\d+$/.test(digits)) return { ...base, status: "invalid-response", code: "invalid.notAnInteger", values: { text } };
  const v = Number(digits);
  const x = multiplicationAnswer(instance);
  const numbers = { a, b, v };
  const slip = (code: string): ValidationResponse => ({ ...base, status: "incorrect", code: `${prefix}.${code}`, values: numbers });
  if (v === x) return { ...base, status: "correct", code: `${prefix}.correct`, values: { ...numbers, x } };
  if (form === "groups-of" && v === a + b) return slip("added");
  if (form === "groups-of" && v === a) return slip("count");
  if (form === "groups-of" && v === b) return slip("size");
  if (form === "groups-of" && Math.abs(v - x) === b) return slip("extra");
  if (form === "times" && v === a + b) return slip("added");
  if (form === "times" && (Math.abs(v - x) === a || Math.abs(v - x) === b)) return slip("row");
  if (form === "quotient" && v === a * b) return slip("multiplied");
  if (form === "quotient" && v === a - b) return slip("subtracted");
  if (form === "quotient" && v === b) return slip("divisor");
  return slip("generic");
}
