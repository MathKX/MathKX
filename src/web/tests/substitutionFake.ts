// What the service gives for putting a number in an expression (specs/051), for the fake API: instances, steps,
// judgements, and answers. A question gives the coefficient a, the constant b, and the value c of x, and asks for
// a · c + b.
import type {
  Identity,
  InstanceDto,
  SkillDto,
  StepDto,
  StepKind,
  ValidationResponse,
} from "../src/api/types";

const DEFINITIONS: Record<string, [number, number, number]> = {
  // 14: side by side 34 or 36, the three added 9, the product 12.
  "algebra.substitution.substitute-small": [3, 2, 4],
  "algebra.substitution.substitute-medium": [6, 9, 7],
  "algebra.substitution.substitute-large": [9, 40, 10],
};

export const isSubstitutionForm = (form: string | undefined) =>
  form === "substitution";

/** A skill whose practice starts on the one definition named. */
export const substitutionSkill = (definition: string): SkillDto => ({
  id: "algebra.substitution",
  name: { nb: "Sette inn tall i uttrykk", en: "Putting numbers in expressions" },
  prerequisites: [],
  ladder: [
    {
      definition,
      version: 1,
      description: { nb: "Sett inn", en: "Substitute" },
    },
  ],
  definitions: [`${definition}@1`],
});

export function substitutionInstance(
  identity: Identity,
): InstanceDto | undefined {
  const known = DEFINITIONS[identity.definitionId];
  if (!known) return undefined;
  const [a, b, c] = known;
  return {
    identity,
    skill: "algebra.substitution",
    a,
    b,
    c,
    prompt: `substitute(${a}, ${b}, ${c})`,
    form: "substitution",
    representations: {
      help: ["substitute-steps"],
      explanation: ["substitute-steps"],
    },
    generator: { name: "substitution", version: 1 },
    validator: { name: "substitution-answer", version: 1 },
    lessons: [],
  };
}

export const substitutionAnswer = ({
  a,
  b,
  c,
}: Pick<InstanceDto, "a" | "b" | "c">) => a * (c ?? 0) + b;

/** StepModels.SubstituteSteps. */
export function substitutionSteps(
  a: number,
  b: number,
  c: number,
  kind: StepKind,
): StepDto[] {
  const expression = { coefficient: a, constant: b, value: c };
  const product = a * c;
  const x = product + b;
  const step = (
    index: number,
    reveals: boolean,
    visual: Record<string, unknown>,
    code: string,
    values: Record<string, number | string>,
  ): StepDto => ({
    kind,
    representation: "substitute-steps",
    index,
    count: 3,
    reveals,
    visual,
    text: { code, values },
  });
  return [
    step(0, false, expression, "explain.substitution.swap", { a, b, c }),
    step(1, false, { ...expression, product }, "explain.substitution.times", {
      a,
      c,
      p: product,
    }),
    step(2, true, { ...expression, product, x }, "explain.substitution.solved", {
      p: product,
      b,
      c,
      x,
    }),
  ];
}

/** SignedAnswerValidator.Substitution and Substitution.Slip. */
export function judgeSubstitution(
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
  const x = a * c + b;
  const values = { a, b, c, v };
  if (v === x)
    return {
      ...base,
      status: "correct",
      code: "subst.correct",
      values: { ...values, x },
    };
  const joined = Number(`${a}${c}`);
  const named =
    v === joined + b || v === joined
      ? "joined"
      : v === a + b + c
        ? "added"
        : v === a * c
          ? "product"
          : "generic";
  return { ...base, status: "incorrect", code: `subst.${named}`, values };
}
