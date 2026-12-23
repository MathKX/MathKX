// What the fake API needs of one question form, in one object, so that a new topic adds a file and a line in topics.ts
// (specs/077). The service is tested on its own; a fake gives what its topic's tests ask for.
import type { AnswerDto, Identity, InstanceDto, SkillDto, StepDto, StepKind, ValidationResponse } from "../src/api/types";

type Operands = Pick<InstanceDto, "a" | "b"> & { c: number; d: number };
export type FakeStep = [visual: Record<string, unknown>, text: string, values: Record<string, string | number>];

export interface TopicFake {
  form: NonNullable<InstanceDto["form"]>;
  skill: string;
  name: SkillDto["name"];
  /** Each family's one question, by the last part of its id. */
  questions: Record<string, number[]>;
  prompt(q: Operands): string;
  representation: string;
  steps(q: Operands): FakeStep[];
  answer(q: Operands): AnswerDto["answer"];
  judge(q: Operands, text: string): Pick<ValidationResponse, "status" | "code" | "values">;
}

const operands = ({ a, b, c = 0, d = 0 }: { a: number; b: number; c?: number; d?: number }): Operands => ({ a, b, c, d });

export function topicInstance(topics: TopicFake[], identity: Identity): InstanceDto | undefined {
  for (const topic of topics) {
    const [a, b, c, d] = topic.questions[identity.definitionId.slice(topic.skill.length + 1)] ?? [];
    if (!identity.definitionId.startsWith(`${topic.skill}.`) || a === undefined || b === undefined) continue;
    const q = { a, b, ...(c === undefined ? {} : { c }), ...(d === undefined ? {} : { d }) };
    return {
      identity,
      skill: topic.skill,
      ...q,
      prompt: topic.prompt(operands(q)),
      form: topic.form,
      representations: { help: [topic.representation], explanation: [topic.representation] },
      generator: { name: topic.form, version: 1 },
      validator: { name: `${topic.form}-answer`, version: 1 },
      lessons: [],
    };
  }
  return undefined;
}

/** The steps; the last one names the answer. */
export const topicSteps = (topic: TopicFake, q: { a: number; b: number; c?: number; d?: number }, kind: StepKind): StepDto[] =>
  topic.steps(operands(q)).map(([visual, code, values], index, all) => ({ kind, representation: topic.representation, index, count: all.length, reveals: index === all.length - 1, visual, text: { code, values } }));

export const topicAnswer = (topic: TopicFake, instance: InstanceDto) => topic.answer(operands(instance));

export const judgeTopic = (topic: TopicFake, instance: InstanceDto, text: string, submissionId: string): ValidationResponse => ({ validator: instance.validator, submissionId, ...topic.judge(operands(instance), text) });

/** A skill whose practice starts on the one family named. */
export const topicSkill = (topic: TopicFake, family: string): SkillDto => ({
  id: topic.skill,
  name: topic.name,
  prerequisites: [],
  ladder: [{ definition: `${topic.skill}.${family}`, version: 1, description: topic.name }],
  definitions: [`${topic.skill}.${family}@1`],
});

/** The answer without its unit, one of `units`, when it has one. */
const measured = (text: string, units: string[]) => {
  const trimmed = text.trim();
  const unit = units.find((u) => trimmed.endsWith(u));
  const typed = unit === undefined ? trimmed : trimmed.slice(0, -unit.length).trim();
  return /^[-−–]?\d{1,3}([ \u00a0\u202f]\d{3})+([.,]\d+)?$/.test(typed) ? typed.replace(/\s/g, "") : typed; // specs/086 FR-007
};

/** DecimalAnswerValidator: `slip` names a wrong number, compared by value. */
export function judgeDecimal(prefix: string, units: string[], answer: number, text: string, slip: (is: (n: number) => boolean, value: number) => string): ReturnType<TopicFake["judge"]> {
  const v = measured(text, units).replace(",", ".");
  if (!/^-?\d{1,12}(\.\d{1,6})?$/.test(v)) return { status: "invalid-response", code: "invalid.notADecimal", values: { text } };
  const is = (n: number) => Math.abs(Number(v) - n) < 1e-9;
  return is(answer) ? { status: "correct", code: `${prefix}.correct`, values: { v, x: v } } : { status: "incorrect", code: `${prefix}.${slip(is, Number(v))}`, values: { v } };
}

/** SignedAnswerValidator: a whole number. */
export function judgeWhole(prefix: string, units: string[], answer: number, text: string, slip: (v: number) => string, values: Record<string, number> = {}): ReturnType<TopicFake["judge"]> {
  const digits = measured(text, units).replace(/^[−–]/, "-");
  if (!/^-?\d{1,9}$/.test(digits)) return { status: "invalid-response", code: "invalid.notAnInteger", values: { text } };
  const v = Number(digits);
  return v === answer ? { status: "correct", code: `${prefix}.correct`, values: { ...values, v, x: v } } : { status: "incorrect", code: `${prefix}.${slip(v)}`, values: { ...values, v } };
}

/** Whether a value is a longer number, rounded or cut off after `places` decimals or more, as the service reads it. */
export const isShort = (value: number, exact: number, places: number) =>
  Array.from({ length: 7 - places }, (_, i) => 10 ** (places + i)).some((n) => [Math.round(exact * n), Math.floor(exact * n)].some((m) => Math.abs(value - m / n) < 1e-9));
