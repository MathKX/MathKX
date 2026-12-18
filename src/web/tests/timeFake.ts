// What the service gives for units of time (specs/029), for the fake API: instances, steps, judgements, and answers. A
// question is the time a in the unit b, written in the unit c; units are seconds.
import type {
  Identity,
  InstanceDto,
  SkillDto,
  StepDto,
  StepKind,
  ValidationResponse,
} from "../src/api/types";

const DEFINITIONS: Record<string, [number, number, number]> = {
  "geometry.time-units.time-to-smaller": [3, 3600, 60], // 3 hours in minutes
  "geometry.time-units.time-to-larger": [48, 3600, 86400], // 48 hours in days
};

const NAMES: Record<number, string> = {
  1: "s",
  60: "min",
  3600: "h",
  86400: "d",
};
const LADDER = [86400, 3600, 60, 1];

export const isTimeForm = (form: string | undefined) => form === "time-unit";

/** A skill whose practice starts on the one definition named. */
export const timeSkill = (definition: string): SkillDto => ({
  id: "geometry.time-units",
  name: { nb: "Tidsenheter", en: "Units of time" },
  prerequisites: [],
  ladder: [
    {
      definition,
      version: 1,
      description: { nb: "Tidsenheter", en: "Units of time" },
    },
  ],
  definitions: [`${definition}@1`],
});

const factorOf = (b: number, c: number) => (b > c ? b / c : c / b);
const answerOf = (a: number, b: number, c: number) =>
  b > c ? a * factorOf(b, c) : a / factorOf(b, c);

export function timeInstance(identity: Identity): InstanceDto | undefined {
  const known = DEFINITIONS[identity.definitionId];
  if (!known) return undefined;
  const [a, b, c] = known;
  return {
    identity,
    skill: "geometry.time-units",
    a,
    b,
    c,
    prompt: `time(${a}, ${b}, ${c})`,
    form: "time-unit",
    representations: { help: ["time-ladder"], explanation: ["time-ladder"] },
    generator: { name: "time-unit", version: 1 },
    validator: { name: "time-unit-answer", version: 1 },
    lessons: [],
  };
}

export const timeAnswer = ({ a, b, c }: Pick<InstanceDto, "a" | "b" | "c">) =>
  answerOf(a, b, c ?? 1);

/** StepModels.TimeLadder. */
export function timeSteps(
  a: number,
  b: number,
  c: number,
  kind: StepKind,
): StepDto[] {
  const factor = factorOf(b, c);
  const x = answerOf(a, b, c);
  const down = b > c;
  const [from, to] = [NAMES[b] ?? "", NAMES[c] ?? ""];
  const step = (
    index: number,
    reveals: boolean,
    visual: Record<string, unknown>,
    code: string,
    values: Record<string, number | string>,
  ): StepDto => ({
    kind,
    representation: "time-ladder",
    index,
    count: 3,
    reveals,
    visual,
    text: { code, values },
  });
  const units = { units: LADDER, edges: [24, 60, 60], from: b, to: c };
  return [
    step(0, false, units, "explain.timeLadder.find", { from, to }),
    step(
      1,
      false,
      { ...units, factor },
      down ? "explain.timeLadder.down" : "explain.timeLadder.up",
      { from, to, factor },
    ),
    step(
      2,
      true,
      { ...units, factor, x },
      down ? "explain.timeLadder.times" : "explain.timeLadder.divided",
      { a, from, to, factor, x },
    ),
  ];
}

/** SignedAnswerValidator.TimeUnit and TimeUnits.Slip. */
export function judgeTime(
  instance: InstanceDto,
  text: string,
  submissionId: string,
): ValidationResponse {
  const { a, b, validator } = instance;
  const c = instance.c ?? 1;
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
      code: "time.correct",
      values: { ...values, x },
    };
  const down = b > c;
  const f = factorOf(b, c);
  const reversed = down ? a % f === 0 && v === a / f : v === a * f;
  const decimal = [10, 100].some((t) =>
    down ? v === a * t : a % t === 0 && v === a / t,
  );
  const named =
    v === a ? "same" : reversed ? "wrongWay" : decimal ? "decimal" : "generic";
  return { ...base, status: "incorrect", code: `time.${named}`, values };
}
