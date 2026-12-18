// What the service gives for units of length (specs/028), for the fake API: instances, steps, judgements, and answers. A
// question is the length a in the unit b, written in the unit c; units are millimetres.
import type {
  Identity,
  InstanceDto,
  SkillDto,
  StepDto,
  StepKind,
  ValidationResponse,
} from "../src/api/types";

const DEFINITIONS: Record<string, [number, number, number]> = {
  "geometry.length-units.length-to-smaller": [3, 1000, 10], // 3 m in cm
  "geometry.length-units.length-to-larger": [400, 10, 1000], // 400 cm in m
};

const SYMBOLS: Record<number, string> = {
  1: "mm",
  10: "cm",
  100: "dm",
  1000: "m",
  1000000: "km",
};
const LADDER = [1000000, 1000, 100, 10, 1];

export const isLengthForm = (form: string | undefined) =>
  form === "length-unit";

/** A skill whose practice starts on the one definition named. */
export const lengthSkill = (definition: string): SkillDto => ({
  id: "geometry.length-units",
  name: { nb: "Lengdeenheter", en: "Units of length" },
  prerequisites: [],
  ladder: [
    {
      definition,
      version: 1,
      description: { nb: "Lengdeenheter", en: "Units of length" },
    },
  ],
  definitions: [`${definition}@1`],
});

const factorOf = (b: number, c: number) => (b > c ? b / c : c / b);
const answerOf = (a: number, b: number, c: number) =>
  b > c ? a * factorOf(b, c) : a / factorOf(b, c);

export function lengthInstance(identity: Identity): InstanceDto | undefined {
  const known = DEFINITIONS[identity.definitionId];
  if (!known) return undefined;
  const [a, b, c] = known;
  return {
    identity,
    skill: "geometry.length-units",
    a,
    b,
    c,
    prompt: `length(${a}, ${b}, ${c})`,
    form: "length-unit",
    representations: { help: ["unit-ladder"], explanation: ["unit-ladder"] },
    generator: { name: "length-unit", version: 1 },
    validator: { name: "length-unit-answer", version: 1 },
    lessons: [],
  };
}

export const lengthAnswer = ({ a, b, c }: Pick<InstanceDto, "a" | "b" | "c">) =>
  answerOf(a, b, c ?? 0);

/** StepModels.UnitLadder. */
export function lengthSteps(
  a: number,
  b: number,
  c: number,
  kind: StepKind,
): StepDto[] {
  const factor = factorOf(b, c);
  const x = answerOf(a, b, c);
  const down = b > c;
  const [from, to] = [SYMBOLS[b] ?? "", SYMBOLS[c] ?? ""];
  const step = (
    index: number,
    reveals: boolean,
    visual: Record<string, unknown>,
    code: string,
    values: Record<string, number | string>,
  ): StepDto => ({
    kind,
    representation: "unit-ladder",
    index,
    count: 3,
    reveals,
    visual,
    text: { code, values },
  });
  const units = { units: LADDER, edges: [1000, 10, 10, 10], from: b, to: c };
  return [
    step(0, false, units, "explain.unitLadder.find", { from, to }),
    step(
      1,
      false,
      { ...units, factor },
      down ? "explain.unitLadder.down" : "explain.unitLadder.up",
      { from, to, factor },
    ),
    step(
      2,
      true,
      { ...units, factor, x },
      down ? "explain.unitLadder.times" : "explain.unitLadder.divided",
      { a, from, to, factor, x },
    ),
  ];
}

/** SignedAnswerValidator.LengthUnit and LengthUnits.Slip. */
export function judgeLength(
  instance: InstanceDto,
  text: string,
  submissionId: string,
): ValidationResponse {
  const { a, b, validator } = instance;
  const c = instance.c ?? 0;
  const base = { validator, submissionId };
  const trimmed = text.trim().replace("−", "-");
  if (!/^-?\d+$/.test(trimmed))
    return {
      ...base,
      status: "invalid-response",
      code: "invalid.notAnInteger",
      values: { text },
    };
  const v = Number(trimmed);
  const x = answerOf(a, b, c);
  const values = { a, b, v };
  if (v === x)
    return {
      ...base,
      status: "correct",
      code: "length.correct",
      values: { ...values, x },
    };
  const down = b > c;
  const factors = [10, 100, 1000];
  const reversed = factors.some((f) =>
    down ? a % f === 0 && v === a / f : v === a * f,
  );
  const other = factors.some(
    (f) =>
      f !== factorOf(b, c) && (down ? v === a * f : a % f === 0 && v === a / f),
  );
  const named =
    v === a ? "same" : reversed ? "wrongWay" : other ? "factor" : "generic";
  return { ...base, status: "incorrect", code: `length.${named}`, values };
}
