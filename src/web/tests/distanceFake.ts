// What the service gives for the distance from a speed and a time (specs/052), for the fake API: instances, steps,
// judgements, and answers. A question has a car drive at a km/h for b hours and asks how far it goes.
import type {
  Identity,
  InstanceDto,
  SkillDto,
  StepDto,
  StepKind,
  ValidationResponse,
} from "../src/api/types";

const DEFINITIONS: Record<string, [number, number]> = {
  "numbers.speed-distance.distance-small": [40, 3], // 120 km
  "numbers.speed-distance.distance-medium": [60, 4], // the speed divided by the hours is 15
  "numbers.speed-distance.distance-large": [120, 8], // the longest road: 960 km
};

export const isDistanceForm = (form: string | undefined) => form === "distance";

/** A skill whose practice starts on the one definition named. */
export const distanceSkill = (definition: string): SkillDto => ({
  id: "numbers.speed-distance",
  name: { nb: "Fart og strekning", en: "Speed and distance" },
  prerequisites: [],
  ladder: [
    {
      definition,
      version: 1,
      description: { nb: "Lenger", en: "Further" },
    },
  ],
  definitions: [`${definition}@1`],
});

export function distanceInstance(identity: Identity): InstanceDto | undefined {
  const known = DEFINITIONS[identity.definitionId];
  if (!known) return undefined;
  const [a, b] = known;
  return {
    identity,
    skill: "numbers.speed-distance",
    a,
    b,
    prompt: `distance(${a}, ${b})`,
    form: "distance",
    representations: {
      help: ["distance-bar"],
      explanation: ["distance-bar"],
    },
    generator: { name: "distance", version: 1 },
    validator: { name: "distance-answer", version: 1 },
    lessons: [],
  };
}

export const distanceAnswer = ({ a, b }: Pick<InstanceDto, "a" | "b">) => a * b;

/** StepModels.DistanceBar. */
export function distanceSteps(a: number, b: number, kind: StepKind): StepDto[] {
  const road = { speed: a, hours: b };
  const x = a * b;
  const step = (
    index: number,
    reveals: boolean,
    visual: Record<string, unknown>,
    code: string,
    values: Record<string, number | string>,
  ): StepDto => ({
    kind,
    representation: "distance-bar",
    index,
    count: 3,
    reveals,
    visual,
    text: { code, values },
  });
  return [
    step(0, false, road, "explain.distance.start", { a, b }),
    step(1, false, { ...road, km: a }, "explain.distance.each", { a, b }),
    step(2, true, { ...road, km: a, x }, "explain.distance.solved", { a, b, x }),
  ];
}

/** SignedAnswerValidator.Distance and Distance.Slip. */
export function judgeDistance(
  instance: InstanceDto,
  text: string,
  submissionId: string,
): ValidationResponse {
  const { a, b, validator } = instance;
  const base = { validator, submissionId };
  // The answer may end in kilometres.
  const measured = text.trim();
  const unit = ["kilometres", "kilometers", "kilometre", "kilometer", "km.", "km"].find((u) => measured.endsWith(u));
  const trimmed = (
    unit === undefined ? measured : measured.slice(0, -unit.length)
  )
    .trim()
    .replace(/^[−–]/, "-");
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
  const x = a * b;
  const values = { a, b, v };
  if (v === x)
    return {
      ...base,
      status: "correct",
      code: "distance.correct",
      values: { ...values, x },
    };
  const named =
    v === a + b
      ? "added"
      : v === a
        ? "speed"
        : a % b === 0 && v === a / b
          ? "divided"
          : "generic";
  return { ...base, status: "incorrect", code: `distance.${named}`, values };
}
