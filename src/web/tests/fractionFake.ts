// What the service gives for fractions (specs/016), for the fake API: instances, steps, judgements, and explorers.
import type { AnswerDto, EqualFractionsExplorerDto, FractionExplorerDto, Identity, InstanceDto, QuestionForm, SkillDto, StepDto, StepKind, ValidationResponse } from "../src/api/types";

type Numbers = [a: number, b: number, c?: number | undefined];

const DEFINITIONS: Record<string, { form: QuestionForm; numbers: Numbers; representation: string }> = {
  "numbers.fractions.read-a-bar": { form: "fraction-part", numbers: [3, 4], representation: "fraction-bar" },
  "numbers.fractions.read-a-point": { form: "fraction-point", numbers: [2, 5], representation: "fraction-line" },
  "numbers.equal-fractions.more-parts": { form: "equal-fraction", numbers: [2, 3, 6], representation: "fraction-cut" },
  "numbers.equal-fractions.fewer-parts": { form: "equal-fraction", numbers: [6, 8, 4], representation: "fraction-cut" },
  "numbers.adding-fractions.add": { form: "fraction-sum", numbers: [2, 3, 7], representation: "fraction-parts" },
  "numbers.adding-fractions.subtract": { form: "fraction-difference", numbers: [5, 2, 8], representation: "fraction-parts" },
};

/** A skill whose practice starts on the one definition named. */
export const fractionSkill = (definition: string): SkillDto => {
  const id = definition.slice(0, definition.lastIndexOf("."));
  return { id, name: { nb: "Brøk", en: "Fractions" }, prerequisites: [], ladder: [{ definition, version: 1, description: { nb: "Brøk", en: "Fractions" } }], definitions: [`${definition}@1`] };
};

export const isFraction = (instance: InstanceDto) => Object.values(DEFINITIONS).some((d) => d.form === instance.form);

export function fractionInstance(identity: Identity): InstanceDto | undefined {
  const known = DEFINITIONS[identity.definitionId];
  if (!known) return undefined;
  const { form, representation } = known;
  const [a, b, c] = known.numbers;
  const prompt = form === "equal-fraction" ? `${a}/${b} = ?/${c}` : form === "fraction-sum" ? `${a}/${c} + ${b}/${c}` : form === "fraction-difference" ? `${a}/${c} − ${b}/${c}` : "?/?";
  return {
    identity,
    skill: identity.definitionId.slice(0, identity.definitionId.lastIndexOf(".")),
    a,
    b,
    ...(c === undefined ? {} : { c }),
    prompt,
    form,
    representations: { help: [representation], explanation: [representation] },
    generator: { name: form === "fraction-point" ? "fraction-part" : form, version: 1 },
    validator: { name: `${form}-answer`, version: 1 },
    lessons: [],
  };
}

export function fractionAnswer({ form, a, b, c = b }: Pick<InstanceDto, "form" | "a" | "b" | "c">): AnswerDto["answer"] {
  if (form === "equal-fraction") return { kind: "integer", value: (a * c) / b };
  if (form === "fraction-sum") return { kind: "fraction", value: a + b, denominator: c };
  if (form === "fraction-difference") return { kind: "fraction", value: a - b, denominator: c };
  return { kind: "fraction", value: a, denominator: b };
}

/** StepModels.FractionBar, FractionLine, FractionCut, and FractionParts. */
export function fractionSteps(form: QuestionForm, [a, b, c = b]: Numbers, kind: StepKind): StepDto[] {
  const answer = fractionAnswer({ form, a, b, c });
  const whole = answer.value;
  const x = `${whole}/${answer.denominator ?? c}`;
  const step = (visual: Record<string, unknown>, code: string, values: Record<string, number | string>) => ({ reveals: "x" in visual, visual, text: { code: `explain.${code}`, values } });
  const steps = () => {
    if (form === "fraction-part" || form === "fraction-point") {
      const [name, figure] = form === "fraction-part" ? ["fractionBar", { parts: b, coloured: a }] : ["fractionLine", { parts: b, point: a }];
      const toCount = form === "fraction-part" ? "coloured" : "toPoint";
      return [
        step({ ...figure, mark: "all" }, `${name}.parts`, { b }),
        step({ ...figure, mark: toCount }, `${name}.${form === "fraction-part" ? "coloured" : "point"}`, {}),
        step({ ...figure, mark: form === "fraction-part" ? "none" : toCount, x }, `${name}.solved`, { a, b, x }),
      ];
    }
    if (form === "equal-fraction") {
      const cutting = c > b;
      const factor = cutting ? c / b : b / c;
      const bar = (changed: boolean) => ({ parts: b, coloured: a, cut: changed && cutting ? factor : 1, join: changed && !cutting ? factor : 1 });
      return [
        step(bar(false), "fractionCut.show", { a, b }),
        step(bar(true), `fractionCut.${cutting ? "cut" : "join"}`, { factor, c }),
        step({ ...bar(true), x }, `fractionCut.${cutting ? "solvedCut" : "solvedJoin"}`, { a, b, c, factor, x: whole }),
      ];
    }
    const sum = form === "fraction-sum";
    const changed = { parts: c, coloured: a, added: sum ? b : 0, removed: sum ? 0 : b };
    return [
      step({ parts: c, coloured: a, added: 0, removed: 0 }, "fractionParts.show", { a, c }),
      step(changed, `fractionParts.${sum ? "add" : "remove"}`, { b, c }),
      step({ ...changed, x }, `fractionParts.${sum ? "solvedSum" : "solvedDifference"}`, { a, b, c, x }),
    ];
  };
  const representation = Object.values(DEFINITIONS).find((d) => d.form === form)?.representation ?? "";
  return steps().map((s, index) => ({ kind, representation, index, count: 3, ...s }));
}

/** The validators, for the slips the tests ask about; every other wrong answer is generic. */
export function judgeFraction(instance: InstanceDto, text: string, submissionId: string): ValidationResponse {
  const { form, a, b, c, validator } = instance;
  const base = { validator, submissionId };
  const prefix = form === "fraction-part" ? "part" : form === "fraction-point" ? "point" : form === "equal-fraction" ? "same" : form === "fraction-sum" ? "fsum" : "fdiff";
  const answer = fractionAnswer(instance);
  const invalid = (code: string): ValidationResponse => ({ ...base, status: "invalid-response", code: `invalid.${code}`, values: { text } });
  const numbers = { a, b, ...(c === undefined ? {} : { c }) };
  if (answer.kind === "integer") {
    if (!/^\d+$/.test(text.trim())) return invalid("notAnInteger");
    const v = Number(text);
    if (v === answer.value) return { ...base, status: "correct", code: `${prefix}.correct`, values: { ...numbers, v, x: v } };
    return { ...base, status: "incorrect", code: `${prefix}.${v === a ? "kept" : "generic"}`, values: { ...numbers, v } };
  }
  const match = /^(\d+)(?:\s*\/\s*(\d+))?$/.exec(text.trim());
  if (!match) return invalid("notAFraction");
  const top = Number(match[1]);
  const bottom = match[2] === undefined ? undefined : Number(match[2]);
  if (bottom === 0) return invalid("zeroDenominator");
  const v = bottom === undefined ? `${top}` : `${top}/${bottom}`;
  const below = answer.denominator ?? 1;
  if (top * below === answer.value * (bottom ?? 1)) return { ...base, status: "correct", code: `${prefix}.correct`, values: { ...numbers, v, x: v } };
  const slip = bottom === undefined ? "count" : top === below && bottom === answer.value && c === undefined ? "flipped" : prefix === "fsum" && bottom === 2 * below ? "denominators" : "generic";
  return { ...base, status: "incorrect", code: `${prefix}.${slip}`, values: { ...numbers, v } };
}

export const fractionExplorer = (parts: number): FractionExplorerDto => ({ type: "fraction-explorer", parts, min: 2, max: 12 });

export const equalFractions = (a: number, b: number): EqualFractionsExplorerDto => ({
  type: "equal-fractions-explorer",
  a,
  b,
  states: Array.from({ length: Math.floor(12 / b) }, (_, i) => ({ pieces: i + 1, numerator: a * (i + 1), denominator: b * (i + 1) })),
});
