// What the service gives for going through one (specs/037), for the fake API: instances, steps, judgements, and
// answers. A question says that a things cost b kr and asks what c of them cost.
import type {
  Identity,
  InstanceDto,
  SkillDto,
  StepDto,
  StepKind,
  ValidationResponse,
} from "../src/api/types";

const DEFINITIONS: Record<string, [number, number, number]> = {
  "numbers.unit-rate.rate-small": [3, 12, 5], // 4 kr each: 20 kr
  "numbers.unit-rate.rate-medium": [5, 35, 8],
  "numbers.unit-rate.rate-large": [8, 200, 3],
};

export const isRateForm = (form: string | undefined) => form === "unit-rate";

/** A skill whose practice starts on the one definition named. */
export const rateSkill = (definition: string): SkillDto => ({
  id: "numbers.unit-rate",
  name: { nb: "Gå veien om én", en: "Going through one" },
  prerequisites: [],
  ladder: [
    {
      definition,
      version: 1,
      description: { nb: "Billetter", en: "Tickets" },
    },
  ],
  definitions: [`${definition}@1`],
});

export function rateInstance(identity: Identity): InstanceDto | undefined {
  const known = DEFINITIONS[identity.definitionId];
  if (!known) return undefined;
  const [a, b, c] = known;
  return {
    identity,
    skill: "numbers.unit-rate",
    a,
    b,
    c,
    prompt: `rate(${a}, ${b}, ${c})`,
    form: "unit-rate",
    representations: { help: ["rate-table"], explanation: ["rate-table"] },
    generator: { name: "unit-rate", version: 1 },
    validator: { name: "unit-rate-answer", version: 1 },
    lessons: [],
  };
}

export const rateAnswer = ({ a, b, c }: Pick<InstanceDto, "a" | "b" | "c">) =>
  (c ?? 0) * (b / a);

/** StepModels.RateTable. */
export function rateSteps(
  a: number,
  b: number,
  c: number,
  kind: StepKind,
): StepDto[] {
  const table = { count: a, price: b, asked: c };
  const one = b / a;
  const x = c * one;
  const step = (
    index: number,
    reveals: boolean,
    visual: Record<string, unknown>,
    code: string,
    values: Record<string, number | string>,
  ): StepDto => ({
    kind,
    representation: "rate-table",
    index,
    count: 3,
    reveals,
    visual,
    text: { code, values },
  });
  return [
    step(0, false, table, "explain.rate.start", { a, b, c }),
    step(1, false, { ...table, one }, "explain.rate.one", { a, b, u: one }),
    step(2, true, { ...table, one, x }, "explain.rate.solved", {
      c,
      u: one,
      x,
    }),
  ];
}

/** SignedAnswerValidator.UnitRate and UnitRate.Slip. */
export function judgeRate(
  instance: InstanceDto,
  text: string,
  submissionId: string,
): ValidationResponse {
  const { a, b, validator } = instance;
  const c = instance.c ?? 0;
  const base = { validator, submissionId };
  // The answer may end in kroner.
  const measured = text.trim();
  const unit = ["kroner", "kr.", "kr"].find((u) => measured.endsWith(u));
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
  const x = c * (b / a);
  const values = { a, b, c, v };
  if (v === x)
    return {
      ...base,
      status: "correct",
      code: "rate.correct",
      values: { ...values, x },
    };
  const named =
    v === b / a
      ? "unit"
      : v === b * c
        ? "times"
        : v === b + c - a
          ? "added"
          : "generic";
  return { ...base, status: "incorrect", code: `rate.${named}`, values };
}
