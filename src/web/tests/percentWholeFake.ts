// What the service gives for the whole from a percent (specs/046), for the fake API: instances, steps, judgements, and
// answers. A question says that b % of the pupils, a pupils, cycle to school, and asks how many pupils there are in all.
import type {
  Identity,
  InstanceDto,
  SkillDto,
  StepDto,
  StepKind,
  ValidationResponse,
} from "../src/api/types";

const DEFINITIONS: Record<string, [number, number]> = {
  "numbers.whole-from-percent.whole-from-percent-small": [6, 20], // 1/5, one part: 30
  "numbers.whole-from-percent.whole-from-percent-medium": [21, 35], // 7/20, one part 3: 60
  "numbers.whole-from-percent.whole-from-percent-large": [90, 75], // 3/4, one part 30: 120
};

export const isPercentWholeForm = (form: string | undefined) =>
  form === "percent-whole";

/** A skill whose practice starts on the one definition named. */
export const percentWholeSkill = (definition: string): SkillDto => ({
  id: "numbers.whole-from-percent",
  name: { nb: "Finn det hele fra prosenten", en: "Find the whole from a percentage" },
  prerequisites: [],
  ladder: [
    {
      definition,
      version: 1,
      description: { nb: "Det hele", en: "The whole" },
    },
  ],
  definitions: [`${definition}@1`],
});

export function percentWholeInstance(
  identity: Identity,
): InstanceDto | undefined {
  const known = DEFINITIONS[identity.definitionId];
  if (!known) return undefined;
  const [a, b] = known;
  return {
    identity,
    skill: "numbers.whole-from-percent",
    a,
    b,
    prompt: `percent-whole(${a}, ${b})`,
    form: "percent-whole",
    representations: {
      help: ["percent-whole-bar"],
      explanation: ["percent-whole-bar"],
    },
    generator: { name: "percent-whole", version: 1 },
    validator: { name: "percent-whole-answer", version: 1 },
    lessons: [],
  };
}

const gcd = (a: number, b: number): number => (b === 0 ? a : gcd(b, a % b));

export const percentWholeAnswer = ({ a, b }: Pick<InstanceDto, "a" | "b">) =>
  (a * 100) / b;

/** StepModels.PercentWholeBar. */
export function percentWholeSteps(
  a: number,
  b: number,
  kind: StepKind,
): StepDto[] {
  const g = gcd(b, 100);
  const [p, q] = [b / g, 100 / g];
  const each = a / p;
  const x = (a * 100) / b;
  const bar = { part: a, percent: b };
  const parts = { ...bar, top: p, bottom: q, each };
  const step = (
    index: number,
    reveals: boolean,
    visual: Record<string, unknown>,
    code: string,
    values: Record<string, number | string>,
  ): StepDto => ({
    kind,
    representation: "percent-whole-bar",
    index,
    count: 3,
    reveals,
    visual,
    text: { code, values },
  });
  return [
    step(0, false, bar, "explain.percentWhole.start", { a, b }),
    p === 1
      ? step(1, false, parts, "explain.percentWhole.partsOne", { a, b, q })
      : step(1, false, parts, "explain.percentWhole.parts", { a, b, p, q, e: each }),
    step(2, true, { ...parts, x }, "explain.percentWhole.solved", { q, e: each, x }),
  ];
}

/** SignedAnswerValidator.PercentWhole and PercentWhole.Slip. */
export function judgePercentWhole(
  instance: InstanceDto,
  text: string,
  submissionId: string,
): ValidationResponse {
  const { a, b, validator } = instance;
  const base = { validator, submissionId };
  // The answer may end in pupils.
  const measured = text.trim();
  const unit = ["elever", "pupils"].find((u) => measured.endsWith(u));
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
  const p = b / gcd(b, 100);
  const x = (a * 100) / b;
  const values = { a, b, v };
  if (v === x)
    return {
      ...base,
      status: "correct",
      code: "whole.correct",
      values: { ...values, x },
    };
  const named =
    v === a
      ? "given"
      : p > 1 && v === a / p
        ? "one"
        : v === x - a
          ? "rest"
          : (a * b) % 100 === 0 && v === (a * b) / 100
            ? "percentOf"
            : "generic";
  return { ...base, status: "incorrect", code: `whole.${named}`, values };
}
