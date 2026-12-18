// What the service gives for powers, square roots, and Pythagoras (specs/019), for the fake API: instances, steps,
// judgements, and the square explorer.
import type { Identity, InstanceDto, QuestionForm, SkillDto, SquareExplorerDto, StepDto, StepKind, ValidationResponse } from "../src/api/types";

const DEFINITIONS: Record<string, { form: QuestionForm; numbers: [number, number] }> = {
  "numbers.powers.square-numbers": { form: "square-number", numbers: [7, 2] },
  "numbers.powers.powers": { form: "power", numbers: [3, 4] },
  "numbers.square-roots.of-square-numbers": { form: "square-root", numbers: [36, 2] },
  "geometry.pythagorean-theorem.hypotenuse": { form: "hypotenuse", numbers: [6, 8] },
  "geometry.pythagorean-theorem.leg": { form: "leg", numbers: [5, 13] },
};
const REPRESENTATION: Partial<Record<QuestionForm, string>> = {
  "square-number": "grid-square",
  power: "repeated-factors",
  "square-root": "grid-square",
  hypotenuse: "right-triangle",
  leg: "right-triangle",
};
const PREFIX: Partial<Record<QuestionForm, string>> = {
  "square-number": "square",
  power: "power",
  "square-root": "root",
  hypotenuse: "hypotenuse",
  leg: "leg",
};
const GENERATOR: Partial<Record<QuestionForm, string>> = {
  "square-number": "power",
  power: "power",
  "square-root": "square-root",
  hypotenuse: "right-triangle",
  leg: "right-triangle-leg",
};

/** A skill whose practice starts on the one definition named. */
export const powerSkill = (definition: string): SkillDto => {
  const id = definition.slice(0, definition.lastIndexOf("."));
  return {
    id,
    name: { nb: "Potenser", en: "Powers" },
    prerequisites: [],
    ladder: [{ definition, version: 1, description: { nb: "Potenser", en: "Powers" } }],
    definitions: [`${definition}@1`],
  };
};

export const isPowerForm = (form: string | undefined): form is QuestionForm => form !== undefined && form in REPRESENTATION;

export function powerInstance(identity: Identity): InstanceDto | undefined {
  const known = DEFINITIONS[identity.definitionId];
  if (!known) return undefined;
  const { form } = known;
  const [a, b] = known.numbers;
  const representation = REPRESENTATION[form] ?? "";
  return {
    identity,
    skill: identity.definitionId.slice(0, identity.definitionId.lastIndexOf(".")),
    a,
    b,
    prompt: form === "square-root" ? `√${a}` : form === "hypotenuse" ? `√(${a}² + ${b}²)` : form === "leg" ? `√(${b}² − ${a}²)` : `${a}^${b}`,
    form,
    representations: { help: [representation], explanation: [representation] },
    generator: { name: GENERATOR[form] ?? "", version: 1 },
    validator: { name: `${form}-answer`, version: 1 },
    lessons: [],
  };
}

const root = (n: number) => Math.round(Math.sqrt(n));

export const powerAnswer = ({ form, a, b }: Pick<InstanceDto, "form" | "a" | "b">): number =>
  form === "square-root" ? root(a) : form === "hypotenuse" ? root(a * a + b * b) : form === "leg" ? root(b * b - a * a) : a ** b;

/** StepModels.GridSquare, GridRoot, Factors, TriangleHypotenuse, and TriangleLeg. */
export function powerSteps(form: QuestionForm, [a, b]: [number, number], kind: StepKind): StepDto[] {
  const x = powerAnswer({ form, a, b });
  const step = (visual: Record<string, unknown>, code: string, values: Record<string, number>) => ({
    reveals: "x" in visual,
    visual,
    text: { code: `explain.${code}`, values },
  });
  const steps = () => {
    switch (form) {
      case "square-number": {
        const grid = (mark: string) => ({ width: a, height: a, mark });
        return [
          step(grid("none"), "gridSquare.show", { a }),
          step(grid("rows"), "gridSquare.rows", { a }),
          step({ ...grid("rows"), x }, "gridSquare.solvedSquare", { a, x }),
        ];
      }
      case "square-root": {
        const grid = (mark: string) => ({ width: x, height: x, mark });
        return [
          step(grid("none"), "gridSquare.root", { a }),
          step(grid("rows"), "gridSquare.count", { a }),
          step({ ...grid("rows"), x }, "gridSquare.solvedRoot", { a, x }),
        ];
      }
      case "power": {
        const products = Array.from({ length: b }, (_, i) => a ** (i + 1));
        const row = (used: number) => ({ base: a, exponent: b, factors: [products[used - 1], ...Array.from({ length: b - used }, () => a)] });
        const middle = Array.from({ length: Math.max(0, b - 2) }, (_, i) =>
          step(row(i + 2), "factors.multiply", { p: products[i] ?? 0, a, q: products[i + 1] ?? 0 }),
        );
        return [step(row(1), "factors.show", { a, b }), ...middle, step({ ...row(b), x }, "factors.solved", { p: products[b - 2] ?? 0, a, b, x })];
      }
      case "hypotenuse": {
        const [aa, bb] = [a * a, b * b];
        const triangle = (mark: string) => ({ across: a, up: b, find: "long", mark });
        return [
          step(triangle("none"), "triangle.showHypotenuse", { a, b }),
          step({ ...triangle("squares"), acrossSquare: aa, upSquare: bb }, "triangle.squares", { a, aa, b, bb }),
          step({ ...triangle("all"), acrossSquare: aa, upSquare: bb, longSquare: aa + bb }, "triangle.sum", { aa, bb, s: aa + bb }),
          step({ ...triangle("all"), acrossSquare: aa, upSquare: bb, longSquare: aa + bb, x }, "triangle.solvedHypotenuse", { s: aa + bb, x }),
        ];
      }
      default: {
        const [aa, bb] = [a * a, b * b];
        const triangle = (mark: string) => ({ across: a, up: x, long: b, find: "up", mark }); // to scale, so the size is sent
        return [
          step(triangle("none"), "triangle.showLeg", { a, b }),
          step({ ...triangle("squares"), acrossSquare: aa, longSquare: bb }, "triangle.squares", { a, aa, b, bb }),
          step({ ...triangle("all"), acrossSquare: aa, longSquare: bb, upSquare: bb - aa }, "triangle.difference", { aa, bb, s: bb - aa }),
          step({ ...triangle("all"), acrossSquare: aa, longSquare: bb, upSquare: bb - aa, x }, "triangle.solvedLeg", { s: bb - aa, x }),
        ];
      }
    }
  };
  const raw = steps();
  return raw.map((s, index) => ({ kind, representation: REPRESENTATION[form] ?? "", index, count: raw.length, ...s }));
}

/** PowerAnswerValidator, for the slips the tests ask about; every other wrong answer is generic. */
export function judgePower(instance: InstanceDto, text: string, submissionId: string): ValidationResponse {
  const { a, b, validator } = instance;
  const form = instance.form ?? "addition";
  const base = { validator, submissionId };
  const prefix = PREFIX[form];
  const trimmed = text.trim();
  const triangle = form === "hypotenuse" || form === "leg";
  const digits = (triangle && trimmed.endsWith("cm") ? trimmed.slice(0, -2) : trimmed).trim();
  if (!/^[-−]?\d+$/.test(digits)) return { ...base, status: "invalid-response", code: "invalid.notAnInteger", values: { text } };
  const v = Number(digits.replace("−", "-"));
  const x = powerAnswer(instance);
  const numbers = { a, b, v };
  const slip = (code: string): ValidationResponse => ({ ...base, status: "incorrect", code: `${prefix}.${code}`, values: numbers });
  if (v === x) return { ...base, status: "correct", code: `${prefix}.correct`, values: { ...numbers, x } };
  if (form === "square-number" && v === 2 * a) return slip("doubled");
  if (form === "power" && v === a * b) return slip("multiplied");
  if (form === "power" && v === b ** a) return slip("swapped");
  if (form === "square-root" && v === a / 2) return slip("halved");
  if (form === "square-root" && v === a) return slip("same");
  if (form === "hypotenuse" && v === a * a + b * b) return slip("squares");
  if (form === "hypotenuse" && v === a + b) return slip("added");
  if (form === "hypotenuse" && v === Math.abs(a - b)) return slip("subtracted");
  if (form === "leg" && v === b * b - a * a) return slip("squares");
  if (form === "leg" && v === b - a) return slip("subtracted");
  return slip("generic");
}

export const squareExplorer = (side: number): SquareExplorerDto => ({
  type: "square-explorer",
  side,
  states: Array.from({ length: 10 }, (_, i) => ({ side: i + 1, square: (i + 1) * (i + 1) })),
});
