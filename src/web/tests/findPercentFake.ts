// What the service gives for finding the percent (specs/045), for the fake API: instances, steps, judgements, and
// answers. A question says that of b pupils, a cycle to school, and asks what percentage of the pupils cycle.
import type {
  Identity,
  InstanceDto,
  SkillDto,
  StepDto,
  StepKind,
  ValidationResponse,
} from "../src/api/types";

const DEFINITIONS: Record<string, [number, number]> = {
  "numbers.find-the-percent.find-percent-small": [9, 12], // 3/4: 75 %
  "numbers.find-the-percent.find-percent-medium": [15, 60], // 1/4, one part: 25 %
  "numbers.find-the-percent.find-percent-large": [72, 180], // 2/5: 40 %
};

export const isFindPercentForm = (form: string | undefined) =>
  form === "find-percent";

/** A skill whose practice starts on the one definition named. */
export const findPercentSkill = (definition: string): SkillDto => ({
  id: "numbers.find-the-percent",
  name: { nb: "Finn prosenten", en: "Find the percentage" },
  prerequisites: [],
  ladder: [
    {
      definition,
      version: 1,
      description: { nb: "Prosenten", en: "The percentage" },
    },
  ],
  definitions: [`${definition}@1`],
});

export function findPercentInstance(
  identity: Identity,
): InstanceDto | undefined {
  const known = DEFINITIONS[identity.definitionId];
  if (!known) return undefined;
  const [a, b] = known;
  return {
    identity,
    skill: "numbers.find-the-percent",
    a,
    b,
    prompt: `find-percent(${a}, ${b})`,
    form: "find-percent",
    representations: {
      help: ["find-percent-bar"],
      explanation: ["find-percent-bar"],
    },
    generator: { name: "find-percent", version: 1 },
    validator: { name: "find-percent-answer", version: 1 },
    lessons: [],
  };
}

const gcd = (a: number, b: number): number => (b === 0 ? a : gcd(b, a % b));

export const findPercentAnswer = ({ a, b }: Pick<InstanceDto, "a" | "b">) =>
  (a * 100) / b;

/** StepModels.FindPercentBar. */
export function findPercentSteps(
  a: number,
  b: number,
  kind: StepKind,
): StepDto[] {
  const g = gcd(a, b);
  const [p, q] = [a / g, b / g];
  const each = 100 / q;
  const x = (a * 100) / b;
  const bar = { part: a, whole: b };
  const step = (
    index: number,
    reveals: boolean,
    visual: Record<string, unknown>,
    code: string,
    values: Record<string, number | string>,
  ): StepDto => ({
    kind,
    representation: "find-percent-bar",
    index,
    count: 3,
    reveals,
    visual,
    text: { code, values },
  });
  return [
    step(0, false, bar, "explain.findPercent.start", { a, b }),
    p === a
      ? step(1, false, { ...bar, top: p, bottom: q }, "explain.findPercent.parts", { a, b })
      : step(1, false, { ...bar, top: p, bottom: q }, "explain.findPercent.simplify", { a, b, p, q }),
    p === 1
      ? step(2, true, { ...bar, top: p, bottom: q, each, x }, "explain.findPercent.solvedOne", { q, x })
      : step(2, true, { ...bar, top: p, bottom: q, each, x }, "explain.findPercent.solved", { p, q, e: each, x }),
  ];
}

/** SignedAnswerValidator.FindPercent and FindPercent.Slip. */
export function judgeFindPercent(
  instance: InstanceDto,
  text: string,
  submissionId: string,
): ValidationResponse {
  const { a, b, validator } = instance;
  const base = { validator, submissionId };
  // The answer may end in a percent sign or the word.
  const measured = text.trim();
  const unit = ["prosent", "percent", "%"].find((u) => measured.endsWith(u));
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
  const x = (a * 100) / b;
  const values = { a, b, v };
  if (v === x)
    return {
      ...base,
      status: "correct",
      code: "portion.correct",
      values: { ...values, x },
    };
  const named =
    v === a
      ? "count"
      : v === 100 - x
        ? "other"
        : b % a === 0 && v === b / a
          ? "flipped"
          : "generic";
  return { ...base, status: "incorrect", code: `portion.${named}`, values };
}
