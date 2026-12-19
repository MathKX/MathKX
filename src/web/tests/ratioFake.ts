// What the service gives for sharing in a ratio (specs/038), for the fake API: instances, steps, judgements, and
// answers. A question shares c kr in the ratio a : b and asks what Ada, the first, gets.
import type {
  Identity,
  InstanceDto,
  SkillDto,
  StepDto,
  StepKind,
  ValidationResponse,
} from "../src/api/types";

const DEFINITIONS: Record<string, [number, number, number]> = {
  "numbers.ratio.ratio-small": [2, 3, 30], // 6 kr a part: 12 kr
  "numbers.ratio.ratio-medium": [1, 4, 25], // one part is the share
  "numbers.ratio.ratio-large": [2, 7, 450],
};

export const isRatioForm = (form: string | undefined) => form === "ratio-share";

/** A skill whose practice starts on the one definition named. */
export const ratioSkill = (definition: string): SkillDto => ({
  id: "numbers.ratio",
  name: { nb: "Dele i et forhold", en: "Sharing in a ratio" },
  prerequisites: [],
  ladder: [
    {
      definition,
      version: 1,
      description: { nb: "Forhold", en: "Ratio" },
    },
  ],
  definitions: [`${definition}@1`],
});

export function ratioInstance(identity: Identity): InstanceDto | undefined {
  const known = DEFINITIONS[identity.definitionId];
  if (!known) return undefined;
  const [a, b, c] = known;
  return {
    identity,
    skill: "numbers.ratio",
    a,
    b,
    c,
    prompt: `ratio(${a}, ${b}, ${c})`,
    form: "ratio-share",
    representations: { help: ["ratio-bar"], explanation: ["ratio-bar"] },
    generator: { name: "ratio-share", version: 1 },
    validator: { name: "ratio-share-answer", version: 1 },
    lessons: [],
  };
}

export const ratioAnswer = ({ a, b, c }: Pick<InstanceDto, "a" | "b" | "c">) =>
  (a * (c ?? 0)) / (a + b);

/** StepModels.RatioBar. */
export function ratioSteps(
  a: number,
  b: number,
  c: number,
  kind: StepKind,
): StepDto[] {
  const bar = { first: a, second: b, whole: c };
  const n = a + b;
  const p = c / n;
  const x = a * p;
  const count = a === 1 ? 2 : 3;
  const step = (
    index: number,
    reveals: boolean,
    visual: Record<string, unknown>,
    code: string,
    values: Record<string, number | string>,
  ): StepDto => ({
    kind,
    representation: "ratio-bar",
    index,
    count,
    reveals,
    visual,
    text: { code, values },
  });
  const start = step(0, false, bar, "explain.ratio.start", { a, b, c, n });
  if (a === 1)
    return [
      start,
      step(1, true, { ...bar, part: p, x }, "explain.ratio.single", {
        c,
        n,
        p,
        x,
      }),
    ];
  return [
    start,
    step(1, false, { ...bar, part: p }, "explain.ratio.part", { c, n, p }),
    step(2, true, { ...bar, part: p, x }, "explain.ratio.solved", {
      a,
      p,
      x,
    }),
  ];
}

/** SignedAnswerValidator.RatioShare and RatioShare.Slip. */
export function judgeRatio(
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
  const part = c / (a + b);
  const x = a * part;
  const values = { a, b, c, v };
  if (v === x)
    return {
      ...base,
      status: "correct",
      code: "ratio.correct",
      values: { ...values, x },
    };
  const named =
    v === b * part
      ? "other"
      : v === part
        ? "part"
        : 2 * v === c
          ? "half"
          : "generic";
  return { ...base, status: "incorrect", code: `ratio.${named}`, values };
}
