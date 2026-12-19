// What the service gives for the height of a box from its volume (specs/042), for the fake API: instances, steps,
// judgements, and answers. A question gives a box's volume a and its bottom, b by c, and asks how high it is.
import type {
  Identity,
  InstanceDto,
  SkillDto,
  StepDto,
  StepKind,
  ValidationResponse,
} from "../src/api/types";

const DEFINITIONS: Record<string, [number, number, number]> = {
  "geometry.box-height.box-height-small": [36, 3, 3], // 4 cm
  "geometry.box-height.box-height-medium": [120, 6, 4], // 5 cm
  "geometry.box-height.box-height-large": [504, 9, 7], // 8 cm
};

export const isBoxHeightForm = (form: string | undefined) =>
  form === "box-height";

/** A skill whose practice starts on the one definition named. */
export const boxHeightSkill = (definition: string): SkillDto => ({
  id: "geometry.box-height",
  name: { nb: "Finn høyden fra volumet", en: "A box's height from its volume" },
  prerequisites: [],
  ladder: [
    { definition, version: 1, description: { nb: "Bokser", en: "Boxes" } },
  ],
  definitions: [`${definition}@1`],
});

export function boxHeightInstance(identity: Identity): InstanceDto | undefined {
  const known = DEFINITIONS[identity.definitionId];
  if (!known) return undefined;
  const [a, b, c] = known;
  return {
    identity,
    skill: "geometry.box-height",
    a,
    b,
    c,
    prompt: `height(${a}, ${b}, ${c})`,
    form: "box-height",
    representations: {
      help: ["box-height-layers"],
      explanation: ["box-height-layers"],
    },
    generator: { name: "box-height", version: 1 },
    validator: { name: "box-height-answer", version: 1 },
    lessons: [],
  };
}

export const boxHeightAnswer = ({
  a,
  b,
  c,
}: Pick<InstanceDto, "a" | "b" | "c">) => a / (b * (c ?? 1));

/** StepModels.BoxHeightLayers. */
export function boxHeightSteps(
  a: number,
  b: number,
  c: number,
  kind: StepKind,
): StepDto[] {
  const box = { volume: a, length: b, width: c };
  const base = b * c;
  const x = a / base;
  const step = (
    index: number,
    reveals: boolean,
    visual: Record<string, unknown>,
    code: string,
    values: Record<string, number | string>,
  ): StepDto => ({
    kind,
    representation: "box-height-layers",
    index,
    count: 3,
    reveals,
    visual,
    text: { code, values },
  });
  return [
    step(0, false, box, "explain.height.start", { a, b, c }),
    step(1, false, { ...box, base }, "explain.height.base", { b, c, base }),
    step(2, true, { ...box, base, x }, "explain.height.solved", { a, base, x }),
  ];
}

/** SignedAnswerValidator.BoxHeight and BoxHeight.Slip. */
export function judgeBoxHeight(
  instance: InstanceDto,
  text: string,
  submissionId: string,
): ValidationResponse {
  const { a, b, validator } = instance;
  const c = instance.c ?? 1;
  const base = { validator, submissionId };
  // The answer may end in cm.
  const measured = text.trim();
  const trimmed = (measured.endsWith("cm") ? measured.slice(0, -2) : measured)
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
  const x = a / (b * c);
  const values = { a, b, c, v };
  if (v === x)
    return {
      ...base,
      status: "correct",
      code: "height.correct",
      values: { ...values, x },
    };
  const named =
    v === b * c
      ? "base"
      : (a % b === 0 && v === a / b) || (a % c === 0 && v === a / c)
        ? "oneSide"
        : v === a - b * c
          ? "minus"
          : v === b || v === c
            ? "given"
            : "generic";
  return { ...base, status: "incorrect", code: `height.${named}`, values };
}
