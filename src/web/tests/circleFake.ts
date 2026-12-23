// What the service gives for the circumference of a circle (specs/076), for the fake API: instances, steps, judgements, and answers.
import type { Identity, InstanceDto, SkillDto, StepDto, StepKind, ValidationResponse } from "../src/api/types";
import { decimalText } from "../src/components/math/Decimals";

const SKILL = "geometry.circle-circumference";
const NAME = { nb: "Omkretsen av en sirkel", en: "The circumference of a circle" };
const DEFINITIONS: Record<string, [number, number]> = {
  [`${SKILL}.circle-small`]: [5, 1], // 15.7
  [`${SKILL}.circle-medium`]: [20, 1], // 62.8
  [`${SKILL}.circle-large`]: [3, 2], // 18.84
};

export const isCircleForm = (form: string | undefined) => form === "circle-circumference";

/** The skill, whose practice starts on the one definition named. */
export const circleSkill = (definition: string): SkillDto => ({
  id: SKILL,
  name: NAME,
  prerequisites: [],
  ladder: [{ definition, version: 1, description: NAME }],
  definitions: [`${definition}@1`],
});

export function circleInstance(identity: Identity): InstanceDto | undefined {
  const known = DEFINITIONS[identity.definitionId];
  if (!known) return undefined;
  const [a, b] = known;
  return {
    identity,
    skill: SKILL,
    a,
    b,
    prompt: `circumference(${b === 2 ? "radius" : "diameter"} ${a})`,
    form: "circle-circumference",
    representations: { help: ["circle-unroll"], explanation: ["circle-unroll"] },
    generator: { name: "circle-circumference", version: 1 },
    validator: { name: "circle-circumference-answer", version: 1 },
    lessons: [],
  };
}

/** CircleCircumference.Answer, in hundredths. */
export const circleHundredths = (a: number, b: number) => 314 * a * b;

/** StepModels.CircleUnroll. */
export function circleSteps(a: number, b: number, kind: StepKind): StepDto[] {
  const d = a * b;
  const x = decimalText(circleHundredths(a, b));
  const known = b === 2 ? { radius: a, diameter: d } : { diameter: d };
  const steps: [Record<string, unknown>, string, Record<string, string | number>][] = [
    ...(b === 2
      ? ([
          [{ radius: a }, "startRadius", { a }],
          [known, "diameter", { a, d }],
        ] as [Record<string, unknown>, string, Record<string, string | number>][])
      : ([[known, "startDiameter", { a }]] as [Record<string, unknown>, string, Record<string, string | number>][])),
    [{ ...known, three: 3 * d }, "unroll", { d, n: 3 * d }],
    [{ ...known, three: 3 * d, x }, "solved", { d, x }],
  ];
  return steps.map(([visual, code, values], index) => ({ kind, representation: "circle-unroll", index, count: steps.length, reveals: "x" in visual, visual, text: { code: `explain.circumference.${code}`, values } }));
}

/** CircleCircumference.Slip, with the answers the tests give; the slips themselves are tested in the service. */
export function judgeCircle(instance: InstanceDto, text: string, submissionId: string): ValidationResponse {
  const { a, b, validator } = instance;
  const base = { validator, submissionId };
  const v = text.trim().replace(/\s*cm$/, "").replace(",", ".");
  if (!/^-?\d{1,12}(\.\d{1,6})?$/.test(v)) return { ...base, status: "invalid-response", code: "invalid.notADecimal", values: { text } };
  const d = a * b;
  const values = { a, b, v };
  const is = (n: number) => Math.abs(Number(v) - n) < 1e-9;
  if (is(3.14 * d)) return { ...base, status: "correct", code: "circ.correct", values: { ...values, x: v } };
  const slip =
    is(1.57 * d) ? "radius"
    : b === 1 && is(6.28 * d) ? "doubled"
    : is(0.785 * d * d) ? "area"
    : is(3 * d) ? "three"
    : is(d + 3.14) || is(a + 3.14) ? "added"
    : is(31.4 * d) || is(0.314 * d) ? "point"
    : (Number(v) >= 3.1 * d && Number(v) <= 3.15 * d) || is(Math.round(3.14 * d)) ? "near"
    : "generic";
  return { ...base, status: "incorrect", code: `circ.${slip}`, values };
}
