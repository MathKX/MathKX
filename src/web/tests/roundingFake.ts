// What the service gives for rounding (specs/026), for the fake API: instances, steps, judgements, and answers. A question
// is a rounded to the nearest b, ten or hundred.
import type { Identity, InstanceDto, SkillDto, StepDto, StepKind, ValidationResponse } from "../src/api/types";

const DEFINITIONS: Record<string, [number, number]> = {
  "numbers.rounding.round-to-ten": [347, 10],
  "numbers.rounding.round-to-hundred": [349, 100],
  "numbers.rounding.round-to-ten-small": [65, 10],
};

export const isRoundForm = (form: string | undefined) => form === "round";

/** A skill whose practice starts on the one definition named. */
export const roundingSkill = (definition: string): SkillDto => ({
  id: "numbers.rounding",
  name: { nb: "Avrunding", en: "Rounding" },
  prerequisites: [],
  ladder: [{ definition, version: 1, description: { nb: "Avrunding", en: "Rounding" } }],
  definitions: [`${definition}@1`],
});

export function roundingInstance(identity: Identity): InstanceDto | undefined {
  const known = DEFINITIONS[identity.definitionId];
  if (!known) return undefined;
  const [a, b] = known;
  return {
    identity,
    skill: "numbers.rounding",
    a,
    b,
    prompt: `round(${a}, ${b})`,
    form: "round",
    representations: { help: ["rounding-line"], explanation: ["rounding-line"] },
    generator: { name: "round", version: 1 },
    validator: { name: "round-answer", version: 1 },
    lessons: [],
  };
}

const lower = (a: number, b: number) => Math.floor(a / b) * b;
const round = (a: number, b: number) => (a - lower(a, b) >= b / 2 ? lower(a, b) + b : lower(a, b));

export const roundingAnswer = ({ a, b }: Pick<InstanceDto, "a" | "b">) => round(a, b);

/** StepModels.RoundingLine. */
export function roundingSteps(a: number, b: number, kind: StepKind): StepDto[] {
  const [low, high, half, x] = [lower(a, b), lower(a, b) + b, lower(a, b) + b / 2, round(a, b)];
  const step = (index: number, reveals: boolean, visual: Record<string, unknown>, code: string, values: Record<string, number>): StepDto => ({
    kind,
    representation: "rounding-line",
    index,
    count: 3,
    reveals,
    visual,
    text: { code, values },
  });
  const closing = a === half ? "explain.roundingLine.halfUp" : x === high ? "explain.roundingLine.up" : "explain.roundingLine.down";
  return [
    step(0, false, { lower: low, upper: high }, "explain.roundingLine.between", { a, lower: low, upper: high }),
    step(1, false, { lower: low, upper: high, half }, "explain.roundingLine.half", { half }),
    step(2, true, { lower: low, upper: high, half, x }, closing, { a, x, place: b }),
  ];
}

/** SignedAnswerValidator.Round and Rounding.Slip. */
export function judgeRounding(instance: InstanceDto, text: string, submissionId: string): ValidationResponse {
  const { a, b, validator } = instance;
  const base = { validator, submissionId };
  const trimmed = text.trim().replace("−", "-");
  if (!/^-?\d+$/.test(trimmed)) return { ...base, status: "invalid-response", code: "invalid.notAnInteger", values: { text } };
  const v = Number(trimmed);
  const x = round(a, b);
  const values = { a, b, v };
  if (v === x) return { ...base, status: "correct", code: "round.correct", values: { ...values, x } };
  const low = lower(a, b);
  const named =
    a - low === b / 2 && v === low
      ? "half"
      : b === 100 && v === round(round(a, 10), 100)
        ? "chained"
        : v === low || v === low + b
          ? "wrongWay"
          : v === round(a, b === 10 ? 100 : 10)
            ? "place"
            : "generic";
  return { ...base, status: "incorrect", code: `round.${named}`, values };
}
