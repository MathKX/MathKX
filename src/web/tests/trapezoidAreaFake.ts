// What the service gives for the area of a trapezoid (specs/050), for the fake API: instances, steps, judgements, and
// answers. A question gives the parallel sides a and b and the height c, in cm, and asks for the area in cm².
import type {
  Identity,
  InstanceDto,
  SkillDto,
  StepDto,
  StepKind,
  ValidationResponse,
} from "../src/api/types";

const DEFINITIONS: Record<string, [number, number, number]> = {
  // 16 cm²: the parallelogram 32, one side times the height 24 or 8, the sides' mean 4.
  "geometry.trapezoid-area.trapezoid-small": [6, 2, 4],
  "geometry.trapezoid-area.trapezoid-medium": [9, 5, 6],
  "geometry.trapezoid-area.trapezoid-large": [12, 5, 6],
};

export const isTrapezoidAreaForm = (form: string | undefined) =>
  form === "trapezoid-area";

/** A skill whose practice starts on the one definition named. */
export const trapezoidAreaSkill = (definition: string): SkillDto => ({
  id: "geometry.trapezoid-area",
  name: { nb: "Arealet av et trapes", en: "The area of a trapezoid" },
  prerequisites: [],
  ladder: [
    {
      definition,
      version: 1,
      description: { nb: "Trapes", en: "Trapezoid" },
    },
  ],
  definitions: [`${definition}@1`],
});

export function trapezoidAreaInstance(
  identity: Identity,
): InstanceDto | undefined {
  const known = DEFINITIONS[identity.definitionId];
  if (!known) return undefined;
  const [a, b, c] = known;
  return {
    identity,
    skill: "geometry.trapezoid-area",
    a,
    b,
    c,
    prompt: `trapezoid(${a}, ${b}, ${c})`,
    form: "trapezoid-area",
    representations: {
      help: ["trapezoid-double"],
      explanation: ["trapezoid-double"],
    },
    generator: { name: "trapezoid-area", version: 1 },
    validator: { name: "trapezoid-area-answer", version: 1 },
    lessons: [],
  };
}

export const trapezoidAreaAnswer = ({
  a,
  b,
  c,
}: Pick<InstanceDto, "a" | "b" | "c">) => ((a + b) * (c ?? 0)) / 2;

/** StepModels.TrapezoidDouble. */
export function trapezoidAreaSteps(
  a: number,
  b: number,
  c: number,
  kind: StepKind,
): StepDto[] {
  const shape = {
    bottom: a,
    top: b,
    height: c,
    shift: Math.max(1, Math.floor((a - b) / 2)),
  };
  const sum = a + b;
  const whole = sum * c;
  const x = whole / 2;
  const step = (
    index: number,
    reveals: boolean,
    visual: Record<string, unknown>,
    code: string,
    values: Record<string, number | string>,
  ): StepDto => ({
    kind,
    representation: "trapezoid-double",
    index,
    count: 4,
    reveals,
    visual,
    text: { code, values },
  });
  return [
    step(0, false, shape, "explain.trapezoid.start", { a, b, h: c }),
    step(1, false, { ...shape, mark: "copy", sum }, "explain.trapezoid.copy", {
      a,
      b,
      s: sum,
    }),
    step(
      2,
      false,
      { ...shape, mark: "copy", sum, whole },
      "explain.trapezoid.whole",
      { s: sum, h: c, w: whole },
    ),
    step(3, true, { ...shape, sum, whole, x }, "explain.trapezoid.solved", {
      w: whole,
      x,
    }),
  ];
}

/** SignedAnswerValidator.TrapezoidArea and TrapezoidArea.Slip. */
export function judgeTrapezoidArea(
  instance: InstanceDto,
  text: string,
  submissionId: string,
): ValidationResponse {
  const { a, b, validator } = instance;
  const c = instance.c ?? 0;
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
  const x = ((a + b) * c) / 2;
  const values = { a, b, c, v };
  if (v === x)
    return {
      ...base,
      status: "correct",
      code: "trap.correct",
      values: { ...values, x },
    };
  const named =
    v === (a + b) * c
      ? "whole"
      : v === a * c || v === b * c
        ? "side"
        : (a + b) % 2 === 0 && v === (a + b) / 2
          ? "height"
          : "generic";
  return { ...base, status: "incorrect", code: `trap.${named}`, values };
}
