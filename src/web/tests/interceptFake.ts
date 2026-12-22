// What the service gives for where a line through two points crosses the y axis (specs/055), for the fake API:
// instances, steps, judgements, and answers. A question gives the points (a, b) and (c, d) and asks for the intercept.
import type {
  Identity,
  InstanceDto,
  SkillDto,
  StepDto,
  StepKind,
  ValidationResponse,
} from "../src/api/types";

const DEFINITIONS: Record<string, [number, number, number, number]> = {
  "functions.intercept.intercept-small": [2, 6, 5, 9], // slope 1: intercept 4
  "functions.intercept.intercept-medium": [2, 6, 4, 4], // slope -1: intercept 8, and 6 - 2 is the second point's y
  "functions.intercept.intercept-large": [1, 7, 3, 3], // slope -2: intercept 9
};

export const isInterceptForm = (form: string | undefined) => form === "intercept";

/** A skill whose practice starts on the one definition named. */
export const interceptSkill = (definition: string): SkillDto => ({
  id: "functions.intercept",
  name: { nb: "Konstantledd", en: "The y-intercept" },
  prerequisites: [],
  ladder: [
    {
      definition,
      version: 1,
      description: { nb: "Linjer som synker", en: "Falling lines" },
    },
  ],
  definitions: [`${definition}@1`],
});

export function interceptInstance(identity: Identity): InstanceDto | undefined {
  const known = DEFINITIONS[identity.definitionId];
  if (!known) return undefined;
  const [a, b, c, d] = known;
  return {
    identity,
    skill: "functions.intercept",
    a,
    b,
    c,
    d,
    prompt: `intercept(${a}, ${b}, ${c}, ${d})`,
    form: "intercept",
    representations: {
      help: ["intercept-grid"],
      explanation: ["intercept-grid"],
    },
    generator: { name: "intercept", version: 1 },
    validator: { name: "intercept-answer", version: 1 },
    lessons: [],
  };
}

const slopeOf = (a: number, b: number, c: number, d: number) => (d - b) / (c - a);

export const interceptAnswer = ({ a, b, c, d }: Pick<InstanceDto, "a" | "b" | "c" | "d">) => b - a * slopeOf(a, b, c ?? 0, d ?? 0);

/** StepModels.InterceptGrid. */
export function interceptSteps(a: number, b: number, c: number, d: number, kind: StepKind): StepDto[] {
  const points = { a, b, c, d };
  const [run, rise] = [c - a, d - b];
  const m = rise / run;
  const x = b - a * m;
  const step = (
    index: number,
    reveals: boolean,
    visual: Record<string, unknown>,
    code: string,
    values: Record<string, number | string>,
  ): StepDto => ({
    kind,
    representation: "intercept-grid",
    index,
    count: 3,
    reveals,
    visual,
    text: { code, values },
  });
  return [
    step(0, false, points, "explain.intercept.start", points),
    step(1, false, { ...points, run, rise, m }, rise > 0 ? "explain.intercept.up" : "explain.intercept.down", rise > 0 ? { run, rise, m } : { run, fall: -rise, m }),
    step(2, true, { ...points, run, rise, m, x }, "explain.intercept.solved", { a, b, m, x }),
  ];
}

/** SignedAnswerValidator.Intercept and Intercept.Slip. */
export function judgeIntercept(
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
  const m = slopeOf(a, b, c, d);
  const x = b - a * m;
  const values = { a, b, v };
  if (v === x)
    return {
      ...base,
      status: "correct",
      code: "intercept.correct",
      values: { ...values, x },
    };
  const named = v === b || v === d ? "point" : v === m ? "slope" : v === b + m * a ? "direction" : v === b - m ? "onestep" : "generic";
  return { ...base, status: "incorrect", code: `intercept.${named}`, values };
}
