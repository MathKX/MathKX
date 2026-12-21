// What the service gives for the range (specs/054), for the fake API: instances, steps, judgements, and answers. A
// question gives four numbers, a, b, c, and d, and asks for their range, the largest less the smallest.
import type {
  Identity,
  InstanceDto,
  SkillDto,
  StepDto,
  StepKind,
  ValidationResponse,
} from "../src/api/types";

const DEFINITIONS: Record<string, [number, number, number, number]> = {
  "statistics.range.range-small": [5, 2, 4, 9], // 9 - 2: range 7
  "statistics.range.range-medium": [50, 25, 20, 35], // 50 - 20: range 30
  "statistics.range.range-large": [2, 0, 8, -4], // 8 - (-4): range 12
};

export const isDataRangeForm = (form: string | undefined) => form === "range";

/** A skill whose practice starts on the one definition named. */
export const rangeSkill = (definition: string): SkillDto => ({
  id: "statistics.range",
  name: { nb: "Variasjonsbredde", en: "Range" },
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

export function rangeInstance(identity: Identity): InstanceDto | undefined {
  const known = DEFINITIONS[identity.definitionId];
  if (!known) return undefined;
  const [a, b, c, d] = known;
  return {
    identity,
    skill: "statistics.range",
    a,
    b,
    c,
    d,
    prompt: `range(${a}, ${b}, ${c}, ${d})`,
    form: "range",
    representations: {
      help: ["range-line"],
      explanation: ["range-line"],
    },
    generator: { name: "range", version: 1 },
    validator: { name: "range-answer", version: 1 },
    lessons: [],
  };
}

const spread = (numbers: number[]) => ({ low: Math.min(...numbers), high: Math.max(...numbers) });

export const rangeAnswer = ({ a, b, c, d }: Pick<InstanceDto, "a" | "b" | "c" | "d">) => {
  const { low, high } = spread([a, b, c ?? 0, d ?? 0]);
  return high - low;
};

/** StepModels.RangeLine. */
export function rangeSteps(a: number, b: number, c: number, d: number, kind: StepKind): StepDto[] {
  const numbers = { a, b, c, d };
  const { low, high } = spread([a, b, c, d]);
  const x = high - low;
  const step = (
    index: number,
    reveals: boolean,
    visual: Record<string, unknown>,
    code: string,
    values: Record<string, number | string>,
  ): StepDto => ({
    kind,
    representation: "range-line",
    index,
    count: 3,
    reveals,
    visual,
    text: { code, values },
  });
  return [
    step(0, false, numbers, "explain.range.start", numbers),
    step(1, false, { ...numbers, low, high }, "explain.range.ends", { low, high }),
    step(2, true, { ...numbers, low, high, x }, "explain.range.solved", { low, high, x }),
  ];
}

/** SignedAnswerValidator.DataRange and DataRange.Slip. */
export function judgeDataRange(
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
  const { low, high } = spread([a, b, c, d]);
  const x = high - low;
  const values = { a, b, v };
  if (v === x)
    return {
      ...base,
      status: "correct",
      code: "range.correct",
      values: { ...values, x },
    };
  const named =
    v === high
      ? "largest"
      : low < 0 && (v === high + low || v === -(high + low))
        ? "sign"
        : v === high + low
          ? "sum"
          : v === d - a
            ? "ends"
            : "generic";
  return { ...base, status: "incorrect", code: `range.${named}`, values };
}
