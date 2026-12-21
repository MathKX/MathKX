// What the service gives for the slope of a line through two points (specs/053), for the fake API: instances, steps,
// judgements, and answers. A question gives the points (a, b) and (c, d) and asks for the slope of the line.
import type {
  Identity,
  InstanceDto,
  SkillDto,
  StepDto,
  StepKind,
  ValidationResponse,
} from "../src/api/types";

const DEFINITIONS: Record<string, [number, number, number, number]> = {
  "functions.slope.slope-small": [5, 1, 7, 7], // run 2, rise 6: slope 3
  "functions.slope.slope-medium": [1, 4, 4, 10], // 4 for the first point's y shared by its x
  "functions.slope.slope-large": [2, 9, 5, 3], // a falling line: slope -2
};

export const isSlopeForm = (form: string | undefined) => form === "slope";

/** A skill whose practice starts on the one definition named. */
export const slopeSkill = (definition: string): SkillDto => ({
  id: "functions.slope",
  name: { nb: "Stigningstall", en: "Slope" },
  prerequisites: [],
  ladder: [
    {
      definition,
      version: 1,
      description: { nb: "Brattere", en: "Steeper" },
    },
  ],
  definitions: [`${definition}@1`],
});

export function slopeInstance(identity: Identity): InstanceDto | undefined {
  const known = DEFINITIONS[identity.definitionId];
  if (!known) return undefined;
  const [a, b, c, d] = known;
  return {
    identity,
    skill: "functions.slope",
    a,
    b,
    c,
    d,
    prompt: `slope(${a}, ${b}, ${c}, ${d})`,
    form: "slope",
    representations: {
      help: ["slope-grid"],
      explanation: ["slope-grid"],
    },
    generator: { name: "slope", version: 1 },
    validator: { name: "slope-answer", version: 1 },
    lessons: [],
  };
}

export const slopeAnswer = ({ a, b, c, d }: Pick<InstanceDto, "a" | "b" | "c" | "d">) => ((d ?? 0) - b) / ((c ?? 0) - a);

/** StepModels.SlopeGrid. */
export function slopeSteps(a: number, b: number, c: number, d: number, kind: StepKind): StepDto[] {
  const points = { a, b, c, d };
  const [run, rise] = [c - a, d - b];
  const x = rise / run;
  const step = (
    index: number,
    reveals: boolean,
    visual: Record<string, unknown>,
    code: string,
    values: Record<string, number | string>,
  ): StepDto => ({
    kind,
    representation: "slope-grid",
    index,
    count: 3,
    reveals,
    visual,
    text: { code, values },
  });
  return [
    step(0, false, points, "explain.slope.start", points),
    step(1, false, { ...points, run, rise }, rise > 0 ? "explain.slope.up" : "explain.slope.down", rise > 0 ? { run, rise } : { run, fall: -rise }),
    step(2, true, { ...points, run, rise, x }, "explain.slope.solved", { run, rise, x }),
  ];
}

/** SignedAnswerValidator.Slope and Slope.Slip. */
export function judgeSlope(
  instance: InstanceDto,
  text: string,
  submissionId: string,
): ValidationResponse {
  const { a, b, validator } = instance;
  const [c, d] = [instance.c ?? 0, instance.d ?? 0];
  const base = { validator, submissionId };
  const trimmed = text.trim().replace(/^[−–]/, "-");
  if (!/^-?\d+$/.test(trimmed) || Number(trimmed) < -2147483648 || Number(trimmed) > 2147483647)
    return {
      ...base,
      status: "invalid-response",
      code: "invalid.notAnInteger",
      values: { text },
    };
  const v = Number(trimmed);
  const x = (d - b) / (c - a);
  const values = { a, b, v };
  if (v === x)
    return {
      ...base,
      status: "correct",
      code: "slope.correct",
      values: { ...values, x },
    };
  const named =
    v === d - b
      ? "rise"
      : v === c - a
        ? "run"
        : v === -x
          ? "sign"
          : (a !== 0 && b % a === 0 && v === b / a) || (c !== 0 && d % c === 0 && v === d / c)
            ? "point"
            : "generic";
  return { ...base, status: "incorrect", code: `slope.${named}`, values };
}
