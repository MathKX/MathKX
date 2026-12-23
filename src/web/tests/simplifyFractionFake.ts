// What the service gives for a fraction in lowest terms (specs/072), for the fake API: instances, steps, judgements, and answers.
import type { AnswerDto, Identity, InstanceDto, SkillDto, StepDto, StepKind, ValidationResponse } from "../src/api/types";

const SKILL = "numbers.simplifying-fractions";
const NAME = { nb: "Forkorte brøker", en: "Simplifying fractions" };
const DEFINITIONS: Record<string, [number, number]> = {
  [`${SKILL}.simplify-small`]: [6, 10], // 3/5
  [`${SKILL}.simplify-medium`]: [8, 12], // 2/3
  [`${SKILL}.simplify-large`]: [21, 28], // 3/4
};
const shared = (p: number, q: number): number => (q === 0 ? p : shared(q, p % q));

export const isSimplifyForm = (form: string | undefined) => form === "simplify-fraction";

/** The skill, whose practice starts on the one definition named. */
export const simplifySkill = (definition: string): SkillDto => ({
  id: SKILL,
  name: NAME,
  prerequisites: [],
  ladder: [{ definition, version: 1, description: NAME }],
  definitions: [`${definition}@1`],
});

export function simplifyInstance(identity: Identity): InstanceDto | undefined {
  const known = DEFINITIONS[identity.definitionId];
  if (!known) return undefined;
  const [a, b] = known;
  return {
    identity,
    skill: SKILL,
    a,
    b,
    prompt: `${a}/${b} = ?`,
    form: "simplify-fraction",
    representations: { help: ["joined-bar"], explanation: ["joined-bar"] },
    generator: { name: "simplify-fraction", version: 1 },
    validator: { name: "simplify-fraction-answer", version: 1 },
    lessons: [],
  };
}

export const simplifyAnswer = (a: number, b: number): AnswerDto["answer"] => ({ kind: "fraction", value: a / shared(a, b), denominator: b / shared(a, b) });

/** StepModels.JoinedBar. */
export function simplifySteps(a: number, b: number, kind: StepKind): StepDto[] {
  const [g, fraction] = [shared(a, b), `${a}/${b}`];
  const [top, bottom] = [a / g, b / g];
  const x = `${top}/${bottom}`;
  const drawn = { coloured: a, parts: b, fraction };
  const step = (index: number, visual: Record<string, unknown>, code: string, values: Record<string, string | number>): StepDto => ({
    kind,
    representation: "joined-bar",
    index,
    count: 3,
    reveals: "x" in visual,
    visual,
    text: { code: `explain.simplify.${code}`, values },
  });
  return [
    step(0, drawn, "start", { f: fraction, a, b }),
    step(1, { ...drawn, group: g }, "group", { a, b, g }),
    step(2, { ...drawn, group: g, top, bottom, x }, "solved", { a, b, g, p: top, q: bottom, f: fraction, x }),
  ];
}

/** SimplifyFraction.Slip, with the answers the tests give; the slips themselves are tested in the service. */
export function judgeSimplify(instance: InstanceDto, text: string, submissionId: string): ValidationResponse {
  const { a, b, validator } = instance;
  const base = { validator, submissionId };
  const match = /^(\d+)(?:\s*[/⁄]\s*(\d+))?$/.exec(text.trim());
  const n = Number(match?.[1]);
  const d = match?.[2] === undefined ? undefined : Number(match[2]);
  if (!match || d === 0) return { ...base, status: "invalid-response", code: d === 0 ? "invalid.zeroDenominator" : "invalid.notAFraction", values: { text } };
  const g = shared(a, b);
  const v = d === undefined ? `${n}` : `${n}/${d}`;
  const values = { a, b, v };
  if (n === a / g && d === b / g) return { ...base, status: "correct", code: "simp.correct", values: { ...values, x: v } };
  const factors = Array.from({ length: g }, (_, i) => i + 1).filter((k) => k > 1 && g % k === 0);
  const [over, under] = [factors.some((k) => n * k === a), factors.some((k) => (d ?? 0) * k === b)];
  const slip =
    d === undefined ? (factors.includes(n) ? "factor" : n * a === b ? "flipped" : "generic")
    : n * b === a * d ? (d < b ? "partly" : "kept")
    : (over && d === b) || (n === a && under) ? "oneSide"
    : n * a === b * d ? "flipped"
    : over && under ? "different"
    : factors.some((k) => n === a - k && d === b - k) ? "subtracted"
    : "generic";
  return { ...base, status: "incorrect", code: `simp.${slip}`, values };
}
