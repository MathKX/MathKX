// What the service gives for the percentage a price is raised by (specs/048), for the fake API: instances, steps, judgements,
// and answers. A question says that a bike cost a kr and now costs b kr, and asks by what percentage the price is raised.
import type {
  Identity,
  InstanceDto,
  SkillDto,
  StepDto,
  StepKind,
  ValidationResponse,
} from "../src/api/types";

const DEFINITIONS: Record<string, [number, number]> = {
  "numbers.rise-percent.rise-percent-small": [40, 50], // 10/40 = 1/4: 25 %, and 10/50 = 20 % of the new price
  "numbers.rise-percent.rise-percent-medium": [160, 280], // 120/160 = 3/4: 75 %
  "numbers.rise-percent.rise-percent-large": [250, 350], // 100/250 = 2/5: 40 %
};

export const isRisePercentForm = (form: string | undefined) =>
  form === "rise-percent";

/** A skill whose practice starts on the one definition named. */
export const risePercentSkill = (definition: string): SkillDto => ({
  id: "numbers.rise-percent",
  name: { nb: "Hvor mange prosent er prisen satt opp?", en: "By what percentage is the price raised?" },
  prerequisites: [],
  ladder: [
    {
      definition,
      version: 1,
      description: { nb: "Økningen", en: "The rise" },
    },
  ],
  definitions: [`${definition}@1`],
});

export function risePercentInstance(
  identity: Identity,
): InstanceDto | undefined {
  const known = DEFINITIONS[identity.definitionId];
  if (!known) return undefined;
  const [a, b] = known;
  return {
    identity,
    skill: "numbers.rise-percent",
    a,
    b,
    prompt: `rise-percent(${a}, ${b})`,
    form: "rise-percent",
    representations: {
      help: ["rise-percent-bar"],
      explanation: ["rise-percent-bar"],
    },
    generator: { name: "rise-percent", version: 1 },
    validator: { name: "rise-percent-answer", version: 1 },
    lessons: [],
  };
}

const gcd = (a: number, b: number): number => (b === 0 ? a : gcd(b, a % b));

export const risePercentAnswer = ({ a, b }: Pick<InstanceDto, "a" | "b">) =>
  ((b - a) * 100) / a;

/** StepModels.RisePercentBar. */
export function risePercentSteps(
  a: number,
  b: number,
  kind: StepKind,
): StepDto[] {
  const d = b - a;
  const g = gcd(d, a);
  const [p, q] = [d / g, a / g];
  const each = 100 / q;
  const x = (d * 100) / a;
  const bar = { price: a, now: b };
  const parts = { ...bar, rise: d, top: p, bottom: q };
  const step = (
    index: number,
    reveals: boolean,
    visual: Record<string, unknown>,
    code: string,
    values: Record<string, number | string>,
  ): StepDto => ({
    kind,
    representation: "rise-percent-bar",
    index,
    count: 3,
    reveals,
    visual,
    text: { code, values },
  });
  return [
    step(0, false, bar, "explain.risePercent.start", { a, b }),
    p === d
      ? step(1, false, parts, "explain.risePercent.parts", { a, b, d })
      : step(1, false, parts, "explain.risePercent.simplify", { a, b, d, p, q }),
    p === 1
      ? step(2, true, { ...parts, each, x }, "explain.risePercent.solvedOne", { q, x })
      : step(2, true, { ...parts, each, x }, "explain.risePercent.solved", { p, q, e: each, x }),
  ];
}

/** SignedAnswerValidator.RisePercent and RisePercent.Slip. */
export function judgeRisePercent(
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
  const d = b - a;
  const x = (d * 100) / a;
  const values = { a, b, v };
  if (v === x)
    return {
      ...base,
      status: "correct",
      code: "rise.correct",
      values: { ...values, x },
    };
  const named =
    v === d
      ? "amount"
      : v === 100 + x
        ? "total"
        : (d * 100) % b === 0 && v === (d * 100) / b
          ? "newBase"
          : "generic";
  return { ...base, status: "incorrect", code: `rise.${named}`, values };
}
