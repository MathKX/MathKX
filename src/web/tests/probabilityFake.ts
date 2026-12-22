// What the service gives for the probability of one draw (specs/057), for the fake API: instances, steps, judgements, and
// answers. A bag holds a red and b blue balls, and the question asks for the probability of drawing a red one.
import type { AnswerDto, Identity, InstanceDto, SkillDto, StepDto, StepKind, ValidationResponse } from "../src/api/types";

const DEFINITIONS: Record<string, [number, number]> = {
  "statistics.probability.probability-small": [3, 5], // 3/8
  "statistics.probability.probability-medium": [4, 8], // 4/12 = 1/3
  "statistics.probability.probability-large": [14, 6], // 14/20 = 7/10
};

export const isProbabilityForm = (form: string | undefined) => form === "probability";

/** A skill whose practice starts on the one definition named. */
export const probabilitySkill = (definition: string): SkillDto => ({
  id: "statistics.probability",
  name: { nb: "Sannsynlighet", en: "Probability" },
  prerequisites: [],
  ladder: [{ definition, version: 1, description: { nb: "Sannsynlighet", en: "Probability" } }],
  definitions: [`${definition}@1`],
});

export function probabilityInstance(identity: Identity): InstanceDto | undefined {
  const known = DEFINITIONS[identity.definitionId];
  if (!known) return undefined;
  const [a, b] = known;
  return {
    identity,
    skill: "statistics.probability",
    a,
    b,
    prompt: `probability(${a}, ${b})`,
    form: "probability",
    representations: { help: ["probability-balls"], explanation: ["probability-balls"] },
    generator: { name: "probability", version: 1 },
    validator: { name: "probability-answer", version: 1 },
    lessons: [],
  };
}

const gcd = (a: number, b: number): number => (b === 0 ? a : gcd(b, a % b));

export const probabilityAnswer = ({ a, b }: Pick<InstanceDto, "a" | "b">): AnswerDto["answer"] => ({ kind: "fraction", value: a, denominator: a + b });

/** StepModels.ProbabilityBalls. */
export function probabilitySteps(a: number, b: number, kind: StepKind): StepDto[] {
  const total = a + b;
  const g = gcd(a, total);
  const [x, y] = [`${a}/${total}`, `${a / g}/${total / g}`];
  const balls = { red: a, blue: b };
  const step = (index: number, visual: Record<string, unknown>, code: string, values: Record<string, number | string>): StepDto => ({
    kind,
    representation: "probability-balls",
    index,
    count: 3,
    reveals: "x" in visual,
    visual,
    text: { code: `explain.probability.${code}`, values },
  });
  return [
    step(0, balls, "start", { a, b }),
    step(1, { ...balls, all: total }, "total", { a, b, t: total }),
    g === 1 ? step(2, { ...balls, all: total, x }, "solved", { a, t: total, x }) : step(2, { ...balls, all: total, x, lowest: y }, "solvedLowest", { a, t: total, x, y }),
  ];
}

/** FractionAnswerValidator.Probability and Probability.Slip. */
export function judgeProbability(instance: InstanceDto, text: string, submissionId: string): ValidationResponse {
  const { a, b, validator } = instance;
  const base = { validator, submissionId };
  const invalid = (code: string): ValidationResponse => ({ ...base, status: "invalid-response", code: `invalid.${code}`, values: { text } });
  const match = /^(-?\d+)(?:\s*\/\s*(\d+))?$/.exec(text.trim());
  if (!match) return invalid("notAFraction");
  const top = Number(match[1]);
  const bottom = match[2] === undefined ? undefined : Number(match[2]);
  if (bottom === 0) return invalid("zeroDenominator");
  const total = a + b;
  const v = bottom === undefined ? `${top}` : `${top}/${bottom}`;
  const is = (p: number, q: number) => top * q === p * (bottom ?? 1);
  if (is(a, total)) return { ...base, status: "correct", code: "chance.correct", values: { a, b, v, x: v } };
  const named = bottom === undefined ? "count" : is(a, b) ? "toOther" : is(b, total) ? "other" : is(total, a) ? "flipped" : is(1, total) ? "one" : "generic";
  return { ...base, status: "incorrect", code: `chance.${named}`, values: { a, b, v } };
}
