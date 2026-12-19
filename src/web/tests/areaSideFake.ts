// What the service gives for a side from the area (specs/041), for the fake API: instances, steps, judgements, and
// answers. A question gives a rectangle's area a and one side b, and asks for the other side.
import type {
  Identity,
  InstanceDto,
  SkillDto,
  StepDto,
  StepKind,
  ValidationResponse,
} from "../src/api/types";

const DEFINITIONS: Record<string, [number, number]> = {
  "geometry.area-side.area-side-small": [15, 3], // 5 cm
  "geometry.area-side.area-side-medium": [56, 8], // 7 cm
  "geometry.area-side.area-side-large": [72, 9], // 8 cm
};

export const isAreaSideForm = (form: string | undefined) =>
  form === "area-side";

/** A skill whose practice starts on the one definition named. */
export const areaSideSkill = (definition: string): SkillDto => ({
  id: "geometry.area-side",
  name: { nb: "Finn en side fra arealet", en: "A side from the area" },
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

export function areaSideInstance(identity: Identity): InstanceDto | undefined {
  const known = DEFINITIONS[identity.definitionId];
  if (!known) return undefined;
  const [a, b] = known;
  return {
    identity,
    skill: "geometry.area-side",
    a,
    b,
    prompt: `width(${a}, ${b})`,
    form: "area-side",
    representations: {
      help: ["area-side-grid"],
      explanation: ["area-side-grid"],
    },
    generator: { name: "area-side", version: 1 },
    validator: { name: "area-side-answer", version: 1 },
    lessons: [],
  };
}

export const areaSideAnswer = ({ a, b }: Pick<InstanceDto, "a" | "b">) => a / b;

/** StepModels.AreaSideGrid. */
export function areaSideSteps(a: number, b: number, kind: StepKind): StepDto[] {
  const given = { area: a, side: b };
  const x = a / b;
  const step = (
    index: number,
    reveals: boolean,
    visual: Record<string, unknown>,
    code: string,
    values: Record<string, number | string>,
  ): StepDto => ({
    kind,
    representation: "area-side-grid",
    index,
    count: 3,
    reveals,
    visual,
    text: { code, values },
  });
  return [
    step(0, false, given, "explain.width.start", { a, b }),
    step(1, false, { ...given, row: b }, "explain.width.row", { b }),
    step(2, true, { ...given, row: b, x }, "explain.width.solved", { a, b, x }),
  ];
}

/** SignedAnswerValidator.AreaSide and AreaSide.Slip. */
export function judgeAreaSide(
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
  const x = a / b;
  const values = { a, b, v };
  if (v === x)
    return {
      ...base,
      status: "correct",
      code: "width.correct",
      values: { ...values, x },
    };
  const named =
    v === a - b
      ? "minus"
      : a % 2 === 0 && v === a / 2 - b
        ? "perimeter"
        : v === a * b
          ? "times"
          : v === b
            ? "given"
            : "generic";
  return { ...base, status: "incorrect", code: `width.${named}`, values };
}
