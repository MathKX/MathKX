// What the service gives for the area of a triangle (specs/036), for the fake API: instances, steps, judgements, and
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
  "geometry.triangle-area.triangle-small": [6, 4], // 12 cm²: the rectangle 24
  "geometry.triangle-area.triangle-medium": [8, 5],
  "geometry.triangle-area.triangle-large": [12, 9],
};

export const isTriangleAreaForm = (form: string | undefined) =>
  form === "triangle-area";

/** A skill whose practice starts on the one definition named. */
export const triangleAreaSkill = (definition: string): SkillDto => ({
  id: "geometry.triangle-area",
  name: { nb: "Arealet av en trekant", en: "The area of a triangle" },
  prerequisites: [],
  ladder: [
    {
      definition,
      version: 1,
      description: { nb: "Trekant", en: "Triangle" },
    },
  ],
  definitions: [`${definition}@1`],
});

export function triangleAreaInstance(
  identity: Identity,
): InstanceDto | undefined {
  const known = DEFINITIONS[identity.definitionId];
  if (!known) return undefined;
  const [a, b] = known;
  return {
    identity,
    skill: "geometry.triangle-area",
    a,
    b,
    prompt: `triangle(${a}, ${b})`,
    form: "triangle-area",
    representations: {
      help: ["triangle-half"],
      explanation: ["triangle-half"],
    },
    generator: { name: "triangle-area", version: 1 },
    validator: { name: "triangle-area-answer", version: 1 },
    lessons: [],
  };
}

export const triangleAreaAnswer = ({ a, b }: Pick<InstanceDto, "a" | "b">) =>
  (a * b) / 2;

/** StepModels.TriangleHalf. */
export function triangleAreaSteps(
  g: number,
  h: number,
  kind: StepKind,
): StepDto[] {
  const shape = { base: g, height: h, apex: Math.max(1, Math.floor(g / 3)) };
  const rectangle = g * h;
  const x = rectangle / 2;
  const step = (
    index: number,
    reveals: boolean,
    visual: Record<string, unknown>,
    code: string,
    values: Record<string, number | string>,
  ): StepDto => ({
    kind,
    representation: "triangle-half",
    index,
    count: 4,
    reveals,
    visual,
    text: { code, values },
  });
  return [
    step(0, false, shape, "explain.triangle.start", { g, h }),
    step(1, false, { ...shape, rectangle }, "explain.triangle.rectangle", {
      g,
      h,
      r: rectangle,
    }),
    step(
      2,
      false,
      { ...shape, rectangle, mark: "halves" },
      "explain.triangle.halves",
      {},
    ),
    step(3, true, { ...shape, rectangle, x }, "explain.triangle.solved", {
      g,
      h,
      r: rectangle,
      x,
    }),
  ];
}

/** SignedAnswerValidator.TriangleArea and TriangleArea.Slip. */
export function judgeTriangleArea(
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
  const x = (a * b) / 2;
  const values = { a, b, v };
  if (v === x)
    return {
      ...base,
      status: "correct",
      code: "triangle.correct",
      values: { ...values, x },
    };
  const named = v === a * b ? "whole" : v === a + b ? "sum" : "generic";
  return { ...base, status: "incorrect", code: `triangle.${named}`, values };
}
