using System.Globalization;
using System.Text.RegularExpressions;
using MathKX.Domain.Content;

namespace MathKX.Domain.Results;

/// <summary>The capability model's status set. Only the first three are produced by the pilot validator.</summary>
public enum ValidationStatus
{
    Correct,
    Incorrect,
    InvalidResponse,
    PartiallyCorrect,
    ReviewNeeded,
}

public static class ValidationStatusNames
{
    public static string ToWire(this ValidationStatus status) => status switch
    {
        ValidationStatus.Correct => "correct",
        ValidationStatus.Incorrect => "incorrect",
        ValidationStatus.InvalidResponse => "invalid-response",
        ValidationStatus.PartiallyCorrect => "partially-correct",
        ValidationStatus.ReviewNeeded => "review-needed",
        _ => throw new ArgumentOutOfRangeException(nameof(status)),
    };
}

/// <summary>Feedback codes: the registered misconception codes plus the correct and input-guidance codes.</summary>
public static class FeedbackCodes
{
    public const string Correct = "correct";
    public const string OneGroup = "add.oneGroup";
    public const string Concat = "add.concat";
    public const string OffByOne = "add.offByOne";
    public const string Subtracted = "add.subtracted";
    public const string Generic = "add.generic";
    public const string EquationCorrect = "eq.correct";
    public const string EquationAdded = "eq.added";
    public const string EquationTotal = "eq.total";
    public const string EquationAddend = "eq.addend";
    public const string EquationOffByOne = "eq.offByOne";
    public const string EquationGeneric = "eq.generic";
    public const string FactorCorrect = "fac.correct";
    public const string FactorMultiplied = "fac.multiplied";
    public const string FactorTotal = "fac.total";
    public const string FactorSubtracted = "fac.subtracted";
    public const string FactorFactor = "fac.factor";
    public const string FactorOffByOne = "fac.offByOne";
    public const string FactorGeneric = "fac.generic";
    public const string TwoStepCorrect = "two.correct";
    public const string TwoStepNotShared = "two.notShared";
    public const string TwoStepAddedFirst = "two.addedFirst";
    public const string TwoStepDivideFirst = "two.divideFirst";
    public const string TwoStepFactorAsAddend = "two.factorAsAddend";
    public const string TwoStepOffByOne = "two.offByOne";
    public const string TwoStepGeneric = "two.generic";
    public const string BothSidesCorrect = "both.correct";
    public const string BothSidesNotShared = "both.notShared";
    public const string BothSidesIgnoredRight = "both.ignoredRight";
    public const string BothSidesAddedBoxes = "both.addedBoxes";
    public const string BothSidesAddedWeights = "both.addedWeights";
    public const string BothSidesOffByOne = "both.offByOne";
    public const string BothSidesGeneric = "both.generic";
    public const string BondCorrect = "bond.correct";
    public const string BondTotal = "bond.total";
    public const string BondAdded = "bond.added";
    public const string BondPart = "bond.part";
    public const string BondOffByOne = "bond.offByOne";
    public const string BondGeneric = "bond.generic";
    public const string SumCorrect = "sum.correct";
    public const string DifferenceCorrect = "diff.correct";
    public const string InvalidEmpty = "invalid.empty";
    public const string InvalidNotAnInteger = "invalid.notAnInteger";
    public const string InvalidNotAFraction = "invalid.notAFraction";
    public const string InvalidNotADecimal = "invalid.notADecimal";
    public const string InvalidNotAMixedNumber = "invalid.notAMixedNumber";
    public const string InvalidZeroDenominator = "invalid.zeroDenominator";

    /// <summary>The codes <c>integer-answer@1</c> emits for a wrong answer.</summary>
    public static readonly IReadOnlyList<string> Misconceptions = [OneGroup, Concat, OffByOne, Subtracted, Generic];

    /// <summary>The codes <c>equation-answer@1</c> emits for a wrong answer (specs/009).</summary>
    public static readonly IReadOnlyList<string> EquationMisconceptions = [EquationAdded, EquationTotal, EquationAddend, EquationOffByOne, EquationGeneric];

    /// <summary>The codes <c>factor-answer@1</c> emits for a wrong answer (specs/010).</summary>
    public static readonly IReadOnlyList<string> FactorMisconceptions = [FactorMultiplied, FactorTotal, FactorSubtracted, FactorFactor, FactorOffByOne, FactorGeneric];

    /// <summary>The codes <c>two-step-answer@1</c> emits for a wrong answer (specs/011).</summary>
    public static readonly IReadOnlyList<string> TwoStepMisconceptions = [TwoStepNotShared, TwoStepAddedFirst, TwoStepDivideFirst, TwoStepFactorAsAddend, TwoStepOffByOne, TwoStepGeneric];

    /// <summary>The codes <c>both-sides-answer@1</c> emits for a wrong answer (specs/012).</summary>
    public static readonly IReadOnlyList<string> BothSidesMisconceptions = [BothSidesNotShared, BothSidesIgnoredRight, BothSidesAddedBoxes, BothSidesAddedWeights, BothSidesOffByOne, BothSidesGeneric];

    /// <summary>The codes <c>missing-part-answer@1</c> emits for a wrong answer (specs/014).</summary>
    public static readonly IReadOnlyList<string> BondMisconceptions = [BondTotal, BondAdded, BondPart, BondOffByOne, BondGeneric];

    /// <summary>The codes <c>integer-sum-answer@1</c> emits for a wrong answer (specs/015).</summary>
    public static readonly IReadOnlyList<string> SumMisconceptions = ["sum.sign", "sum.direction", "sum.droppedSign", "sum.offByOne", "sum.generic"];

    /// <summary>The codes <c>integer-difference-answer@1</c> emits for a wrong answer (specs/015).</summary>
    public static readonly IReadOnlyList<string> DifferenceMisconceptions = ["diff.sign", "diff.direction", "diff.droppedSign", "diff.offByOne", "diff.generic"];

    /// <summary>The codes <c>fraction-part-answer@1</c> emits for a wrong answer (specs/016).</summary>
    public static readonly IReadOnlyList<string> PartMisconceptions = ["part.count", "part.flipped", "part.rest", "part.toRest", "part.generic"];

    /// <summary>The codes <c>fraction-point-answer@1</c> emits for a wrong answer (specs/016).</summary>
    public static readonly IReadOnlyList<string> PointMisconceptions = ["point.count", "point.flipped", "point.fromEnd", "point.marks", "point.generic"];

    /// <summary>The codes <c>equal-fraction-answer@1</c> emits for a wrong answer (specs/016).</summary>
    public static readonly IReadOnlyList<string> EqualFractionMisconceptions = ["same.kept", "same.added", "same.factor", "same.offByOne", "same.generic"];

    /// <summary>The codes <c>fraction-sum-answer@1</c> emits for a wrong answer (specs/016).</summary>
    public static readonly IReadOnlyList<string> FractionSumMisconceptions = ["fsum.count", "fsum.denominators", "fsum.operation", "fsum.offByOne", "fsum.generic"];

    /// <summary>The codes <c>fraction-difference-answer@1</c> emits for a wrong answer (specs/016).</summary>
    public static readonly IReadOnlyList<string> FractionDifferenceMisconceptions = ["fdiff.count", "fdiff.operation", "fdiff.offByOne", "fdiff.generic"];

    /// <summary>The codes <c>fraction-of-answer@1</c> emits for a wrong answer (specs/017).</summary>
    public static readonly IReadOnlyList<string> ShareMisconceptions = ["share.onePart", "share.rest", "share.notShared", "share.subtracted", "share.offByOne", "share.generic"];

    /// <summary>The codes <c>hundred-grid-answer@1</c> emits for a wrong answer (specs/017).</summary>
    public static readonly IReadOnlyList<string> GridMisconceptions = ["grid.rest", "grid.rows", "grid.offByOne", "grid.generic"];

    /// <summary>The codes <c>fraction-percent-answer@1</c> emits for a wrong answer (specs/017).</summary>
    public static readonly IReadOnlyList<string> ConvertMisconceptions = ["convert.onePart", "convert.rest", "convert.number", "convert.tenths", "convert.generic"];

    /// <summary>The codes <c>percent-of-answer@1</c> emits for a wrong answer (specs/017).</summary>
    public static readonly IReadOnlyList<string> PercentMisconceptions = ["percent.percentage", "percent.onePart", "percent.rest", "percent.divided", "percent.subtracted", "percent.offByOne", "percent.generic"];

    /// <summary>The codes <c>grid-perimeter-answer@1</c> emits for a wrong answer (specs/018).</summary>
    public static readonly IReadOnlyList<string> AroundMisconceptions = ["around.area", "around.half", "around.squares", "around.offByOne", "around.generic"];

    /// <summary>The codes <c>side-perimeter-answer@1</c> emits for a wrong answer (specs/018).</summary>
    public static readonly IReadOnlyList<string> PerimeterMisconceptions = ["perimeter.area", "perimeter.half", "perimeter.threeSides", "perimeter.offByOne", "perimeter.generic"];

    /// <summary>The codes <c>grid-area-answer@1</c> emits for a wrong answer (specs/018).</summary>
    public static readonly IReadOnlyList<string> SquaresMisconceptions = ["squares.perimeter", "squares.added", "squares.edge", "squares.row", "squares.offByOne", "squares.generic"];

    /// <summary>The codes <c>side-area-answer@1</c> emits for a wrong answer (specs/018).</summary>
    public static readonly IReadOnlyList<string> AreaMisconceptions = ["area.perimeter", "area.added", "area.row", "area.offByOne", "area.generic"];

    /// <summary>The codes <c>l-area-answer@1</c> emits for a wrong answer (specs/018).</summary>
    public static readonly IReadOnlyList<string> SplitMisconceptions = ["split.whole", "split.cut", "split.added", "split.onePart", "split.perimeter", "split.offByOne", "split.generic"];

    /// <summary>The codes <c>l-perimeter-answer@1</c> emits for a wrong answer (specs/018).</summary>
    public static readonly IReadOnlyList<string> OutlineMisconceptions = ["outline.area", "outline.missed", "outline.offByOne", "outline.generic"];

    /// <summary>The codes <c>square-number-answer@1</c> emits for a wrong answer (specs/019).</summary>
    public static readonly IReadOnlyList<string> SquareMisconceptions = ["square.doubled", "square.added", "square.row", "square.offByOne", "square.generic"];

    /// <summary>The codes <c>power-answer@1</c> emits for a wrong answer (specs/019).</summary>
    public static readonly IReadOnlyList<string> PowerMisconceptions = ["power.multiplied", "power.added", "power.swapped", "power.factor", "power.offByOne", "power.generic"];

    /// <summary>The codes <c>square-root-answer@1</c> emits for a wrong answer (specs/019).</summary>
    public static readonly IReadOnlyList<string> RootMisconceptions = ["root.halved", "root.same", "root.offByOne", "root.generic"];

    /// <summary>The codes <c>hypotenuse-answer@1</c> emits for a wrong answer (specs/019).</summary>
    public static readonly IReadOnlyList<string> HypotenuseMisconceptions = ["hypotenuse.squares", "hypotenuse.added", "hypotenuse.subtracted", "hypotenuse.offByOne", "hypotenuse.generic"];

    /// <summary>The codes <c>leg-answer@1</c> emits for a wrong answer (specs/019).</summary>
    public static readonly IReadOnlyList<string> LegMisconceptions = ["leg.squares", "leg.subtracted", "leg.added", "leg.offByOne", "leg.generic"];

    /// <summary>The codes <c>groups-of-answer@1</c> emits for a wrong answer (specs/020).</summary>
    public static readonly IReadOnlyList<string> GroupsMisconceptions = ["groups.added", "groups.count", "groups.size", "groups.extra", "groups.offByOne", "groups.generic"];

    /// <summary>The codes <c>times-answer@1</c> emits for a wrong answer (specs/020).</summary>
    public static readonly IReadOnlyList<string> TimesMisconceptions = ["times.added", "times.row", "times.offByOne", "times.generic"];

    /// <summary>The codes <c>quotient-answer@1</c> emits for a wrong answer (specs/020).</summary>
    public static readonly IReadOnlyList<string> QuotientMisconceptions = ["quotient.multiplied", "quotient.subtracted", "quotient.divisor", "quotient.offByOne", "quotient.generic"];

    /// <summary>The codes <c>signed-product-answer@1</c> emits for a wrong answer (specs/021).</summary>
    public static readonly IReadOnlyList<string> SignedProductMisconceptions = ["negtimes.sign", "negtimes.added", "negtimes.factor", "negtimes.generic"];

    /// <summary>The codes <c>signed-quotient-answer@1</c> emits for a wrong answer (specs/021).</summary>
    public static readonly IReadOnlyList<string> SignedQuotientMisconceptions = ["negdivide.sign", "negdivide.multiplied", "negdivide.divisor", "negdivide.generic"];

    /// <summary>The codes <c>signed-equation-answer@1</c> emits for a wrong answer (specs/023).</summary>
    public static readonly IReadOnlyList<string> SignedEquationMisconceptions = ["lineq.sign", "lineq.addend", "lineq.multiplied", "lineq.order", "lineq.generic"];

    /// <summary>specs/024: the order of operations.</summary>
    /// <summary>specs/025: common factors and multiples.</summary>
    /// <summary>specs/026: rounding.</summary>
    /// <summary>specs/031: units of mass.</summary>
    public static readonly IReadOnlyList<string> MassMisconceptions = ["mass.same", "mass.wrongWay", "mass.factor", "mass.generic"];

    /// <summary>specs/034: the volume of a box.</summary>
    public static readonly IReadOnlyList<string> CuboidMisconceptions = ["cuboid.face", "cuboid.added", "cuboid.surface", "cuboid.generic"];

    /// <summary>specs/035: the surface area of a box.</summary>
    public static readonly IReadOnlyList<string> SurfaceMisconceptions = ["surface.half", "surface.volume", "surface.face", "surface.pair", "surface.generic"];

    /// <summary>specs/036: the area of a triangle.</summary>
    public static readonly IReadOnlyList<string> TriangleMisconceptions = ["triangle.whole", "triangle.sum", "triangle.generic"];

    /// <summary>specs/049: the area of a parallelogram.</summary>
    public static readonly IReadOnlyList<string> ParallelogramMisconceptions = ["para.half", "para.sum", "para.generic"];

    /// <summary>specs/077: the area of a circle.</summary>
    public static readonly IReadOnlyList<string> CircleAreaMisconceptions = ["carea.circumference", "carea.once", "carea.diameter", "carea.pi", "carea.three", "carea.point", "carea.near", "carea.generic"];

    /// <summary>specs/078: the diameter or the radius of a circle from its circumference.</summary>
    public static readonly IReadOnlyList<string> CircleMeasureMisconceptions = ["cdiam.other", "cdiam.multiplied", "cdiam.three", "cdiam.subtracted", "cdiam.point", "cdiam.near", "cdiam.generic"];

    /// <summary>specs/079: the volume of a cylinder.</summary>
    public static readonly IReadOnlyList<string> CylinderVolumeMisconceptions = ["cyl.side", "cyl.once", "cyl.diameter", "cyl.base", "cyl.pi", "cyl.three", "cyl.added", "cyl.point", "cyl.near", "cyl.generic"];

    /// <summary>specs/080: the time from a distance and a speed.</summary>
    public static readonly IReadOnlyList<string> TravelTimeMisconceptions = ["trip.minutes", "trip.rounded", "trip.multiplied", "trip.subtracted", "trip.swapped", "trip.point", "trip.generic"];

    /// <summary>specs/081: the speed from a distance and a time.</summary>
    public static readonly IReadOnlyList<string> TravelSpeedMisconceptions = ["kmh.half", "kmh.rounded", "kmh.minutes", "kmh.multiplied", "kmh.subtracted", "kmh.swapped", "kmh.point", "kmh.generic"];

    /// <summary>specs/082: a length from the scale of a map or a drawing.</summary>
    public static readonly IReadOnlyList<string> MapScaleMisconceptions = ["scale.unit", "scale.real", "scale.one", "scale.divided", "scale.multiplied", "scale.added", "scale.point", "scale.generic"];

    /// <summary>specs/083: the interest on an amount.</summary>
    public static readonly IReadOnlyList<string> SimpleInterestMisconceptions = ["interest.year", "interest.total", "interest.compound", "interest.months", "interest.tenths", "interest.rate", "interest.hundred", "interest.point", "interest.generic"];

    /// <summary>specs/084: the number of combinations.</summary>
    public static readonly IReadOnlyList<string> CombinationsMisconceptions = ["combo.added", "combo.one", "combo.pair", "combo.partly", "combo.twice", "combo.generic"];

    /// <summary>specs/085: the exponent when powers are multiplied or divided.</summary>
    public static readonly IReadOnlyList<string> PowerRuleMisconceptions = ["powrule.multiplied", "powrule.divided", "powrule.subtracted", "powrule.added", "powrule.one", "powrule.value", "powrule.generic"];

    /// <summary>specs/086: a number in standard form.</summary>
    public static readonly IReadOnlyList<string> StandardFormMisconceptions = ["stdform.added", "stdform.place", "stdform.times", "stdform.power", "stdform.zeros", "stdform.digits", "stdform.decimals", "stdform.sign", "stdform.generic"];

    /// <summary>specs/087: the number before x when like terms are collected.</summary>
    public static readonly IReadOnlyList<string> LikeTermsMisconceptions = ["liketerms.constant", "liketerms.added", "liketerms.sign", "liketerms.multiplied", "liketerms.one", "liketerms.generic"];

    /// <summary>specs/088: the number without x when brackets are expanded.</summary>
    public static readonly IReadOnlyList<string> ExpandBracketsMisconceptions = ["expand.kept", "expand.added", "expand.sign", "expand.before", "expand.collected", "expand.generic"];

    /// <summary>specs/089: the largest number that can be taken outside brackets.</summary>
    public static readonly IReadOnlyList<string> FactorOutMisconceptions = ["outside.smaller", "outside.oneSide", "outside.collected", "outside.sign", "outside.generic"];

    /// <summary>specs/090: the growth factor of a change in percent.</summary>
    public static readonly IReadOnlyList<string> GrowthFactorMisconceptions = ["growth.part", "growth.direction", "growth.percent", "growth.place", "growth.point", "growth.generic"];

    /// <summary>specs/091: an amount after several years of growth.</summary>
    public static readonly IReadOnlyList<string> RepeatedGrowthMisconceptions = ["regrow.years", "regrow.simple", "regrow.change", "regrow.direction", "regrow.times", "regrow.place", "regrow.generic"];

    /// <summary>specs/092: x in two equations with two unknowns.</summary>
    public static readonly IReadOnlyList<string> EquationPairMisconceptions = ["pair.other", "pair.undivided", "pair.wrongway", "pair.ignored", "pair.generic"];

    /// <summary>specs/093: subtraction within 20.</summary>
    public static readonly IReadOnlyList<string> TakeAwayMisconceptions = ["away.added", "away.ones", "away.near", "away.generic"];

    /// <summary>specs/094: adding two-digit numbers.</summary>
    public static readonly IReadOnlyList<string> TwoDigitSumMisconceptions = ["twosum.carry", "twosum.joined", "twosum.part", "twosum.subtracted", "twosum.near", "twosum.generic"];

    /// <summary>specs/095: subtracting two-digit numbers.</summary>
    public static readonly IReadOnlyList<string> TwoDigitDifferenceMisconceptions = ["twodiff.added", "twodiff.ten", "twodiff.part", "twodiff.ones", "twodiff.near", "twodiff.generic"];

    /// <summary>specs/096: multiplying two-digit numbers.</summary>
    public static readonly IReadOnlyList<string> TwoDigitProductMisconceptions = ["twoprod.added", "twoprod.carry", "twoprod.joined", "twoprod.part", "twoprod.once", "twoprod.generic"];

    /// <summary>specs/097: division with a remainder.</summary>
    public static readonly IReadOnlyList<string> DivisionRemainderMisconceptions = ["rem.count", "rem.used", "rem.large", "rem.none", "rem.missing", "rem.generic"];

    /// <summary>specs/098: dividing larger numbers.</summary>
    public static readonly IReadOnlyList<string> TwoDigitQuotientMisconceptions = ["twoquot.times", "twoquot.part", "twoquot.regroup", "twoquot.joined", "twoquot.ten", "twoquot.near", "twoquot.generic"];

    /// <summary>specs/099: sides of similar triangles.</summary>
    public static readonly IReadOnlyList<string> SimilarTrianglesMisconceptions = ["similar.added", "similar.factor", "similar.direction", "similar.given", "similar.product", "similar.generic"];

    /// <summary>specs/100: multiplying two two-digit numbers.</summary>
    public static readonly IReadOnlyList<string> LongProductMisconceptions = ["longprod.added", "longprod.corners", "longprod.place", "longprod.part", "longprod.zeros", "longprod.sum", "longprod.generic"];

    /// <summary>specs/101: expected numbers.</summary>
    public static readonly IReadOnlyList<string> ExpectedCountMisconceptions = ["expect.other", "expect.part", "expect.half", "expect.times", "expect.toOther", "expect.balls", "expect.generic"];

    /// <summary>specs/102: the angles of a polygon.</summary>
    public static readonly IReadOnlyList<string> PolygonAnglesMisconceptions = ["polygon.triangles", "polygon.sum", "polygon.known", "polygon.outside", "polygon.turn", "polygon.all", "polygon.count", "polygon.even", "polygon.generic"];

    /// <summary>specs/103: a speed in another unit.</summary>
    public static readonly IReadOnlyList<string> SpeedUnitMisconceptions = ["speedunit.way", "speedunit.metres", "speedunit.minute", "speedunit.same", "speedunit.about", "speedunit.point", "speedunit.generic"];

    /// <summary>specs/104: where a line crosses the x-axis.</summary>
    public static readonly IReadOnlyList<string> LineZeroMisconceptions = ["zero.sign", "zero.intercept", "zero.undivided", "zero.slope", "zero.minus", "zero.generic"];

    /// <summary>specs/106: an area in another unit.</summary>
    public static readonly IReadOnlyList<string> AreaUnitMisconceptions = ["areaunit.length", "areaunit.way", "areaunit.same", "areaunit.factor", "areaunit.generic"];

    /// <summary>specs/107: the volume of a pyramid.</summary>
    public static readonly IReadOnlyList<string> PyramidVolumeMisconceptions = ["pyramid.box", "pyramid.half", "pyramid.base", "pyramid.added", "pyramid.generic"];

    /// <summary>specs/076: the circumference of a circle.</summary>
    public static readonly IReadOnlyList<string> CircumferenceMisconceptions = ["circ.radius", "circ.doubled", "circ.area", "circ.three", "circ.added", "circ.point", "circ.near", "circ.generic"];

    /// <summary>specs/050: the area of a trapezoid.</summary>
    public static readonly IReadOnlyList<string> TrapezoidMisconceptions = ["trap.whole", "trap.side", "trap.height", "trap.generic"];

    /// <summary>specs/051: putting a number in an expression.</summary>
    public static readonly IReadOnlyList<string> SubstitutionMisconceptions = ["subst.joined", "subst.added", "subst.product", "subst.generic"];

    /// <summary>specs/037: going through one.</summary>
    public static readonly IReadOnlyList<string> RateMisconceptions = ["rate.unit", "rate.times", "rate.added", "rate.generic"];

    /// <summary>specs/038: sharing in a ratio.</summary>
    public static readonly IReadOnlyList<string> RatioMisconceptions = ["ratio.other", "ratio.part", "ratio.half", "ratio.generic"];

    /// <summary>specs/039: a price cut by a percent.</summary>
    public static readonly IReadOnlyList<string> DiscountMisconceptions = ["discount.cut", "discount.raised", "discount.minus", "discount.generic"];

    /// <summary>specs/044: a price raised by a percent.</summary>
    public static readonly IReadOnlyList<string> MarkupMisconceptions = ["markup.rise", "markup.lowered", "markup.plus", "markup.generic"];

    /// <summary>specs/052: the distance from a speed and a time.</summary>
    public static readonly IReadOnlyList<string> DistanceMisconceptions = ["distance.added", "distance.speed", "distance.divided", "distance.generic"];

    /// <summary>specs/053: the slope of a line through two points.</summary>
    public static readonly IReadOnlyList<string> SlopeMisconceptions = ["slope.rise", "slope.run", "slope.sign", "slope.point", "slope.generic"];

    /// <summary>specs/055: where a line through two points crosses the y axis.</summary>
    public static readonly IReadOnlyList<string> InterceptMisconceptions = ["intercept.point", "intercept.slope", "intercept.direction", "intercept.onestep", "intercept.generic"];

    /// <summary>specs/054: the range of four numbers.</summary>
    public static readonly IReadOnlyList<string> DataRangeMisconceptions = ["range.largest", "range.sign", "range.sum", "range.ends", "range.generic"];

    /// <summary>specs/058: a term of a sequence.</summary>
    public static readonly IReadOnlyList<string> NumberSequenceMisconceptions = ["sequence.extra", "sequence.start", "sequence.times", "sequence.next", "sequence.generic"];

    /// <summary>specs/056: the median of four numbers.</summary>
    public static readonly IReadOnlyList<string> MedianMisconceptions = ["median.middle", "median.sum", "median.unsorted", "median.mean", "median.generic"];

    /// <summary>specs/045: finding the percent.</summary>
    public static readonly IReadOnlyList<string> FindPercentMisconceptions = ["portion.count", "portion.other", "portion.flipped", "portion.generic"];

    /// <summary>specs/057: the probability of one draw.</summary>
    public static readonly IReadOnlyList<string> ProbabilityMisconceptions = ["chance.count", "chance.toOther", "chance.other", "chance.flipped", "chance.one", "chance.generic"];

    /// <summary>specs/059: a fraction times a fraction.</summary>
    public static readonly IReadOnlyList<string> FractionProductMisconceptions = ["fprod.count", "fprod.denominators", "fprod.parts", "fprod.sum", "fprod.crossed", "fprod.generic"];

    /// <summary>specs/060: a fraction divided by a fraction.</summary>
    public static readonly IReadOnlyList<string> FractionQuotientMisconceptions = ["fquot.product", "fquot.flipped", "fquot.numerators", "fquot.kept", "fquot.generic"];

    /// <summary>specs/061: a decimal added to a decimal.</summary>
    public static readonly IReadOnlyList<string> DecimalSumMisconceptions = ["decsum.wholes", "decsum.lined", "decsum.carry", "decsum.point", "decsum.generic"];

    /// <summary>specs/062: a decimal taken from a decimal.</summary>
    public static readonly IReadOnlyList<string> DecimalDifferenceMisconceptions = ["decdiff.added", "decdiff.turned", "decdiff.lined", "decdiff.exchange", "decdiff.point", "decdiff.generic"];

    /// <summary>specs/063: a decimal times a whole number or a decimal.</summary>
    public static readonly IReadOnlyList<string> DecimalProductMisconceptions = ["decprod.tenths", "decprod.joined", "decprod.added", "decprod.parts", "decprod.point", "decprod.generic"];

    /// <summary>specs/064: a decimal divided by a whole number or a decimal.</summary>
    public static readonly IReadOnlyList<string> DecimalQuotientMisconceptions = ["decquot.tenths", "decquot.kept", "decquot.turned", "decquot.multiplied", "decquot.subtracted", "decquot.point", "decquot.generic"];

    /// <summary>specs/065: a fraction as a decimal.</summary>
    public static readonly IReadOnlyList<string> FractionDecimalMisconceptions = ["fdec.digits", "fdec.rest", "fdec.part", "fdec.flipped", "fdec.point", "fdec.generic"];

    /// <summary>specs/066: a decimal as a fraction.</summary>
    public static readonly IReadOnlyList<string> DecimalFractionMisconceptions = ["dfrac.count", "dfrac.digits", "dfrac.whole", "dfrac.flipped", "dfrac.place", "dfrac.generic"];

    /// <summary>specs/067: a decimal times 10 or 100.</summary>
    public static readonly IReadOnlyList<string> DecimalShiftMisconceptions = ["decshift.unchanged", "decshift.smaller", "decshift.places", "decshift.parts", "decshift.added", "decshift.generic"];

    /// <summary>specs/068: a number divided by 10 or 100.</summary>
    public static readonly IReadOnlyList<string> PlaceQuotientMisconceptions = ["placequot.unchanged", "placequot.greater", "placequot.places", "placequot.zero", "placequot.dropped", "placequot.subtracted", "placequot.generic"];

    /// <summary>specs/069: a decimal rounded to the nearest tenth or whole number.</summary>
    public static readonly IReadOnlyList<string> DecimalRoundMisconceptions = ["decround.half", "decround.chained", "decround.wrongWay", "decround.unchanged", "decround.place", "decround.point", "decround.generic"];

    /// <summary>specs/070: a mixed number as one fraction.</summary>
    public static readonly IReadOnlyList<string> MixedFractionMisconceptions = ["mixed.count", "mixed.rest", "mixed.added", "mixed.multiplied", "mixed.joined", "mixed.wholes", "mixed.flipped", "mixed.generic"];

    /// <summary>specs/075: a whole number divided by a fraction.</summary>
    public static readonly IReadOnlyList<string> WholeByFractionMisconceptions = ["wfrac.parts", "wfrac.multiplied", "wfrac.numerator", "wfrac.flipped", "wfrac.subtracted", "wfrac.wholes", "wfrac.remainder", "wfrac.generic"];

    /// <summary>specs/074: a fraction divided by a whole number.</summary>
    public static readonly IReadOnlyList<string> FractionShareMisconceptions = ["fshare.count", "fshare.multiplied", "fshare.same", "fshare.subtracted", "fshare.added", "fshare.flipped", "fshare.generic"];

    /// <summary>specs/073: a whole number times a fraction.</summary>
    public static readonly IReadOnlyList<string> FractionTimesMisconceptions = ["ftimes.count", "ftimes.both", "ftimes.denominator", "ftimes.added", "ftimes.sum", "ftimes.flipped", "ftimes.generic"];

    /// <summary>specs/072: a fraction in lowest terms.</summary>
    public static readonly IReadOnlyList<string> SimplifyFractionMisconceptions = ["simp.partly", "simp.kept", "simp.factor", "simp.oneSide", "simp.flipped", "simp.different", "simp.subtracted", "simp.generic"];

    /// <summary>specs/071: a fraction as a mixed number.</summary>
    public static readonly IReadOnlyList<string> FractionMixedMisconceptions = ["fmix.improper", "fmix.rest", "fmix.wholes", "fmix.swapped", "fmix.parts", "fmix.remainder", "fmix.count", "fmix.generic"];

    /// <summary>specs/046: the whole from a part and its percent.</summary>
    public static readonly IReadOnlyList<string> PercentWholeMisconceptions = ["whole.given", "whole.one", "whole.rest", "whole.percentOf", "whole.generic"];

    /// <summary>specs/047: the percentage a price is cut by.</summary>
    public static readonly IReadOnlyList<string> CutPercentMisconceptions = ["drop.amount", "drop.left", "drop.newBase", "drop.generic"];

    /// <summary>specs/048: the percentage a price is raised by.</summary>
    public static readonly IReadOnlyList<string> RisePercentMisconceptions = ["rise.amount", "rise.total", "rise.newBase", "rise.generic"];

    /// <summary>specs/040: a side from the perimeter.</summary>
    /// <summary>specs/042: the height of a box from its volume.</summary>
    public static readonly IReadOnlyList<string> BoxHeightMisconceptions = ["height.base", "height.oneSide", "height.minus", "height.given", "height.generic"];

    /// <summary>specs/043: the missing number from the mean.</summary>
    public static readonly IReadOnlyList<string> MeanMissingMisconceptions = ["missing.total", "missing.known", "missing.mean", "missing.pair", "missing.given", "missing.generic"];

    /// <summary>specs/041: a side from the area.</summary>
    public static readonly IReadOnlyList<string> AreaSideMisconceptions = ["width.minus", "width.perimeter", "width.times", "width.given", "width.generic"];

    public static readonly IReadOnlyList<string> PerimeterSideMisconceptions = ["side.oneSide", "side.notHalved", "side.half", "side.given", "side.generic"];

    /// <summary>specs/033: the mean.</summary>
    public static readonly IReadOnlyList<string> MeanMisconceptions = ["mean.sum", "mean.half", "mean.middle", "mean.range", "mean.generic"];

    /// <summary>specs/032: angles.</summary>
    public static readonly IReadOnlyList<string> AngleMisconceptions = ["angle.total", "angle.one", "angle.added", "angle.same", "angle.generic"];

    /// <summary>specs/030: units of volume.</summary>
    public static readonly IReadOnlyList<string> VolumeMisconceptions = ["volume.same", "volume.wrongWay", "volume.factor", "volume.generic"];

    /// <summary>specs/029: units of time.</summary>
    public static readonly IReadOnlyList<string> TimeMisconceptions = ["time.same", "time.wrongWay", "time.decimal", "time.generic"];

    /// <summary>specs/028: units of length.</summary>
    public static readonly IReadOnlyList<string> LengthMisconceptions = ["length.same", "length.wrongWay", "length.factor", "length.generic"];

    /// <summary>specs/027: place value.</summary>
    public static readonly IReadOnlyList<string> PlaceMisconceptions = ["place.digit", "place.shifted", "place.tail", "place.generic"];

    public static readonly IReadOnlyList<string> RoundMisconceptions = ["round.half", "round.chained", "round.wrongWay", "round.place", "round.generic"];

    public static readonly IReadOnlyList<string> CommonMisconceptions = ["gcd.multiple", "gcd.notLargest", "gcd.generic", "lcm.product", "lcm.factor", "lcm.notLeast", "lcm.generic"];

    public static readonly IReadOnlyList<string> OrderMisconceptions = ["addtimes.leftToRight", "addtimes.generic", "subtimes.leftToRight", "subtimes.generic", "brackets.ignored", "brackets.generic"];

    /// <summary>The codes <c>unlike-fraction-sum-answer@1</c> can emit for a wrong answer (specs/022 FR-001), in precedence order.</summary>
    public static readonly IReadOnlyList<string> UnlikeSumMisconceptions = ["usum.count", "usum.parts", "usum.numerators", "usum.generic"];

    /// <summary>The codes <c>unlike-fraction-difference-answer@1</c> can emit for a wrong answer (specs/022 FR-001), in precedence order.</summary>
    public static readonly IReadOnlyList<string> UnlikeDifferenceMisconceptions = ["udiff.count", "udiff.parts", "udiff.numerators", "udiff.generic"];
}

/// <summary>
/// What the learner submitted. Reading is input guidance, not a mathematical judgement. A fraction has its numerator as
/// <see cref="Value"/> and its denominator as <see cref="Denominator"/>, which is null when the learner wrote a whole
/// number; a denominator of 0 is no number, so it leaves <see cref="Value"/> null (specs/016 FR-002). A decimal is a
/// <see cref="Number"/> instead, exact and with the decimals the learner wrote, so 1,20 stays 1.20 (specs/061 FR-003). A mixed number
/// has its whole number as <see cref="Wholes"/> before the fraction (specs/071 FR-003).
/// </summary>
public sealed partial record ResponseArtifact(string Kind, string OriginalText, int? Value, int? Denominator = null, decimal? Number = null, int? Wholes = null)
{
    public const string Integer = "integer";
    public const string Fraction = "fraction";
    public const string Decimal = "decimal";
    public const string Mixed = "mixed";

    /// <summary>A hyphen, a minus sign (U+2212), or an en dash may stand before the digits (specs/015 FR-005).</summary>
    [GeneratedRegex("^[-−–]?[0-9]+$")]
    private static partial Regex IntegerPattern();

    /// <summary>A number with a space between its thousands, 450 000, as the app writes them, perhaps with decimals (specs/086 FR-007).</summary>
    [GeneratedRegex("^[-−–]?[0-9]{1,3}(?:[ \\u00a0\\u202f][0-9]{3})+(?:[.,][0-9]+)?$")]
    private static partial Regex GroupedPattern();

    /// <summary>The number without the spaces between its thousands. Other spaces are left, so the text is then no number.</summary>
    private static string Ungrouped(string trimmed) => GroupedPattern().IsMatch(trimmed) ? string.Concat(trimmed.Where(c => !char.IsWhiteSpace(c))) : trimmed;

    /// <summary>A whole number, or two with a slash or a fraction slash (U+2044) between, perhaps with spaces around it.</summary>
    [GeneratedRegex(@"^(?<top>[-−–]?[0-9]+)(?:\s*[/⁄]\s*(?<bottom>[0-9]+))?$")]
    private static partial Regex FractionPattern();

    /// <summary>A number with a point or a comma before its decimals, or a whole number (specs/061 FR-003).</summary>
    [GeneratedRegex(@"^[-−–]?[0-9]{1,12}(?:[.,][0-9]{1,6})?$")]
    private static partial Regex DecimalPattern();

    /// <summary>A whole number, one or more spaces, and a fraction; or either of them alone (specs/071 FR-003).</summary>
    [GeneratedRegex(@"^(?:(?<wholes>[0-9]+)\s+)?(?<top>[0-9]+)\s*[/⁄]\s*(?<bottom>[0-9]+)$|^(?<top>[0-9]+)$")]
    private static partial Regex MixedPattern();

    public static ResponseArtifact ReadInteger(string? text)
    {
        var original = text ?? string.Empty;
        var trimmed = Ungrouped(original.Trim());
        if (trimmed.Length > 0 && IntegerPattern().IsMatch(trimmed) && TryNumber(trimmed, out var value))
        {
            return new ResponseArtifact(Integer, original, value);
        }

        return new ResponseArtifact(Integer, original, null);
    }

    /// <summary>A whole number, perhaps with a percent sign after it (specs/017 FR-003).</summary>
    public static ResponseArtifact ReadPercent(string? text)
    {
        var original = text ?? string.Empty;
        var trimmed = original.TrimEnd();
        return ReadInteger(trimmed.EndsWith('%') ? trimmed[..^1] : trimmed) with { OriginalText = original };
    }

    /// <summary>
    /// A whole number, perhaps with one of <paramref name="units"/> after it, with or without a space (specs/018 FR-003).
    /// Another unit is not read, so it gets input guidance.
    /// </summary>
    public static ResponseArtifact ReadMeasure(string? text, IReadOnlyList<string> units)
    {
        var original = text ?? string.Empty;
        var trimmed = original.Trim();
        var unit = units.FirstOrDefault(u => trimmed.EndsWith(u, StringComparison.Ordinal));
        return ReadInteger(unit is null ? trimmed : trimmed[..^unit.Length]) with { OriginalText = original };
    }

    public static ResponseArtifact ReadFraction(string? text)
    {
        var original = text ?? string.Empty;
        var match = FractionPattern().Match(original.Trim());
        if (!match.Success || !TryNumber(match.Groups["top"].Value, out var top))
        {
            return new ResponseArtifact(Fraction, original, null);
        }

        if (!match.Groups["bottom"].Success)
        {
            return new ResponseArtifact(Fraction, original, top);
        }

        return TryNumber(match.Groups["bottom"].Value, out var bottom)
            ? new ResponseArtifact(Fraction, original, bottom == 0 ? null : top, bottom)
            : new ResponseArtifact(Fraction, original, null);
    }

    /// <summary>
    /// A decimal, or a whole number, with at most twelve digits before the decimal mark and six after it. Either mark is
    /// read, whatever the language (specs/061 FR-003). It may end in one of <paramref name="units"/> (specs/077).
    /// </summary>
    public static ResponseArtifact ReadDecimal(string? text, IReadOnlyList<string>? units = null)
    {
        var original = text ?? string.Empty;
        var trimmed = original.Trim();
        if (units?.FirstOrDefault(u => trimmed.EndsWith(u, StringComparison.Ordinal)) is string unit)
        {
            trimmed = trimmed[..^unit.Length].TrimEnd();
        }

        trimmed = Ungrouped(trimmed);
        var number = DecimalPattern().IsMatch(trimmed)
            ? decimal.Parse(trimmed.Replace('−', '-').Replace('–', '-').Replace(',', '.'), NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture)
            : (decimal?)null;
        return new ResponseArtifact(Decimal, original, null, Number: number);
    }

    /// <summary>
    /// A mixed number, <c>2 3/4</c>: <see cref="Wholes"/>, <see cref="Value"/>, and <see cref="Denominator"/>. A fraction or a whole
    /// number alone is read too, without <see cref="Wholes"/>, so that half an answer can be told what it lacks (specs/071 FR-003).
    /// </summary>
    public static ResponseArtifact ReadMixed(string? text)
    {
        var original = text ?? string.Empty;
        var unread = new ResponseArtifact(Mixed, original, null);
        var match = MixedPattern().Match(original.Trim());
        if (!match.Success || !TryNumber(match.Groups["top"].Value, out var top))
        {
            return unread;
        }

        int? wholes = null;
        if (match.Groups["wholes"].Success)
        {
            if (!TryNumber(match.Groups["wholes"].Value, out var before))
            {
                return unread;
            }

            wholes = before;
        }

        if (!match.Groups["bottom"].Success)
        {
            return unread with { Value = top };
        }

        return TryNumber(match.Groups["bottom"].Value, out var bottom)
            ? unread with { Value = bottom == 0 ? null : top, Denominator = bottom, Wholes = wholes }
            : unread;
    }

    private static bool TryNumber(string digits, out int value) =>
        int.TryParse(digits.Replace('−', '-').Replace('–', '-'), NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out value);

    /// <summary>Whether the text is a number only because a minus sign or an en dash is accepted, which it was not before specs/015.</summary>
    public bool IsReadByItsSign => Value is not null && OriginalText.Trim()[0] is '−' or '–';

    /// <summary>Whether the text is a number only because spaces between the thousands are accepted, which they were not before specs/086.</summary>
    public bool IsReadByItsSpaces => Kind is Integer or Decimal && (Value ?? Number) is not null && SpacedThousand().IsMatch(OriginalText);

    [GeneratedRegex("[0-9][ \\u00a0\\u202f][0-9]{3}")]
    private static partial Regex SpacedThousand();

    public bool IsEmpty => OriginalText.Trim().Length == 0;
}

/// <summary>Typed result: status, code, the values the feedback text needs, and the validator identity. Never prose.</summary>
public sealed record ValidationResult(
    ValidationStatus Status,
    string Code,
    IReadOnlyDictionary<string, object> Values,
    NamedVersion Validator);
