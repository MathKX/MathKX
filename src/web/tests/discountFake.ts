// What the service gives for a price cut by a percent (specs/039), for the fake API: instances, steps, judgements,
// and answers. A question cuts a price of a kr by b % and asks for the new price.
import type {
  Identity,
  InstanceDto,
  SkillDto,
  StepDto,
  StepKind,
  ValidationResponse,
} from "../src/api/types";

const DEFINITIONS: Record<string, [number, number]> = {
  "numbers.discount.discount-small": [200, 25], // a cut of 50 kr: 150 kr
  "numbers.discount.discount-medium": [80, 50], // the cut is the new price
  "numbers.discount.discount-large": [900, 30],
};

export const isDiscountForm = (form: string | undefined) => form === "discount";

/** A skill whose practice starts on the one definition named. */
export const discountSkill = (definition: string): SkillDto => ({
  id: "numbers.discount",
  name: { nb: "Prisavslag i prosent", en: "A price cut by a percent" },
  prerequisites: [],
  ladder: [
    {
      definition,
      version: 1,
      description: { nb: "Salg", en: "Sale" },
    },
  ],
  definitions: [`${definition}@1`],
});

export function discountInstance(identity: Identity): InstanceDto | undefined {
  const known = DEFINITIONS[identity.definitionId];
  if (!known) return undefined;
  const [a, b] = known;
  return {
    identity,
    skill: "numbers.discount",
    a,
    b,
    prompt: `discount(${a}, ${b})`,
    form: "discount",
    representations: {
      help: ["discount-bar"],
      explanation: ["discount-bar"],
    },
    generator: { name: "discount", version: 1 },
    validator: { name: "discount-answer", version: 1 },
    lessons: [],
  };
}

export const discountAnswer = ({ a, b }: Pick<InstanceDto, "a" | "b">) =>
  a - (a * b) / 100;

/** StepModels.DiscountBar. */
export function discountSteps(a: number, b: number, kind: StepKind): StepDto[] {
  const bar = { price: a, percent: b };
  const d = (a * b) / 100;
  const x = a - d;
  const count = d === x ? 2 : 3;
  const step = (
    index: number,
    reveals: boolean,
    visual: Record<string, unknown>,
    code: string,
    values: Record<string, number | string>,
  ): StepDto => ({
    kind,
    representation: "discount-bar",
    index,
    count,
    reveals,
    visual,
    text: { code, values },
  });
  const start = step(0, false, bar, "explain.discount.start", { a, b });
  if (d === x)
    return [
      start,
      step(1, true, { ...bar, cut: d, x }, "explain.discount.half", {
        a,
        b,
        d,
        x,
      }),
    ];
  return [
    start,
    step(1, false, { ...bar, cut: d }, "explain.discount.cut", { a, b, d }),
    step(2, true, { ...bar, cut: d, x }, "explain.discount.solved", {
      a,
      d,
      x,
    }),
  ];
}

/** SignedAnswerValidator.Discount and Discount.Slip. */
export function judgeDiscount(
  instance: InstanceDto,
  text: string,
  submissionId: string,
): ValidationResponse {
  const { a, b, validator } = instance;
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
  const d = (a * b) / 100;
  const x = a - d;
  const values = { a, b, v };
  if (v === x)
    return {
      ...base,
      status: "correct",
      code: "discount.correct",
      values: { ...values, x },
    };
  const named =
    v === d
      ? "cut"
      : v === a + d
        ? "raised"
        : v === a - b
          ? "minus"
          : "generic";
  return { ...base, status: "incorrect", code: `discount.${named}`, values };
}
