// What the service gives for the median (specs/056), for the fake API: instances, steps, judgements, and answers. A
// question gives four numbers, a, b, c, and d, and asks for their median, midway between the two in the middle.
import type {
  Identity,
  InstanceDto,
  SkillDto,
  StepDto,
  StepKind,
  ValidationResponse,
} from "../src/api/types";

const DEFINITIONS: Record<string, [number, number, number, number]> = {
  "statistics.median.median-small": [4, 8, 2, 9], // (4 + 8) : 2: median 6
  "statistics.median.median-medium": [15, 10, 25, 40], // (15 + 25) : 2: median 20
  "statistics.median.median-large": [8, -8, -6, 2], // (-6 + 2) : 2: median -2
};

export const isMedianForm = (form: string | undefined) => form === "median";

/** A skill whose practice starts on the one definition named. */
export const medianSkill = (definition: string): SkillDto => ({
  id: "statistics.median",
  name: { nb: "Median", en: "Median" },
  prerequisites: [],
  ladder: [
    {
      definition,
      version: 1,
      description: { nb: "Større tall", en: "Larger numbers" },
    },
  ],
  definitions: [`${definition}@1`],
});

export function medianInstance(identity: Identity): InstanceDto | undefined {
  const known = DEFINITIONS[identity.definitionId];
  if (!known) return undefined;
  const [a, b, c, d] = known;
  return {
    identity,
    skill: "statistics.median",
    a,
    b,
    c,
    d,
    prompt: `median(${a}, ${b}, ${c}, ${d})`,
    form: "median",
    representations: {
      help: ["median-line"],
      explanation: ["median-line"],
    },
    generator: { name: "median", version: 1 },
    validator: { name: "median-answer", version: 1 },
    lessons: [],
  };
}

const sorted = (numbers: number[]) => [...numbers].sort((p, q) => p - q);
const middle = (numbers: number[]) => {
  const [, low = 0, high = 0] = sorted(numbers);
  return { low, high };
};

export const medianAnswer = ({ a, b, c, d }: Pick<InstanceDto, "a" | "b" | "c" | "d">) => {
  const { low, high } = middle([a, b, c ?? 0, d ?? 0]);
  return (low + high) / 2;
};

/** StepModels.MedianLine. */
export function medianSteps(a: number, b: number, c: number, d: number, kind: StepKind): StepDto[] {
  const numbers = { a, b, c, d };
  const { low, high } = middle([a, b, c, d]);
  const x = (low + high) / 2;
  const [p = 0, q = 0, r = 0, s = 0] = sorted([a, b, c, d]);
  const step = (
    index: number,
    reveals: boolean,
    visual: Record<string, unknown>,
    code: string,
    values: Record<string, number | string>,
  ): StepDto => ({
    kind,
    representation: "median-line",
    index,
    count: 3,
    reveals,
    visual,
    text: { code, values },
  });
  return [
    step(0, false, numbers, "explain.median.start", numbers),
    step(1, false, { ...numbers, low, high }, "explain.median.middle", { p, q, r, s }),
    step(2, true, { ...numbers, low, high, sum: low + high, x }, "explain.median.solved", { low, high, sum: low + high, x }),
  ];
}

/** SignedAnswerValidator.Median and Median.Slip. */
export function judgeMedian(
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
  const { low, high } = middle([a, b, c, d]);
  const x = (low + high) / 2;
  const values = { a, b, v };
  if (v === x)
    return {
      ...base,
      status: "correct",
      code: "median.correct",
      values: { ...values, x },
    };
  const named =
    v === low || v === high
      ? "middle"
      : v === low + high
        ? "sum"
        : (b + c) % 2 === 0 && v === (b + c) / 2
          ? "unsorted"
          : (a + b + c + d) % 4 === 0 && v === (a + b + c + d) / 4
            ? "mean"
            : "generic";
  return { ...base, status: "incorrect", code: `median.${named}`, values };
}
