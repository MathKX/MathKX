// What the service gives for a decimal plus, minus, times, or divided by a decimal (specs/061 to specs/064, specs/067 to specs/069), for the fake API:
// instances, steps, judgements, and answers. Every number is a whole number of hundredths.
import type { AnswerDto, Identity, InstanceDto, SkillDto, StepDto, StepKind, ValidationResponse } from "../src/api/types";
import { decimalText } from "../src/components/math/Decimals";

const DEFINITIONS: Record<string, [number, number]> = {
  "numbers.adding-decimals.decimal-sum-small": [70, 50], // 1.2
  "numbers.adding-decimals.decimal-sum-medium": [30, 25], // 0.55
  "numbers.adding-decimals.decimal-sum-large": [246, 180], // 4.26
  "numbers.subtracting-decimals.decimal-difference-small": [120, 50], // 0.7
  "numbers.subtracting-decimals.decimal-difference-medium": [150, 73], // 0.77
  "numbers.subtracting-decimals.decimal-difference-large": [345, 110], // 2.35
  "numbers.multiplying-decimals.decimal-product-small": [140, 300], // 4.2
  "numbers.multiplying-decimals.decimal-product-medium": [50, 40], // 0.20
  "numbers.multiplying-decimals.decimal-product-large": [130, 170], // 2.21
  "numbers.dividing-decimals.decimal-quotient-small": [360, 400], // 0.9
  "numbers.dividing-decimals.decimal-quotient-medium": [240, 80], // 3
  "numbers.dividing-decimals.decimal-quotient-large": [770, 110], // 7
  "numbers.decimals-times-ten.decimal-shift-small": [90, 1000], // 9
  "numbers.decimals-times-ten.decimal-shift-medium": [347, 1000], // 34.7
  "numbers.decimals-times-ten.decimal-shift-fill": [620, 10000], // 620
  "numbers.dividing-by-ten.place-quotient-small": [4500, 1000], // 4.5
  "numbers.dividing-by-ten.place-quotient-medium": [4060, 1000], // 4.06
  "numbers.dividing-by-ten.place-quotient-fill": [600, 10000], // 0.06
  "numbers.rounding-decimals.decimal-round-small": [8650, 100], // 87
  "numbers.rounding-decimals.decimal-round-medium": [296, 10], // 3.0
  "numbers.rounding-decimals.decimal-round-large": [648, 100], // 6
};

const KINDS = [
  { form: "decimal-sum", sign: "+", figure: "decimal-columns", name: { nb: "Legge sammen desimaltall", en: "Adding decimals" } },
  { form: "decimal-difference", sign: "−", figure: "decimal-columns", name: { nb: "Trekke fra desimaltall", en: "Subtracting decimals" } },
  { form: "decimal-product", sign: "·", figure: "decimal-area", name: { nb: "Gange desimaltall", en: "Multiplying decimals" } },
  { form: "decimal-quotient", sign: ":", figure: "decimal-bar", name: { nb: "Dele desimaltall", en: "Dividing decimals" } },
  { form: "decimal-shift", sign: "·", figure: "place-shift", name: { nb: "Gange desimaltall med 10 og 100", en: "Multiplying decimals by 10 and 100" } },
  { form: "place-quotient", sign: ":", figure: "place-shift-right", name: { nb: "Dele på 10 og 100", en: "Dividing by 10 and 100" } },
  { form: "decimal-round", sign: "to", figure: "rounding-line-decimal", name: { nb: "Avrunding av desimaltall", en: "Rounding decimals" } },
] as const;
const kindOf = (definition: string) => KINDS.find(({ form }) => definition.includes(form)) ?? KINDS[0];
const skillOf = (definition: string) => definition.split(".").slice(0, 2).join(".");
/** A skill whose practice starts on the one definition named. */
export const decimalSkill = (definition: string): SkillDto => ({
  id: skillOf(definition),
  name: kindOf(definition).name,
  prerequisites: [],
  ladder: [{ definition, version: 1, description: kindOf(definition).name }],
  definitions: [`${definition}@1`],
});

export const isDecimalSumForm = (form: string | undefined) => form === "decimal-sum";
export const isDecimalDifferenceForm = (form: string | undefined) => form === "decimal-difference";
export const isDecimalProductForm = (form: string | undefined) => form === "decimal-product";
export const isDecimalShiftForm = (form: string | undefined) => form === "decimal-shift";
export const isPlaceQuotientForm = (form: string | undefined) => form === "place-quotient";
export const isDecimalRoundForm = (form: string | undefined) => form === "decimal-round";
export const isDecimalQuotientForm = (form: string | undefined) => form === "decimal-quotient";

export function decimalInstance(identity: Identity): InstanceDto | undefined {
  const known = DEFINITIONS[identity.definitionId];
  if (!known) return undefined;
  const [a, b] = known;
  const { form, sign, figure } = kindOf(identity.definitionId);
  return {
    identity,
    skill: skillOf(identity.definitionId),
    a,
    b,
    prompt: `${decimalText(a)} ${sign} ${decimalText(b)}`,
    form,
    representations: { help: [figure], explanation: [figure] },
    generator: { name: form, version: 1 },
    validator: { name: `${form}-answer`, version: 1 },
    lessons: [],
  };
}

export const decimalAnswer = (hundredths: number): AnswerDto["answer"] => ({ kind: "decimal", value: hundredths, denominator: 100 });

const placesOf = (n: number) => (n % 10 === 0 ? 1 : 2);
const digitsOf = (n: number) => [Math.floor(n / 100), Math.floor(n / 10) % 10, n % 10];

/** StepModels.DecimalColumns. */
export function decimalSteps(a: number, b: number, kind: StepKind): StepDto[] {
  const places = Math.max(placesOf(a), placesOf(b));
  const row = (n: number, decimals: number) => digitsOf(n).slice(0, places + 1).map((digit, i) => (i <= decimals ? digit : null));
  const full = (n: number) => (n / 100).toFixed(places);
  const tenths = Math.floor(((a % 10) + (b % 10)) / 10);
  const ones = Math.floor(((a % 100) + (b % 100)) / 100);
  const carried = [ones, tenths, 0].slice(0, places + 1);
  const x = full(a + b);
  const shorter = decimalText(a + b);
  const asked = { a: decimalText(a), b: decimalText(b) };
  const lone = placesOf(a) < placesOf(b) ? a : b;
  const step = (index: number, visual: Record<string, unknown>, code: string, values: Record<string, string>): StepDto => ({
    kind,
    representation: "decimal-columns",
    index,
    count: 3,
    reveals: "x" in visual,
    visual,
    text: { code: `explain.decimalColumns.${code}`, values },
  });
  const both = { first: row(a, places), second: row(b, places) };
  return [
    step(0, { first: row(a, placesOf(a)), second: row(b, placesOf(b)) }, "line", asked),
    placesOf(a) === placesOf(b) ? step(1, both, "same", asked) : step(1, both, "fill", { ...asked, e: decimalText(lone), f: full(lone) }),
    step(
      2,
      { ...both, carried, sum: row(a + b, places), x, ...(x === shorter ? {} : { shorter }) },
      `solved${ones + tenths > 0 ? "Carry" : ""}${x === shorter ? "" : "Short"}`,
      { ...asked, x, ...(x === shorter ? {} : { y: shorter }) },
    ),
  ];
}

/** DecimalAnswerValidator.Sum and DecimalSum.Slip. */
export function judgeDecimalSum(instance: InstanceDto, text: string, submissionId: string): ValidationResponse {
  const { a, b, validator } = instance;
  const base = { validator, submissionId };
  const match = /^(-?\d+)(?:[.,](\d{1,6}))?$/.exec(text.trim());
  if (!match) return { ...base, status: "invalid-response", code: "invalid.notADecimal", values: { text } };
  const v = match[2] === undefined ? `${match[1]}` : `${match[1]}.${match[2]}`;
  const is = (value: number) => Math.abs(Number(v) - value) < 1e-9;
  const values = { a: decimalText(a), b: decimalText(b), v };
  if (is((a + b) / 100)) return { ...base, status: "correct", code: "decsum.correct", values: { ...values, x: v } };
  const decimals = (n: number) => (placesOf(n) === 1 ? (n % 100) / 10 : n % 100);
  const whole = (n: number) => (placesOf(n) === 1 ? n / 10 : n);
  const joined = decimals(a) + decimals(b);
  const wholes = is(Math.floor(a / 100) + Math.floor(b / 100) + joined / 10 ** `${joined}`.length);
  const alike = placesOf(a) === placesOf(b);
  const [x, y] = [digitsOf(a), digitsOf(b)] as const;
  const at = (i: number) => (x[i] ?? 0) + (y[i] ?? 0);
  // Every sum with one or both exchanges lost; the right one was judged above.
  const lost = [Math.floor(at(2) / 10), 0].flatMap((kept) => [Math.floor((at(1) + kept) / 10), 0].map((ones) => at(0) + ones + ((at(1) + kept) % 10) / 10 + (at(2) % 10) / 100));
  const slip =
    alike && wholes ? "wholes"
    : !alike && (wholes || is((whole(a) + whole(b)) / 100) || is((whole(a) + whole(b)) / 10)) ? "lined"
    : lost.some(is) ? "carry"
    : [1, 10, 1000, 10000].some((by) => is((a + b) / by)) ? "point"
    : "generic";
  return { ...base, status: "incorrect", code: `decsum.${slip}`, values };
}

/** DecimalDifference.Exchanged. */
function exchangedDigits(a: number, b: number) {
  const [[o = 0, t = 0, h = 0], [, u = 0, i = 0]] = [digitsOf(a), digitsOf(b)];
  const fromTenths = h < i ? 1 : 0;
  const fromOnes = t - fromTenths < u ? 1 : 0;
  return [fromOnes ? o - 1 : null, fromOnes + fromTenths > 0 ? t - fromTenths + 10 * fromOnes : null, fromTenths ? h + 10 : null];
}

/** StepModels.DecimalColumns for a difference: the first two steps are a sum's. */
export function decimalDifferenceSteps(a: number, b: number, kind: StepKind): StepDto[] {
  const [line, middle, solved] = decimalSteps(a, b, kind) as [StepDto, StepDto, StepDto];
  const places = Math.max(placesOf(a), placesOf(b));
  const exchanged = exchangedDigits(a, b).slice(0, places + 1);
  const exchanges = exchanged.some((n) => n !== null);
  const x = ((a - b) / 100).toFixed(places);
  const shorter = decimalText(a - b);
  const short = x === shorter ? {} : { shorter };
  return [
    line,
    middle,
    {
      ...solved,
      visual: { ...middle.visual, ...(exchanges ? { exchanged } : {}), difference: digitsOf(a - b).slice(0, places + 1), x, ...short },
      text: {
        code: `explain.decimalDifference.solved${exchanges ? "Exchange" : ""}${x === shorter ? "" : "Short"}`,
        values: { a: decimalText(a), b: decimalText(b), x, ...(x === shorter ? {} : { y: shorter }) },
      },
    },
  ];
}

/** DecimalAnswerValidator.Difference, with the answers the tests give; the slips themselves are tested in the service. */
export function judgeDecimalDifference(instance: InstanceDto, text: string, submissionId: string): ValidationResponse {
  const { a, b, validator } = instance;
  const base = { validator, submissionId };
  const v = text.trim().replace(",", ".");
  if (!/^-?\d{1,12}(\.\d{1,6})?$/.test(v)) return { ...base, status: "invalid-response", code: "invalid.notADecimal", values: { text } };
  const values = { a: decimalText(a), b: decimalText(b), v };
  const is = (hundredths: number) => Math.abs(Number(v) * 100 - hundredths) < 1e-6;
  if (is(a - b)) return { ...base, status: "correct", code: "decdiff.correct", values: { ...values, x: v } };
  const [x, y] = [digitsOf(a), digitsOf(b)] as const;
  const turned = [100, 10, 1].reduce((total, unit, i) => total + unit * Math.abs((x[i] ?? 0) - (y[i] ?? 0)), 0);
  const slip = is(a + b) ? "added" : is(turned) ? "turned" : is((a - b) * 10) || is((a - b) / 10) ? "point" : "generic";
  return { ...base, status: "incorrect", code: `decdiff.${slip}`, values };
}

/** StepModels.DecimalArea. */
export function decimalProductSteps(a: number, b: number, kind: StepKind): StepDto[] {
  const whole = b % 100 === 0;
  const [rows, columns] = [a / 10, whole ? b / 100 : b / 10];
  const x = ((a * b) / 10000).toFixed(whole ? 1 : 2);
  const shorter = decimalText((a * b) / 100);
  const asked = { a: decimalText(a), b: decimalText(b), m: rows, n: columns };
  const step = (index: number, visual: Record<string, unknown>, code: string, values: Record<string, string | number>): StepDto => ({
    kind,
    representation: "decimal-area",
    index,
    count: 3,
    reveals: "x" in visual,
    visual,
    text: { code: `explain.decimalProduct.${code}`, values },
  });
  const suffix = whole ? "Whole" : "";
  return [
    step(0, {}, `sides${suffix}`, asked),
    step(1, { rows, columns }, `cut${suffix}`, asked),
    step(2, { rows, columns, count: rows * columns, x, ...(x === shorter ? {} : { shorter }) }, `solved${suffix}${x === shorter ? "" : "Short"}`, {
      ...asked,
      p: rows * columns,
      x,
      ...(x === shorter ? {} : { y: shorter }),
    }),
  ];
}

/** DecimalAnswerValidator.Product, with the answers the tests give; the slips themselves are tested in the service. */
export function judgeDecimalProduct(instance: InstanceDto, text: string, submissionId: string): ValidationResponse {
  const { a, b, validator } = instance;
  const base = { validator, submissionId };
  const v = text.trim().replace(",", ".");
  if (!/^-?\d{1,12}(\.\d{1,6})?$/.test(v)) return { ...base, status: "invalid-response", code: "invalid.notADecimal", values: { text } };
  const values = { a: decimalText(a), b: decimalText(b), v };
  const is = (value: number) => Math.abs(Number(v) - value) < 1e-9;
  const product = (a * b) / 10000;
  if (is(product)) return { ...base, status: "correct", code: "decprod.correct", values: { ...values, x: v } };
  const slip = b % 100 !== 0 && is(product * 10) ? "tenths" : is((a + b) / 100) ? "added" : is(product * 100) || is(product * 10) || is(product / 10) ? "point" : "generic";
  return { ...base, status: "incorrect", code: `decprod.${slip}`, values };
}

/** StepModels.DecimalBar. */
export function decimalQuotientSteps(a: number, b: number, kind: StepKind): StepDto[] {
  const whole = b % 100 === 0;
  const [tenths, by] = [a / 10, whole ? b / 100 : b / 10];
  const found = tenths / by;
  const x = decimalText((a * 100) / b);
  const asked = { a: decimalText(a), b: decimalText(b), m: tenths, n: by };
  const cut = { tenths, [whole ? "parts" : "size"]: by };
  const step = (index: number, visual: Record<string, unknown>, code: string, values: Record<string, string | number>): StepDto => ({
    kind,
    representation: "decimal-bar",
    index,
    count: 3,
    reveals: "x" in visual,
    visual,
    text: { code: `explain.decimalQuotient.${code}${whole ? "Whole" : ""}`, values },
  });
  return [step(0, { tenths }, "start", asked), step(1, cut, "cut", asked), step(2, { ...cut, [whole ? "size" : "parts"]: found, x }, "solved", { ...asked, p: found, x })];
}

/** DecimalAnswerValidator.Quotient, with the answers the tests give; the slips themselves are tested in the service. */
export function judgeDecimalQuotient(instance: InstanceDto, text: string, submissionId: string): ValidationResponse {
  const { a, b, validator } = instance;
  const base = { validator, submissionId };
  const v = text.trim().replace(",", ".");
  if (!/^-?\d{1,12}(\.\d{1,6})?$/.test(v)) return { ...base, status: "invalid-response", code: "invalid.notADecimal", values: { text } };
  const values = { a: decimalText(a), b: decimalText(b), v };
  const is = (value: number) => Math.abs(Number(v) - value) < 1e-9;
  if (is(a / b)) return { ...base, status: "correct", code: "decquot.correct", values: { ...values, x: v } };
  const whole = b % 100 === 0;
  const slip =
    whole && is((a / b) * 10) ? "tenths"
    : !whole && is(a / b / 10) ? "kept"
    : is(b / a) ? "turned"
    : is((a * b) / 10000) ? "multiplied"
    : is((a - b) / 100) ? "subtracted"
    : is((a / b) * 10) || is(a / b / 10) ? "point"
    : "generic";
  return { ...base, status: "incorrect", code: `decquot.${slip}`, values };
}

/** StepModels.PlaceShift. */
export function decimalShiftSteps(a: number, b: number, kind: StepKind): StepDto[] {
  const answer = (a * b) / 100;
  const [places, moves] = [placesOf(a), b === 1000 ? 1 : 2];
  const top = answer >= 10000 ? 2 : answer >= 1000 ? 1 : 0;
  const row = (n: number, written: number) =>
    Array.from({ length: top + places + 1 }, (_, i) => {
      const [place, worth] = [top - i, 10 ** (top - i + 2)];
      return (place > 0 && n < worth) || -place > written ? null : Math.floor(n / worth) % 10;
    });
  const x = decimalText(answer);
  const asked = { a: decimalText(a), b: decimalText(b) };
  const drawn = { top, first: row(a, places) };
  const step = (index: number, visual: Record<string, unknown>, code: string, values: Record<string, string>): StepDto => ({
    kind,
    representation: "place-shift",
    index,
    count: 3,
    reveals: "x" in visual,
    visual,
    text: { code: `explain.decimalShift.${code}`, values },
  });
  const solved = places < moves ? "solvedZero" : places === moves ? "solvedWhole" : "solved";
  return [
    step(0, drawn, "start", asked),
    step(1, { ...drawn, moves }, moves === 1 ? "moveOne" : "moveTwo", asked),
    step(2, { ...drawn, moves, second: row(answer, Math.max(places - moves, 0)), x }, solved, { ...asked, x }),
  ];
}

/** DecimalAnswerValidator.Shift, with the answers the tests give; the slips themselves are tested in the service. */
export function judgeDecimalShift(instance: InstanceDto, text: string, submissionId: string): ValidationResponse {
  const { a, b, validator } = instance;
  const base = { validator, submissionId };
  const v = text.trim().replace(",", ".");
  if (!/^-?\d{1,12}(\.\d{1,6})?$/.test(v)) return { ...base, status: "invalid-response", code: "invalid.notADecimal", values: { text } };
  const values = { a: decimalText(a), b: decimalText(b), v };
  const [first, by] = [a / 100, b / 100];
  const is = (value: number) => Math.abs(Number(v) - value) < 1e-9;
  if (is(first * by)) return { ...base, status: "correct", code: "decshift.correct", values: { ...values, x: v } };
  const slip =
    is(first) ? "unchanged"
    : is(first / 10) || is(first / 100) ? "smaller"
    : is(first * 10) || is(first * 100) || is(first * 1000) ? "places"
    : a > 100 && is(Math.floor(first) * by + (a % 100) / 100) ? "parts"
    : is(first + by) ? "added"
    : "generic";
  return { ...base, status: "incorrect", code: `decshift.${slip}`, values };
}

/** StepModels.PlaceShiftRight. */
export function placeQuotientSteps(a: number, b: number, kind: StepKind): StepDto[] {
  const answer = (a * 100) / b;
  const [before, moves] = [a % 100 === 0 ? 0 : 1, b === 1000 ? 1 : 2];
  const [places, top] = [before + moves, a >= 10000 ? 2 : a >= 1000 ? 1 : 0];
  const row = (n: number, written: number) =>
    Array.from({ length: top + places + 1 }, (_, i) => {
      const [place, worth] = [top - i, 10 ** (top - i + 2)];
      return (place > 0 && n < worth) || -place > written ? null : Math.floor(n / worth) % 10;
    });
  const x = decimalText(answer);
  const asked = { a: decimalText(a), b: decimalText(b) };
  const drawn = { top, first: row(a, before) };
  const step = (index: number, visual: Record<string, unknown>, code: string, values: Record<string, string>): StepDto => ({
    kind,
    representation: "place-shift-right",
    index,
    count: 3,
    reveals: "x" in visual,
    visual,
    text: { code: `explain.placeQuotient.${code}`, values },
  });
  const solved = answer >= 100 ? "solved" : answer >= 10 ? "solvedOnes" : "solvedTenths";
  return [
    step(0, drawn, "start", asked),
    step(1, { ...drawn, moves }, moves === 1 ? "moveOne" : "moveTwo", asked),
    step(2, { ...drawn, moves, second: row(answer, places), x }, solved, { ...asked, x }),
  ];
}

/** DecimalAnswerValidator.PlaceQuotient, with the answers the tests give; the slips themselves are tested in the service. */
export function judgePlaceQuotient(instance: InstanceDto, text: string, submissionId: string): ValidationResponse {
  const { a, b, validator } = instance;
  const base = { validator, submissionId };
  const v = text.trim().replace(",", ".");
  if (!/^-?\d{1,12}(\.\d{1,6})?$/.test(v)) return { ...base, status: "invalid-response", code: "invalid.notADecimal", values: { text } };
  const values = { a: decimalText(a), b: decimalText(b), v };
  const [first, by] = [a / 100, b / 100];
  const is = (value: number) => Math.abs(Number(v) - value) < 1e-9;
  if (is(first / by)) return { ...base, status: "correct", code: "placequot.correct", values: { ...values, x: v } };
  const digits = String(a).replace(/0+$/, "");
  const x = (a * 100) / b;
  const slip =
    is(first) ? "unchanged"
    : is(first * 10) || is(first * 100) ? "greater"
    : [10, 100, 1000].some((n) => is(first / n)) ? "places"
    : digits.includes("0") && v.replace(".", "") === digits.replace("0", "") ? "zero"
    : Number(v) > 0 && (is(Math.floor(x / 100)) || is(Math.floor(x / 10) / 10)) ? "dropped"
    : is(first - by) ? "subtracted"
    : "generic";
  return { ...base, status: "incorrect", code: `placequot.${slip}`, values };
}

const roundedTo = (a: number, b: number) => Math.floor((a + b / 2) / b) * b;
export const decimalRoundAnswer = (a: number, b: number) => decimalAnswer(roundedTo(a, b));

/** StepModels.DecimalRoundingLine. */
export function decimalRoundSteps(a: number, b: number, kind: StepKind): StepDto[] {
  const kept = b === 10 ? 1 : 0;
  const at = (n: number) => (n / 100).toFixed(kept);
  const below = Math.floor(a / b) * b;
  const [lower, upper, half, x] = [at(below), at(below + b), ((below + b / 2) / 100).toFixed(kept + 1), at(roundedTo(a, b))];
  const step = (index: number, visual: Record<string, unknown>, code: string, values: Record<string, string>): StepDto => ({
    kind,
    representation: "rounding-line-decimal",
    index,
    count: 3,
    reveals: "x" in visual,
    visual,
    text: { code: `explain.roundingLine.${code}`, values },
  });
  return [
    step(0, { lower, upper }, "between", { a: decimalText(a), lower, upper }),
    step(1, { lower, upper, half }, "half", { half }),
    step(2, { lower, upper, half, x }, a === below + b / 2 ? "halfUp" : x === upper ? "up" : "down", { a: decimalText(a), x }),
  ];
}

/** DecimalAnswerValidator.Round, with the answers the tests give; the slips themselves are tested in the service. */
export function judgeDecimalRound(instance: InstanceDto, text: string, submissionId: string): ValidationResponse {
  const { a, b, validator } = instance;
  const base = { validator, submissionId };
  const v = text.trim().replace(",", ".");
  if (!/^-?\d{1,12}(\.\d{1,6})?$/.test(v)) return { ...base, status: "invalid-response", code: "invalid.notADecimal", values: { text } };
  const values = { a: decimalText(a), b: decimalText(b), v };
  const is = (hundredths: number) => Math.abs(Number(v) * 100 - hundredths) < 1e-6;
  const [x, below] = [roundedTo(a, b), Math.floor(a / b) * b];
  if (is(x)) return { ...base, status: "correct", code: "decround.correct", values: { ...values, x: v } };
  const slip =
    is(below) && a === below + b / 2 ? "half"
    : b === 100 && is(roundedTo(roundedTo(a, 10), 100)) ? "chained"
    : is(below) || is(below + b) ? "wrongWay"
    : is(a) ? "unchanged"
    : is(roundedTo(a, b === 10 ? 100 : 10)) ? "place"
    : [0.01, 0.1, 10, 100].some((n) => is(x * n)) ? "point"
    : "generic";
  return { ...base, status: "incorrect", code: `decround.${slip}`, values };
}
