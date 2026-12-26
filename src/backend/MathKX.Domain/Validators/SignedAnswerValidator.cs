using MathKX.Domain.Content;
using MathKX.Domain.Explanations;
using MathKX.Domain.Instances;
using MathKX.Domain.Results;

namespace MathKX.Domain.Validators;

/// <summary>
/// The validators for products and quotients with negative numbers (specs/021 FR-001), <c>signed-product-answer@1</c> and
/// <c>signed-quotient-answer@1</c>, for equations with negative numbers (specs/023 FR-001), <c>signed-equation-answer@1</c>, and for
/// the order of operations (specs/024 FR-001), <c>plus-times-answer@1</c>, <c>minus-times-answer@1</c>, and <c>brackets-times-answer@1</c>. Every answer is a whole number, perhaps negative, and a wrong one gets exactly one code,
/// the first slip that gives the same number.
/// </summary>
public sealed class SignedAnswerValidator : IAnswerValidator
{
    private readonly string _codes;
    private readonly Func<Instance, int?> _answer;
    private readonly Func<Instance, long, int, string> _slip;
    private readonly IReadOnlyList<string> _units;

    private SignedAnswerValidator(string form, string codes, Func<Instance, int?> answer, Func<Instance, long, int, string> slip, IReadOnlyList<string>? units = null)
    {
        _units = units ?? [];
        Identity = new NamedVersion($"{form}-answer", 1);
        Form = form;
        _codes = codes;
        _answer = answer;
        _slip = slip;
    }

    public NamedVersion Identity { get; }

    public string Form { get; }

    /// <summary><c>a · b</c>: the sign turned, the factors added, or one factor too many or too few.</summary>
    public static SignedAnswerValidator Product() => new(QuestionForms.SignedProduct, "negtimes", q => SignedArithmetic.ProductSupports(q.A, q.B) ? q.A * q.B : null, (q, v, x) =>
        v == -x ? "sign"
        : v == (long)q.A + q.B ? "added"
        : Math.Abs(v - x) == Math.Abs(q.A) || Math.Abs(v - x) == Math.Abs(q.B) ? "factor"
        : "generic");

    /// <summary><c>a : b</c>: the sign turned, the numbers multiplied, or the divisor itself.</summary>
    public static SignedAnswerValidator Quotient() => new(QuestionForms.SignedQuotient, "negdivide", q => SignedArithmetic.QuotientSupports(q.A, q.B) ? q.A / q.B : null, (q, v, x) =>
        v == -x ? "sign"
        : v == (long)q.A * q.B ? "multiplied"
        : v == q.B ? "divisor"
        : "generic");

    /// <summary>
    /// <c>ax + c = b</c>: the sign turned, <c>c</c> undone the wrong way, multiplied instead of divided, or divided before
    /// <c>c</c> was undone.
    /// </summary>
    public static SignedAnswerValidator Equation() => new(QuestionForms.SignedEquation, "lineq", q => q.C is int c && SignedEquation.Supports(q.A, c, q.B) ? SignedEquation.Solve(q.A, c, q.B) : null, (q, v, x) =>
    {
        var c = q.C!.Value;
        static long? Divided(long n, int a) => n % a == 0 ? n / a : null;
        return v == -x ? "sign"
            : Divided((long)q.B + c, q.A) == v ? "addend"
            : ((long)q.B - c) * q.A == v ? "multiplied"
            : Divided(q.B, q.A) is long first && first - c == v ? "order"
            : "generic";
    });

    /// <summary>
    /// The order of operations (specs/024): <c>plus-times-answer@1</c>, <c>minus-times-answer@1</c>, and
    /// <c>brackets-times-answer@1</c>. A wrong answer is worked left to right, or with the brackets left out.
    /// </summary>
    /// <summary>
    /// Common factors and multiples (specs/025): <c>common-factor-answer@1</c> and <c>common-multiple-answer@1</c>. A wrong
    /// answer is the other one of the two, the product, or a common factor or multiple that is not the one asked for.
    /// </summary>
    public static SignedAnswerValidator Common(string form) => new(form, CommonFactors.Codes(form), q => CommonFactors.Supports(form, q.A, q.B) ? CommonFactors.Answer(form, q.A, q.B) : null, (q, v, _) =>
        CommonFactors.Slip(form, q.A, q.B, v));

    /// <summary>
    /// Rounding (specs/026): <c>round-answer@1</c>. A wrong answer rounds down from halfway, rounds in two steps, goes to
    /// the other neighbour, or rounds to the other place.
    /// </summary>
    public static SignedAnswerValidator Round() => new(QuestionForms.Round, "round", q => Rounding.Supports(q.A, q.B) ? Rounding.Round(q.A, q.B) : null, (q, v, _) =>
        Rounding.Slip(q.A, q.B, v));

    /// <summary>
    /// Place value (specs/027): <c>place-value-answer@1</c>. A wrong answer is the digit alone, the digit in the place
    /// next to it, or the number from that place on.
    /// </summary>
    /// <summary>
    /// Units of length (specs/028): <c>length-unit-answer@1</c>. A wrong answer is the number unchanged, the other way
    /// round, or the right way with another factor.
    /// </summary>
    public static SignedAnswerValidator LengthUnit() => new(QuestionForms.LengthUnit, "length", q => q.C is int c && LengthUnits.Supports(q.A, q.B, c) ? LengthUnits.Answer(q.A, q.B, c) : null, (q, v, _) =>
        LengthUnits.Slip(q.A, q.B, q.C!.Value, v));

    /// <summary>
    /// Units of time (specs/029): <c>time-unit-answer@1</c>. A wrong answer is the number unchanged, the other way round,
    /// or the right way with 100 or 10.
    /// </summary>
    public static SignedAnswerValidator TimeUnit() => new(QuestionForms.TimeUnit, "time", q => q.C is int c && TimeUnits.Supports(q.A, q.B, c) ? TimeUnits.Answer(q.A, q.B, c) : null, (q, v, _) =>
        TimeUnits.Slip(q.A, q.B, q.C!.Value, v));

    /// <summary>Units of volume (specs/030): <c>volume-unit-answer@1</c>, judged as lengths are.</summary>
    public static SignedAnswerValidator VolumeUnit() => new(QuestionForms.VolumeUnit, "volume", q => q.C is int c && VolumeUnits.Supports(q.A, q.B, c) ? VolumeUnits.Answer(q.A, q.B, c) : null, (q, v, _) =>
        VolumeUnits.Slip(q.A, q.B, q.C!.Value, v));

    /// <summary>Units of mass (specs/031): <c>mass-unit-answer@1</c>, judged as lengths are.</summary>
    public static SignedAnswerValidator MassUnit() => new(QuestionForms.MassUnit, "mass", q => q.C is int c && MassUnits.Supports(q.A, q.B, c) ? MassUnits.Answer(q.A, q.B, c) : null, (q, v, _) =>
        MassUnits.Slip(q.A, q.B, q.C!.Value, v));

    /// <summary>
    /// Angles (specs/032): <c>missing-angle-answer@1</c>. A wrong answer takes the angles from the wrong total, takes away
    /// only one of them, adds them, or is one of them.
    /// </summary>
    public static SignedAnswerValidator MissingAngle() => new(QuestionForms.MissingAngle, "angle", q => q.C is int c && Angles.Supports(q.A, q.B, c) ? Angles.Answer(q.A, q.B, c) : null, (q, v, _) =>
        Angles.Slip(q.A, q.B, q.C!.Value, v));

    /// <summary>The mean (specs/033): <c>mean-answer@1</c>, with the codes <c>mean.sum</c>, <c>mean.half</c>, <c>mean.middle</c>, <c>mean.range</c>, and <c>mean.generic</c>.</summary>
    public static SignedAnswerValidator Mean() => new(QuestionForms.Mean, "mean", q => q.C is int c && Explanations.Mean.Supports(q.A, q.B, c) ? Explanations.Mean.Answer(q.A, q.B, c) : null, (q, v, _) =>
        Explanations.Mean.Slip(q.A, q.B, q.C!.Value, v));

    /// <summary>The volume of a box (specs/034): <c>cuboid-volume-answer@1</c>, with the codes <c>cuboid.face</c>, <c>cuboid.added</c>, <c>cuboid.surface</c>, and <c>cuboid.generic</c>.</summary>
    /// <summary>The surface area of a box (specs/035): <c>cuboid-surface-answer@1</c>, with the codes <c>surface.half</c>, <c>surface.volume</c>, <c>surface.face</c>, <c>surface.pair</c>, and <c>surface.generic</c>.</summary>
    /// <summary>The area of a triangle (specs/036): <c>triangle-area-answer@1</c>, with the codes <c>triangle.whole</c>, <c>triangle.sum</c>, and <c>triangle.generic</c>.</summary>
    public static SignedAnswerValidator TriangleArea() => new(QuestionForms.TriangleArea, "triangle", q => Explanations.TriangleArea.Supports(q.A, q.B) ? Explanations.TriangleArea.Answer(q.A, q.B) : null, (q, v, _) =>
        Explanations.TriangleArea.Slip(q.A, q.B, v), ShapeAnswerValidator.SquareCentimetres);

    /// <summary>The area of a parallelogram (specs/049): <c>parallelogram-area-answer@1</c>, with the codes <c>para.half</c>, <c>para.sum</c>, and <c>para.generic</c>.</summary>
    public static SignedAnswerValidator ParallelogramArea() => new(QuestionForms.ParallelogramArea, "para", q => Explanations.ParallelogramArea.Supports(q.A, q.B) ? Explanations.ParallelogramArea.Answer(q.A, q.B) : null, (q, v, _) =>
        Explanations.ParallelogramArea.Slip(q.A, q.B, v), ShapeAnswerValidator.SquareCentimetres);

    /// <summary>The number of combinations (specs/084): <c>combinations-answer@1</c>, with the codes <c>combo.added</c>, <c>combo.one</c>, <c>combo.pair</c>, <c>combo.partly</c>, <c>combo.twice</c>, and <c>combo.generic</c>.</summary>
    public static SignedAnswerValidator Combinations() => new(QuestionForms.Combinations, "combo", q => q.C is int c && Explanations.Combinations.Supports(q.A, q.B, c) ? Explanations.Combinations.Ways(q.A, q.B, c) : null, (q, v, _) =>
        Explanations.Combinations.Slip(q.A, q.B, q.C!.Value, v));

    /// <summary>The exponent when powers are multiplied or divided (specs/085): <c>power-rule-answer@1</c>, with the codes <c>powrule.multiplied</c>, <c>powrule.divided</c>, <c>powrule.subtracted</c>, <c>powrule.added</c>, <c>powrule.one</c>, <c>powrule.value</c>, and <c>powrule.generic</c>.</summary>
    public static SignedAnswerValidator PowerRule() => new(QuestionForms.PowerRule, "powrule", q => q.C is int c && Explanations.PowerRule.Supports(q.A, q.B, c) ? Explanations.PowerRule.Exponent(q.B, c) : null, (q, v, _) =>
        Explanations.PowerRule.Slip(q.A, q.B, q.C!.Value, v));

    /// <summary>A number in standard form (specs/086): <c>standard-form-answer@1</c>, with the codes <c>stdform.added</c>, <c>stdform.place</c>, <c>stdform.times</c>, <c>stdform.power</c>, <c>stdform.zeros</c>, <c>stdform.digits</c>, <c>stdform.decimals</c>, <c>stdform.sign</c>, and <c>stdform.generic</c>.</summary>
    public static SignedAnswerValidator StandardForm() => new(QuestionForms.StandardForm, "stdform", q => q.C is int c && Explanations.StandardForm.Supports(q.A, q.B, c) ? Explanations.StandardForm.Answer(q.A, q.B, c) : null, (q, v, _) =>
        Explanations.StandardForm.Slip(q.A, q.B, q.C!.Value, v));

    /// <summary>The number before x when like terms are collected (specs/087): <c>like-terms-answer@1</c>, with the codes <c>liketerms.constant</c>, <c>liketerms.added</c>, <c>liketerms.sign</c>, <c>liketerms.multiplied</c>, <c>liketerms.one</c>, and <c>liketerms.generic</c>.</summary>
    public static SignedAnswerValidator LikeTerms() => new(QuestionForms.LikeTerms, "liketerms", q => q.C is int c && Explanations.LikeTerms.Supports(q.A, q.B, c) ? Explanations.LikeTerms.Answer(q.A, c) : null, (q, v, _) =>
        Explanations.LikeTerms.Slip(q.A, q.B, q.C!.Value, v));

    /// <summary>The number without x when brackets are expanded (specs/088): <c>expand-brackets-answer@1</c>, with the codes <c>expand.kept</c>, <c>expand.added</c>, <c>expand.sign</c>, <c>expand.before</c>, <c>expand.collected</c>, and <c>expand.generic</c>.</summary>
    public static SignedAnswerValidator ExpandBrackets() => new(QuestionForms.ExpandBrackets, "expand", q => q.C is int c && Explanations.ExpandBrackets.Supports(q.A, q.B, c) ? Explanations.ExpandBrackets.Answer(q.A, c) : null, (q, v, _) =>
        Explanations.ExpandBrackets.Slip(q.A, q.B, q.C!.Value, v));

    /// <summary>The largest number that can be taken outside brackets (specs/089): <c>factor-out-answer@1</c>, with the codes <c>outside.smaller</c>, <c>outside.oneSide</c>, <c>outside.collected</c>, <c>outside.sign</c>, and <c>outside.generic</c>.</summary>
    public static SignedAnswerValidator FactorOut() => new(QuestionForms.FactorOut, "outside", q => Explanations.FactorOut.Supports(q.A, q.B) ? Explanations.FactorOut.Answer(q.A, q.B) : null, (q, v, _) =>
        Explanations.FactorOut.Slip(q.A, q.B, v));

    /// <summary>X in two equations with two unknowns (specs/092): <c>equation-pair-answer@1</c>, with the codes <c>pair.other</c>, <c>pair.undivided</c>, <c>pair.wrongway</c>, <c>pair.ignored</c>, and <c>pair.generic</c>.</summary>
    public static SignedAnswerValidator EquationPair() => new(QuestionForms.EquationPair, "pair", q => q.C is int c && q.D is int d && Explanations.EquationPair.Supports(q.A, q.B, c, d) ? Explanations.EquationPair.Answer(q.A, q.B, c, d) : null, (q, v, _) =>
        Explanations.EquationPair.Slip(q.A, q.B, q.C!.Value, q.D!.Value, v));

    /// <summary>Subtraction within 20 (specs/093): <c>take-away-answer@1</c>, with the codes <c>away.added</c>, <c>away.ones</c>, <c>away.near</c>, and <c>away.generic</c>.</summary>
    public static SignedAnswerValidator TakeAway() => new(QuestionForms.TakeAway, "away", q => Explanations.TakeAway.Supports(q.A, q.B) ? Explanations.TakeAway.Answer(q.A, q.B) : null, (q, v, _) => Explanations.TakeAway.Slip(q.A, q.B, v));

    /// <summary>Adding two-digit numbers (specs/094): <c>two-digit-sum-answer@1</c>, with the codes <c>twosum.carry</c>, <c>twosum.joined</c>, <c>twosum.part</c>, <c>twosum.subtracted</c>, <c>twosum.near</c>, and <c>twosum.generic</c>.</summary>
    public static SignedAnswerValidator TwoDigitSum() => new(QuestionForms.TwoDigitSum, "twosum", q => Explanations.TwoDigitSum.Supports(q.A, q.B) ? Explanations.TwoDigitSum.Answer(q.A, q.B) : null, (q, v, _) => Explanations.TwoDigitSum.Slip(q.A, q.B, v));

    /// <summary>Subtracting two-digit numbers (specs/095): <c>two-digit-difference-answer@1</c>, with the codes <c>twodiff.added</c>, <c>twodiff.ten</c>, <c>twodiff.part</c>, <c>twodiff.ones</c>, <c>twodiff.near</c>, and <c>twodiff.generic</c>.</summary>
    public static SignedAnswerValidator TwoDigitDifference() => new(QuestionForms.TwoDigitDifference, "twodiff", q => Explanations.TwoDigitDifference.Supports(q.A, q.B) ? Explanations.TwoDigitDifference.Answer(q.A, q.B) : null, (q, v, _) => Explanations.TwoDigitDifference.Slip(q.A, q.B, v));

    /// <summary>Multiplying two-digit numbers (specs/096): <c>two-digit-product-answer@1</c>, with the codes <c>twoprod.added</c>, <c>twoprod.carry</c>, <c>twoprod.joined</c>, <c>twoprod.part</c>, <c>twoprod.once</c>, and <c>twoprod.generic</c>.</summary>
    public static SignedAnswerValidator TwoDigitProduct() => new(QuestionForms.TwoDigitProduct, "twoprod", q => Explanations.TwoDigitProduct.Supports(q.A, q.B) ? Explanations.TwoDigitProduct.Answer(q.A, q.B) : null, (q, v, _) => Explanations.TwoDigitProduct.Slip(q.A, q.B, v));

    /// <summary>Division with a remainder (specs/097): <c>division-remainder-answer@1</c>, with the codes <c>rem.count</c>, <c>rem.used</c>, <c>rem.large</c>, <c>rem.none</c>, <c>rem.missing</c>, and <c>rem.generic</c>.</summary>
    public static SignedAnswerValidator DivisionRemainder() => new(QuestionForms.DivisionRemainder, "rem", q => Explanations.DivisionRemainder.Supports(q.A, q.B) ? Explanations.DivisionRemainder.Answer(q.A, q.B) : null, (q, v, _) => Explanations.DivisionRemainder.Slip(q.A, q.B, v));

    /// <summary>Dividing larger numbers (specs/098): <c>two-digit-quotient-answer@1</c>, with the codes <c>twoquot.times</c>, <c>twoquot.part</c>, <c>twoquot.regroup</c>, <c>twoquot.joined</c>, <c>twoquot.ten</c>, <c>twoquot.near</c>, and <c>twoquot.generic</c>.</summary>
    public static SignedAnswerValidator TwoDigitQuotient() => new(QuestionForms.TwoDigitQuotient, "twoquot", q => Explanations.TwoDigitQuotient.Supports(q.A, q.B) ? Explanations.TwoDigitQuotient.Answer(q.A, q.B) : null, (q, v, _) => Explanations.TwoDigitQuotient.Slip(q.A, q.B, v));

    /// <summary>Sides of similar triangles (specs/099): <c>similar-triangles-answer@1</c>, with the codes <c>similar.added</c>, <c>similar.factor</c>, <c>similar.direction</c>, <c>similar.given</c>, <c>similar.product</c>, and <c>similar.generic</c>.</summary>
    public static SignedAnswerValidator SimilarTriangles() => new(QuestionForms.SimilarTriangles, "similar", q => Explanations.SimilarTriangles.Answer(q.A, q.B, q.C ?? 0), (q, v, _) => Explanations.SimilarTriangles.Slip(q.A, q.B, q.C ?? 0, v), ShapeAnswerValidator.Centimetres);

    /// <summary>Multiplying two two-digit numbers (specs/100): <c>long-product-answer@1</c>, with the codes <c>longprod.added</c>, <c>longprod.corners</c>, <c>longprod.place</c>, <c>longprod.part</c>, <c>longprod.zeros</c>, <c>longprod.sum</c>, and <c>longprod.generic</c>.</summary>
    public static SignedAnswerValidator LongProduct() => new(QuestionForms.LongProduct, "longprod", q => Explanations.LongProduct.Supports(q.A, q.B) ? q.A * q.B : null, (q, v, _) => Explanations.LongProduct.Slip(q.A, q.B, v));

    /// <summary>Expected numbers (specs/101): <c>expected-count-answer@1</c>, with the codes <c>expect.other</c>, <c>expect.part</c>, <c>expect.half</c>, <c>expect.times</c>, <c>expect.toOther</c>, <c>expect.balls</c>, and <c>expect.generic</c>.</summary>
    public static SignedAnswerValidator ExpectedCount() => new(QuestionForms.ExpectedCount, "expect", q => Explanations.ExpectedCount.Supports(q.A, q.B, q.C ?? 0) ? Explanations.ExpectedCount.Answer(q.A, q.B, q.C ?? 0) : null, (q, v, _) => Explanations.ExpectedCount.Slip(q.A, q.B, q.C ?? 0, v));

    /// <summary>The angles of a polygon (specs/102): <c>polygon-angles-answer@1</c>, with the codes <c>polygon.triangles</c>, <c>polygon.sum</c>, <c>polygon.known</c>, <c>polygon.outside</c>, <c>polygon.turn</c>, <c>polygon.all</c>, <c>polygon.count</c>, <c>polygon.even</c>, and <c>polygon.generic</c>.</summary>
    public static SignedAnswerValidator PolygonAngles() => new(QuestionForms.PolygonAngles, "polygon", q => Explanations.PolygonAngles.Supports(q.A, q.B) ? Explanations.PolygonAngles.Answer(q.A, q.B) : null, (q, v, _) => Explanations.PolygonAngles.Slip(q.A, q.B, v), ["°", "grader", "degrees"]);

    /// <summary>Where a line crosses the x-axis (specs/104): <c>line-zero-answer@1</c>, with the codes <c>zero.sign</c>, <c>zero.intercept</c>, <c>zero.undivided</c>, <c>zero.slope</c>, <c>zero.minus</c>, and <c>zero.generic</c>.</summary>
    public static SignedAnswerValidator LineZero() => new(QuestionForms.LineZero, "zero", q => Explanations.LineZero.Supports(q.A, q.B) ? Explanations.LineZero.Answer(q.A, q.B) : null, (q, v, _) => Explanations.LineZero.Slip(q.A, q.B, v));

    /// <summary>An area in another unit (specs/106): <c>area-unit-answer@1</c>, with the codes <c>areaunit.length</c>, <c>areaunit.way</c>, <c>areaunit.same</c>, <c>areaunit.factor</c>, and <c>areaunit.generic</c>.</summary>
    public static SignedAnswerValidator AreaUnit() => new(QuestionForms.AreaUnit, "areaunit", q => AreaUnits.Supports(q.A, q.B, q.C ?? 0) ? AreaUnits.Answer(q.A, q.B, q.C ?? 0) : null, (q, v, _) => AreaUnits.Slip(q.A, q.B, q.C ?? 0, v));

    /// <summary>The volume of a pyramid (specs/107): <c>pyramid-volume-answer@1</c>, with the codes <c>pyramid.box</c>, <c>pyramid.half</c>, <c>pyramid.base</c>, <c>pyramid.added</c>, and <c>pyramid.generic</c>.</summary>
    public static SignedAnswerValidator PyramidVolume() => new(QuestionForms.PyramidVolume, "pyramid", q => Pyramid.Supports(q.A, q.B, q.C ?? 0) ? Pyramid.Answer(q.A, q.B, q.C ?? 0) : null, (q, v, _) => Pyramid.Slip(q.A, q.B, q.C ?? 0, v), ShapeAnswerValidator.CubicCentimetres);

    /// <summary>The area of a trapezoid (specs/050): <c>trapezoid-area-answer@1</c>, with the codes <c>trap.whole</c>, <c>trap.side</c>, <c>trap.height</c>, and <c>trap.generic</c>.</summary>
    public static SignedAnswerValidator TrapezoidArea() => new(QuestionForms.TrapezoidArea, "trap", q => q.C is int c && Explanations.TrapezoidArea.Supports(q.A, q.B, c) ? Explanations.TrapezoidArea.Answer(q.A, q.B, c) : null, (q, v, _) =>
        Explanations.TrapezoidArea.Slip(q.A, q.B, q.C ?? 0, v), ShapeAnswerValidator.SquareCentimetres);

    /// <summary>Putting a number in an expression (specs/051): <c>substitution-answer@1</c>, with the codes <c>subst.joined</c>, <c>subst.added</c>, <c>subst.product</c>, and <c>subst.generic</c>.</summary>
    public static SignedAnswerValidator Substitution() => new(QuestionForms.Substitution, "subst", q => q.C is int c && Explanations.Substitution.Supports(q.A, q.B, c) ? Explanations.Substitution.Answer(q.A, q.B, c) : null, (q, v, _) =>
        Explanations.Substitution.Slip(q.A, q.B, q.C ?? 0, v));

    /// <summary>The ways to write kroner after a price (specs/037), longest first.</summary>
    public static readonly IReadOnlyList<string> Kroner = ["kroner", "kr.", "kr"];

    /// <summary>Going through one (specs/037): <c>unit-rate-answer@1</c>, with the codes <c>rate.unit</c>, <c>rate.times</c>, <c>rate.added</c>, and <c>rate.generic</c>.</summary>
    public static SignedAnswerValidator UnitRate() => new(QuestionForms.UnitRate, "rate", q => q.C is int c && Explanations.UnitRate.Supports(q.A, q.B, c) ? Explanations.UnitRate.Answer(q.A, q.B, c) : null, (q, v, _) =>
        Explanations.UnitRate.Slip(q.A, q.B, q.C!.Value, v), Kroner);

    /// <summary>Sharing in a ratio (specs/038): <c>ratio-share-answer@1</c>, with the codes <c>ratio.other</c>, <c>ratio.part</c>, <c>ratio.half</c>, and <c>ratio.generic</c>.</summary>
    public static SignedAnswerValidator RatioShare() => new(QuestionForms.RatioShare, "ratio", q => q.C is int c && Explanations.RatioShare.Supports(q.A, q.B, c) ? Explanations.RatioShare.Answer(q.A, q.B, c) : null, (q, v, _) =>
        Explanations.RatioShare.Slip(q.A, q.B, q.C!.Value, v), Kroner);

    /// <summary>A price cut by a percent (specs/039): <c>discount-answer@1</c>, with the codes <c>discount.cut</c>, <c>discount.raised</c>, <c>discount.minus</c>, and <c>discount.generic</c>.</summary>
    public static SignedAnswerValidator Discount() => new(QuestionForms.Discount, "discount", q => Explanations.Discount.Supports(q.A, q.B) ? Explanations.Discount.Answer(q.A, q.B) : null, (q, v, _) =>
        Explanations.Discount.Slip(q.A, q.B, v), Kroner);

    /// <summary>A price raised by a percent (specs/044): <c>markup-answer@1</c>, with the codes <c>markup.rise</c>, <c>markup.lowered</c>, <c>markup.plus</c>, and <c>markup.generic</c>.</summary>
    public static SignedAnswerValidator Markup() => new(QuestionForms.Markup, "markup", q => Explanations.Markup.Supports(q.A, q.B) ? Explanations.Markup.Answer(q.A, q.B) : null, (q, v, _) =>
        Explanations.Markup.Slip(q.A, q.B, v), Kroner);

    /// <summary>The distance from a speed and a time (specs/052): <c>distance-answer@1</c>, with the codes <c>distance.added</c>, <c>distance.speed</c>, <c>distance.divided</c>, and <c>distance.generic</c>.</summary>
    public static SignedAnswerValidator Distance() => new(QuestionForms.Distance, "distance", q => Explanations.Distance.Supports(q.A, q.B) ? Explanations.Distance.Answer(q.A, q.B) : null, (q, v, _) =>
        Explanations.Distance.Slip(q.A, q.B, v), Kilometres);

    /// <summary>The units a distance may be written with (specs/052).</summary>
    public static readonly IReadOnlyList<string> Kilometres = ["kilometres", "kilometers", "kilometre", "kilometer", "km.", "km"];

    /// <summary>The slope of a line through two points (specs/053): <c>slope-answer@1</c>, with the codes <c>slope.rise</c>, <c>slope.run</c>, <c>slope.sign</c>, <c>slope.point</c>, and <c>slope.generic</c>. The slope has no unit.</summary>
    public static SignedAnswerValidator Slope() => new(QuestionForms.Slope, "slope", q => q is { C: int c, D: int d } && Explanations.Slope.Supports(q.A, q.B, c, d) ? Explanations.Slope.Answer(q.A, q.B, c, d) : null, (q, v, _) =>
        Explanations.Slope.Slip(q.A, q.B, q.C ?? 0, q.D ?? 0, v));

    /// <summary>Where a line through two points crosses the y axis (specs/055): <c>intercept-answer@1</c>, with the codes <c>intercept.point</c>, <c>intercept.slope</c>, <c>intercept.direction</c>, <c>intercept.onestep</c>, and <c>intercept.generic</c>. The intercept has no unit.</summary>
    public static SignedAnswerValidator Intercept() => new(QuestionForms.Intercept, "intercept", q => q is { C: int c, D: int d } && Explanations.Intercept.Supports(q.A, q.B, c, d) ? Explanations.Intercept.Answer(q.A, q.B, c, d) : null, (q, v, _) =>
        Explanations.Intercept.Slip(q.A, q.B, q.C ?? 0, q.D ?? 0, v));

    /// <summary>The range of four numbers (specs/054): <c>range-answer@1</c>, with the codes <c>range.largest</c>, <c>range.sign</c>, <c>range.sum</c>, <c>range.ends</c>, and <c>range.generic</c>. The range has no unit.</summary>
    public static SignedAnswerValidator DataRange() => new(QuestionForms.DataRange, "range", q => q is { C: int c, D: int d } && Explanations.DataRange.Supports(q.A, q.B, c, d) ? Explanations.DataRange.Answer(q.A, q.B, c, d) : null, (q, v, _) =>
        Explanations.DataRange.Slip(q.A, q.B, q.C ?? 0, q.D ?? 0, v));

    /// <summary>A term of a sequence (specs/058): <c>sequence-answer@1</c>, with the codes <c>sequence.extra</c>, <c>sequence.start</c>, <c>sequence.times</c>, <c>sequence.next</c>, and <c>sequence.generic</c>. The term has no unit.</summary>
    public static SignedAnswerValidator NumberSequence() => new(QuestionForms.NumberSequence, "sequence", q => q is { C: int c, D: int d } && Explanations.NumberSequence.Supports(q.A, q.B, c, d) ? Explanations.NumberSequence.Answer(q.A, q.B, d) : null, (q, v, _) =>
        Explanations.NumberSequence.Slip(q.A, q.B, q.C ?? 0, q.D ?? 0, v));

    /// <summary>The median of four numbers (specs/056): <c>median-answer@1</c>, with the codes <c>median.middle</c>, <c>median.sum</c>, <c>median.unsorted</c>, <c>median.mean</c>, and <c>median.generic</c>. The median has no unit.</summary>
    public static SignedAnswerValidator Median() => new(QuestionForms.Median, "median", q => q is { C: int c, D: int d } && Explanations.Median.Supports(q.A, q.B, c, d) ? Explanations.Median.Answer(q.A, q.B, c, d) : null, (q, v, _) =>
        Explanations.Median.Slip(q.A, q.B, q.C ?? 0, q.D ?? 0, v));

    /// <summary>The ways to write percent after a percentage (specs/045), longest first.</summary>
    public static readonly IReadOnlyList<string> Percent = ["prosent", "percent", "%"];

    /// <summary>Finding the percent (specs/045): <c>find-percent-answer@1</c>, with the codes <c>portion.count</c>, <c>portion.other</c>, <c>portion.flipped</c>, and <c>portion.generic</c>.</summary>
    public static SignedAnswerValidator FindPercent() => new(QuestionForms.FindPercent, "portion", q => Explanations.FindPercent.Supports(q.A, q.B) ? Explanations.FindPercent.Answer(q.A, q.B) : null, (q, v, _) =>
        Explanations.FindPercent.Slip(q.A, q.B, v), Percent);

    /// <summary>The ways to write pupils after a number of them (specs/046).</summary>
    public static readonly IReadOnlyList<string> Pupils = ["elever", "pupils"];

    /// <summary>The whole from a part and its percent (specs/046): <c>percent-whole-answer@1</c>, with the codes <c>whole.given</c>, <c>whole.one</c>, <c>whole.rest</c>, <c>whole.percentOf</c>, and <c>whole.generic</c>.</summary>
    public static SignedAnswerValidator PercentWhole() => new(QuestionForms.PercentWhole, "whole", q => Explanations.PercentWhole.Supports(q.A, q.B) ? Explanations.PercentWhole.Answer(q.A, q.B) : null, (q, v, _) =>
        Explanations.PercentWhole.Slip(q.A, q.B, v), Pupils);

    /// <summary>The percentage a price is cut by (specs/047): <c>cut-percent-answer@1</c>, with the codes <c>drop.amount</c>, <c>drop.left</c>, <c>drop.newBase</c>, and <c>drop.generic</c>.</summary>
    public static SignedAnswerValidator CutPercent() => new(QuestionForms.CutPercent, "drop", q => Explanations.CutPercent.Supports(q.A, q.B) ? Explanations.CutPercent.Answer(q.A, q.B) : null, (q, v, _) =>
        Explanations.CutPercent.Slip(q.A, q.B, v), Percent);

    /// <summary>The percentage a price is raised by (specs/048): <c>rise-percent-answer@1</c>, with the codes <c>rise.amount</c>, <c>rise.total</c>, <c>rise.newBase</c>, and <c>rise.generic</c>.</summary>
    public static SignedAnswerValidator RisePercent() => new(QuestionForms.RisePercent, "rise", q => Explanations.RisePercent.Supports(q.A, q.B) ? Explanations.RisePercent.Answer(q.A, q.B) : null, (q, v, _) =>
        Explanations.RisePercent.Slip(q.A, q.B, v), Percent);

    /// <summary>A side from the perimeter (specs/040): <c>perimeter-side-answer@1</c>, with the codes <c>side.oneSide</c>, <c>side.notHalved</c>, <c>side.half</c>, <c>side.given</c>, and <c>side.generic</c>.</summary>
    public static SignedAnswerValidator PerimeterSide() => new(QuestionForms.PerimeterSide, "side", q => Explanations.PerimeterSide.Supports(q.A, q.B) ? Explanations.PerimeterSide.Answer(q.A, q.B) : null, (q, v, _) =>
        Explanations.PerimeterSide.Slip(q.A, q.B, v), ShapeAnswerValidator.Centimetres);

    /// <summary>A side from the area (specs/041): <c>area-side-answer@1</c>, with the codes <c>width.minus</c>, <c>width.perimeter</c>, <c>width.times</c>, <c>width.given</c>, and <c>width.generic</c>.</summary>
    public static SignedAnswerValidator AreaSide() => new(QuestionForms.AreaSide, "width", q => Explanations.AreaSide.Supports(q.A, q.B) ? Explanations.AreaSide.Answer(q.A, q.B) : null, (q, v, _) =>
        Explanations.AreaSide.Slip(q.A, q.B, v), ShapeAnswerValidator.Centimetres);

    public static SignedAnswerValidator CuboidSurface() => new(QuestionForms.CuboidSurface, "surface", q => q.C is int c && Explanations.CuboidSurface.Supports(q.A, q.B, c) ? Explanations.CuboidSurface.Answer(q.A, q.B, c) : null, (q, v, _) =>
        Explanations.CuboidSurface.Slip(q.A, q.B, q.C!.Value, v), ShapeAnswerValidator.SquareCentimetres);

    /// <summary>The height of a box from its volume (specs/042): <c>box-height-answer@1</c>, with the codes <c>height.base</c>, <c>height.oneSide</c>, <c>height.minus</c>, <c>height.given</c>, and <c>height.generic</c>.</summary>
    public static SignedAnswerValidator BoxHeight() => new(QuestionForms.BoxHeight, "height", q => q.C is int c && Explanations.BoxHeight.Supports(q.A, q.B, c) ? Explanations.BoxHeight.Answer(q.A, q.B, c) : null, (q, v, _) =>
        Explanations.BoxHeight.Slip(q.A, q.B, q.C!.Value, v), ShapeAnswerValidator.Centimetres);

    /// <summary>The missing number from the mean (specs/043): <c>mean-missing-answer@1</c>, with the codes <c>missing.total</c>, <c>missing.known</c>, <c>missing.mean</c>, <c>missing.pair</c>, <c>missing.given</c>, and <c>missing.generic</c>.</summary>
    public static SignedAnswerValidator MeanMissing() => new(QuestionForms.MeanMissing, "missing", q => q.C is int c && Explanations.MeanMissing.Supports(q.A, q.B, c) ? Explanations.MeanMissing.Answer(q.A, q.B, c) : null, (q, v, _) =>
        Explanations.MeanMissing.Slip(q.A, q.B, q.C!.Value, v));

    public static SignedAnswerValidator CuboidVolume() => new(QuestionForms.CuboidVolume, "cuboid", q => q.C is int c && Cuboid.Supports(q.A, q.B, c) ? Cuboid.Answer(q.A, q.B, c) : null, (q, v, _) =>
        Cuboid.Slip(q.A, q.B, q.C!.Value, v), ShapeAnswerValidator.CubicCentimetres);

    public static SignedAnswerValidator PlaceValue() => new(QuestionForms.PlaceValue, "place", q => Explanations.PlaceValue.Supports(q.A, q.B) ? Explanations.PlaceValue.Answer(q.A, q.B) : null, (q, v, _) =>
        Explanations.PlaceValue.Slip(q.A, q.B, v));

    public static SignedAnswerValidator Order(string form) => new(form, OrderOfOperations.Codes(form), q => q.C is int c && OrderOfOperations.Supports(form, q.A, q.B, c) ? OrderOfOperations.Answer(form, q.A, q.B, c) : null, (q, v, _) =>
        v == OrderOfOperations.Slip(form, q.A, q.B, q.C!.Value) ? (form == QuestionForms.BracketsTimes ? "ignored" : "leftToRight") : "generic");

    public int ExpectedAnswer(Instance instance) => _answer(instance)
        ?? throw new InvalidOperationException($"{instance.Identity.DefinitionKey}: {instance.Prompt} is no question these validators judge.");

    /// <summary>A whole number, after a unit when the answer has one, as a box's volume in cm³ or its surface area in cm² (PR 116 review).</summary>
    public ResponseArtifact Read(string? text) => _units.Count > 0 ? ResponseArtifact.ReadMeasure(text, _units) : ResponseArtifact.ReadInteger(text);

    public ValidationResult Validate(Instance instance, ResponseArtifact artifact)
    {
        if (artifact.Value is not int v)
        {
            var code = artifact.IsEmpty ? FeedbackCodes.InvalidEmpty : FeedbackCodes.InvalidNotAnInteger;
            return new ValidationResult(ValidationStatus.InvalidResponse, code, new Dictionary<string, object> { ["text"] = artifact.OriginalText }, Identity);
        }

        var expected = ExpectedAnswer(instance);
        var values = new Dictionary<string, object> { ["a"] = instance.A, ["b"] = instance.B, ["v"] = v };
        if (instance.C is int c)
        {
            values["c"] = c;
        }

        if (v == expected)
        {
            values["x"] = expected; // only a correct result carries the answer
            return new ValidationResult(ValidationStatus.Correct, $"{_codes}.correct", values, Identity);
        }

        return new ValidationResult(ValidationStatus.Incorrect, $"{_codes}.{_slip(instance, v, expected)}", values, Identity);
    }
}
