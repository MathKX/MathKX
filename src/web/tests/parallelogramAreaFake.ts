// What the service gives for the area of a parallelogram (specs/049), for the fake API: instances, steps, judgements, and
// answers. A question gives a base a and a height b, in cm, and asks for the area in cm².
import type {
  Identity,
  InstanceDto,
  SkillDto,
  StepDto,
  StepKind,
  ValidationResponse,
} from "../src/api/types";

const DEFINITIONS: Record<string, [number, number]> = {
  "geometry.parallelogram-area.parallelogram-small": [6, 4], // 24 cm²: half of it 12, the sides added 10
  "geometry.parallelogram-area.parallelogram-medium": [8, 5],
  "geometry.parallelogram-area.parallelogram-large": [12, 5],
};

export const isParallelogramAreaForm = (form: string | undefined) =>
  form === "parallelogram-area";

/** A skill whose practice starts on the one definition named. */
export const parallelogramAreaSkill = (definition: string): SkillDto => ({
  id: "geometry.parallelogram-area",
  name: { nb: "Arealet av et parallellogram", en: "The area of a parallelogram" },
  prerequisites: [],
  ladder: [
    {
      definition,
      version: 1,
      description: { nb: "Parallellogram", en: "Parallelogram" },
    },
  ],
  definitions: [`${definition}@1`],
});

export function parallelogramAreaInstance(
  identity: Identity,
): InstanceDto | undefined {
  const known = DEFINITIONS[identity.definitionId];
  if (!known) return undefined;
  const [a, b] = known;
  return {
    identity,
    skill: "geometry.parallelogram-area",
    a,
    b,
    prompt: `parallelogram(${a}, ${b})`,
    form: "parallelogram-area",
    representations: {
      help: ["parallelogram-move"],
      explanation: ["parallelogram-move"],
    },
    generator: { name: "parallelogram-area", version: 1 },
    validator: { name: "parallelogram-area-answer", version: 1 },
    lessons: [],
  };
}

export const parallelogramAreaAnswer = ({ a, b }: Pick<InstanceDto, "a" | "b">) =>
  a * b;

/** StepModels.ParallelogramMove. */
export function parallelogramAreaSteps(
  g: number,
  h: number,
  kind: StepKind,
): StepDto[] {
  const shape = { base: g, height: h, shift: Math.max(1, Math.floor(g / 3)) };
  const x = g * h;
  const step = (
    index: number,
    reveals: boolean,
    visual: Record<string, unknown>,
    code: string,
    values: Record<string, number | string>,
  ): StepDto => ({
    kind,
    representation: "parallelogram-move",
    index,
    count: 4,
    reveals,
    visual,
    text: { code, values },
  });
  return [
    step(0, false, shape, "explain.parallelogram.start", { g, h }),
    step(1, false, { ...shape, mark: "cut" }, "explain.parallelogram.cut", {}),
    step(2, false, { ...shape, mark: "moved" }, "explain.parallelogram.moved", {
      g,
      h,
    }),
    step(3, true, { ...shape, mark: "moved", x }, "explain.parallelogram.solved", {
      g,
      h,
      x,
    }),
  ];
}

/** SignedAnswerValidator.ParallelogramArea and ParallelogramArea.Slip. */
export function judgeParallelogramArea(
  instance: InstanceDto,
  text: string,
  submissionId: string,
): ValidationResponse {
  const { a, b, validator } = instance;
  const base = { validator, submissionId };
  // The answer may end in its unit.
  const measured = text.trim();
  const unit = ["cm^2", "cm²", "cm2"].find((u) => measured.endsWith(u));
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
      code: "para.correct",
      values: { ...values, x },
    };
  const named =
    (a * b) % 2 === 0 && v === (a * b) / 2
      ? "half"
      : v === a + b
        ? "sum"
        : "generic";
  return { ...base, status: "incorrect", code: `para.${named}`, values };
}
