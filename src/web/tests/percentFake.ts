// What the service gives for a part of a number and percent (specs/017), for the fake API: instances, steps, judgements,
// and explorers.
import type { Identity, InstanceDto, PercentBarExplorerDto, PercentExplorerDto, QuestionForm, SkillDto, StepDto, StepKind, ValidationResponse } from "../src/api/types";

type Numbers = [a: number, b: number, c?: number | undefined];

const DEFINITIONS: Record<string, { form: QuestionForm; numbers: Numbers }> = {
  "numbers.fraction-of-a-number.one-part": { form: "fraction-of", numbers: [1, 3, 12] },
  "numbers.fraction-of-a-number.several-parts": { form: "fraction-of", numbers: [3, 4, 12] },
  "numbers.percent.read-a-grid": { form: "hundred-grid", numbers: [24, 100] },
  "numbers.percent.fraction-as-percent": { form: "fraction-percent", numbers: [2, 5] },
  "numbers.percent-of-a-number.one-part": { form: "percent-of", numbers: [25, 12] },
  "numbers.percent-of-a-number.several-parts": { form: "percent-of", numbers: [75, 28] },
};
const REPRESENTATION: Partial<Record<QuestionForm, string>> = { "fraction-of": "part-bar", "hundred-grid": "hundred-grid", "fraction-percent": "percent-bar", "percent-of": "percent-bar" };
const PREFIX: Partial<Record<QuestionForm, string>> = { "fraction-of": "share", "hundred-grid": "grid", "fraction-percent": "convert", "percent-of": "percent" };

/** A skill whose practice starts on the one definition named. */
export const percentSkill = (definition: string): SkillDto => {
  const id = definition.slice(0, definition.lastIndexOf("."));
  return { id, name: { nb: "Prosent", en: "Percent" }, prerequisites: [], ladder: [{ definition, version: 1, description: { nb: "Prosent", en: "Percent" } }], definitions: [`${definition}@1`] };
};

export const isPercentForm = (form: string | undefined): form is QuestionForm => form !== undefined && form in REPRESENTATION;

export function percentInstance(identity: Identity): InstanceDto | undefined {
  const known = DEFINITIONS[identity.definitionId];
  if (!known) return undefined;
  const { form } = known;
  const [a, b, c] = known.numbers;
  const representation = REPRESENTATION[form] ?? "";
  return {
    identity,
    skill: identity.definitionId.slice(0, identity.definitionId.lastIndexOf(".")),
    a,
    b,
    ...(c === undefined ? {} : { c }),
    prompt: form === "fraction-of" ? `${a}/${b} · ${c}` : form === "hundred-grid" ? "? %" : form === "fraction-percent" ? `${a}/${b} = ? %` : `${a} % · ${b}`,
    form,
    representations: { help: [representation], explanation: [representation] },
    generator: { name: form, version: 1 },
    validator: { name: `${form}-answer`, version: 1 },
    lessons: [],
  };
}

export const percentAnswer = ({ form, a, b, c = 0 }: Pick<InstanceDto, "form" | "a" | "b" | "c">): number =>
  form === "fraction-of" ? (a * c) / b : form === "hundred-grid" ? a : form === "fraction-percent" ? (a * 100) / b : (a * b) / 100;

const commonDivisor = (m: number, n: number): number => (n === 0 ? m : commonDivisor(n, m % n));

/** StepModels.PartBar, HundredGrid, ToPercent, and PercentOf. */
export function percentSteps(form: QuestionForm, [a, b, c]: Numbers, kind: StepKind): StepDto[] {
  const x = percentAnswer({ form, a, b, c: c ?? 0 });
  const step = (visual: Record<string, unknown>, code: string, values: Record<string, number>) => ({ reveals: "x" in visual, visual, text: { code: `explain.${code}`, values } });
  const steps = () => {
    if (form === "hundred-grid") {
      const count = a % 10 === 0 ? "rows" : a < 10 ? "squares" : "rowsAndSquares";
      return [
        step({ coloured: a, mark: "none" }, "hundredGrid.show", {}),
        step({ coloured: a, mark: "rows" }, `hundredGrid.${count}`, {}),
        step({ coloured: a, mark: "rows", x }, "hundredGrid.solved", { x }),
      ];
    }
    if (form === "percent-of") {
      const part = commonDivisor(a, 100);
      const [parts, coloured] = [100 / part, a / part];
      const each = b / parts;
      const cut = { parts, coloured, whole: b, percent: part };
      return [
        step({ parts: 1, coloured: 0, whole: b }, "percentOf.show", { b }),
        step(cut, "percentOf.parts", { a, parts, part }),
        coloured === 1 ? step(cut, "percentOf.divide", { b, parts }) : step({ ...cut, each }, "percentOf.one", { b, parts, each }),
        step({ ...cut, each, x }, `percentOf.${coloured === 1 ? "solvedOne" : "solvedMany"}`, { a, b, parts, coloured, each, x }),
      ];
    }
    const toPercent = form === "fraction-percent";
    const each = (toPercent ? 100 : c ?? 0) / b;
    const name = toPercent ? "toPercent" : "partBar";
    const numbers = { b, ...(toPercent ? {} : { c: c ?? 0 }) };
    const bar = { parts: b, coloured: a, ...(toPercent ? {} : { whole: c ?? 0 }) };
    const one = toPercent ? { percent: each } : { each };
    return [
      step(bar, `${name}.show`, { a, ...numbers }),
      a === 1 ? step(bar, `${name}.divide`, numbers) : step({ ...bar, ...one }, `${name}.one`, { ...numbers, each }),
      step({ ...bar, ...one, x }, `${name}.${a === 1 ? "solvedOne" : "solvedMany"}`, { a, ...numbers, each, x }),
    ];
  };
  const raw = steps();
  return raw.map((s, index) => ({ kind, representation: REPRESENTATION[form] ?? "", index, count: raw.length, ...s }));
}

/** ShareAnswerValidator, for the slips the tests ask about; every other wrong answer is generic. */
export function judgePercent(instance: InstanceDto, text: string, submissionId: string): ValidationResponse {
  const { a, b, c, validator } = instance;
  const form = instance.form ?? "addition";
  const base = { validator, submissionId };
  const prefix = PREFIX[form];
  const sign = form === "hundred-grid" || form === "fraction-percent";
  const match = /^(\d+)(\s*%)?$/.exec(text.trim());
  if (!match || (match[2] && !sign)) return { ...base, status: "invalid-response", code: "invalid.notAnInteger", values: { text } };
  const v = Number(match[1]);
  const x = percentAnswer(instance);
  const numbers = { a, b, ...(c === undefined ? {} : { c }), v };
  if (v === x) return { ...base, status: "correct", code: `${prefix}.correct`, values: { ...numbers, x } };
  if (form === "percent-of") {
    const part = commonDivisor(a, 100);
    if (v === a) return { ...base, status: "incorrect", code: "percent.percentage", values: numbers };
    if (v === (b * part) / 100) return { ...base, status: "incorrect", code: "percent.onePart", values: { ...numbers, part } };
  }
  if (form === "fraction-of" && a > 1 && v === (c ?? 0) / b) return { ...base, status: "incorrect", code: "share.onePart", values: numbers };
  if (form === "hundred-grid" && v === 100 - a) return { ...base, status: "incorrect", code: "grid.rest", values: numbers };
  return { ...base, status: "incorrect", code: `${prefix}.generic`, values: numbers };
}

export const percentExplorer = (coloured: number): PercentExplorerDto => ({ type: "percent-explorer", coloured, squares: 100 });

export const percentBar = (whole: number): PercentBarExplorerDto => ({
  type: "percent-bar-explorer",
  whole,
  states: Array.from({ length: 11 }, (_, i) => ({ percent: i * 10, value: (whole * i) / 10 })),
});
