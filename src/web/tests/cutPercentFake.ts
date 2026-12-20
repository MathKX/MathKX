// What the service gives for the percentage a price is cut by (specs/047), for the fake API: instances, steps, judgements, and
// answers. A question says that a jacket cost a kr and now costs b kr, and asks by what percentage the price is cut.
import type {
  Identity,
  InstanceDto,
  SkillDto,
  StepDto,
  StepKind,
  ValidationResponse,
} from "../src/api/types";

const DEFINITIONS: Record<string, [number, number]> = {
  "numbers.cut-percent.cut-percent-small": [50, 40], // 10/50 = 1/5: 20 %
  "numbers.cut-percent.cut-percent-medium": [160, 40], // 120/160 = 3/4: 75 %
  "numbers.cut-percent.cut-percent-large": [250, 150], // 100/250 = 2/5: 40 %
};

export const isCutPercentForm = (form: string | undefined) =>
  form === "cut-percent";

/** A skill whose practice starts on the one definition named. */
export const cutPercentSkill = (definition: string): SkillDto => ({
  id: "numbers.cut-percent",
  name: { nb: "Hvor mange prosent er prisen satt ned?", en: "By what percentage is the price cut?" },
  prerequisites: [],
  ladder: [
    {
      definition,
      version: 1,
      description: { nb: "Avslaget", en: "The cut" },
    },
  ],
  definitions: [`${definition}@1`],
});

export function cutPercentInstance(
  identity: Identity,
): InstanceDto | undefined {
  const known = DEFINITIONS[identity.definitionId];
  if (!known) return undefined;
  const [a, b] = known;
  return {
    identity,
    skill: "numbers.cut-percent",
    a,
    b,
    prompt: `cut-percent(${a}, ${b})`,
    form: "cut-percent",
    representations: {
      help: ["cut-percent-bar"],
      explanation: ["cut-percent-bar"],
    },
    generator: { name: "cut-percent", version: 1 },
    validator: { name: "cut-percent-answer", version: 1 },
    lessons: [],
  };
}

const gcd = (a: number, b: number): number => (b === 0 ? a : gcd(b, a % b));

export const cutPercentAnswer = ({ a, b }: Pick<InstanceDto, "a" | "b">) =>
  ((a - b) * 100) / a;

/** StepModels.CutPercentBar. */
export function cutPercentSteps(
  a: number,
  b: number,
  kind: StepKind,
): StepDto[] {
  const d = a - b;
  const g = gcd(d, a);
  const [p, q] = [d / g, a / g];
  const each = 100 / q;
  const x = (d * 100) / a;
  const bar = { price: a, now: b };
  const parts = { ...bar, cut: d, top: p, bottom: q };
  const step = (
    index: number,
    reveals: boolean,
    visual: Record<string, unknown>,
    code: string,
    values: Record<string, number | string>,
  ): StepDto => ({
    kind,
    representation: "cut-percent-bar",
    index,
    count: 3,
    reveals,
    visual,
    text: { code, values },
  });
  return [
    step(0, false, bar, "explain.cutPercent.start", { a, b }),
    p === d
      ? step(1, false, parts, "explain.cutPercent.parts", { a, b, d })
      : step(1, false, parts, "explain.cutPercent.simplify", { a, b, d, p, q }),
    p === 1
      ? step(2, true, { ...parts, each, x }, "explain.cutPercent.solvedOne", { q, x })
      : step(2, true, { ...parts, each, x }, "explain.cutPercent.solved", { p, q, e: each, x }),
  ];
}

/** SignedAnswerValidator.CutPercent and CutPercent.Slip. */
export function judgeCutPercent(
  instance: InstanceDto,
  text: string,
  submissionId: string,
): ValidationResponse {
  const { a, b, validator } = instance;
  const base = { validator, submissionId };
  // The answer may end in %, prosent, or percent.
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
  const d = a - b;
  const x = (d * 100) / a;
  const values = { a, b, v };
  if (v === x)
    return {
      ...base,
      status: "correct",
      code: "drop.correct",
      values: { ...values, x },
    };
  const named =
    v === d
      ? "amount"
      : v === 100 - x
        ? "left"
        : (d * 100) % b === 0 && v === (d * 100) / b
          ? "newBase"
          : "generic";
  return { ...base, status: "incorrect", code: `drop.${named}`, values };
}
