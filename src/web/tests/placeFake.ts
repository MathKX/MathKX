// What the service gives for place value (specs/027), for the fake API: instances, steps, judgements, and answers. A
// question is what the digit c is worth in a, standing in the place b.
import type { Identity, InstanceDto, SkillDto, StepDto, StepKind, ValidationResponse } from "../src/api/types";

const DEFINITIONS: Record<string, [number, number]> = {
  "numbers.place-value.place-three-digit": [347, 10],
  "numbers.place-value.place-four-digit": [1462, 100],
};

export const isPlaceForm = (form: string | undefined) => form === "place-value";

/** A skill whose practice starts on the one definition named. */
export const placeSkill = (definition: string): SkillDto => ({
  id: "numbers.place-value",
  name: { nb: "Plassverdi", en: "Place value" },
  prerequisites: [],
  ladder: [{ definition, version: 1, description: { nb: "Plassverdi", en: "Place value" } }],
  definitions: [`${definition}@1`],
});

const digitOf = (a: number, b: number) => Math.floor(a / b) % 10;

export function placeInstance(identity: Identity): InstanceDto | undefined {
  const known = DEFINITIONS[identity.definitionId];
  if (!known) return undefined;
  const [a, b] = known;
  const c = digitOf(a, b);
  return {
    identity,
    skill: "numbers.place-value",
    a,
    b,
    c,
    prompt: `place(${c}, ${a}, ${b})`,
    form: "place-value",
    representations: { help: ["place-table"], explanation: ["place-table"] },
    generator: { name: "place-value", version: 1 },
    validator: { name: "place-value-answer", version: 1 },
    lessons: [],
  };
}

export const placeAnswer = ({ a, b }: Pick<InstanceDto, "a" | "b">) => digitOf(a, b) * b;

/** StepModels.PlaceTable. */
export function placeSteps(a: number, b: number, kind: StepKind): StepDto[] {
  const width = String(a).length;
  const places = Array.from({ length: width }, (_, i) => 10 ** (width - 1 - i));
  const digits = places.map((p) => Math.floor(a / p) % 10);
  const digit = digitOf(a, b);
  const x = digit * b;
  const step = (index: number, reveals: boolean, visual: Record<string, unknown>, code: string, values: Record<string, number>): StepDto => ({
    kind,
    representation: "place-table",
    index,
    count: 3,
    reveals,
    visual,
    text: { code, values },
  });
  return [
    step(0, false, { places, digits, digit }, "explain.placeTable.columns", { a }),
    step(1, false, { places, digits, digit, place: b }, "explain.placeTable.column", { digit, place: b }),
    step(2, true, { places, digits, digit, place: b, x }, "explain.placeTable.worth", { digit, place: b, x }),
  ];
}

/** SignedAnswerValidator.PlaceValue and PlaceValue.Slip. */
export function judgePlace(instance: InstanceDto, text: string, submissionId: string): ValidationResponse {
  const { a, b, validator } = instance;
  const base = { validator, submissionId };
  const trimmed = text.trim().replace("−", "-");
  if (!/^-?\d+$/.test(trimmed)) return { ...base, status: "invalid-response", code: "invalid.notAnInteger", values: { text } };
  const v = Number(trimmed);
  const digit = digitOf(a, b);
  const x = digit * b;
  const values = { a, b, v };
  if (v === x) return { ...base, status: "correct", code: "place.correct", values: { ...values, x } };
  const named = v === digit ? "digit" : v === digit * b * 10 || v === digit * (b / 10) ? "shifted" : v === a % (b * 10) ? "tail" : "generic";
  return { ...base, status: "incorrect", code: `place.${named}`, values };
}
