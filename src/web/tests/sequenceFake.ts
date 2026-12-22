// What the service gives for a term of a sequence (specs/058), for the fake API: instances, steps, judgements, and
// answers. A sequence starts a, b, c and changes by the same amount each time, and the question asks for term number d.
import type { Identity, InstanceDto, SkillDto, StepDto, StepKind, ValidationResponse } from "../src/api/types";

const DEFINITIONS: Record<string, [number, number, number, number]> = {
  "functions.number-sequences.sequence-small": [4, 7, 10, 8], // 25
  "functions.number-sequences.sequence-medium": [7, 15, 23, 14], // 111
  "functions.number-sequences.sequence-large": [70, 66, 62, 9], // 38
};

export const isNumberSequenceForm = (form: string | undefined) => form === "sequence";

/** A skill whose practice starts on the one definition named. */
export const sequenceSkill = (definition: string): SkillDto => ({
  id: "functions.number-sequences",
  name: { nb: "Tallfølger", en: "Number sequences" },
  prerequisites: [],
  ladder: [{ definition, version: 1, description: { nb: "Tallfølger", en: "Number sequences" } }],
  definitions: [`${definition}@1`],
});

export function sequenceInstance(identity: Identity): InstanceDto | undefined {
  const known = DEFINITIONS[identity.definitionId];
  if (!known) return undefined;
  const [a, b, c, d] = known;
  return {
    identity,
    skill: "functions.number-sequences",
    a,
    b,
    c,
    d,
    prompt: `sequence(${a}, ${b}, ${c}, ${d})`,
    form: "sequence",
    representations: { help: ["sequence-steps"], explanation: ["sequence-steps"] },
    generator: { name: "sequence", version: 1 },
    validator: { name: "sequence-answer", version: 1 },
    lessons: [],
  };
}

export const sequenceAnswer = ({ a, b, d }: Pick<InstanceDto, "a" | "b" | "d">) => a + ((d ?? 0) - 1) * (b - a);

/** StepModels.SequenceSteps. */
export function sequenceSteps(a: number, b: number, c: number, d: number, kind: StepKind): StepDto[] {
  const change = b - a;
  const [size, steps] = [Math.abs(change), d - 1];
  const [moved, x] = [steps * size, sequenceAnswer({ a, b, d })];
  const way = change > 0 ? "Rising" : "Falling";
  const terms = { first: a, second: b, third: c, position: d, change };
  const step = (index: number, visual: Record<string, unknown>, code: string, values: Record<string, number>): StepDto => ({
    kind,
    representation: "sequence-steps",
    index,
    count: 3,
    reveals: "x" in visual,
    visual,
    text: { code: `explain.sequence.${code}`, values },
  });
  return [
    step(0, terms, `change${way}`, { a, b, c, s: size }),
    step(1, { ...terms, steps }, "steps", { n: d, k: steps }),
    step(2, { ...terms, steps, size, moved, x }, `solved${way}`, { a, n: d, k: steps, s: size, m: moved, x }),
  ];
}

/** SignedAnswerValidator.NumberSequence and NumberSequence.Slip. */
export function judgeNumberSequence(instance: InstanceDto, text: string, submissionId: string): ValidationResponse {
  const { a, b, validator } = instance;
  const [c, d] = [instance.c ?? 0, instance.d ?? 0];
  const base = { validator, submissionId };
  const trimmed = text.trim().replace(/^[−–]/, "-");
  if (!/^-?\d+$/.test(trimmed)) return { ...base, status: "invalid-response", code: "invalid.notAnInteger", values: { text } };
  const v = Number(trimmed);
  const x = sequenceAnswer(instance);
  const values = { a, b, c, v };
  if (v === x) return { ...base, status: "correct", code: "sequence.correct", values: { ...values, x } };
  const change = b - a;
  const size = Math.abs(change);
  const named = v === a + d * change ? "extra" : v === (d - 1) * size ? "start" : v === d * size ? "times" : v === c + change ? "next" : "generic";
  return { ...base, status: "incorrect", code: `sequence.${named}`, values };
}
