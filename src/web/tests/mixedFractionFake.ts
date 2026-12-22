// What the service gives for a mixed number as one fraction (specs/070), for the fake API: instances, steps, judgements, and answers.
import type { AnswerDto, Identity, InstanceDto, SkillDto, StepDto, StepKind, ValidationResponse } from "../src/api/types";
import { mixedText } from "../src/components/math/Fraction";

const SKILL = "numbers.mixed-numbers-as-fractions";
const NAME = { nb: "Blandede tall som brøk", en: "Mixed numbers as fractions" };
const DEFINITIONS: Record<string, [number, number, number]> = {
  [`${SKILL}.mixed-fraction-small`]: [1, 3, 5], // 1 3/5
  [`${SKILL}.mixed-fraction-medium`]: [2, 3, 4], // 2 3/4
  [`${SKILL}.mixed-fraction-large`]: [5, 7, 10], // 5 7/10
};

export const isMixedFractionForm = (form: string | undefined) => form === "mixed-fraction";

/** The skill, whose practice starts on the one definition named. */
export const mixedFractionSkill = (definition: string): SkillDto => ({
  id: SKILL,
  name: NAME,
  prerequisites: [],
  ladder: [{ definition, version: 1, description: NAME }],
  definitions: [`${definition}@1`],
});

export function mixedFractionInstance(identity: Identity): InstanceDto | undefined {
  const known = DEFINITIONS[identity.definitionId];
  if (!known) return undefined;
  const [a, b, c] = known;
  return {
    identity,
    skill: SKILL,
    a,
    b,
    c,
    prompt: `${mixedText(a, b, c)} = ?`,
    form: "mixed-fraction",
    representations: { help: ["mixed-bars"], explanation: ["mixed-bars"] },
    generator: { name: "mixed-fraction", version: 1 },
    validator: { name: "mixed-fraction-answer", version: 1 },
    lessons: [],
  };
}

export const mixedFractionAnswer = (a: number, b: number, c: number): AnswerDto["answer"] => ({ kind: "fraction", value: a * c + b, denominator: c });

/** StepModels.MixedBars. */
export function mixedFractionSteps(a: number, b: number, c: number, kind: StepKind): StepDto[] {
  const mixed = mixedText(a, b, c);
  const count = a * c + b;
  const x = `${count}/${c}`;
  const drawn = { wholes: a, top: b, parts: c, mixed };
  const step = (index: number, visual: Record<string, unknown>, code: string, values: Record<string, string | number>): StepDto => ({
    kind,
    representation: "mixed-bars",
    index,
    count: 3,
    reveals: "x" in visual,
    visual,
    text: { code: `explain.mixedFraction.${code}`, values },
  });
  return [
    step(0, drawn, "start", { d: mixed }),
    step(1, { ...drawn, cells: c }, "cut", { c }),
    step(2, { ...drawn, cells: c, count, x }, "solved", { w: a, c, b, n: count, d: mixed, x }),
  ];
}

/** FractionAnswerValidator.Mixed, with the answers the tests give; the slips themselves are tested in the service. */
export function judgeMixedFraction(instance: InstanceDto, text: string, submissionId: string): ValidationResponse {
  const { a, b, c = 1, validator } = instance;
  const base = { validator, submissionId };
  const written = /^(-?\d{1,9})(?:\/(\d{1,9}))?$/.exec(text.trim());
  if (!written || Number(written[2]) === 0) return { ...base, status: "invalid-response", code: written ? "invalid.zeroDenominator" : "invalid.notAFraction", values: { text } };
  const [p, d] = [Number(written[1]), written[2] === undefined ? undefined : Number(written[2])];
  const values = { a: mixedText(a, b, c), b, c, v: written[0] };
  const is = (top: number, bottom: number) => p * bottom === top * (d ?? 1);
  if (is(a * c + b, c)) return { ...base, status: "correct", code: "mixed.correct", values: { ...values, x: written[0] } };
  const slip =
    d === undefined ? "count"
    : is(b, c) ? "rest"
    : d === c && p === a + b ? "added"
    : d === c && p === a * b ? "multiplied"
    : d === c && p === a * 10 + b ? "joined"
    : is(a, 1) ? "wholes"
    : is(c, a * c + b) ? "flipped"
    : "generic";
  return { ...base, status: "incorrect", code: `mixed.${slip}`, values };
}
