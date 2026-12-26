using System.Globalization;
using MathKX.Domain.Content;
using MathKX.Domain.Random;
using MathKX.Domain.Validators;

namespace MathKX.Domain.Instances;

/// <summary>(definition ID, definition version, seed). Fixed tasks have no seed.</summary>
public sealed record InstanceIdentity(string DefinitionId, int Version, Seed? Seed)
{
    public string DefinitionKey => $"{DefinitionId}@{Version}";
}

/// <summary>
/// A resolved question: presentation data only. There is deliberately no Sum member. <see cref="Form"/> says how A
/// and B are asked (specs/009 FR-003): <c>A + B = ?</c> for addition, <c>x + A = B</c> for an unknown addend,
/// <c>Ax = B</c> for an unknown factor (specs/010), <c>Ax + C = B</c> for a two-step equation (specs/011), and
/// <c>Ax + C = Dx + B</c> for an equation with x on both sides (specs/012), and <c>A + ? = B</c> for the missing part
/// of a number bond (specs/014), and <c>A + B</c> or <c>A − B</c> with numbers that may be negative (specs/015). The fraction forms (specs/016) ask for <c>A/B</c> in
/// a picture, for <c>A/B = ?/C</c>, and for <c>A/C + B/C</c> or <c>A/C − B/C</c>. Other forms than the two-step, both-sides,
/// and the last three have no third number <see cref="C"/>, and only both-sides has a fourth <see cref="D"/>, the boxes
/// on the right.
/// </summary>
public sealed record Instance(
    InstanceIdentity Identity,
    string Skill,
    int A,
    int B,
    RepresentationRoles Representations,
    NamedVersion? Generator,
    NamedVersion Validator,
    string Form = QuestionForms.Addition,
    int? C = null,
    int? D = null)
{
    public string Prompt => Form switch
    {
        QuestionForms.UnknownAddend => string.Create(CultureInfo.InvariantCulture, $"x + {A} = {B}"),
        QuestionForms.UnknownFactor => string.Create(CultureInfo.InvariantCulture, $"{A}x = {B}"),
        QuestionForms.TwoStep => string.Create(CultureInfo.InvariantCulture, $"{A}x + {C} = {B}"),
        // One box on the right is written x, not 1x (specs/012 edge cases).
        QuestionForms.BothSides => string.Create(CultureInfo.InvariantCulture, $"{A}x + {C} = {(D == 1 ? "" : D)}x + {B}"),
        QuestionForms.MissingPart => string.Create(CultureInfo.InvariantCulture, $"{A} + ? = {B}"),
        QuestionForms.IntegerSum => $"{Signed(A)} + {Bracketed(B)}",
        QuestionForms.IntegerDifference => $"{Signed(A)} − {Bracketed(B)}",
        // The picture is the question, and its numbers would be the answer; the app describes it in the learner's language.
        QuestionForms.FractionPart or QuestionForms.FractionPoint => "?/?",
        QuestionForms.EqualFraction => string.Create(CultureInfo.InvariantCulture, $"{A}/{B} = ?/{C}"),
        QuestionForms.FractionSum => string.Create(CultureInfo.InvariantCulture, $"{A}/{C} + {B}/{C}"),
        QuestionForms.FractionDifference => string.Create(CultureInfo.InvariantCulture, $"{A}/{C} − {B}/{C}"),
        QuestionForms.UnlikeFractionSum => string.Create(CultureInfo.InvariantCulture, $"{A}/{B} + {C}/{D}"),
        QuestionForms.FractionQuotient => string.Create(CultureInfo.InvariantCulture, $"{A}/{B} : {C}/{D}"),
        QuestionForms.FractionTimes => $"{Explanations.FractionTimes.Written(A, B, C ?? 0)} = ?",
        QuestionForms.WholeByFraction => $"{Explanations.WholeByFraction.Written(A, B, C ?? 0)} = ?",
        QuestionForms.FractionShare => $"{Explanations.FractionShare.Written(A, B, C ?? 0)} = ?",
        QuestionForms.SimplifyFraction => $"{Explanations.FractionMixed.Written(A, B)} = ?",
        QuestionForms.FractionMixed => $"{Explanations.FractionMixed.Written(A, B)} = ?",
        QuestionForms.MixedFraction => $"{Explanations.MixedFraction.Written(A, B, C ?? 0)} = ?",
        QuestionForms.DecimalFraction => string.Create(CultureInfo.InvariantCulture, $"{Explanations.DecimalFraction.Decimal(A, B)} = ?"),
        QuestionForms.FractionDecimal => string.Create(CultureInfo.InvariantCulture, $"{A}/{B} = ?"),
        QuestionForms.DecimalRound => $"round({Explanations.DecimalText.OfHundredths(A)}, {Explanations.DecimalText.OfHundredths(B)})",
        QuestionForms.PlaceQuotient or QuestionForms.DecimalQuotient => $"{Explanations.DecimalText.OfHundredths(A)} : {Explanations.DecimalText.OfHundredths(B)}",
        QuestionForms.DecimalShift or QuestionForms.DecimalProduct => $"{Explanations.DecimalText.OfHundredths(A)} · {Explanations.DecimalText.OfHundredths(B)}",
        QuestionForms.DecimalDifference => $"{Explanations.DecimalText.OfHundredths(A)} − {Explanations.DecimalText.OfHundredths(B)}",
        QuestionForms.DecimalSum => $"{Explanations.DecimalText.OfHundredths(A)} + {Explanations.DecimalText.OfHundredths(B)}",
        QuestionForms.FractionProduct => string.Create(CultureInfo.InvariantCulture, $"{A}/{B} · {C}/{D}"),
        QuestionForms.UnlikeFractionDifference => string.Create(CultureInfo.InvariantCulture, $"{A}/{B} − {C}/{D}"),
        // "Of" is a word, which the app writes in the learner's language; here it is the multiplication it stands for.
        QuestionForms.FractionOf => string.Create(CultureInfo.InvariantCulture, $"{A}/{B} · {C}"),
        QuestionForms.HundredGrid => "? %",
        QuestionForms.FractionPercent => string.Create(CultureInfo.InvariantCulture, $"{A}/{B} = ? %"),
        QuestionForms.PercentOf => string.Create(CultureInfo.InvariantCulture, $"{A} % · {B}"),
        // A figure is the question; here it is the calculation that answers it (specs/018).
        QuestionForms.GridPerimeter or QuestionForms.SidePerimeter => string.Create(CultureInfo.InvariantCulture, $"2 · ({A} + {B})"),
        QuestionForms.GridArea or QuestionForms.SideArea => string.Create(CultureInfo.InvariantCulture, $"{A} · {B}"),
        QuestionForms.LArea => string.Create(CultureInfo.InvariantCulture, $"{A} · {B} − {C} · {D}"),
        QuestionForms.LPerimeter => string.Create(CultureInfo.InvariantCulture, $"2 · ({A} + {B})"),
        QuestionForms.SquareNumber or QuestionForms.Power => string.Create(CultureInfo.InvariantCulture, $"{A}^{B}"),
        QuestionForms.SquareRoot => string.Create(CultureInfo.InvariantCulture, $"√{A}"),
        // A triangle is the question; here it is the calculation that answers it (specs/019).
        QuestionForms.Hypotenuse => string.Create(CultureInfo.InvariantCulture, $"√({A}² + {B}²)"),
        QuestionForms.Leg => string.Create(CultureInfo.InvariantCulture, $"√({B}² − {A}²)"),
        // Equal groups are a picture; here it is the product that counts them (specs/020).
        QuestionForms.GroupsOf or QuestionForms.Times => string.Create(CultureInfo.InvariantCulture, $"{A} · {B}"),
        QuestionForms.Quotient => string.Create(CultureInfo.InvariantCulture, $"{A} : {B}"),
        // A negative number is in brackets after an operator, as in a sum (specs/015, specs/021).
        QuestionForms.SignedProduct => $"{Signed(A)} · {Bracketed(B)}",
        QuestionForms.SignedQuotient => $"{Signed(A)} : {Bracketed(B)}",
        // x for 1x, −x for −1x, x − 4 for x + (−4), and no + 0 (specs/023 edge cases).
        QuestionForms.SignedEquation => $"{Term(A)}{Addend(C ?? 0)} = {Signed(B)}",
        // specs/024: a, b, and c as the question names them, operators spaced.
        QuestionForms.PlusTimes => string.Create(CultureInfo.InvariantCulture, $"{A} + {B} · {C}"),
        QuestionForms.MinusTimes => string.Create(CultureInfo.InvariantCulture, $"{A} − {B} · {C}"),
        QuestionForms.BracketsTimes => string.Create(CultureInfo.InvariantCulture, $"({A} + {B}) · {C}"),
        // specs/025: the greatest common factor and the least common multiple, by their usual short names.
        QuestionForms.CommonFactor => string.Create(CultureInfo.InvariantCulture, $"gcd({A}, {B})"),
        QuestionForms.CommonMultiple => string.Create(CultureInfo.InvariantCulture, $"lcm({A}, {B})"),
        // specs/026: a rounded to the nearest b.
        QuestionForms.Round => string.Create(CultureInfo.InvariantCulture, $"round({A}, {B})"),
        // specs/027: the digit C of A, standing in the place B.
        // specs/028: the length A in the unit B, written in the unit C.
        // specs/029: the time A in the unit B, written in the unit C.
        // specs/031: the mass A in the unit B, written in the unit C.
        QuestionForms.MassUnit => string.Create(CultureInfo.InvariantCulture, $"mass({A}, {B}, {C})"),
        // specs/034: a box A long, B wide, and C high.
        QuestionForms.CuboidVolume => string.Create(CultureInfo.InvariantCulture, $"cuboid({A}, {B}, {C})"),
        // specs/035: the surface of a box A long, B wide, and C high.
        QuestionForms.CuboidSurface => string.Create(CultureInfo.InvariantCulture, $"surface({A}, {B}, {C})"),
        // specs/036: the area of a triangle with base A and height B.
        QuestionForms.TriangleArea => string.Create(CultureInfo.InvariantCulture, $"triangle({A}, {B})"),
        // specs/049: the area of a parallelogram with base A and height B.
        QuestionForms.ParallelogramArea => string.Create(CultureInfo.InvariantCulture, $"parallelogram({A}, {B})"),
        // specs/077: the area of a circle.
        QuestionForms.CircleArea => string.Create(CultureInfo.InvariantCulture, $"area(circle, {(B == Explanations.CircleCircumference.Radius ? "radius" : "diameter")} {A})"),
        // specs/078: the diameter or the radius of a circle from its circumference.
        QuestionForms.CircleDiameter => $"{(B == Explanations.CircleCircumference.Radius ? "radius" : "diameter")}(circle, circumference {Explanations.DecimalText.OfHundredths(A)})",
        // specs/079: the volume of a cylinder.
        QuestionForms.CylinderVolume => string.Create(CultureInfo.InvariantCulture, $"volume(cylinder, {(C == Explanations.CircleCircumference.Radius ? "radius" : "diameter")} {A}, height {B})"),
        // specs/080: the time from a distance and a speed.
        QuestionForms.TravelTime => string.Create(CultureInfo.InvariantCulture, $"time({A} km, {B} km/h)"),
        // specs/081: the speed from a distance and a time.
        QuestionForms.TravelSpeed => string.Create(CultureInfo.InvariantCulture, $"speed({A} km, {Explanations.TravelSpeed.Hours(B)} h)"),
        // specs/082: a length from the scale of a map or a drawing.
        QuestionForms.MapScale => FormattableString.Invariant(C == Explanations.MapScale.Paper ? $"paper(real {A} m, scale 1:{B})" : (FormattableString)$"real(paper {A} cm, scale 1:{B})"),
        // specs/083: the interest on an amount.
        QuestionForms.SimpleInterest => string.Create(CultureInfo.InvariantCulture, $"interest({A} kr, {B}%, {C} months)"),
        // specs/084: the number of combinations.
        QuestionForms.Combinations => FormattableString.Invariant(C is int hats and > 1 ? $"ways({A} sweaters, {B} trousers, {hats} hats)" : (FormattableString)$"ways({A} sweaters, {B} trousers)"),
        // specs/085: the exponent when powers are multiplied or divided.
        QuestionForms.PowerRule => FormattableString.Invariant(C is int over and < 0 ? $"{A}^{B} : {A}^{-over}" : (FormattableString)$"{A}^{B} · {A}^{C}"),
        // specs/086: a number in standard form.
        QuestionForms.StandardForm => C == Explanations.StandardForm.Exponent ? $"{Explanations.StandardForm.Plain(A, B)} = {Explanations.StandardForm.Front(A)} · 10^n" : FormattableString.Invariant($"{Explanations.StandardForm.Front(A)} · 10^{B}"),
        // specs/087: the number before x when like terms are collected.
        QuestionForms.LikeTerms => FormattableString.Invariant(C is int less and < 0 ? $"{A}x + {B} - {-less}x = ?x + {B}" : (FormattableString)$"{A}x + {B} + {C}x = ?x + {B}"),
        // specs/088: the number without x when brackets are expanded.
        QuestionForms.ExpandBrackets => FormattableString.Invariant($"{A}({(B == 1 ? string.Empty : FormattableString.Invariant($"{B}"))}x {(C < 0 ? '-' : '+')} {Math.Abs(C ?? 0)})"),
        // specs/089: the largest number that can be taken outside brackets.
        QuestionForms.FactorOut => FormattableString.Invariant($"{A}x {(B < 0 ? '-' : '+')} {Math.Abs(B)}"),
        // specs/090: the growth factor of a change in percent.
        QuestionForms.GrowthFactor => FormattableString.Invariant($"growth({(B == Explanations.GrowthFactor.Down ? '-' : '+')}{A}%)"),
        // specs/091: an amount after several years of growth.
        QuestionForms.RepeatedGrowth => string.Create(CultureInfo.InvariantCulture, $"growth({A} kr, {B:+0;-0}%, {C} years)"),
        // specs/092: x in two equations with two unknowns.
        QuestionForms.EquationPair => string.Create(CultureInfo.InvariantCulture, $"{(A == 1 ? "" : A)}x + y = {C}, {(Math.Abs(B) == 1 ? "" : Math.Abs(B))}x {(B < 0 ? "-" : "+")} y = {D}, x = ?"),
        // specs/093: subtraction within 20.
        QuestionForms.TakeAway => string.Create(CultureInfo.InvariantCulture, $"{A} − {B}"),
        // specs/094: adding two-digit numbers.
        QuestionForms.TwoDigitSum => string.Create(CultureInfo.InvariantCulture, $"{A} + {B}"),
        // specs/095: subtracting two-digit numbers.
        QuestionForms.TwoDigitDifference => string.Create(CultureInfo.InvariantCulture, $"{A} − {B}"),
        // specs/096: multiplying two-digit numbers.
        QuestionForms.TwoDigitProduct => string.Create(CultureInfo.InvariantCulture, $"{A} · {B}"),
        // specs/097: division with a remainder.
        QuestionForms.DivisionRemainder => string.Create(CultureInfo.InvariantCulture, $"remainder({A}, {B})"),
        // specs/098: dividing larger numbers.
        QuestionForms.TwoDigitQuotient => string.Create(CultureInfo.InvariantCulture, $"{A} : {B}"),
        // specs/099: sides of similar triangles.
        QuestionForms.SimilarTriangles => string.Create(CultureInfo.InvariantCulture, $"similar({A}, {B}, {C})"),
        // specs/100: multiplying two two-digit numbers.
        QuestionForms.LongProduct => string.Create(CultureInfo.InvariantCulture, $"{A} · {B}"),
        // specs/101: expected numbers.
        QuestionForms.ExpectedCount => string.Create(CultureInfo.InvariantCulture, $"expected({A} red, {B} blue, {C} draws)"),
        // specs/102: the angles of a polygon.
        QuestionForms.PolygonAngles => B switch { 0 => string.Create(CultureInfo.InvariantCulture, $"polygon({A} sides, sum)"), 1 => string.Create(CultureInfo.InvariantCulture, $"polygon(regular, {A} sides, each)"), _ => string.Create(CultureInfo.InvariantCulture, $"polygon({A} sides, last after {B})") },
        // specs/103: a speed in another unit.
        QuestionForms.SpeedUnit => string.Create(CultureInfo.InvariantCulture, $"speed({A} {(B == Explanations.SpeedUnit.ToMetres ? "km/h in m/s" : "m/s in km/h")})"),
        // specs/104: where a line crosses the x-axis.
        QuestionForms.LineZero => string.Create(CultureInfo.InvariantCulture, $"zero(y = {A}x {(B < 0 ? '-' : '+')} {Math.Abs(B)})"),
        // specs/106: an area in another unit.
        QuestionForms.AreaUnit => string.Create(CultureInfo.InvariantCulture, $"areaunit({A}, {B}, {C})"),
        // specs/107: the volume of a pyramid.
        QuestionForms.PyramidVolume => string.Create(CultureInfo.InvariantCulture, $"pyramid({A}, {B}, {C})"),
        // specs/076: the circumference of a circle with a diameter or a radius of A cm.
        QuestionForms.CircleCircumference => string.Create(CultureInfo.InvariantCulture, $"circumference({(B == Explanations.CircleCircumference.Radius ? "radius" : "diameter")} {A})"),
        // specs/050: the area of a trapezoid with parallel sides A and B and height C.
        QuestionForms.TrapezoidArea => string.Create(CultureInfo.InvariantCulture, $"trapezoid({A}, {B}, {C})"),
        // specs/051: the value of A · x + B when x = C.
        QuestionForms.Substitution => string.Create(CultureInfo.InvariantCulture, $"substitute({A}, {B}, {C})"),
        // specs/037: A things cost B kr; what do C cost?
        QuestionForms.UnitRate => string.Create(CultureInfo.InvariantCulture, $"rate({A}, {B}, {C})"),
        // specs/038: C kr shared in the ratio A : B; what does the first get?
        QuestionForms.RatioShare => string.Create(CultureInfo.InvariantCulture, $"ratio({A}, {B}, {C})"),
        // specs/039: A kr cut by B %; what is the new price?
        QuestionForms.Discount => string.Create(CultureInfo.InvariantCulture, $"discount({A}, {B})"),
        // specs/044: a price A raised by B %.
        QuestionForms.Markup => string.Create(CultureInfo.InvariantCulture, $"markup({A}, {B})"),
        // specs/052: a car at A km/h for B hours; how far?
        QuestionForms.Distance => string.Create(CultureInfo.InvariantCulture, $"distance({A}, {B})"),
        // specs/053: the slope of the line through (A, B) and (C, D).
        QuestionForms.Slope => string.Create(CultureInfo.InvariantCulture, $"slope({A}, {B}, {C}, {D})"),
        // specs/055: the intercept of the line through (A, B) and (C, D).
        QuestionForms.Intercept => string.Create(CultureInfo.InvariantCulture, $"intercept({A}, {B}, {C}, {D})"),
        // specs/054: the range of A, B, C, and D.
        QuestionForms.DataRange => string.Create(CultureInfo.InvariantCulture, $"range({A}, {B}, {C}, {D})"),
        // specs/058: term number D of the sequence that starts A, B, C.
        QuestionForms.NumberSequence => string.Create(CultureInfo.InvariantCulture, $"sequence({A}, {B}, {C}, {D})"),
        // specs/056: the median of A, B, C, and D.
        QuestionForms.Median => string.Create(CultureInfo.InvariantCulture, $"median({A}, {B}, {C}, {D})"),
        // specs/045: of B pupils, A cycle; what percentage?
        QuestionForms.FindPercent => string.Create(CultureInfo.InvariantCulture, $"find-percent({A}, {B})"),
        // specs/057: a bag with A red and B blue balls; the probability of red.
        QuestionForms.Probability => string.Create(CultureInfo.InvariantCulture, $"probability({A}, {B})"),
        // specs/046: B % of the pupils are A pupils; how many in all?
        QuestionForms.PercentWhole => string.Create(CultureInfo.InvariantCulture, $"percent-whole({A}, {B})"),
        // specs/047: a price of A kr is now B kr; by how many percent is it cut?
        QuestionForms.CutPercent => string.Create(CultureInfo.InvariantCulture, $"cut-percent({A}, {B})"),
        // specs/048: a price of A kr is now B kr; by how many percent is it raised?
        QuestionForms.RisePercent => string.Create(CultureInfo.InvariantCulture, $"rise-percent({A}, {B})"),
        // specs/040: a rectangle with perimeter A and one side B; the other side.
        QuestionForms.PerimeterSide => string.Create(CultureInfo.InvariantCulture, $"side({A}, {B})"),
        // specs/041: a rectangle with area A and one side B; the other side.
        QuestionForms.AreaSide => string.Create(CultureInfo.InvariantCulture, $"width({A}, {B})"),
        // specs/042: a box with volume A and a bottom B by C; its height.
        QuestionForms.BoxHeight => string.Create(CultureInfo.InvariantCulture, $"height({A}, {B}, {C})"),
        // specs/043: three numbers with the mean A, two of them B and C; the third.
        QuestionForms.MeanMissing => string.Create(CultureInfo.InvariantCulture, $"mean({B}, {C}, ?) = {A}"),
        // specs/033: the mean of A, B, and C.
        QuestionForms.Mean => string.Create(CultureInfo.InvariantCulture, $"mean({A}, {B}, {C})"),
        // specs/032: the angles A and B of the figure C, a line, a triangle, or a point.
        QuestionForms.MissingAngle => string.Create(CultureInfo.InvariantCulture, $"angle({A}, {B}, {C})"),
        // specs/030: the volume A in the unit B, written in the unit C.
        QuestionForms.VolumeUnit => string.Create(CultureInfo.InvariantCulture, $"volume({A}, {B}, {C})"),
        QuestionForms.TimeUnit => string.Create(CultureInfo.InvariantCulture, $"time({A}, {B}, {C})"),
        QuestionForms.LengthUnit => string.Create(CultureInfo.InvariantCulture, $"length({A}, {B}, {C})"),
        QuestionForms.PlaceValue => string.Create(CultureInfo.InvariantCulture, $"place({C}, {A}, {B})"),
        _ => string.Create(CultureInfo.InvariantCulture, $"{A} + {B}"),
    };

    /// <summary>A number with a minus sign (U+2212) rather than a hyphen, as mathematics writes it.</summary>
    public static string Signed(int n) => n.ToString(CultureInfo.InvariantCulture).Replace('-', '−');

    /// <summary><c>ax</c> as mathematics writes it: <c>x</c> for <c>1x</c> and <c>−x</c> for <c>−1x</c>.</summary>
    public static string Term(int a) => a switch { 1 => "x", -1 => "−x", _ => $"{Signed(a)}x" };

    /// <summary>A number added to a term: <c> + 5</c>, <c> − 5</c> for <c>+ (−5)</c>, and nothing for 0.</summary>
    public static string Addend(int c) => c switch { 0 => "", > 0 => $" + {Signed(c)}", _ => $" − {Signed(-c)}" };

    /// <summary>A number after an operator: a negative one is in brackets, as in 4 − (−2).</summary>
    public static string Bracketed(int n) => n < 0 ? $"({Signed(n)})" : Signed(n);
}

public sealed class UnknownDefinitionException(string key) : Exception($"Definition {key} is not defined.")
{
    public string Key { get; } = key;
}

public sealed class MissingSeedException(string key) : Exception($"Definition {key} is generated and needs a seed.")
{
    public string Key { get; } = key;
}

public sealed class UnknownGeneratorException(string key) : Exception($"Generator {key} is registered in content but not implemented.")
{
    public string Key { get; } = key;
}
