// What the service gives for a side from the perimeter (specs/040), for the fake API: instances, steps, judgements,
// and answers. A question gives a rectangle's perimeter a and one side b, and asks for the other side.
import type {
  Identity,
  InstanceDto,
  SkillDto,
  StepDto,
  StepKind,
  ValidationResponse,
} from "../src/api/types";

const DEFINITIONS: Record<string, [number, number]> = {
  "geometry.perimeter-side.perimeter-side-small": [18, 4], // 5 cm
  "geometry.perimeter-side.perimeter-side-medium": [34, 7], // 10 cm
  "geometry.perimeter-side.perimeter-side-large": [70, 12], // 23 cm
};

export const isPerimeterSideForm = (form: string | undefined) =>
  form === "perimeter-side";

/** A skill whose practice starts on the one definition named. */
export const perimeterSideSkill = (definition: string): SkillDto => ({
  id: "geometry.perimeter-side",
  name: { nb: "Finn en side fra omkretsen", en: "A side from the perimeter" },
  prerequisites: [],
  ladder: [
    {
      definition,
      version: 1,
      description: { nb: "Rektangler", en: "Rectangles" },
    },
  ],
  definitions: [`${definition}@1`],
});

export function perimeterSideInstance(
  identity: Identity,
): InstanceDto | undefined {
  const known = DEFINITIONS[identity.definitionId];
  if (!known) return undefined;
  const [a, b] = known;
  return {
    identity,
    skill: "geometry.perimeter-side",
    a,
    b,
    prompt: `side(${a}, ${b})`,
    form: "perimeter-side",
    representations: {
      help: ["perimeter-side-figure"],
      explanation: ["perimeter-side-figure"],
    },
    generator: { name: "perimeter-side", version: 1 },
    validator: { name: "perimeter-side-answer", version: 1 },
    lessons: [],
  };
}

export const perimeterSideAnswer = ({ a, b }: Pick<InstanceDto, "a" | "b">) =>
  a / 2 - b;

/** StepModels.PerimeterSideFigure. */
export function perimeterSideSteps(
  a: number,
  b: number,
  kind: StepKind,
): StepDto[] {
  const given = { perimeter: a, side: b };
  const h = a / 2;
  const x = h - b;
  const step = (
    index: number,
    reveals: boolean,
    visual: Record<string, unknown>,
    code: string,
    values: Record<string, number | string>,
  ): StepDto => ({
    kind,
    representation: "perimeter-side-figure",
    index,
    count: 3,
    reveals,
    visual,
    text: { code, values },
  });
  return [
    step(0, false, given, "explain.side.start", { a, b }),
    step(1, false, { ...given, half: h }, "explain.side.half", { a, h }),
    step(2, true, { ...given, half: h, x }, "explain.side.solved", {
      b,
      h,
      x,
    }),
  ];
}

/** SignedAnswerValidator.PerimeterSide and PerimeterSide.Slip. */
export function judgePerimeterSide(
  instance: InstanceDto,
  text: string,
  submissionId: string,
): ValidationResponse {
  const { a, b, validator } = instance;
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
  const x = a / 2 - b;
  const values = { a, b, v };
  if (v === x)
    return {
      ...base,
      status: "correct",
      code: "side.correct",
      values: { ...values, x },
    };
  const named =
    v === a - b
      ? "oneSide"
      : v === a - 2 * b
        ? "notHalved"
        : v === a / 2
          ? "half"
          : v === b
            ? "given"
            : "generic";
  return { ...base, status: "incorrect", code: `side.${named}`, values };
}
