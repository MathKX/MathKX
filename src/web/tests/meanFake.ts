// What the service gives for the mean (specs/033), for the fake API: instances, steps, judgements, and answers. A question
// gives three numbers, a, b, and c, and asks for their mean.
import type {
  Identity,
  InstanceDto,
  SkillDto,
  StepDto,
  StepKind,
  ValidationResponse,
} from "../src/api/types";

const DEFINITIONS: Record<string, [number, number, number]> = {
  "statistics.mean.mean-small": [2, 3, 10], // a mean of 5, a middle number of 3
  "statistics.mean.mean-twenty": [3, 18, 12],
  "statistics.mean.mean-large": [30, 55, 95],
};

export const isMeanForm = (form: string | undefined) => form === "mean";

/** A skill whose practice starts on the one definition named. */
export const meanSkill = (definition: string): SkillDto => ({
  id: "statistics.mean",
  name: { nb: "Gjennomsnitt", en: "The mean" },
  prerequisites: [],
  ladder: [
    {
      definition,
      version: 1,
      description: { nb: "Gjennomsnitt", en: "The mean" },
    },
  ],
  definitions: [`${definition}@1`],
});

export function meanInstance(identity: Identity): InstanceDto | undefined {
  const known = DEFINITIONS[identity.definitionId];
  if (!known) return undefined;
  const [a, b, c] = known;
  return {
    identity,
    skill: "statistics.mean",
    a,
    b,
    c,
    prompt: `mean(${a}, ${b}, ${c})`,
    form: "mean",
    representations: { help: ["mean-bars"], explanation: ["mean-bars"] },
    generator: { name: "mean", version: 1 },
    validator: { name: "mean-answer", version: 1 },
    lessons: [],
  };
}

export const meanAnswer = ({ a, b, c }: Pick<InstanceDto, "a" | "b" | "c">) =>
  (a + b + (c ?? 0)) / 3;

/** StepModels.MeanBars. */
export function meanSteps(
  a: number,
  b: number,
  c: number,
  kind: StepKind,
): StepDto[] {
  const values = [a, b, c];
  const s = a + b + c;
  const x = s / 3;
  const step = (
    index: number,
    reveals: boolean,
    visual: Record<string, unknown>,
    code: string,
    textValues: Record<string, number | string>,
  ): StepDto => ({
    kind,
    representation: "mean-bars",
    index,
    count: 3,
    reveals,
    visual,
    text: { code, values: textValues },
  });
  return [
    step(0, false, { values }, "explain.meanBars.start", {}),
    step(1, false, { values, sum: s }, "explain.meanBars.sum", { a, b, c, s }),
    step(2, true, { values, sum: s, x }, "explain.meanBars.solved", { s, x }),
  ];
}

/** SignedAnswerValidator.Mean and Mean.Slip. */
export function judgeMean(
  instance: InstanceDto,
  text: string,
  submissionId: string,
): ValidationResponse {
  const { a, b, validator } = instance;
  const c = instance.c ?? 0;
  const base = { validator, submissionId };
  const trimmed = text.trim().replace(/^[−–]/, "-");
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
  const sum = a + b + c;
  const x = sum / 3;
  const values = { a, b, v, c };
  if (v === x)
    return {
      ...base,
      status: "correct",
      code: "mean.correct",
      values: { ...values, x },
    };
  const middle = [a, b, c].sort((p, q) => p - q)[1];
  const named =
    v === sum
      ? "sum"
      : sum % 2 === 0 && v === sum / 2
        ? "half"
        : v === middle
          ? "middle"
          : v === Math.max(a, b, c) - Math.min(a, b, c)
            ? "range"
            : "generic";
  return { ...base, status: "incorrect", code: `mean.${named}`, values };
}
