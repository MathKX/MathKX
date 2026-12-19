// What the service gives for the missing number from the mean (specs/043), for the fake API: instances, steps,
// judgements, and answers. A question gives the mean a of three numbers and two of them, b and c, and asks for the third.
import type {
  Identity,
  InstanceDto,
  SkillDto,
  StepDto,
  StepKind,
  ValidationResponse,
} from "../src/api/types";

const DEFINITIONS: Record<string, [number, number, number]> = {
  "statistics.mean-missing.mean-missing-small": [4, 2, 3], // 7
  "statistics.mean-missing.mean-missing-medium": [12, 8, 13], // 15
  "statistics.mean-missing.mean-missing-large": [40, 20, 35], // 65
};

export const isMeanMissingForm = (form: string | undefined) =>
  form === "mean-missing";

/** A skill whose practice starts on the one definition named. */
export const meanMissingSkill = (definition: string): SkillDto => ({
  id: "statistics.mean-missing",
  name: {
    nb: "Det manglende tallet fra gjennomsnittet",
    en: "The missing number from the mean",
  },
  prerequisites: [],
  ladder: [
    {
      definition,
      version: 1,
      description: { nb: "Tre tall", en: "Three numbers" },
    },
  ],
  definitions: [`${definition}@1`],
});

export function meanMissingInstance(
  identity: Identity,
): InstanceDto | undefined {
  const known = DEFINITIONS[identity.definitionId];
  if (!known) return undefined;
  const [a, b, c] = known;
  return {
    identity,
    skill: "statistics.mean-missing",
    a,
    b,
    c,
    prompt: `mean(${b}, ${c}, ?) = ${a}`,
    form: "mean-missing",
    representations: {
      help: ["mean-missing-bars"],
      explanation: ["mean-missing-bars"],
    },
    generator: { name: "mean-missing", version: 1 },
    validator: { name: "mean-missing-answer", version: 1 },
    lessons: [],
  };
}

export const meanMissingAnswer = ({
  a,
  b,
  c,
}: Pick<InstanceDto, "a" | "b" | "c">) => 3 * a - b - (c ?? 0);

/** StepModels.MeanMissingBars. */
export function meanMissingSteps(
  a: number,
  b: number,
  c: number,
  kind: StepKind,
): StepDto[] {
  const given = { values: [b, c], mean: a };
  const together = 3 * a;
  const known = b + c;
  const x = together - known;
  const step = (
    index: number,
    reveals: boolean,
    visual: Record<string, unknown>,
    code: string,
    values: Record<string, number | string>,
  ): StepDto => ({
    kind,
    representation: "mean-missing-bars",
    index,
    count: 3,
    reveals,
    visual,
    text: { code, values },
  });
  return [
    step(0, false, given, "explain.missing.start", { a, b, c }),
    step(1, false, { ...given, together, known }, "explain.missing.total", {
      a,
      t: together,
      b,
      c,
      k: known,
    }),
    step(2, true, { ...given, together, known, x }, "explain.missing.solved", {
      t: together,
      k: known,
      x,
    }),
  ];
}

/** SignedAnswerValidator.MeanMissing and MeanMissing.Slip. */
export function judgeMeanMissing(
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
  const x = 3 * a - b - c;
  const values = { a, b, c, v };
  if (v === x)
    return {
      ...base,
      status: "correct",
      code: "missing.correct",
      values: { ...values, x },
    };
  const named =
    v === 3 * a
      ? "total"
      : v === b + c
        ? "known"
        : v === a
          ? "mean"
          : (b + c) % 2 === 0 && v === (b + c) / 2
            ? "pair"
            : v === b || v === c
              ? "given"
              : "generic";
  return { ...base, status: "incorrect", code: `missing.${named}`, values };
}
