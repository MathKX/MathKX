// Renders a question's prompt as MathML for the eye and as hidden text for a screen reader, by the question form the
// service names (specs/009 FR-003): "a + b = ?" for addition, "x + a = b" for an unknown addend, "ax = b" for an unknown
// factor (specs/010), and "ax + c = b" for a two-step equation (specs/011), "ax + c = dx + b" for x on both sides
// (specs/012), where one box on the right is written x, and "a + ? = b" for the missing part of a number bond (specs/014),
// and "a + b = ?" or "a − b = ?" with numbers that may be negative (specs/015).
// The fraction forms (specs/016) are a picture, or fractions set with the line between the numbers.
// The forms for a part of a whole (specs/017) are a grid of 100 squares, "3/4 of 12", "3/4 = ? %", and "75 % of 28".
// The forms for area and perimeter (specs/018) are a figure: a rectangle on a grid or with its sides in cm, or an L-shape.
// Powers and square roots (specs/019) are written a² or a^b, and √a; Pythagoras is a right triangle.
// The numbers come from the service. It can take focus from code, so a new question can receive it (specs/005 FR-016), but
// is not a Tab stop.
import { ladderKind, lengthText, unitSymbol, unitWords } from "./UnitLadder";
import { timeWords } from "./TimeLadder";
import type { Ref } from "react";
import type { QuestionForm } from "../../api/types";
import { localDecimal, translate, type Lang } from "../../i18n";
import { answerKindOf, formOf } from "../../state/observations";
import { decimalText, isDecimalForm, kronerText, readNumbers, shownDecimal, spacedNumber } from "./Decimals";
import { Stacked, fractionWords, mixedWords } from "./Fraction";
import { FractionBar, FractionLine } from "./FractionFigures";
import { HundredGrid, gridLayout, percent } from "./PercentFigures";
import { ShapeQuestion } from "./ShapeFigures";
import { Power, powerText, TriangleQuestion } from "./PowerFigures";
import { AngleFigure, kindName } from "./AngleFigure";
import { CuboidFigure } from "./CuboidFigure";
import { CylinderFigure } from "./CylinderFigure";
import { TriangleAreaFigure, questionApex } from "./TriangleAreaFigure";
import { ParallelogramAreaFigure, questionShift } from "./ParallelogramAreaFigure";
import { PyramidFigure } from "./PyramidFigure";
import { SimilarFigure } from "./SimilarTriangles";
import { CircleFigure } from "./CircleFigure";
import { TrapezoidAreaFigure } from "./TrapezoidAreaFigure";
import { GroupsQuestion, divisionSign } from "./MultiplicationFigures";
import { EquationRow, equationText, spokenEquation } from "./EquationSteps";
import { OrderRow, isOrderForm, orderText, spokenOrder } from "./OrderSteps";
import { isCommonForm } from "./CommonLists";

/** The unknown's symbol: notation, the same in every language, as in the lesson's $x + 3 = 7$. */
export const UNKNOWN = "x";

export { formOf };

// specs/082: a drawing's scale is under 1 : 1000 and its real lengths are in metres; a map's are in kilometres.
const scaleUnit = (b: number) => (b < 1000 ? "m" : "km");
const scaleKey = (b: number, c?: number) => `mapScale${c === 2 ? "Paper" : "Real"}${b < 1000 ? "Plan" : "Map"}` as const;
/** The length given, as the question writes it, and the scale with a space between its thousands. */
const scaleNumbers = (a: number, b: number, c?: number) => ({ a: c === 2 && b >= 1000 ? decimalText(a / 10) : a, s: spacedNumber(b) });

// specs/083: a time from a year is in whole years, and one under a year in months.
const interestKey = (c = 0) => (c >= 12 ? "interestYears" : "interestMonths");
const interestTime = (c = 0) => (c >= 12 ? c / 12 : c);

// specs/084: a third number of 1 means two kinds of things.
const comboKey = (c = 1) => (c === 1 ? "comboTwo" : "comboThree");

/** specs/085: 2³ · 2⁴, or 2⁷ : 2³ when the second exponent is negative. */
const powersText = (lang: Lang, a: number, b: number, c: number) => `${powerText(a, b)} ${c < 0 ? divisionSign(lang) : "·"} ${powerText(a, Math.abs(c))}`;

/** specs/086: a third number of 2 asks for the exponent. */
const standardKey = (c?: number) => (c === 2 ? "standardFormFind" : "standardFormWrite");
/** The number in front, the exponent, and the whole number as the question writes it. */
const standardNumbers = (a: number, b: number) => ({ a: decimalText(a, 10), b, v: b < 1 ? decimalText(a, 10 ** (1 - b)) : spacedNumber(a * 10 ** (b - 1)) });

/** specs/087: 3x + 4 + 5x, or 9x + 4 − 3x when the last number is negative. */
export const likeTermsText = (a: number, b: number, c: number) => `${a}${UNKNOWN} + ${b} ${c < 0 ? "−" : "+"} ${Math.abs(c)}${UNKNOWN}`;

/** specs/088: a number before x, which is not written when it is 1. */
export const xText = (n: number) => `${n < 0 ? "−" : ""}${n === 1 ? "" : Math.abs(n)}${UNKNOWN}`;
/** specs/088: 3(2x − 4), with the last number negative when it is subtracted. No line breaks inside the brackets. */
export const bracketsText = (a: number, b: number, c: number) => `${a < 0 ? "−" : ""}${Math.abs(a)}(${xText(b)}\u00a0${c < 0 ? "−" : "+"}\u00a0${Math.abs(c)})`;
/** specs/088: a term with x, and the whole question, in words. */
export const spokenX = (lang: Lang, n: number) => (n === 1 ? UNKNOWN : `${spokenNumber(lang, n)} ${UNKNOWN}`);
export const spokenBrackets = (lang: Lang, a: number, b: number, c: number) =>
  translate(lang, c < 0 ? "practice.spokenBracketsMinus" : "practice.spokenBracketsPlus", { a: spokenNumber(lang, a), t: spokenX(lang, b), c: Math.abs(c) });

/** specs/089: 12x − 18, with the last number negative when it is subtracted. No line breaks in it. */
export const termsText = (a: number, b: number) => `${xText(a)}\u00a0${b < 0 ? "−" : "+"}\u00a0${Math.abs(b)}`;
export const spokenTerms = (lang: Lang, a: number, b: number) => translate(lang, b < 0 ? "practice.spokenTermsMinus" : "practice.spokenTermsPlus", { t: spokenX(lang, a), n: Math.abs(b) });

/** specs/090: a second number of 2 is a change down. */
const growthKey = (b: number) => (b === 2 ? "growthDown" : "growthUp");

/** specs/091: a percent below 0 is a value that falls. */
const regrowKey = (b: number) => (b < 0 ? "regrowDown" : "regrowUp");
const regrowNumbers = (a: number, b: number, c = 0) => ({ a: kronerText(a), p: Math.abs(b), n: c });

/** specs/092: 2x + y = 11, or 3x − y = 4 when `sign` is below 0, on one line. */
const pairText = (n: number, sign: number, total = 0) => `${xText(n)} ${sign < 0 ? "−" : "+"} y = ${total}`.replaceAll(" ", "\u00a0");
export const spokenPair = (lang: Lang, n: number, sign: number, total = 0) => translate(lang, sign < 0 ? "a11y.pairMinus" : "a11y.pairPlus", { t: spokenX(lang, n), c: total });

// specs/102: all the angles, each of equal ones, or the last.
const polygonKey = (b: number) => (b === 0 ? "polygonSum" : b === 1 ? "polygonEach" : "polygonLast");

// specs/103: a second number of 2 asks for metres per second.
const speedKey = (b: number) => (b === 2 ? "speedToSecond" : "speedToHour");

const spokenKeys = { addition: "practice.spoken", "unknown-addend": "practice.spokenEquation", "unknown-factor": "practice.spokenTimes", "two-step": "practice.spokenTwoStep", "both-sides": "practice.spokenBothSides", "missing-part": "practice.spokenMissingPart", "integer-sum": "practice.spokenIntegerSum", "integer-difference": "practice.spokenIntegerDifference", "fraction-part": "practice.spokenPart", "fraction-point": "practice.spokenPoint", "equal-fraction": "practice.spokenEqual", "fraction-sum": "practice.spokenIntegerSum", "fraction-difference": "practice.spokenIntegerDifference", "fraction-of": "practice.spokenShare", "hundred-grid": "practice.spokenGrid", "fraction-percent": "practice.spokenConvert", "percent-of": "practice.spokenPercentOf", "grid-perimeter": "practice.spokenGridPerimeter", "side-perimeter": "practice.spokenSidePerimeter", "grid-area": "practice.spokenGridArea", "side-area": "practice.spokenSideArea", "l-area": "practice.spokenLArea", "l-perimeter": "practice.spokenLPerimeter", "square-number": "practice.spokenPower", power: "practice.spokenPower", "square-root": "practice.spokenRoot", hypotenuse: "practice.spokenHypotenuse", leg: "practice.spokenLeg", "groups-of": "practice.spokenGroups", times: "practice.spokenTimesProduct", quotient: "practice.spokenQuotient", "signed-product": "practice.spokenTimesProduct", "signed-quotient": "practice.spokenQuotient", "unlike-fraction-sum": "practice.spokenIntegerSum", "fraction-product": "practice.spokenFractionProduct", "fraction-quotient": "practice.spokenFractionQuotient", "decimal-sum": "practice.spokenIntegerSum", "decimal-difference": "practice.spokenIntegerDifference", "decimal-product": "practice.spokenTimesProduct", "decimal-shift": "practice.spokenTimesProduct", "place-quotient": "practice.spokenQuotient", "decimal-round": "practice.spokenRoundTenth", "decimal-quotient": "practice.spokenQuotient", "fraction-decimal": "practice.spokenFractionDecimal", "decimal-fraction": "practice.spokenDecimalFraction", "mixed-fraction": "practice.spokenMixedFraction", "fraction-mixed": "practice.spokenFractionMixed", "simplify-fraction": "practice.spokenSimplify", "fraction-times": "practice.spokenFractionProduct", "fraction-share": "practice.spokenFractionQuotient", "whole-by-fraction": "practice.spokenFractionQuotient", "unlike-fraction-difference": "practice.spokenIntegerDifference", "signed-equation": "practice.spokenSignedEquation", "plus-times": "practice.spokenOrderQuestion", "minus-times": "practice.spokenOrderQuestion", "brackets-times": "practice.spokenOrderQuestion", "common-factor": "practice.spokenCommonFactor", "common-multiple": "practice.spokenCommonMultiple", round: "practice.spokenRoundTen", "place-value": "practice.spokenPlaceValue", "length-unit": "practice.spokenLengthUnit", "volume-unit": "practice.spokenLengthUnit", "mass-unit": "practice.spokenLengthUnit", "time-unit": "record.timeUnit", "missing-angle": "practice.spokenAngleTriangle", mean: "practice.spokenMean", "cuboid-volume": "practice.spokenCuboid", "cuboid-surface": "practice.spokenSurface", "triangle-area": "practice.spokenTriangleArea", "parallelogram-area": "practice.spokenParallelogramArea", "trapezoid-area": "practice.spokenTrapezoidArea", "circle-area": "practice.spokenCircleAreaDiameter", "circle-diameter": "practice.spokenCircleMeasureDiameter", "cylinder-volume": "practice.spokenCylinderDiameter", "travel-time": "practice.spokenTravelTime", "travel-speed": "practice.spokenTravelSpeed", "map-scale": "practice.mapScaleRealMap", "simple-interest": "practice.interestYears", "combinations": "practice.comboTwo", "power-rule": "practice.powerRuleTimes", "standard-form": "practice.standardFormWrite", "like-terms": "practice.likeTermsPlus", "expand-brackets": "practice.expandBrackets", "factor-out": "practice.factorOut", "growth-factor": "practice.growthUp", "repeated-growth": "practice.regrowUp", "equation-pair": "practice.equationPair", "take-away": "practice.spokenIntegerDifference", "two-digit-sum": "practice.spoken", "two-digit-difference": "practice.spokenIntegerDifference", "two-digit-product": "practice.spokenTimesProduct", "division-remainder": "practice.remainder", "two-digit-quotient": "practice.spokenQuotient", "similar-triangles": "practice.spokenSimilar", "long-product": "practice.spokenTimesProduct", "expected-count": "practice.expected", "polygon-angles": "practice.polygonSum", "speed-unit": "practice.speedToHour", "line-zero": "practice.lineZero", "area-unit": "practice.spokenLengthUnit", "pyramid-volume": "practice.spokenPyramid", "circle-circumference": "practice.spokenCircleDiameter", "substitution": "practice.spokenSubstitution", "unit-rate": "practice.spokenRate", "ratio-share": "practice.spokenRatio", discount: "practice.spokenDiscount", markup: "practice.spokenMarkup", distance: "practice.spokenDistance", slope: "practice.spokenSlope", intercept: "practice.spokenIntercept", range: "practice.spokenDataRange", sequence: "practice.spokenNumberSequence", median: "practice.spokenMedian", "find-percent": "practice.spokenFindPercent", "probability": "practice.spokenProbability", "percent-whole": "practice.spokenPercentWhole", "cut-percent": "practice.spokenCutPercent", "rise-percent": "practice.spokenRisePercent", "perimeter-side": "practice.spokenPerimeterSide", "area-side": "practice.spokenAreaSide", "box-height": "practice.spokenBoxHeight", "mean-missing": "practice.spokenMeanMissing" } as const;
const writtenKeys = { addition: "record.question", "unknown-addend": "record.equation", "unknown-factor": "record.equationTimes", "two-step": "record.equationTwoStep", "both-sides": "record.equationBothSides", "missing-part": "record.missingPart", "integer-sum": "record.integerSum", "integer-difference": "record.integerDifference", "fraction-part": "record.fractionPart", "fraction-point": "record.fractionPoint", "equal-fraction": "record.equalFraction", "fraction-sum": "record.fractionSum", "fraction-difference": "record.fractionDifference", "fraction-of": "record.fractionOf", "hundred-grid": "record.hundredGrid", "fraction-percent": "record.fractionPercent", "percent-of": "record.percentOf", "grid-perimeter": "record.gridPerimeter", "side-perimeter": "record.sidePerimeter", "grid-area": "record.gridArea", "side-area": "record.sideArea", "l-area": "record.lArea", "l-perimeter": "record.lPerimeter", "square-number": "record.power", power: "record.power", "square-root": "record.squareRoot", hypotenuse: "record.hypotenuse", leg: "record.leg", "groups-of": "record.groupsOf", times: "record.times", quotient: "record.quotient", "signed-product": "record.signedProduct", "signed-quotient": "record.signedQuotient", "unlike-fraction-sum": "record.unlikeSum", "fraction-product": "record.fractionProduct", "fraction-quotient": "record.fractionQuotient", "decimal-sum": "record.integerSum", "decimal-difference": "record.integerDifference", "decimal-product": "record.decimalProduct", "decimal-shift": "record.decimalProduct", "place-quotient": "record.quotient", "decimal-round": "record.roundTenth", "decimal-quotient": "record.quotient", "fraction-decimal": "record.fractionDecimal", "decimal-fraction": "record.decimalFraction", "mixed-fraction": "record.mixedFraction", "fraction-mixed": "record.fractionMixed", "simplify-fraction": "record.simplify", "fraction-times": "record.fractionTimes", "fraction-share": "record.fractionShare", "whole-by-fraction": "record.wholeByFraction", "unlike-fraction-difference": "record.unlikeDifference", "signed-equation": "record.signedEquation", "plus-times": "record.order", "minus-times": "record.order", "brackets-times": "record.order" , "common-factor": "record.commonFactor", "common-multiple": "record.commonMultiple", round: "record.roundTen", "place-value": "record.placeValue", "length-unit": "record.lengthUnit", "volume-unit": "record.lengthUnit", "mass-unit": "record.lengthUnit", "time-unit": "record.timeUnit", "missing-angle": "record.angleTriangle", mean: "record.mean", "cuboid-volume": "record.cuboid", "cuboid-surface": "record.surface", "triangle-area": "record.triangleArea", "parallelogram-area": "record.parallelogramArea", "trapezoid-area": "record.trapezoidArea", "circle-area": "record.circleAreaDiameter", "circle-diameter": "record.circleMeasureDiameter", "cylinder-volume": "record.cylinderDiameter", "travel-time": "record.travelTime", "travel-speed": "record.travelSpeed", "map-scale": "record.mapScaleRealMap", "simple-interest": "record.interestYears", "combinations": "record.comboTwo", "power-rule": "record.powerRule", "standard-form": "record.standardFormWrite", "like-terms": "record.likeTerms", "expand-brackets": "record.expandBrackets", "factor-out": "record.factorOut", "growth-factor": "record.growthUp", "repeated-growth": "record.regrowUp", "equation-pair": "record.equationPair", "take-away": "record.integerDifference", "two-digit-sum": "record.question", "two-digit-difference": "record.integerDifference", "two-digit-product": "record.times", "division-remainder": "record.remainder", "two-digit-quotient": "record.quotient", "similar-triangles": "record.similar", "long-product": "record.times", "expected-count": "record.expected", "polygon-angles": "record.polygonSum", "speed-unit": "record.speedToHour", "line-zero": "record.lineZero", "area-unit": "record.lengthUnit", "pyramid-volume": "record.pyramid", "circle-circumference": "record.circleDiameter", "substitution": "record.substitution", "unit-rate": "record.rate", "ratio-share": "record.ratio", discount: "record.discount", markup: "record.markup", distance: "record.distance", slope: "record.slope", intercept: "record.intercept", range: "record.range", sequence: "record.sequence", median: "record.median", "find-percent": "record.findPercent", "probability": "record.probability", "percent-whole": "record.percentWhole", "cut-percent": "record.cutPercent", "rise-percent": "record.risePercent", "perimeter-side": "record.perimeterSide", "area-side": "record.areaSide", "box-height": "record.boxHeight", "mean-missing": "record.meanMissing" } as const;

/** One box on the right is read and written as x, not 1x (specs/012 edge cases). */
const spokenKey = (form: QuestionForm, d?: number) => (form === "both-sides" && d === 1 ? "practice.spokenBothSidesOne" : spokenKeys[form]);
/** specs/026, specs/069: the place is a word, not a number: tier or hundrer, or for a decimal, tidel or helt tall. */
const isRoundForm = (form: QuestionForm) => form === "round" || form === "decimal-round";
const roundKey = (kind: "practice.spokenRound" | "record.round", form: QuestionForm, b: number) => `${kind}${form === "round" ? (b === 100 ? "Hundred" : "Ten") : b === 100 ? "Whole" : "Tenth"}` as const;
const writtenKey = (form: QuestionForm, d?: number) => (form === "both-sides" && d === 1 ? "record.equationBothSidesOne" : writtenKeys[form]);
/** specs/032: a line, a triangle, or a point, by the question's c. */
const angleKey = (kind: "practice.spokenAngle" | "record.angle", c: number | undefined) => `${kind}${kindName(c)}` as const;

/** specs/076: a circle's diameter or its radius, by the question's b. */
const circleKey = (kind: "practice.spokenCircle" | "record.circle", b: number) => `${kind}${b === 2 ? "Radius" : "Diameter"}` as const;

/** c is the third number of ax + c = b (specs/011) and ax + c = dx + b, d the fourth (specs/012); the other forms have neither. */
export function spokenQuestion(lang: Lang, form: QuestionForm, a: number, b: number, c?: number, d?: number): string {
  const parts = c ?? b;
  if (isRoundForm(form)) return translate(lang, roundKey("practice.spokenRound", form, b), readNumbers(form, a, b));
  if (isDecimalForm(form) || form === "decimal-fraction") return translate(lang, spokenKey(form), readNumbers(form, a, b));
  if (form === "equal-fraction") return translate(lang, spokenKey(form), { a: fractionWords(lang, a, b), b: fractionWords(lang, "?", parts) });
  if (form === "unlike-fraction-sum" || form === "unlike-fraction-difference" || form === "fraction-product" || form === "fraction-quotient") return translate(lang, spokenKey(form), { a: fractionWords(lang, a, b), b: fractionWords(lang, c ?? 1, d ?? 2) });
  if (form === "fraction-sum" || form === "fraction-difference") return translate(lang, spokenKey(form), { a: fractionWords(lang, a, parts), b: fractionWords(lang, b, parts) });
  if (form === "fraction-of" || form === "fraction-share") return translate(lang, spokenKey(form), { a: fractionWords(lang, a, b), b: parts });
  if (form === "fraction-times" || form === "whole-by-fraction") return translate(lang, spokenKey(form), { a, b: fractionWords(lang, b, parts) });
  if (form === "mixed-fraction") return translate(lang, spokenKey(form), { a: mixedWords(lang, a, b, parts) });
  if (form === "fraction-percent" || form === "fraction-decimal" || form === "fraction-mixed" || form === "simplify-fraction") return translate(lang, spokenKey(form), { a: fractionWords(lang, a, b) });
  if (form === "hundred-grid") return translate(lang, spokenKey(form), gridLayout(a)); // as it looks, not its number, which is the answer
  if (form === "signed-equation") return translate(lang, spokenKey(form), { equation: spokenEquation(lang, a, c ?? 0, b) });
  if (isOrderForm(form)) return translate(lang, spokenKey(form), { expression: spokenOrder(lang, form, a, b, c ?? 0) });
  if (form === "time-unit") return writtenQuestion(lang, form, a, b, c);
  if (form === "missing-angle") return translate(lang, angleKey("practice.spokenAngle", c), { a, b });
  if (form === "circle-area") return translate(lang, b === 2 ? "practice.spokenCircleAreaRadius" : "practice.spokenCircleAreaDiameter", { a });
  if (form === "circle-diameter") return translate(lang, b === 2 ? "practice.spokenCircleMeasureRadius" : "practice.spokenCircleMeasureDiameter", { a: decimalText(a) });
  if (form === "cylinder-volume") return translate(lang, c === 2 ? "practice.spokenCylinderRadius" : "practice.spokenCylinderDiameter", { a, b });
  if (form === "travel-speed") return translate(lang, "practice.spokenTravelSpeed", { a, t: decimalText(50 * b) }); // specs/081: b is in half hours
  if (form === "map-scale") return translate(lang, `practice.${scaleKey(b, c)}`, scaleNumbers(a, b, c)); // specs/082
  if (form === "simple-interest") return translate(lang, `practice.${interestKey(c)}`, { a, b, n: interestTime(c) }); // specs/083
  if (form === "combinations") return translate(lang, `practice.${comboKey(c)}`, { a, b, c: c ?? 1 }); // specs/084
  if (form === "power-rule") return translate(lang, c !== undefined && c < 0 ? "practice.powerRuleOver" : "practice.powerRuleTimes", { a, b, c: Math.abs(c ?? 0) }); // specs/085
  if (form === "standard-form") return translate(lang, `practice.${standardKey(c)}`, standardNumbers(a, b)); // specs/086
  if (form === "like-terms") return translate(lang, c !== undefined && c < 0 ? "practice.likeTermsMinus" : "practice.likeTermsPlus", { a, b, c: Math.abs(c ?? 0) }); // specs/087
  if (form === "expand-brackets") return translate(lang, "practice.expandBrackets", { e: spokenBrackets(lang, a, b, c ?? 0) }); // specs/088
  if (form === "factor-out") return translate(lang, "practice.factorOut", { e: spokenTerms(lang, a, b) }); // specs/089
  if (form === "growth-factor") return translate(lang, `practice.${growthKey(b)}`, { a }); // specs/090
  if (form === "repeated-growth") return translate(lang, `practice.${regrowKey(b)}`, regrowNumbers(a, b, c)); // specs/091
  if (form === "equation-pair") return translate(lang, "practice.equationPair", { p: spokenPair(lang, a, 1, c), q: spokenPair(lang, Math.abs(b), b, d) }); // specs/092
  if (form === "similar-triangles") return translate(lang, "practice.spokenSimilar", { a, b, c: c ?? 0 }); // specs/099
  if (form === "polygon-angles") return translate(lang, `practice.${polygonKey(b)}`, { a, b }); // specs/102
  if (form === "speed-unit") return translate(lang, `practice.${speedKey(b)}`, { a }); // specs/103
  if (form === "line-zero") return translate(lang, "practice.lineZero", { e: spokenTerms(lang, a, b) }); // specs/104
  if (form === "area-unit") return translate(lang, "practice.spokenLengthUnit", { a: kronerText(a), from: unitWords(lang, b, a, "area"), to: unitWords(lang, c ?? 0, 2, "area") }); // specs/106
  if (form === "pyramid-volume") return translate(lang, "practice.spokenPyramid", { a, b, c: c ?? 0 }); // specs/107
  if (form === "circle-circumference") return translate(lang, circleKey("practice.spokenCircle", b), { a });
  if (form === "length-unit" || form === "volume-unit" || form === "mass-unit") return translate(lang, "practice.spokenLengthUnit", { a, from: unitWords(lang, b, a, ladderKind(form)), to: unitWords(lang, c ?? 0, 2, ladderKind(form)) });
  // Every number below 0 is said with its sign, the third and fourth too, as in the range and the median (specs/054, specs/056).
  return translate(lang, spokenKey(form, d), { a: spokenNumber(lang, a), b: spokenNumber(lang, b), c: c === undefined ? "" : spokenNumber(lang, c), d: d === undefined ? "" : spokenNumber(lang, d) });
}

/** A question about a figure's perimeter or area (specs/018). */
export const isShape = (form: QuestionForm) => SHAPES.has(form);
const SHAPES: ReadonlySet<QuestionForm> = new Set<QuestionForm>(["grid-perimeter", "side-perimeter", "grid-area", "side-area", "l-area", "l-perimeter"]);

/** A question about a right triangle (specs/019). */
export const isTriangle = (form: QuestionForm) => form === "hypotenuse" || form === "leg";

/** A question that is a picture: it has no mathematics to write, so a text names the picture instead (specs/016 FR-001, specs/017, specs/018, specs/019, specs/020). */
export const isPicture = (form: QuestionForm) => form === "fraction-part" || form === "fraction-point" || form === "hundred-grid" || isShape(form) || isTriangle(form) || form === "groups-of" || form === "missing-angle" || form === "cuboid-volume" || form === "cuboid-surface" || form === "triangle-area" || form === "parallelogram-area" || form === "trapezoid-area" || form === "circle-circumference" || form === "pyramid-volume" || form === "similar-triangles" || form === "cylinder-volume" || form === "circle-diameter" || form === "circle-area";

const pictureQuestions: Partial<Record<QuestionForm, string>> = {
  "fraction-part": "practice.questionPart",
  "fraction-point": "practice.questionPoint",
  "hundred-grid": "practice.questionGrid",
  "grid-perimeter": "practice.questionGridPerimeter",
  "side-perimeter": "practice.questionSidePerimeter",
  "grid-area": "practice.questionGridArea",
  "side-area": "practice.questionSideArea",
  "l-area": "practice.questionLArea",
  "l-perimeter": "practice.questionLPerimeter",
  hypotenuse: "practice.questionHypotenuse",
  leg: "practice.questionLeg",
  "groups-of": "practice.questionGroups",
  "missing-angle": "practice.questionAngle",
  "cuboid-volume": "practice.questionCuboid",
  "cuboid-surface": "practice.questionSurface",
  "triangle-area": "practice.questionTriangleArea",
  "parallelogram-area": "practice.questionParallelogramArea",
  "trapezoid-area": "practice.questionTrapezoidArea",
  "circle-area": "practice.questionCircleArea",
  "circle-diameter": "practice.questionCircleMeasureDiameter",
  "cylinder-volume": "practice.questionCylinder",
  "similar-triangles": "practice.questionSimilar",
  "pyramid-volume": "practice.questionPyramid",
  "circle-circumference": "practice.questionCircle",
};

/** The unit an answer is in, written after the field's label: a perimeter or a side in cm, an area in cm² (specs/018 FR-003, specs/019 FR-003). */
export const answerUnit = (form: QuestionForm) => (form === "pyramid-volume" ? "cm³" : form === "similar-triangles" ? "cm" : form === "repeated-growth" ? "kr" : form === "simple-interest" ? "kr" : form === "cylinder-volume" ? "cm³" : form === "circle-diameter" ? "cm" : form === "circle-area" ? "cm²" : form === "side-perimeter" || form === "perimeter-side" || form === "area-side" || form === "box-height" || form === "circle-circumference" || isTriangle(form) ? "cm" : form === "side-area" || form === "cuboid-surface" || form === "triangle-area" || form === "parallelogram-area" || form === "trapezoid-area" ? "cm²" : form === "cuboid-volume" ? "cm³" : form === "unit-rate" || form === "ratio-share" || form === "discount" || form === "markup" ? "kr" : form === "distance" ? "km" : form === "find-percent" || form === "cut-percent" || form === "rise-percent" ? "%" : undefined);

/** The answer field's label, with the unit when the answer has one. */
export const answerLabel = (lang: Lang, form: QuestionForm, b = 0, c = 0) => {
  if (form === "map-scale") return translate(lang, "practice.answerLabelUnit", { unit: c === 2 ? "cm" : scaleUnit(b) }); // specs/082
  if (form === "polygon-angles") return translate(lang, "practice.answerLabelDegrees"); // specs/102
  if (form === "speed-unit") return translate(lang, b === 2 ? "practice.answerLabelMetres" : "practice.answerLabelSpeed"); // specs/103
  if (form === "area-unit") return translate(lang, "practice.answerLabelUnit", { unit: unitSymbol(c, "area") }); // specs/106
  if (form === "missing-angle") return translate(lang, "practice.answerLabelDegrees"); // "in °" would read oddly (specs/032)
  const unit = answerUnit(form);
  if (form === "travel-time") return translate(lang, "practice.answerLabelHours"); // specs/080
  if (form === "travel-speed") return translate(lang, "practice.answerLabelSpeed"); // specs/081
  return unit === undefined ? translate(lang, "practice.answerLabel") : translate(lang, "practice.answerLabelUnit", { unit });
};

/** A negative number in words, "minus 3" or "negative 3": a speech engine may pass over the sign (specs/015 US4). */
export const spokenNumber = (lang: Lang, n: number) => (n < 0 ? translate(lang, "practice.spokenNegative", { n: -n }) : n);

/** The on-screen keyboard for a form's answers (DL-020): a phone's digit pad may have no minus sign (specs/015 US4) and no slash. */
export const answerInputMode = (form: QuestionForm) => (answerKindOf(form) === "decimal" ? "decimal" : canBeNegative(form) || answerKindOf(form) === "fraction" || answerKindOf(form) === "mixed" ? "text" : "numeric");

/** The forms whose answer may be negative (specs/015, specs/021, specs/023). */
const canBeNegative = (form: QuestionForm) => form === "integer-sum" || form === "integer-difference" || form === "signed-product" || form === "signed-quotient" || form === "signed-equation" || form === "standard-form" || form === "like-terms" || form === "expand-brackets" || form === "line-zero" || form === "slope" || form === "median"; // specs/053: a falling line's slope is negative; specs/056: a median of numbers below 0

/** How to write the answer, under the field's label, when digits alone are not enough (specs/016 FR-002). */
export const answerHint = (lang: Lang, form: QuestionForm, b = 0, c = 0) => {
  const kind = answerKindOf(form);
  if (kind === "mixed") return translate(lang, "practice.mixedHint"); // specs/071 FR-003
  if (form === "circle-diameter") return undefined; // specs/078: every answer is a whole number of centimetres
  if (form === "travel-time") return translate(lang, "practice.hoursHint"); // specs/080: whole hours are right too
  if (form === "travel-speed") return undefined; // specs/081: every speed is a whole number of km/h
  if (form === "map-scale" && (c === 2 || b < 1000)) return undefined; // specs/082: these are whole centimetres and metres
  if (form === "simple-interest") return undefined; // specs/083: every answer is a whole number of kroner
  if (form === "repeated-growth") return undefined; // specs/091: every answer is a whole number of kroner
  if (form === "simplify-fraction") return translate(lang, "practice.simplifyHint"); // specs/072: no other equal fraction is right
  if (form === "whole-by-fraction" || form === "fraction-quotient") return translate(lang, "practice.quotientHint"); // specs/075: the answer may be a whole number
  return kind === "fraction" ? translate(lang, "practice.fractionHint") : kind === "decimal" ? translate(lang, form === "decimal-round" || form === "speed-unit" ? "practice.decimalRoundHint" : "practice.decimalHint") : undefined; // specs/061 FR-003
};

/** A number in MathML; after an operator, a negative one is in brackets. */
export function Signed({ n, bracketed = false }: { n: number; bracketed?: boolean }) {
  if (n >= 0) return <mn>{n}</mn>;
  // A row of its own, so the sign comes first in it and is set as a sign, not as an operator with space around it.
  const signed = (
    <mrow>
      <mo>−</mo>
      <mn>{-n}</mn>
    </mrow>
  );
  if (!bracketed) return signed;
  return (
    <mrow>
      <mo>(</mo>
      {signed}
      <mo>)</mo>
    </mrow>
  );
}

/**
 * The question as a screen reader should hear it where the written question is the accessible text: the order of
 * operations says its brackets (specs/024, PR 105 review), since "3 + 4 · 2" and "(3 + 4) · 2" may be read alike.
 * Fractions are said in words too, since "3/4" and "2/3 · 4/5" may be read as dates and lose their signs (PR 142 and PR 148
 * reviews).
 */
const hasWrittenFraction = (form: QuestionForm) =>
  form === "fraction-sum" || form === "fraction-difference" || form === "unlike-fraction-sum" || form === "unlike-fraction-difference" || form === "fraction-product" || form === "fraction-quotient" || form === "fraction-percent" || form === "fraction-decimal" || form === "mixed-fraction" || form === "fraction-mixed" || form === "simplify-fraction" || form === "fraction-times" || form === "fraction-share" || form === "whole-by-fraction";
export const accessibleQuestion = (lang: Lang, form: QuestionForm, a: number, b: number, c?: number, d?: number) =>
  isOrderForm(form) ? spokenOrder(lang, form, a, b, c ?? 0) : hasWrittenFraction(form) ? spokenQuestion(lang, form, a, b, c, d) : form === "length-unit" || form === "volume-unit" || form === "mass-unit" || form === "ratio-share" || form === "discount" || form === "markup" || form === "distance" || form === "slope" || form === "intercept" || form === "range" || form === "sequence" || form === "median" || form === "find-percent" || form === "probability" || form === "percent-whole" || form === "cut-percent" || form === "rise-percent" || form === "area-side" || form === "travel-time" || form === "travel-speed" || form === "map-scale" || form === "power-rule" || form === "standard-form" || form === "like-terms" || form === "expand-brackets" || form === "factor-out" || form === "growth-factor" || form === "repeated-growth" || form === "equation-pair" || form === "division-remainder" || form === "expected-count" || form === "polygon-angles" || form === "speed-unit" || form === "line-zero" || form === "area-unit" || form === "simple-interest" || form === "box-height" ? spokenQuestion(lang, form, a, b, c, d) : writtenQuestion(lang, form, a, b, c, d);

/** Whether the written question is one a screen reader may not read as meant, so that `accessibleQuestion` is said instead. */
export const isSaidApart = (form: QuestionForm) =>
  isOrderForm(form) || form === "power-rule" || form === "area-unit" || form === "line-zero" || form === "speed-unit" || form === "polygon-angles" || form === "expected-count" || form === "division-remainder" || form === "equation-pair" || form === "repeated-growth" || form === "growth-factor" || form === "factor-out" || form === "expand-brackets" || form === "like-terms" || form === "standard-form" || form === "length-unit" || form === "volume-unit" || form === "mass-unit" || form === "ratio-share" || form === "discount" || form === "markup" || form === "distance" || form === "slope" || form === "intercept" || form === "range" || form === "sequence" || form === "median" || form === "find-percent" || form === "probability" || form === "percent-whole" || form === "cut-percent" || form === "rise-percent" || form === "area-side" || form === "box-height" || form === "travel-time" || form === "travel-speed" || form === "map-scale" || form === "simple-interest";

export const writtenQuestion = (lang: Lang, form: QuestionForm, a: number, b: number, c?: number, d?: number) =>
  form === "pyramid-volume" ? translate(lang, "record.pyramid", { a, b, c: c ?? 0 }) : form === "area-unit" ? lengthText(lang, a, b, c ?? 0, "area") : form === "line-zero" ? translate(lang, "record.lineZero", { e: termsText(a, b) }) : form === "speed-unit" ? translate(lang, `record.${speedKey(b)}`, { a }) : form === "polygon-angles" ? translate(lang, `record.${polygonKey(b)}`, { a, b }) : form === "similar-triangles" ? translate(lang, "record.similar", { a, b, c: c ?? 0 }) : form === "equation-pair" ? translate(lang, "record.equationPair", { p: pairText(a, 1, c), q: pairText(Math.abs(b), b, d) }) : form === "repeated-growth" ? translate(lang, `record.${regrowKey(b)}`, regrowNumbers(a, b, c)) : form === "growth-factor" ? translate(lang, `record.${growthKey(b)}`, { a }) : form === "factor-out" ? translate(lang, "record.factorOut", { e: termsText(a, b) }) : form === "expand-brackets" ? translate(lang, "record.expandBrackets", { e: bracketsText(a, b, c ?? 0) }) : form === "like-terms" ? translate(lang, "record.likeTerms", { e: likeTermsText(a, b, c ?? 0), b }) : form === "standard-form" ? translate(lang, `record.${standardKey(c)}`, { ...standardNumbers(a, b), p: powerText(10, b) }) : form === "power-rule" ? translate(lang, "record.powerRule", { a, p: powersText(lang, a, b, c ?? 0) }) : form === "combinations" ? translate(lang, `record.${comboKey(c)}`, { a, b, c: c ?? 1 }) : form === "simple-interest" ? translate(lang, `record.${interestKey(c)}`, { a, b, n: interestTime(c) }) : form === "map-scale" ? translate(lang, `record.${scaleKey(b, c)}`, scaleNumbers(a, b, c)) : form === "travel-speed" ? translate(lang, "record.travelSpeed", { a, t: decimalText(50 * b) }) : form === "circle-diameter" ? translate(lang, b === 2 ? "record.circleMeasureRadius" : "record.circleMeasureDiameter", { a: decimalText(a) }) : isDecimalForm(form) || form === "decimal-fraction" || form === "mixed-fraction" || isRoundForm(form) ? translate(lang, isRoundForm(form) ? roundKey("record.round", form, b) : writtenKey(form), readNumbers(form, a, b, c)) : translate(lang, form === "missing-angle" ? angleKey("record.angle", c) : form === "circle-area" ? (b === 2 ? "record.circleAreaRadius" : "record.circleAreaDiameter") : form === "cylinder-volume" ? (c === 2 ? "record.cylinderRadius" : "record.cylinderDiameter") : form === "circle-circumference" ? circleKey("record.circle", b) : writtenKey(form, d), { a, b, c: c ?? "", d: d ?? "", ...(form === "hundred-grid" ? gridLayout(a) : {}), ...(form === "signed-equation" ? { equation: equationText(a, c ?? 0, b) } : {}), ...(isOrderForm(form) ? { expression: orderText(form, a, b, c ?? 0) } : {}), ...(form === "length-unit" || form === "volume-unit" || form === "mass-unit" ? { from: unitSymbol(b, ladderKind(form)), to: unitSymbol(c ?? 0, ladderKind(form)) } : {}), ...(form === "time-unit" ? { from: timeWords(lang, b, a), to: timeWords(lang, c ?? 1, 2) } : {}) });

/** The prompt's MathML row, for the eye only: for the prompt itself and for the "Back to your question" link. */
export function QuestionRow({ form, a, b, c, d, lang }: { form: QuestionForm; a: number; b: number; c?: number | undefined; d?: number | undefined; lang: Lang }) {
  // specs/025: a question in words, which no MathML row would hold on a phone.
  if (isCommonForm(form) || isRoundForm(form) || form === "place-value" || form === "length-unit" || form === "volume-unit" || form === "mass-unit" || form === "time-unit" || form === "mean" || form === "unit-rate" || form === "ratio-share" || form === "discount" || form === "markup" || form === "distance" || form === "slope" || form === "intercept" || form === "range" || form === "sequence" || form === "median" || form === "find-percent" || form === "probability" || form === "percent-whole" || form === "cut-percent" || form === "rise-percent" || form === "perimeter-side" || form === "area-side" || form === "box-height" || form === "travel-time" || form === "travel-speed" || form === "map-scale" || form === "simple-interest" || form === "combinations" || form === "power-rule" || form === "standard-form" || form === "like-terms" || form === "expand-brackets" || form === "factor-out" || form === "growth-factor" || form === "repeated-growth" || form === "equation-pair" || form === "division-remainder" || form === "expected-count" || form === "polygon-angles" || form === "speed-unit" || form === "line-zero" || form === "area-unit" || form === "mean-missing") return <span aria-hidden="true" className="mkx-words-question">{writtenQuestion(lang, form, a, b, c, d)}</span>;
  // specs/051: the expression, then the value of x as words and a second expression, so a phone can break between them.
  if (form === "substitution")
    return (
      <span aria-hidden="true" className="mkx-words-question">
        <math display="inline">
          <mrow>
            <mn>{a}</mn>
            <mi>{UNKNOWN}</mi>
            <mo>+</mo>
            <mn>{b}</mn>
            <mo>=</mo>
            <mi>?</mi>
          </mrow>
        </math>{" "}
        {translate(lang, "practice.substitutionWhen")}{" "}
        <math display="inline">
          <mrow>
            <mi>{UNKNOWN}</mi>
            <mo>=</mo>
            <mn>{c}</mn>
          </mrow>
        </math>
      </span>
    );
  return (
    <math display="inline" aria-hidden="true">
      {form === "equal-fraction" ? (
        <mrow>
          <Stacked top={a} bottom={b} />
          <mo>=</mo>
          <Stacked top="?" bottom={c ?? b} />
        </mrow>
      ) : form === "unlike-fraction-sum" || form === "unlike-fraction-difference" || form === "fraction-product" || form === "fraction-quotient" ? (
        <mrow>
          <Stacked top={a} bottom={b} />
          <mo>{form === "unlike-fraction-sum" ? "+" : form === "fraction-product" ? "·" : form === "fraction-quotient" ? divisionSign(lang) : "−"}</mo>
          <Stacked top={c ?? 1} bottom={d ?? 2} />
          <mo>=</mo>
          <mi>?</mi>
        </mrow>
      ) : form === "fraction-sum" || form === "fraction-difference" ? (
        <mrow>
          <Stacked top={a} bottom={c ?? b} />
          <mo>{form === "fraction-sum" ? "+" : "−"}</mo>
          <Stacked top={b} bottom={c ?? b} />
          <mo>=</mo>
          <mi>?</mi>
        </mrow>
      ) : form === "decimal-fraction" ? (
        <mrow>
          <mn>{localDecimal(lang, decimalText(a, b))}</mn>
          <mo>=</mo>
          <mi>?</mi>
        </mrow>
      ) : form === "whole-by-fraction" ? (
        <mrow>
          <mn>{a}</mn>
          <mo>{divisionSign(lang)}</mo>
          <Stacked top={b} bottom={c ?? 1} />
          <mo>=</mo>
          <mi>?</mi>
        </mrow>
      ) : form === "fraction-share" ? (
        <mrow>
          <Stacked top={a} bottom={b} />
          <mo>{divisionSign(lang)}</mo>
          <mn>{c}</mn>
          <mo>=</mo>
          <mi>?</mi>
        </mrow>
      ) : form === "fraction-times" ? (
        <mrow>
          <mn>{a}</mn>
          <mo>·</mo>
          <Stacked top={b} bottom={c ?? 1} />
          <mo>=</mo>
          <mi>?</mi>
        </mrow>
      ) : form === "mixed-fraction" ? (
        <mrow>
          <mn>{a}</mn>
          <mspace width="0.12em" />
          <Stacked top={b} bottom={c ?? 1} />
          <mo>=</mo>
          <mi>?</mi>
        </mrow>
      ) : form === "fraction-percent" || form === "fraction-decimal" || form === "fraction-mixed" || form === "simplify-fraction" ? (
        <mrow>
          <Stacked top={a} bottom={b} />
          <mo>=</mo>
          {form === "fraction-percent" ? <mtext>{percent(lang, "?")}</mtext> : <mi>?</mi>}
        </mrow>
      ) : form === "fraction-of" || form === "percent-of" ? (
        <mrow>
          {form === "fraction-of" ? <Stacked top={a} bottom={b} /> : <mtext>{percent(lang, a)}</mtext>}
          {/* No-break spaces: MathML drops ordinary ones at the ends of a text. */}
          <mtext>{`\u00a0${translate(lang, "practice.of")}\u00a0`}</mtext>
          <mn>{form === "fraction-of" ? c : b}</mn>
          <mo>=</mo>
          <mi>?</mi>
        </mrow>
      ) : form === "square-number" || form === "power" ? (
        <mrow>
          <Power a={a} b={b} />
          <mo>=</mo>
          <mi>?</mi>
        </mrow>
      ) : form === "times" || form === "long-product" || form === "two-digit-product" || form === "two-digit-quotient" || form === "quotient" ? (
        <mrow>
          <mn>{a}</mn>
          <mo>{form === "quotient" || form === "two-digit-quotient" ? divisionSign(lang) : "·"}</mo>
          <mn>{b}</mn>
          <mo>=</mo>
          <mi>?</mi>
        </mrow>
      ) : form === "square-root" ? (
        <mrow>
          <msqrt>
            <mn>{a}</mn>
          </msqrt>
          <mo>=</mo>
          <mi>?</mi>
        </mrow>
      ) : form === "both-sides" ? (
        <mrow>
          <mn>{a}</mn>
          <mi>{UNKNOWN}</mi>
          <mo>+</mo>
          <mn>{c}</mn>
          <mo>=</mo>
          {d === 1 ? null : <mn>{d}</mn>}
          <mi>{UNKNOWN}</mi>
          <mo>+</mo>
          <mn>{b}</mn>
        </mrow>
      ) : form === "signed-equation" ? (
        <EquationRow a={a} c={c ?? 0} b={b} />
      ) : isOrderForm(form) ? (
        <mrow>
          <OrderRow form={form} a={a} b={b} c={c ?? 0} />
          <mo>=</mo>
          <mi>?</mi>
        </mrow>
      ) : form === "two-step" ? (
        <mrow>
          <mn>{a}</mn>
          <mi>{UNKNOWN}</mi>
          <mo>+</mo>
          <mn>{c}</mn>
          <mo>=</mo>
          <mn>{b}</mn>
        </mrow>
      ) : form === "unknown-factor" ? (
        <mrow>
          <mn>{a}</mn>
          <mi>{UNKNOWN}</mi>
          <mo>=</mo>
          <mn>{b}</mn>
        </mrow>
      ) : form === "missing-part" ? (
        <mrow>
          <mn>{a}</mn>
          <mo>+</mo>
          <mi>?</mi>
          <mo>=</mo>
          <mn>{b}</mn>
        </mrow>
      ) : form === "signed-product" || form === "signed-quotient" ? (
        <mrow>
          <Signed n={a} />
          <mo>{form === "signed-quotient" ? divisionSign(lang) : "·"}</mo>
          <Signed n={b} bracketed />
          <mo>=</mo>
          <mi>?</mi>
        </mrow>
      ) : form === "integer-sum" || form === "integer-difference" || form === "two-digit-difference" || form === "two-digit-sum" || form === "take-away" ? (
        <mrow>
          <Signed n={a} />
          <mo>{form === "integer-sum" || form === "two-digit-sum" ? "+" : "−"}</mo>
          <Signed n={b} bracketed />
          <mo>=</mo>
          <mi>?</mi>
        </mrow>
      ) : isDecimalForm(form) ? (
        <mrow>
          <mn>{shownDecimal(lang, a)}</mn>
          <mo>{form === "decimal-difference" ? "−" : form === "decimal-product" || form === "decimal-shift" ? "·" : form === "decimal-quotient" || form === "place-quotient" ? divisionSign(lang) : "+"}</mo>
          <mn>{shownDecimal(lang, b)}</mn>
          <mo>=</mo>
          <mi>?</mi>
        </mrow>
      ) : form === "unknown-addend" ? (
        <mrow>
          <mi>{UNKNOWN}</mi>
          <mo>+</mo>
          <mn>{a}</mn>
          <mo>=</mo>
          <mn>{b}</mn>
        </mrow>
      ) : (
        <mrow>
          <mn>{a}</mn>
          <mo>+</mo>
          <mn>{b}</mn>
          <mo>=</mo>
          <mi>?</mi>
        </mrow>
      )}
    </math>
  );
}

interface QuestionPromptProps {
  form: QuestionForm;
  a: number;
  b: number;
  c?: number | undefined;
  d?: number | undefined;
  lang: Lang;
  /** A change of question is announced, where the focus stays on the control that asked for it. */
  announced?: boolean;
  ref?: Ref<HTMLParagraphElement>;
}

/** The words are text, not an `aria-label`: a paragraph may not have one, and NVDA read the question as "blank" (T098). */
export function QuestionPrompt({ form, a, b, c, d, lang, announced = false, ref }: QuestionPromptProps) {
  const picture = isPicture(form);
  return (
    <p ref={ref} tabIndex={-1} className={picture ? "mkx-picture" : "mkx-expr"} aria-live={announced ? "polite" : undefined} data-testid="prompt" data-form={form}>
      <span className="mkx-visually-hidden" data-testid="prompt-spoken">
        {spokenQuestion(lang, form, a, b, c, d)}
      </span>
      {picture ? (
        <>
          {form === "groups-of" ? <GroupsQuestion a={a} b={b} lang={lang} /> : form === "missing-angle" ? <AngleFigure kind={c ?? 1} a={a} b={b} /> : form === "cuboid-volume" || form === "cuboid-surface" ? <CuboidFigure a={a} b={b} c={c ?? 1} /> : form === "triangle-area" ? <TriangleAreaFigure g={a} h={b} apex={questionApex(a)} /> : form === "parallelogram-area" ? <ParallelogramAreaFigure g={a} h={b} shift={questionShift(a)} /> : form === "circle-area" ? <CircleFigure length={a} radius={b === 2} /> : form === "circle-diameter" ? <CircleFigure length="?" radius={b === 2} around={`${localDecimal(lang, decimalText(a))} cm`} /> : form === "cylinder-volume" ? <CylinderFigure length={a} height={b} radius={c === 2} /> : form === "similar-triangles" ? <SimilarFigure a={a} b={b} c={c ?? 0} /> : form === "pyramid-volume" ? <PyramidFigure a={a} b={b} c={c ?? 0} /> : form === "circle-circumference" ? <CircleFigure length={a} radius={b === 2} /> : form === "trapezoid-area" ? <TrapezoidAreaFigure a={a} b={b} h={c ?? 0} /> : isTriangle(form) ? <TriangleQuestion form={form} a={a} b={b} /> : isShape(form) ? <ShapeQuestion form={form} a={a} b={b} c={c} d={d} /> : form === "fraction-part" ? <FractionBar parts={b} coloured={a} /> : form === "hundred-grid" ? <HundredGrid coloured={a} /> : <FractionLine parts={b} point={a} />}
          <span className="mkx-picture__question" aria-hidden="true">
            {translate(lang, form === "circle-diameter" && b === 2 ? "practice.questionCircleMeasureRadius" : (pictureQuestions[form] ?? "practice.questionPoint"))}
          </span>
        </>
      ) : (
        <QuestionRow form={form} a={a} b={b} c={c} d={d} lang={lang} />
      )}
    </p>
  );
}

/** An addition prompt: self-check questions are addition only (specs/009 edge cases). */
export function AdditionPrompt(props: { a: number; b: number; lang: Lang; ref?: Ref<HTMLParagraphElement> }) {
  return <QuestionPrompt form="addition" {...props} />;
}
