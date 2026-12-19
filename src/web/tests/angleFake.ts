// What the service gives for angles (specs/032), for the fake API: instances, steps, judgements, and answers. A question
// gives the angles a and b of the figure c, 0 a line, 1 a triangle, or 2 a point, and asks for the missing one.
import type {
  Identity,
  InstanceDto,
  SkillDto,
  StepDto,
  StepKind,
  ValidationResponse,
} from "../src/api/types";

const DEFINITIONS: Record<string, [number, number, number]> = {
  "geometry.angles.angle-line": [130, 0, 0], // 130° on a line
  "geometry.angles.angle-triangle": [60, 70, 1], // 60° and 70° in a triangle
  "geometry.angles.angle-all": [150, 120, 2], // 150° and 120° around a point
};

export const isAngleForm = (form: string | undefined) =>
  form === "missing-angle";

/** A skill whose practice starts on the one definition named. */
export const angleSkill = (definition: string): SkillDto => ({
  id: "geometry.angles",
  name: { nb: "Vinkler", en: "Angles" },
  prerequisites: [],
  ladder: [
    { definition, version: 1, description: { nb: "Vinkler", en: "Angles" } },
  ],
  definitions: [`${definition}@1`],
});

const fullOf = (c: number) => (c === 2 ? 360 : 180);
const answerOf = (a: number, b: number, c: number) => fullOf(c) - a - b;

export function angleInstance(identity: Identity): InstanceDto | undefined {
  const known = DEFINITIONS[identity.definitionId];
  if (!known) return undefined;
  const [a, b, c] = known;
  return {
    identity,
    skill: "geometry.angles",
    a,
    b,
    c,
    prompt: `angle(${a}, ${b}, ${c})`,
    form: "missing-angle",
    representations: { help: ["angle-figure"], explanation: ["angle-figure"] },
    generator: { name: "missing-angle", version: 1 },
    validator: { name: "missing-angle-answer", version: 1 },
    lessons: [],
  };
}

export const angleAnswer = ({ a, b, c }: Pick<InstanceDto, "a" | "b" | "c">) =>
  answerOf(a, b, c ?? 1);

/** StepModels.AngleFigure. */
export function angleSteps(
  a: number,
  b: number,
  c: number,
  kind: StepKind,
): StepDto[] {
  const full = fullOf(c);
  const line = c === 0;
  const sum = line ? a : a + b;
  const x = answerOf(a, b, c);
  const base = { kind: c, angles: line ? [a] : [a, b], full };
  const count = line ? 2 : 3;
  const step = (
    index: number,
    reveals: boolean,
    visual: Record<string, unknown>,
    code: string,
    values: Record<string, number | string>,
  ): StepDto => ({
    kind,
    representation: "angle-figure",
    index,
    count,
    reveals,
    visual,
    text: { code, values },
  });
  const opening = step(
    0,
    false,
    base,
    `explain.angleFigure.${["line", "triangle", "point"][c]}`,
    { total: full },
  );
  const closing = (index: number) =>
    step(index, true, { ...base, sum, x }, "explain.angleFigure.solved", {
      total: full,
      s: sum,
      x,
    });
  return line
    ? [opening, closing(1)]
    : [
        opening,
        step(1, false, { ...base, sum }, "explain.angleFigure.sum", {
          a,
          b,
          s: sum,
        }),
        closing(2),
      ];
}

/** SignedAnswerValidator.MissingAngle and Angles.Slip. */
export function judgeAngle(
  instance: InstanceDto,
  text: string,
  submissionId: string,
): ValidationResponse {
  const { a, b, validator } = instance;
  const c = instance.c ?? 1;
  const base = { validator, submissionId };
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
  const values = { a, b, v, c };
  if (v === x)
    return {
      ...base,
      status: "correct",
      code: "angle.correct",
      values: { ...values, x },
    };
  const full = fullOf(c);
  const named = [90, 180, 360].some(
    (t) => t !== full && v === t - a - b && v > 0,
  )
    ? "total"
    : c !== 0 && (v === full - a || v === full - b)
      ? "one"
      : c !== 0 && v === a + b
        ? "added"
        : v === a || (c !== 0 && v === b)
          ? "same"
          : "generic";
  return { ...base, status: "incorrect", code: `angle.${named}`, values };
}
