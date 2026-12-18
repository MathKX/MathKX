// What the service gives for units of mass (specs/031), for the fake API: instances, steps, judgements, and answers. A
// question is the mass a in the unit b, written in the unit c; units are grams.
import type {
  Identity,
  InstanceDto,
  SkillDto,
  StepDto,
  StepKind,
  ValidationResponse,
} from "../src/api/types";

const DEFINITIONS: Record<string, [number, number, number]> = {
  "geometry.mass-units.mass-to-smaller": [3, 1000, 100], // 3 kg in hg
  "geometry.mass-units.mass-to-larger": [6000, 1, 1000], // 6000 g in kg
};

const SYMBOLS: Record<number, string> = {
  1: "g",
  100: "hg",
  1000: "kg",
  1000000: "t",
};
const LADDER = [1000000, 1000, 100, 1];

export const isMassForm = (form: string | undefined) => form === "mass-unit";

/** A skill whose practice starts on the one definition named. */
export const massSkill = (definition: string): SkillDto => ({
  id: "geometry.mass-units",
  name: { nb: "Masseenheter", en: "Units of mass" },
  prerequisites: [],
  ladder: [
    {
      definition,
      version: 1,
      description: { nb: "Masseenheter", en: "Units of mass" },
    },
  ],
  definitions: [`${definition}@1`],
});

const factorOf = (b: number, c: number) => (b > c ? b / c : c / b);
const answerOf = (a: number, b: number, c: number) =>
  b > c ? a * factorOf(b, c) : a / factorOf(b, c);

export function massInstance(identity: Identity): InstanceDto | undefined {
  const known = DEFINITIONS[identity.definitionId];
  if (!known) return undefined;
  const [a, b, c] = known;
  return {
    identity,
    skill: "geometry.mass-units",
    a,
    b,
    c,
    prompt: `mass(${a}, ${b}, ${c})`,
    form: "mass-unit",
    representations: {
      help: ["mass-ladder"],
      explanation: ["mass-ladder"],
    },
    generator: { name: "mass-unit", version: 1 },
    validator: { name: "mass-unit-answer", version: 1 },
    lessons: [],
  };
}

export const massAnswer = ({ a, b, c }: Pick<InstanceDto, "a" | "b" | "c">) =>
  answerOf(a, b, c ?? 0);

/** StepModels.UnitLadder. */
export function massSteps(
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
    representation: "mass-ladder",
    index,
    count: 3,
    reveals,
    visual,
    text: { code, values },
  });
  const units = { units: LADDER, edges: [1000, 10, 100], from: b, to: c };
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

/** SignedAnswerValidator.MassUnit and MassUnits.Slip. */
export function judgeMass(
  instance: InstanceDto,
  text: string,
  submissionId: string,
): ValidationResponse {
  const { a, b, validator } = instance;
  const c = instance.c ?? 0;
  const base = { validator, submissionId };
  // ResponseArtifact.ReadInteger: a minus, en dash, or hyphen, and a whole number in Int32 (PR 111 review).
  const trimmed = text.trim().replace(/^[−–]/, "-");
  if (
    !/^-?\d+$/.test(trimmed) ||
    Number(trimmed) < -2147483648 ||
    Number(trimmed) > 2147483647
  )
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
      code: "mass.correct",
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
  return { ...base, status: "incorrect", code: `mass.${named}`, values };
}
