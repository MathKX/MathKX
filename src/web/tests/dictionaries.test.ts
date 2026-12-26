import { describe, expect, it } from "vitest";
import { nb } from "../src/i18n/nb";
import { en } from "../src/i18n/en";
import { flattenKeys } from "../src/i18n";
import codes from "../src/i18n/codes.json";

const keysOf = (d: object) => flattenKeys(d).sort();

describe("dictionaries", () => {
  it("have identical key sets in both languages", () => {
    expect(keysOf(en)).toEqual(keysOf(nb));
  });

  it("have a non-empty string at every key", () => {
    for (const dictionary of [nb, en]) {
      const walk = (value: unknown, path: string) => {
        if (typeof value === "string") {
          expect(value.trim(), path).not.toBe("");
          return;
        }
        expect(value, path).toBeTypeOf("object");
        for (const [k, v] of Object.entries(value as Record<string, unknown>)) walk(v, `${path}.${k}`);
      };
      walk(dictionary, "root");
    }
  });

  it("cover every feedback code, status, outcome, tag, and step text code", () => {
    expect(Object.keys(nb.feedback).sort()).toEqual([...codes.feedback].sort());
    expect(Object.keys(nb.status).sort()).toEqual([...codes.status].sort());
    expect(Object.keys(nb.outcome).sort()).toEqual([...codes.outcome].sort());
    expect(Object.keys(nb.tag).sort()).toEqual([...codes.tag].sort());
    expect(Object.keys(nb.explain).sort()).toEqual([...codes.stepText].sort());
  });

  it("list exactly the registered misconception codes plus each validator's correct code and the input codes", () => {
    const registered = ["add.oneGroup", "add.concat", "add.offByOne", "add.subtracted", "add.generic"];
    const equation = ["eq.added", "eq.total", "eq.addend", "eq.offByOne", "eq.generic"]; // specs/009
    const product = ["fac.multiplied", "fac.total", "fac.subtracted", "fac.factor", "fac.offByOne", "fac.generic"]; // specs/010
    const twoStep = ["two.notShared", "two.addedFirst", "two.divideFirst", "two.factorAsAddend", "two.offByOne", "two.generic"]; // specs/011
    const bothSides = ["both.notShared", "both.ignoredRight", "both.addedBoxes", "both.addedWeights", "both.offByOne", "both.generic"]; // specs/012
    const bond = ["bond.total", "bond.added", "bond.part", "bond.offByOne", "bond.generic"]; // specs/014
    const integers = ["sum", "diff"].flatMap((p) => ["correct", "sign", "direction", "droppedSign", "offByOne", "generic"].map((c) => `${p}.${c}`)); // specs/015
    const fractions = { part: ["count", "flipped", "rest", "toRest"], point: ["count", "flipped", "fromEnd", "marks"], same: ["kept", "added", "factor", "offByOne"], fsum: ["count", "denominators", "operation", "offByOne"], fdiff: ["count", "operation", "offByOne"] }; // specs/016
    const fractionCodes = Object.entries(fractions).flatMap(([p, slips]) => ["correct", ...slips, "generic"].map((c) => `${p}.${c}`));
    const percent = { share: ["onePart", "rest", "notShared", "subtracted", "offByOne"], grid: ["rest", "rows", "offByOne"], convert: ["onePart", "rest", "number", "tenths"], percent: ["percentage", "onePart", "rest", "divided", "subtracted", "offByOne"] }; // specs/017
    const percentCodes = Object.entries(percent).flatMap(([p, slips]) => ["correct", ...slips, "generic"].map((c) => `${p}.${c}`));
    const shapes = { around: ["area", "half", "squares", "offByOne"], perimeter: ["area", "half", "threeSides", "offByOne"], squares: ["perimeter", "added", "edge", "row", "offByOne"], area: ["perimeter", "added", "row", "offByOne"], split: ["whole", "cut", "added", "onePart", "perimeter", "offByOne"], outline: ["area", "missed", "offByOne"] }; // specs/018
    const shapeCodes = Object.entries(shapes).flatMap(([p, slips]) => ["correct", ...slips, "generic"].map((c) => `${p}.${c}`));
    const powers = { square: ["doubled", "added", "row", "offByOne"], power: ["multiplied", "added", "swapped", "factor", "offByOne"], root: ["halved", "same", "offByOne"], hypotenuse: ["squares", "added", "subtracted", "offByOne"], leg: ["squares", "subtracted", "added", "offByOne"] }; // specs/019
    const powerCodes = Object.entries(powers).flatMap(([p, slips]) => ["correct", ...slips, "generic"].map((c) => `${p}.${c}`));
    const products = { groups: ["added", "count", "size", "extra", "offByOne"], times: ["added", "row", "offByOne"], quotient: ["multiplied", "subtracted", "divisor", "offByOne"] }; // specs/020
    const productCodes = Object.entries(products).flatMap(([p, slips]) => ["correct", ...slips, "generic"].map((c) => `${p}.${c}`));
    const signed = { negtimes: ["sign", "added", "factor"], negdivide: ["sign", "multiplied", "divisor"] }; // specs/021
    const signedCodes = Object.entries(signed).flatMap(([p, slips]) => ["correct", ...slips, "generic"].map((c) => `${p}.${c}`));
    const placeCodes = ["correct", "digit", "shifted", "tail", "generic"].map((c) => `place.${c}`); // specs/027
    const lengthCodes = ["correct", "same", "wrongWay", "factor", "generic"].map((c) => `length.${c}`); // specs/028
    const timeCodes = ["correct", "same", "wrongWay", "decimal", "generic"].map((c) => `time.${c}`); // specs/029
    const volumeCodes = ["correct", "same", "wrongWay", "factor", "generic"].map((c) => `volume.${c}`); // specs/030
    const massCodes = ["correct", "same", "wrongWay", "factor", "generic"].map((c) => `mass.${c}`); // specs/031
    const cuboidCodes = ["correct", "face", "added", "surface", "generic"].map((c) => `cuboid.${c}`); // specs/034
    const surfaceCodes = ["correct", "half", "volume", "face", "pair", "generic"].map((c) => `surface.${c}`); // specs/035
    const triangleCodes = ["correct", "whole", "sum", "generic"].map((c) => `triangle.${c}`); // specs/036
    const paraCodes = ["correct", "half", "sum", "generic"].map((c) => `para.${c}`); // specs/049
    const trapCodes = ["correct", "whole", "side", "height", "generic"].map((c) => `trap.${c}`); // specs/050
    const substCodes = ["correct", "joined", "added", "product", "generic"].map((c) => `subst.${c}`); // specs/051
    const rateCodes = ["correct", "unit", "times", "added", "generic"].map((c) => `rate.${c}`); // specs/037
    const ratioCodes = ["correct", "other", "part", "half", "generic"].map((c) => `ratio.${c}`); // specs/038
    const discountCodes = ["correct", "cut", "raised", "minus", "generic"].map((c) => `discount.${c}`); // specs/039
    const markupCodes = ["correct", "rise", "lowered", "plus", "generic"].map((c) => `markup.${c}`); // specs/044
    const distanceCodes = ["correct", "added", "speed", "divided", "generic"].map((c) => `distance.${c}`); // specs/052
    const slopeCodes = ["correct", "rise", "run", "sign", "point", "generic"].map((c) => `slope.${c}`); // specs/053
    const interceptCodes = ["correct", "point", "slope", "direction", "onestep", "generic"].map((c) => `intercept.${c}`); // specs/055
    const rangeCodes = ["correct", "largest", "sign", "sum", "ends", "generic"].map((c) => `range.${c}`); // specs/054
    const sequenceCodes = ["correct", "extra", "start", "times", "next", "generic"].map((c) => `sequence.${c}`); // specs/058
    const productFractionCodes = ["correct", "count", "denominators", "parts", "sum", "crossed", "generic"].map((c) => `fprod.${c}`); // specs/059
    const circleAreaCodes = ["correct", "circumference", "once", "diameter", "pi", "three", "point", "near", "generic"].map((c) => `carea.${c}`); // specs/077
    const circleMeasureCodes = ["correct", "other", "multiplied", "three", "subtracted", "point", "near", "generic"].map((c) => `cdiam.${c}`); // specs/078
    const cylinderVolumeCodes = ["correct", "side", "once", "diameter", "base", "pi", "three", "added", "point", "near", "generic"].map((c) => `cyl.${c}`); // specs/079
    const travelTimeCodes = ["correct", "minutes", "rounded", "multiplied", "subtracted", "swapped", "point", "generic"].map((c) => `trip.${c}`); // specs/080
    const travelSpeedCodes = ["correct", "half", "rounded", "minutes", "multiplied", "subtracted", "swapped", "point", "generic"].map((c) => `kmh.${c}`); // specs/081
    const mapScaleCodes = ["correct", "unit", "real", "one", "divided", "multiplied", "added", "point", "generic"].map((c) => `scale.${c}`); // specs/082
    const simpleInterestCodes = ["correct", "year", "total", "compound", "months", "tenths", "rate", "hundred", "point", "generic"].map((c) => `interest.${c}`); // specs/083
    const combinationsCodes = ["correct", "added", "one", "pair", "partly", "twice", "generic"].map((c) => `combo.${c}`); // specs/084
    const powerRuleCodes = ["correct", "multiplied", "divided", "subtracted", "added", "one", "value", "generic"].map((c) => `powrule.${c}`); // specs/085
    const standardFormCodes = ["correct", "added", "place", "times", "power", "zeros", "digits", "decimals", "sign", "generic"].map((c) => `stdform.${c}`); // specs/086
    const likeTermsCodes = ["correct", "constant", "added", "sign", "multiplied", "one", "generic"].map((c) => `liketerms.${c}`); // specs/087
    const expandBracketsCodes = ["correct", "kept", "added", "sign", "before", "collected", "generic"].map((c) => `expand.${c}`); // specs/088
    const factorOutCodes = ["correct", "smaller", "oneSide", "collected", "sign", "generic"].map((c) => `outside.${c}`); // specs/089
    const growthFactorCodes = ["correct", "part", "direction", "percent", "place", "point", "generic"].map((c) => `growth.${c}`); // specs/090
    const repeatedGrowthCodes = ["correct", "years", "simple", "change", "direction", "times", "place", "generic"].map((c) => `regrow.${c}`); // specs/091
    const equationPairCodes = ["correct", "other", "undivided", "wrongway", "ignored", "generic"].map((c) => `pair.${c}`); // specs/092
    const takeAwayCodes = ["correct", "added", "ones", "near", "generic"].map((c) => `away.${c}`); // specs/093
    const twoDigitSumCodes = ["correct", "carry", "joined", "part", "subtracted", "near", "generic"].map((c) => `twosum.${c}`); // specs/094
    const twoDigitDifferenceCodes = ["correct", "added", "ten", "part", "ones", "near", "generic"].map((c) => `twodiff.${c}`); // specs/095
    const twoDigitProductCodes = ["correct", "added", "carry", "joined", "part", "once", "generic"].map((c) => `twoprod.${c}`); // specs/096
    const divisionRemainderCodes = ["correct", "count", "used", "large", "none", "missing", "generic"].map((c) => `rem.${c}`); // specs/097
    const twoDigitQuotientCodes = ["correct", "times", "part", "regroup", "joined", "ten", "near", "generic"].map((c) => `twoquot.${c}`); // specs/098
    const similarTrianglesCodes = ["correct", "added", "factor", "direction", "given", "product", "generic"].map((c) => `similar.${c}`); // specs/099
    const longProductCodes = ["correct", "added", "corners", "place", "part", "zeros", "sum", "generic"].map((c) => `longprod.${c}`); // specs/100
    const expectedCountCodes = ["correct", "other", "part", "half", "times", "toOther", "balls", "generic"].map((c) => `expect.${c}`); // specs/101
    const polygonAnglesCodes = ["correct", "triangles", "sum", "known", "outside", "turn", "all", "count", "even", "generic"].map((c) => `polygon.${c}`); // specs/102
    const speedUnitCodes = ["correct", "way", "metres", "minute", "same", "about", "point", "generic"].map((c) => `speedunit.${c}`); // specs/103
    const lineZeroCodes = ["correct", "sign", "intercept", "undivided", "slope", "minus", "generic"].map((c) => `zero.${c}`); // specs/104
    const areaUnitCodes = ["correct", "length", "way", "same", "factor", "generic"].map((c) => `areaunit.${c}`); // specs/106
    const pyramidVolumeCodes = ["correct", "box", "half", "base", "added", "generic"].map((c) => `pyramid.${c}`); // specs/107
    const circleCodes = ["correct", "radius", "doubled", "area", "three", "added", "point", "near", "generic"].map((c) => `circ.${c}`); // specs/076
    const fitCodes = ["correct", "parts", "multiplied", "numerator", "flipped", "subtracted", "wholes", "remainder", "generic"].map((c) => `wfrac.${c}`); // specs/075
    const shareCodes = ["correct", "count", "multiplied", "same", "subtracted", "added", "flipped", "generic"].map((c) => `fshare.${c}`); // specs/074
    const timesCodes = ["correct", "count", "both", "denominator", "added", "sum", "flipped", "generic"].map((c) => `ftimes.${c}`); // specs/073
    const simplifyCodes = ["correct", "partly", "kept", "factor", "oneSide", "flipped", "different", "subtracted", "generic"].map((c) => `simp.${c}`); // specs/072
    const fractionMixedCodes = ["correct", "improper", "rest", "wholes", "swapped", "parts", "remainder", "count", "generic"].map((c) => `fmix.${c}`); // specs/071
    const mixedFractionCodes = ["correct", "count", "rest", "added", "multiplied", "joined", "wholes", "flipped", "generic"].map((c) => `mixed.${c}`); // specs/070
    const decimalFractionCodes = ["correct", "count", "digits", "whole", "flipped", "place", "generic"].map((c) => `dfrac.${c}`); // specs/066
    const fractionDecimalCodes = ["correct", "digits", "rest", "part", "flipped", "point", "generic"].map((c) => `fdec.${c}`); // specs/065
    const decimalShiftCodes = ["correct", "unchanged", "smaller", "places", "parts", "added", "generic"].map((c) => `decshift.${c}`); // specs/067
    const placeQuotientCodes = ["correct", "unchanged", "greater", "places", "zero", "dropped", "subtracted", "generic"].map((c) => `placequot.${c}`); // specs/068
    const decimalRoundCodes = ["correct", "half", "chained", "wrongWay", "unchanged", "place", "point", "generic"].map((c) => `decround.${c}`); // specs/069
    const decimalQuotientCodes = ["correct", "tenths", "kept", "turned", "multiplied", "subtracted", "point", "generic"].map((c) => `decquot.${c}`); // specs/064
    const decimalProductCodes = ["correct", "tenths", "joined", "added", "parts", "point", "generic"].map((c) => `decprod.${c}`); // specs/063
    const decimalDifferenceCodes = ["correct", "added", "turned", "lined", "exchange", "point", "generic"].map((c) => `decdiff.${c}`); // specs/062
    const decimalSumCodes = ["correct", "wholes", "lined", "carry", "point", "generic"].map((c) => `decsum.${c}`); // specs/061
    const quotientFractionCodes = ["correct", "product", "flipped", "numerators", "kept", "generic"].map((c) => `fquot.${c}`); // specs/060
    const medianCodes = ["correct", "middle", "sum", "unsorted", "mean", "generic"].map((c) => `median.${c}`); // specs/056
    const portionCodes = ["correct", "count", "other", "flipped", "generic"].map((c) => `portion.${c}`); // specs/045
    const chanceCodes = ["correct", "count", "toOther", "other", "flipped", "one", "generic"].map((c) => `chance.${c}`); // specs/057
    const wholeCodes = ["correct", "given", "one", "rest", "percentOf", "generic"].map((c) => `whole.${c}`); // specs/046
    const dropCodes = ["correct", "amount", "left", "newBase", "generic"].map((c) => `drop.${c}`); // specs/047
    const riseCodes = ["correct", "amount", "total", "newBase", "generic"].map((c) => `rise.${c}`); // specs/048
    const sideCodes = ["correct", "oneSide", "notHalved", "half", "given", "generic"].map((c) => `side.${c}`); // specs/040
    const widthCodes = ["correct", "minus", "perimeter", "times", "given", "generic"].map((c) => `width.${c}`); // specs/041
    const heightCodes = ["correct", "base", "oneSide", "minus", "given", "generic"].map((c) => `height.${c}`); // specs/042
    const missingCodes = ["correct", "total", "known", "mean", "pair", "given", "generic"].map((c) => `missing.${c}`); // specs/043
    const meanCodes = ["correct", "sum", "half", "middle", "range", "generic"].map((c) => `mean.${c}`); // specs/033
    const angleCodes = ["correct", "total", "one", "added", "same", "generic"].map((c) => `angle.${c}`); // specs/032
    const roundCodes = ["correct", "half", "chained", "wrongWay", "place", "generic"].map((c) => `round.${c}`); // specs/026
    const commonCodes = ["gcd.multiple", "gcd.notLargest", "gcd.generic", "lcm.product", "lcm.factor", "lcm.notLeast", "lcm.generic", "gcd.correct", "lcm.correct"]; // specs/025
    const orderCodes = ["addtimes.leftToRight", "addtimes.generic", "subtimes.leftToRight", "subtimes.generic", "brackets.ignored", "brackets.generic"]; // specs/024
    const lineqCodes = ["correct", "sign", "addend", "multiplied", "order", "generic"].map((c) => `lineq.${c}`); // specs/023
    const unlikeCodes = ["usum", "udiff"].flatMap((p) => ["correct", "count", "parts", "numerators", "generic"].map((c) => `${p}.${c}`)); // specs/022
    expect([...codes.feedback].sort()).toEqual(
      [...registered, ...equation, ...product, ...twoStep, ...bothSides, ...bond, ...integers, ...fractionCodes, ...percentCodes, ...shapeCodes, ...powerCodes, ...productCodes, ...signedCodes, ...unlikeCodes, ...lineqCodes, ...orderCodes, ...commonCodes, ...roundCodes, ...placeCodes, ...lengthCodes, ...timeCodes, ...volumeCodes, ...massCodes, ...angleCodes, ...meanCodes, ...cuboidCodes, ...surfaceCodes, ...triangleCodes, ...paraCodes, ...trapCodes, ...substCodes, ...rateCodes, ...ratioCodes, ...discountCodes, ...markupCodes, ...distanceCodes, ...slopeCodes, ...interceptCodes, ...rangeCodes, ...sequenceCodes, ...productFractionCodes, ...quotientFractionCodes, ...decimalSumCodes, ...decimalDifferenceCodes, ...circleCodes, ...pyramidVolumeCodes, ...areaUnitCodes, ...lineZeroCodes, ...speedUnitCodes, ...polygonAnglesCodes, ...expectedCountCodes, ...longProductCodes, ...similarTrianglesCodes, ...twoDigitQuotientCodes, ...divisionRemainderCodes, ...twoDigitProductCodes, ...twoDigitDifferenceCodes, ...twoDigitSumCodes, ...takeAwayCodes, ...equationPairCodes, ...repeatedGrowthCodes, ...growthFactorCodes, ...factorOutCodes, ...expandBracketsCodes, ...likeTermsCodes, ...standardFormCodes, ...powerRuleCodes, ...combinationsCodes, ...simpleInterestCodes, ...mapScaleCodes, ...travelSpeedCodes, ...travelTimeCodes, ...cylinderVolumeCodes, ...circleMeasureCodes, ...circleAreaCodes, ...fitCodes, ...shareCodes, ...timesCodes, ...simplifyCodes, ...fractionMixedCodes, ...mixedFractionCodes, ...decimalFractionCodes, ...fractionDecimalCodes, ...decimalShiftCodes, ...placeQuotientCodes, ...decimalRoundCodes, ...decimalQuotientCodes, ...decimalProductCodes, ...medianCodes, ...portionCodes, ...chanceCodes, ...wholeCodes, ...dropCodes, ...riseCodes, ...sideCodes, ...widthCodes, ...heightCodes, ...missingCodes, "addtimes.correct", "subtimes.correct", "brackets.correct", "correct", "eq.correct", "fac.correct", "two.correct", "both.correct", "bond.correct", "invalid.empty", "invalid.notAnInteger", "invalid.notAFraction", "invalid.notADecimal", "invalid.notAMixedNumber", "invalid.zeroDenominator"].sort(),
    );
  });
});
