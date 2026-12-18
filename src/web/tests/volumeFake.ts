// What the service gives for units of volume (specs/030), for the fake API: instances, steps, judgements, and answers. A
// question is the volume a in the unit b, written in the unit c; units are millilitres.
import type {
  Identity,
  InstanceDto,
  SkillDto,
  StepDto,
  StepKind,
  ValidationResponse,
} from "../src/api/types";

const DEFINITIONS: Record<string, [number, number, number]> = {
  "geometry.volume-units.volume-to-smaller": [3, 1000, 100], // 3 l in dl
  "geometry.volume-units.volume-to-larger": [400, 10, 1000], // 400 cl in l
};

const SYMBOLS: Record<number, string> = {
  1: "ml",
  10: "cl",
  100: "dl",
  1000: "l",
};
const LADDER = [1000, 100, 10, 1];

export const isVolumeForm = (form: string | undefined) =>
  form === "volume-unit";

/** A skill whose practice starts on the one definition named. */
export const volumeSkill = (definition: string): SkillDto => ({
  id: "geometry.volume-units",
  name: { nb: "Volumenheter", en: "Units of volume" },
  prerequisites: [],
  ladder: [
    {
      definition,
      version: 1,
      description: { nb: "Volumenheter", en: "Units of volume" },
    },
  ],
  definitions: [`${definition}@1`],
});

const factorOf = (b: number, c: number) => (b > c ? b / c : c / b);
const answerOf = (a: number, b: number, c: number) =>
  b > c ? a * factorOf(b, c) : a / factorOf(b, c);

export function volumeInstance(identity: Identity): InstanceDto | undefined {
  const known = DEFINITIONS[identity.definitionId];
  if (!known) return undefined;
  const [a, b, c] = known;
  return {
    identity,
    skill: "geometry.volume-units",
    a,
    b,
    c,
    prompt: `volume(${a}, ${b}, ${c})`,
    form: "volume-unit",
    representations: {
      help: ["volume-ladder"],
      explanation: ["volume-ladder"],
    },
    generator: { name: "volume-unit", version: 1 },
    validator: { name: "volume-unit-answer", version: 1 },
    lessons: [],
  };
}

export const volumeAnswer = ({ a, b, c }: Pick<InstanceDto, "a" | "b" | "c">) =>
  answerOf(a, b, c ?? 0);

/** StepModels.UnitLadder. */
export function volumeSteps(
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
    representation: "volume-ladder",
    index,
    count: 3,
    reveals,
    visual,
    text: { code, values },
  });
  const units = { units: LADDER, edges: [10, 10, 10], from: b, to: c };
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

/** SignedAnswerValidator.VolumeUnit and VolumeUnits.Slip. */
export function judgeVolume(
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
      code: "volume.correct",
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
  return { ...base, status: "incorrect", code: `volume.${named}`, values };
}
