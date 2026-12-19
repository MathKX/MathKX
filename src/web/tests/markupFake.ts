// What the service gives for a price raised by a percent (specs/044), for the fake API: instances, steps, judgements,
// and answers. A question raises a price of a kr by b % and asks for the new price.
import type {
  Identity,
  InstanceDto,
  SkillDto,
  StepDto,
  StepKind,
  ValidationResponse,
} from "../src/api/types";

const DEFINITIONS: Record<string, [number, number]> = {
  "numbers.markup.markup-small": [200, 25], // a rise of 50 kr: 250 kr
  "numbers.markup.markup-medium": [80, 50], // the rise is the price less the rise
  "numbers.markup.markup-large": [650, 40],
};

export const isMarkupForm = (form: string | undefined) => form === "markup";

/** A skill whose practice starts on the one definition named. */
export const markupSkill = (definition: string): SkillDto => ({
  id: "numbers.markup",
  name: { nb: "Prisøkning i prosent", en: "A price raised by a percent" },
  prerequisites: [],
  ladder: [
    {
      definition,
      version: 1,
      description: { nb: "Dyrere", en: "Dearer" },
    },
  ],
  definitions: [`${definition}@1`],
});

export function markupInstance(identity: Identity): InstanceDto | undefined {
  const known = DEFINITIONS[identity.definitionId];
  if (!known) return undefined;
  const [a, b] = known;
  return {
    identity,
    skill: "numbers.markup",
    a,
    b,
    prompt: `markup(${a}, ${b})`,
    form: "markup",
    representations: {
      help: ["markup-bar"],
      explanation: ["markup-bar"],
    },
    generator: { name: "markup", version: 1 },
    validator: { name: "markup-answer", version: 1 },
    lessons: [],
  };
}

export const markupAnswer = ({ a, b }: Pick<InstanceDto, "a" | "b">) =>
  a + (a * b) / 100;

/** StepModels.MarkupBar. */
export function markupSteps(a: number, b: number, kind: StepKind): StepDto[] {
  const bar = { price: a, percent: b };
  const r = (a * b) / 100;
  const x = a + r;
  const step = (
    index: number,
    reveals: boolean,
    visual: Record<string, unknown>,
    code: string,
    values: Record<string, number | string>,
  ): StepDto => ({
    kind,
    representation: "markup-bar",
    index,
    count: 3,
    reveals,
    visual,
    text: { code, values },
  });
  return [
    step(0, false, bar, "explain.markup.start", { a, b }),
    step(1, false, { ...bar, rise: r }, "explain.markup.rise", { a, b, r }),
    step(2, true, { ...bar, rise: r, x }, "explain.markup.solved", { a, r, x }),
  ];
}

/** SignedAnswerValidator.Markup and Markup.Slip. */
export function judgeMarkup(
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
  const r = (a * b) / 100;
  const x = a + r;
  const values = { a, b, v };
  if (v === x)
    return {
      ...base,
      status: "correct",
      code: "markup.correct",
      values: { ...values, x },
    };
  const named =
    v === r
      ? "rise"
      : v === a - r
        ? "lowered"
        : v === a + b
          ? "plus"
          : "generic";
  return { ...base, status: "incorrect", code: `markup.${named}`, values };
}
