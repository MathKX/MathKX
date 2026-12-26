using System.Runtime.CompilerServices;
using MathKX.Domain.Content;
using MathKX.Domain.Explanations;
using MathKX.Domain.Random;
using MathKX.Domain.Validators;

namespace MathKX.Domain.Generators;

/// <summary>
/// The generators for products and quotients with negative numbers (specs/021 FR-001). Each enumerates by its first
/// parameter, then the second, both ascending, keeps only the questions <see cref="SignedArithmetic"/> supports, and draws
/// one index with <see cref="BoundedSampler.NextBelow"/> on a fresh stream seeded with the seed:
/// <list type="bullet">
/// <item><c>signed-product@1</c>: the factors <c>first</c> and <c>second</c>, giving <c>a · b</c>;</item>
/// <item><c>signed-quotient@1</c>: a divisor and a whole answer, giving the number divided <c>a</c> and the divisor <c>b</c>;</item>
/// <item><c>signed-equation@1</c>: the factor <c>a</c>, the addend <c>c</c>, and the unknown <c>x</c>, giving <c>ax + c = b</c>
/// with <c>b = ax + c</c> (specs/023);</item>
/// <item><c>plus-times@1</c>, <c>minus-times@1</c>, and <c>brackets-times@1</c>: <c>a</c>, <c>b</c>, and <c>c</c> for the order of
/// operations (specs/024);</item>
/// <item><c>common-factor@1</c> and <c>common-multiple@1</c>: <c>a</c> and <c>b</c>, <c>a &lt; b</c>, for common factors and
/// multiples (specs/025). The constraint <c>two-operations</c> keeps only equations with both an addend and a
/// factor other than 1 to undo.</item>
/// </list>
/// </summary>
public sealed class SignedGenerator : IGenerator
{
    /// <summary>The constraint of <c>signed-equation@1</c>: both an addend and a factor other than 1 to undo (PR 104 review).</summary>
    public const string TwoOperations = "two-operations";

    private readonly (string Name, int Limit)[] _parameters;
    private readonly string[] _constraints;
    private readonly Func<GeneratorSpec, IEnumerable<Operands>> _questions;

    // The enumeration of each definition, built once: the question pools draw thousands of seeds per definition, and
    // signed-equation@1 enumerates up to 21 × 41 × 21 triples. Keyed by the definition object, so a changed definition
    // is enumerated afresh; the order, and so the seed-to-question mapping, is unchanged.
    private readonly ConditionalWeakTable<ExerciseDefinition, IReadOnlyList<Operands>> _enumerations = new();

    private SignedGenerator(string name, (string Name, int Limit)[] parameters, Func<GeneratorSpec, IEnumerable<Operands>> questions, params string[] constraints)
    {
        Name = name;
        _parameters = parameters;
        _questions = questions;
        _constraints = constraints;
    }

    public static SignedGenerator Product() => new("signed-product", [("first", SignedArithmetic.Max), ("second", SignedArithmetic.Max)], given =>
        from a in Range(given.Parameters["first"])
        from b in Range(given.Parameters["second"])
        where SignedArithmetic.ProductSupports(a, b)
        select new Operands(a, b));

    public static SignedGenerator Quotient() => new("signed-quotient", [("divisor", SignedArithmetic.Max), ("quotient", SignedArithmetic.Max)], given =>
        from divisor in Range(given.Parameters["divisor"])
        from quotient in Range(given.Parameters["quotient"])
        where SignedArithmetic.QuotientSupports(divisor * quotient, divisor)
        select new Operands(divisor * quotient, divisor));

    public static SignedGenerator Equation() => new(
        "signed-equation",
        [("factor", SignedEquation.MaxFactor), ("addend", SignedEquation.MaxAddend), ("unknown", SignedEquation.MaxUnknown)],
        given =>
        {
            var both = given.Constraints?.Contains(TwoOperations) == true;
            return from a in Range(given.Parameters["factor"])
                   from c in Range(given.Parameters["addend"])
                   from x in Range(given.Parameters["unknown"])
                   where SignedEquation.Supports(a, c, (a * x) + c) && SignedEquation.Solve(a, c, (a * x) + c) == x && (!both || (a != 1 && c != 0))
                   select new Operands(a, (a * x) + c, c);
        },
        TwoOperations);

    /// <summary>
    /// The order of operations (specs/024): <c>plus-times@1</c>, <c>minus-times@1</c>, and <c>brackets-times@1</c>, with
    /// the parameters <c>first</c> (<c>a</c>), <c>second</c> (<c>b</c>), and <c>third</c> (<c>c</c>), enumerated in that order.
    /// </summary>
    /// <summary>
    /// Common factors and multiples (specs/025): <c>common-factor@1</c> and <c>common-multiple@1</c>, with the parameters
    /// <c>first</c> (<c>a</c>) and <c>second</c> (<c>b</c>), enumerated in that order.
    /// </summary>
    public static SignedGenerator Common(string form)
    {
        var limit = form == QuestionForms.CommonFactor ? CommonFactors.MaxFactorNumber : CommonFactors.MaxMultipleNumber;
        return new(form, [("first", limit), ("second", limit)], given =>
            from a in Range(given.Parameters["first"])
            from b in Range(given.Parameters["second"])
            where CommonFactors.Supports(form, a, b)
            select new Operands(a, b));
    }

    /// <summary>
    /// Rounding (specs/026): <c>round@1</c>, with the parameters <c>number</c> (<c>a</c>) and <c>digits</c>, the place
    /// <c>b</c> as 10 to that power, enumerated <c>digits</c> first, then <c>number</c>.
    /// </summary>
    public static SignedGenerator Round() => new(QuestionForms.Round, [("number", Rounding.MaxNumber), ("digits", 2)], given =>
        from digits in Range(given.Parameters["digits"])
        from a in Range(given.Parameters["number"])
        where Rounding.Supports(a, Rounding.Place(digits))
        select new Operands(a, Rounding.Place(digits)));

    /// <summary>
    /// Place value (specs/027): <c>place-value@1</c>, with the parameters <c>number</c> (<c>a</c>) and <c>digits</c>, the
    /// place <c>b</c> as 10 to that power, enumerated <c>digits</c> first, then <c>number</c>; <c>c</c> is the digit asked.
    /// </summary>
    /// <summary>
    /// Units of length (specs/028): <c>length-unit@1</c>, with the parameters <c>direction</c> (0 down the ladder to the
    /// smaller unit, 1 up to the larger), the exponents <c>large</c> and <c>small</c> of the two units in millimetres, and
    /// <c>amount</c>, the length in the larger unit, enumerated in that order. <c>a</c> is the length in the unit <c>b</c>
    /// asked from, <c>c</c> the unit asked for.
    /// </summary>
    public static SignedGenerator LengthUnit() => new(QuestionForms.LengthUnit, [("direction", 1), ("large", 6), ("small", 6), ("amount", LengthUnits.MaxAmount)], given =>
        from direction in Range(given.Parameters["direction"])
        from large in Range(given.Parameters["large"])
        from small in Range(given.Parameters["small"])
        from amount in Range(given.Parameters["amount"])
        let big = LengthUnits.Unit(large)
        let little = LengthUnits.Unit(small)
        where big > little && little > 0 && direction is 0 or 1
        let up = direction == 1
        let a = up ? amount * (big / little) : amount
        where LengthUnits.Supports(a, up ? little : big, up ? big : little)
        select new Operands(a, up ? little : big, up ? big : little));

    /// <summary>
    /// Units of mass (specs/031): <c>mass-unit@1</c>, with the parameters of <see cref="LengthUnit"/>: <c>direction</c>,
    /// the exponents <c>large</c> and <c>small</c> of the two units in grams, 0, 2, 3, or 6, and <c>amount</c>, the mass in
    /// the larger unit, enumerated in that order.
    /// </summary>
    public static SignedGenerator MassUnit() => new(QuestionForms.MassUnit, [("direction", 1), ("large", 6), ("small", 6), ("amount", MassUnits.MaxAmount)], given =>
        from direction in Range(given.Parameters["direction"])
        from large in Range(given.Parameters["large"])
        from small in Range(given.Parameters["small"])
        from amount in Range(given.Parameters["amount"])
        let big = MassUnits.Unit(large)
        let little = MassUnits.Unit(small)
        where big > little && little > 0 && direction is 0 or 1
        let up = direction == 1
        let a = up ? amount * (big / little) : amount
        where MassUnits.Supports(a, up ? little : big, up ? big : little)
        select new Operands(a, up ? little : big, up ? big : little));

    /// <summary>
    /// The volume of a box (specs/034): <c>cuboid-volume@1</c>, with the parameters <c>length</c>, <c>width</c>, and
    /// <c>height</c>, enumerated in that order; <c>a</c>, <c>b</c>, and <c>c</c> are the three.
    /// </summary>
    /// <summary>
    /// The surface area of a box (specs/035): <c>cuboid-surface@1</c>, with the same parameters as the volume's,
    /// <c>length</c>, <c>width</c>, and <c>height</c>.
    /// </summary>
    public static SignedGenerator CuboidSurface() => new(QuestionForms.CuboidSurface, [("length", Cuboid.MaxSide), ("width", Cuboid.MaxSide), ("height", Cuboid.MaxSide)], given =>
        from length in Range(given.Parameters["length"])
        from width in Range(given.Parameters["width"])
        from height in Range(given.Parameters["height"])
        where Explanations.CuboidSurface.Supports(length, width, height)
        select new Operands(length, width, height));

    /// <summary>
    /// The area of a triangle (specs/036): <c>triangle-area@1</c>, with the parameters <c>base</c> (<c>a</c>) and
    /// <c>height</c> (<c>b</c>), enumerated in that order, keeping only an even product.
    /// </summary>
    public static SignedGenerator TriangleArea() => new(QuestionForms.TriangleArea, [("base", Explanations.TriangleArea.MaxBase), ("height", Explanations.TriangleArea.MaxHeight)], given =>
        from g in Range(given.Parameters["base"])
        from h in Range(given.Parameters["height"])
        where Explanations.TriangleArea.Supports(g, h)
        select new Operands(g, h));

    /// <summary>
    /// The area of a parallelogram (specs/049): <c>parallelogram-area@1</c>, with the parameters <c>base</c> (<c>a</c>) and
    /// <c>height</c> (<c>b</c>), enumerated in that order, keeping only an even product.
    /// </summary>
    public static SignedGenerator ParallelogramArea() => new(QuestionForms.ParallelogramArea, [("base", Explanations.ParallelogramArea.MaxBase), ("height", Explanations.ParallelogramArea.MaxHeight)], given =>
        from g in Range(given.Parameters["base"])
        from h in Range(given.Parameters["height"])
        where Explanations.ParallelogramArea.Supports(g, h)
        select new Operands(g, h));

    /// <summary>
    /// The area of a trapezoid (specs/050): <c>trapezoid-area@1</c>, with the parameters <c>bottom</c> (<c>a</c>),
    /// <c>top</c> (<c>b</c>), and <c>height</c> (<c>c</c>), enumerated in that order, keeping only questions the help can show.
    /// </summary>
    public static SignedGenerator TrapezoidArea() => new(QuestionForms.TrapezoidArea, [("bottom", Explanations.TrapezoidArea.MaxBottom), ("top", Explanations.TrapezoidArea.MaxBottom - 1), ("height", Explanations.TrapezoidArea.MaxHeight)], given =>
        from bottom in Range(given.Parameters["bottom"])
        from top in Range(given.Parameters["top"])
        from height in Range(given.Parameters["height"])
        where Explanations.TrapezoidArea.Supports(bottom, top, height)
        select new Operands(bottom, top, height));

    /// <summary>
    /// Putting a number in an expression (specs/051): <c>substitution@1</c>, with the parameters <c>coefficient</c>
    /// (<c>a</c>), <c>constant</c> (<c>b</c>), and <c>value</c> (<c>c</c>), enumerated in that order.
    /// </summary>
    public static SignedGenerator Substitution() => new(QuestionForms.Substitution, [("coefficient", Explanations.Substitution.MaxCoefficient), ("constant", Explanations.Substitution.MaxConstant), ("value", Explanations.Substitution.MaxValue)], given =>
        from coefficient in Range(given.Parameters["coefficient"])
        from constant in Range(given.Parameters["constant"])
        from value in Range(given.Parameters["value"])
        where Explanations.Substitution.Supports(coefficient, constant, value)
        select new Operands(coefficient, constant, value));

    /// <summary>
    /// The height of a box from its volume (specs/042): <c>box-height@1</c>, with the parameters <c>length</c> and
    /// <c>width</c>, the bottom (<c>b</c> and <c>c</c>), and <c>height</c>, the answer, enumerated in that order; <c>a</c>
    /// is the volume. The length is never less than the width, so a box with its bottom turned is asked once.
    /// </summary>
    public static SignedGenerator BoxHeight() => new(QuestionForms.BoxHeight, [("length", Explanations.BoxHeight.MaxSide), ("width", Explanations.BoxHeight.MaxSide), ("height", Explanations.BoxHeight.MaxSide)], given =>
        from length in Range(given.Parameters["length"])
        from width in Range(given.Parameters["width"])
        from height in Range(given.Parameters["height"])
        where length >= width && width >= 1 && Explanations.BoxHeight.Supports(length * width * height, length, width)
        select new Operands(length * width * height, length, width));

    /// <summary>
    /// The missing number from the mean (specs/043): <c>mean-missing@1</c>, with the parameters <c>step</c>, which the
    /// numbers are multiples of, <c>first</c> and <c>second</c>, the numbers given (<c>b</c> and <c>c</c>), and
    /// <c>missing</c>, the answer, enumerated in that order; <c>a</c> is the mean. The first given is never more than the
    /// second, so the same two numbers are asked once. Ranges that give more than
    /// <see cref="Explanations.MeanMissing.PoolLimit"/> questions are refused, as for the mean (PR 114 review).
    /// </summary>
    public static SignedGenerator MeanMissing() => new(QuestionForms.MeanMissing, [("step", 100), ("first", Explanations.MeanMissing.MaxValue), ("second", Explanations.MeanMissing.MaxValue), ("missing", Explanations.MeanMissing.MaxValue)], given =>
    {
        var questions = (from step in Range(given.Parameters["step"])
            where step > 0
            from first in Range(given.Parameters["first"])
            where first % step == 0
            from second in Range(given.Parameters["second"])
            where second % step == 0 && first <= second
            from missing in Range(given.Parameters["missing"])
            where missing % step == 0 && (first + second + missing) % 3 == 0
                && Explanations.MeanMissing.Supports((first + second + missing) / 3, first, second)
            select new Operands((first + second + missing) / 3, first, second)).Distinct().Take(Explanations.MeanMissing.PoolLimit + 1).ToList();
        return questions.Count <= Explanations.MeanMissing.PoolLimit
            ? questions
            : throw new InvalidOperationException($"the ranges give more than the {Explanations.MeanMissing.PoolLimit} questions on the missing number from the mean the service's seeds cover.");
    });

    /// <summary>
    /// A side from the area (specs/041): <c>area-side@1</c>, with the parameters <c>side</c>, the side given
    /// (<c>b</c>), and <c>other</c>, the side asked for, enumerated in that order; <c>a</c> is the area,
    /// <c>side · other</c>.
    /// </summary>
    public static SignedGenerator AreaSide() => new(QuestionForms.AreaSide, [("side", Explanations.AreaSide.MaxSide), ("other", Explanations.AreaSide.MaxSide)], given =>
        from side in Range(given.Parameters["side"])
        from other in Range(given.Parameters["other"])
        where side >= 1 && Explanations.AreaSide.Supports(side * other, side)
        select new Operands(side * other, side));

    /// <summary>
    /// A side from the perimeter (specs/040): <c>perimeter-side@1</c>, with the parameters <c>side</c>, the side given
    /// (<c>b</c>), and <c>other</c>, the side asked for, enumerated in that order; <c>a</c> is the perimeter,
    /// <c>2 · (side + other)</c>.
    /// </summary>
    public static SignedGenerator PerimeterSide() => new(QuestionForms.PerimeterSide, [("side", Explanations.PerimeterSide.MaxSide), ("other", Explanations.PerimeterSide.MaxSide)], given =>
        from side in Range(given.Parameters["side"])
        from other in Range(given.Parameters["other"])
        where Explanations.PerimeterSide.Supports(2 * (side + other), side)
        select new Operands(2 * (side + other), side));

    /// <summary>
    /// A price cut by a percent (specs/039): <c>discount@1</c>, with the parameters <c>price</c> (<c>a</c>) and
    /// <c>percent</c> (<c>b</c>), enumerated in that order, keeping only the prices and percents it supports.
    /// </summary>
    public static SignedGenerator Discount() => new(QuestionForms.Discount, [("price", Explanations.Discount.MaxPrice), ("percent", 90)], given =>
        from price in Range(given.Parameters["price"])
        from percent in Range(given.Parameters["percent"])
        where Explanations.Discount.Supports(price, percent)
        select new Operands(price, percent));

    /// <summary>
    /// Finding the percent (specs/045): <c>find-percent@1</c>, with the parameters <c>whole</c> (<c>b</c>) and <c>part</c>
    /// (<c>a</c>), enumerated in that order, keeping only the wholes and parts it supports.
    /// </summary>
    public static SignedGenerator FindPercent() => new(QuestionForms.FindPercent, [("whole", Explanations.FindPercent.MaxWhole), ("part", Explanations.FindPercent.MaxWhole - 1)], given =>
        from whole in Range(given.Parameters["whole"])
        from part in Range(given.Parameters["part"])
        where Explanations.FindPercent.Supports(part, whole)
        select new Operands(part, whole));

    /// <summary>
    /// The probability of one draw (specs/057): <c>probability@1</c>, with the parameters <c>total</c>, all the balls, and
    /// <c>red</c> (<c>a</c>), enumerated in that order; the rest are blue (<c>b</c>).
    /// </summary>
    public static SignedGenerator Probability() => new(QuestionForms.Probability, [("total", Explanations.Probability.MaxTotal), ("red", Explanations.Probability.MaxTotal - Explanations.Probability.MinBalls)], given =>
        from total in Range(given.Parameters["total"])
        from red in Range(given.Parameters["red"])
        where Explanations.Probability.Supports(red, total - red)
        select new Operands(red, total - red));

    /// <summary>
    /// The whole from a part and its percent (specs/046): <c>percent-whole@1</c>, with the parameters <c>percent</c>
    /// (<c>b</c>) and <c>part</c> (<c>a</c>), enumerated in that order, keeping only the percents and parts it supports.
    /// </summary>
    public static SignedGenerator PercentWhole() => new(QuestionForms.PercentWhole, [("percent", 99), ("part", Explanations.PercentWhole.MaxWhole)], given =>
        from percent in Range(given.Parameters["percent"])
        from part in Range(given.Parameters["part"])
        where Explanations.PercentWhole.Supports(part, percent)
        select new Operands(part, percent));

    /// <summary>
    /// The percentage a price is cut by (specs/047): <c>cut-percent@1</c>, with the parameters <c>price</c> (<c>a</c>) and
    /// <c>now</c> (<c>b</c>), enumerated in that order, keeping only the prices it supports.
    /// </summary>
    public static SignedGenerator CutPercent() => new(QuestionForms.CutPercent, [("price", Explanations.CutPercent.MaxPrice), ("now", Explanations.CutPercent.MaxPrice)], given =>
        from price in Range(given.Parameters["price"])
        from now in Range(given.Parameters["now"])
        where Explanations.CutPercent.Supports(price, now)
        select new Operands(price, now));

    /// <summary>
    /// The percentage a price is raised by (specs/048): <c>rise-percent@1</c>, with the parameters <c>price</c> (<c>a</c>) and
    /// <c>now</c> (<c>b</c>), enumerated in that order, keeping only the prices it supports.
    /// </summary>
    public static SignedGenerator RisePercent() => new(QuestionForms.RisePercent, [("price", Explanations.RisePercent.MaxPrice), ("now", Explanations.RisePercent.MaxPrice)], given =>
        from price in Range(given.Parameters["price"])
        from now in Range(given.Parameters["now"])
        where Explanations.RisePercent.Supports(price, now)
        select new Operands(price, now));

    /// <summary>
    /// A price raised by a percent (specs/044): <c>markup@1</c>, with the parameters <c>price</c> (<c>a</c>) and
    /// <c>percent</c> (<c>b</c>), enumerated in that order, keeping only the prices and percents it supports.
    /// </summary>
    public static SignedGenerator Markup() => new(QuestionForms.Markup, [("price", Explanations.Markup.MaxPrice), ("percent", 100)], given =>
        from price in Range(given.Parameters["price"])
        from percent in Range(given.Parameters["percent"])
        where Explanations.Markup.Supports(price, percent)
        select new Operands(price, percent));

    /// <summary>
    /// The distance from a speed and a time (specs/052): <c>distance@1</c>, with the parameters <c>speed</c> (<c>a</c>) and
    /// <c>hours</c> (<c>b</c>), enumerated in that order, keeping only the speeds and hours it supports.
    /// </summary>
    public static SignedGenerator Distance() => new(QuestionForms.Distance, [("speed", Explanations.Distance.MaxSpeed), ("hours", Explanations.Distance.MaxHours)], given =>
        from speed in Range(given.Parameters["speed"])
        from hours in Range(given.Parameters["hours"])
        where Explanations.Distance.Supports(speed, hours)
        select new Operands(speed, hours));

    /// <summary>
    /// The slope of a line through two points (specs/053): <c>slope@1</c>, with the parameters <c>x</c> and <c>y</c>,
    /// the first point (<c>a</c>, <c>b</c>), <c>run</c>, how far the second point lies to the right, and <c>slope</c>,
    /// enumerated in that order. The second point is (<c>a + run</c>, <c>b + slope · run</c>); only the points it
    /// supports are kept.
    /// </summary>
    public static SignedGenerator Slope() => new(QuestionForms.Slope, [("x", Explanations.Slope.MaxCoordinate), ("y", Explanations.Slope.MaxCoordinate), ("run", Explanations.Slope.MaxRun), ("slope", Explanations.Slope.MaxSlope)], given =>
        from x in Range(given.Parameters["x"])
        from y in Range(given.Parameters["y"])
        from run in Range(given.Parameters["run"])
        from slope in Range(given.Parameters["slope"])
        where Explanations.Slope.Supports(x, y, x + run, y + slope * run)
        select new Operands(x, y, x + run, y + slope * run));

    /// <summary>
    /// The intercept of a line through two points (specs/055): <c>intercept@1</c>, with the parameters <c>x</c>, the first
    /// point's x, <c>run</c>, how far the second point lies to the right, <c>slope</c>, and <c>intercept</c>, where the
    /// line crosses the y axis, enumerated in that order. The points are (<c>x</c>, <c>intercept + slope · x</c>) and
    /// (<c>x + run</c>, <c>intercept + slope · (x + run)</c>); only the points it supports are kept.
    /// </summary>
    public static SignedGenerator Intercept() => new(QuestionForms.Intercept, [("x", Explanations.Intercept.MaxCoordinate), ("run", Explanations.Intercept.MaxRun), ("slope", Explanations.Intercept.MaxSlope), ("intercept", Explanations.Intercept.MaxCoordinate)], given =>
        from x in Range(given.Parameters["x"])
        from run in Range(given.Parameters["run"])
        from slope in Range(given.Parameters["slope"])
        from intercept in Range(given.Parameters["intercept"])
        where Explanations.Intercept.Supports(x, intercept + (slope * x), x + run, intercept + (slope * (x + run)))
        select new Operands(x, intercept + (slope * x), x + run, intercept + (slope * (x + run))));

    /// <summary>
    /// The range (specs/054): <c>range@1</c>, with the parameters <c>step</c>, which the numbers are multiples of, and
    /// <c>first</c>, <c>second</c>, <c>third</c>, and <c>fourth</c>, the numbers in the order the question gives them,
    /// enumerated in that order. A question that more than one step gives is kept where it first comes; ranges that give
    /// more than <see cref="Explanations.DataRange.PoolLimit"/> questions are refused, as for the mean.
    /// </summary>
    public static SignedGenerator DataRange() => new(QuestionForms.DataRange, [("step", 50), ("first", Explanations.DataRange.MaxValue), ("second", Explanations.DataRange.MaxValue), ("third", Explanations.DataRange.MaxValue), ("fourth", Explanations.DataRange.MaxValue)], given =>
    {
        var questions = (from step in Range(given.Parameters["step"])
            where step > 0
            from first in Range(given.Parameters["first"])
            where first % step == 0
            from second in Range(given.Parameters["second"])
            where second % step == 0
            from third in Range(given.Parameters["third"])
            where third % step == 0
            from fourth in Range(given.Parameters["fourth"])
            where fourth % step == 0 && Explanations.DataRange.Supports(first, second, third, fourth)
            select new Operands(first, second, third, fourth)).Distinct().Take(Explanations.DataRange.PoolLimit + 1).ToList();
        return questions.Count <= Explanations.DataRange.PoolLimit
            ? questions
            : throw new InvalidOperationException($"the ranges give more than the {Explanations.DataRange.PoolLimit} questions on the range the service's seeds cover.");
    });

    /// <summary>
    /// A term of a sequence that changes by the same amount each time (specs/058): <c>sequence@1</c>, with the parameters
    /// <c>first</c>, <c>change</c>, which is below 0 in a falling sequence, and <c>position</c>, the number of the term asked
    /// for, enumerated in that order. The question gives the first three terms. Bounds that give more than
    /// <see cref="Explanations.NumberSequence.PoolLimit"/> questions are refused, as for the mean.
    /// </summary>
    public static SignedGenerator NumberSequence() => new(QuestionForms.NumberSequence, [("first", Explanations.NumberSequence.MaxFirst), ("change", Explanations.NumberSequence.MaxChange), ("position", Explanations.NumberSequence.MaxPosition)], given =>
    {
        var questions = (from first in Range(given.Parameters["first"])
            from change in Range(given.Parameters["change"])
            from position in Range(given.Parameters["position"])
            where Explanations.NumberSequence.Supports(first, first + change, first + (2 * change), position)
            select new Operands(first, first + change, first + (2 * change), position)).Take(Explanations.NumberSequence.PoolLimit + 1).ToList();
        return questions.Count <= Explanations.NumberSequence.PoolLimit
            ? questions
            : throw new InvalidOperationException($"the bounds give more than the {Explanations.NumberSequence.PoolLimit} questions on a sequence the service's seeds cover.");
    });

    /// <summary>
    /// The median (specs/056): <c>median@1</c>, with the parameters <c>step</c>, which the numbers are multiples of, and
    /// <c>first</c>, <c>second</c>, <c>third</c>, and <c>fourth</c>, the numbers in the order the question gives them,
    /// enumerated in that order. A question that more than one step gives is kept where it first comes; ranges that give
    /// more than <see cref="Explanations.Median.PoolLimit"/> questions are refused, as for the mean.
    /// </summary>
    public static SignedGenerator Median() => new(QuestionForms.Median, [("step", 50), ("first", Explanations.Median.MaxValue), ("second", Explanations.Median.MaxValue), ("third", Explanations.Median.MaxValue), ("fourth", Explanations.Median.MaxValue)], given =>
    {
        var questions = (from step in Range(given.Parameters["step"])
            where step > 0
            from first in Range(given.Parameters["first"])
            where first % step == 0
            from second in Range(given.Parameters["second"])
            where second % step == 0
            from third in Range(given.Parameters["third"])
            where third % step == 0
            from fourth in Range(given.Parameters["fourth"])
            where fourth % step == 0 && Explanations.Median.Supports(first, second, third, fourth)
            select new Operands(first, second, third, fourth)).Distinct().Take(Explanations.Median.PoolLimit + 1).ToList();
        return questions.Count <= Explanations.Median.PoolLimit
            ? questions
            : throw new InvalidOperationException($"the ranges give more than the {Explanations.Median.PoolLimit} questions on the median the service's seeds cover.");
    });

    /// <summary>
    /// Going through one (specs/037): <c>unit-rate@1</c>, with the parameters <c>count</c> (<c>a</c>), <c>price</c>, the
    /// price of one, and <c>asked</c> (<c>c</c>), enumerated in that order; <c>b</c> is the count times the price.
    /// </summary>
    public static SignedGenerator UnitRate() => new(QuestionForms.UnitRate, [("count", Explanations.UnitRate.MaxCount), ("price", Explanations.UnitRate.MaxPrice), ("asked", Explanations.UnitRate.MaxAsked)], given =>
        from count in Range(given.Parameters["count"])
        from price in Range(given.Parameters["price"])
        from asked in Range(given.Parameters["asked"])
        where Explanations.UnitRate.Supports(count, count * price, asked)
        select new Operands(count, count * price, asked));

    /// <summary>
    /// Sharing in a ratio (specs/038): <c>ratio-share@1</c>, with the parameters <c>first</c> (<c>a</c>), <c>second</c>
    /// (<c>b</c>), and <c>part</c>, one part in kroner, enumerated in that order; <c>c</c> is the number of parts times
    /// the part.
    /// </summary>
    public static SignedGenerator RatioShare() => new(QuestionForms.RatioShare, [("first", Explanations.RatioShare.MaxShare), ("second", Explanations.RatioShare.MaxShare), ("part", Explanations.RatioShare.MaxPart)], given =>
        from first in Range(given.Parameters["first"])
        from second in Range(given.Parameters["second"])
        from part in Range(given.Parameters["part"])
        where Explanations.RatioShare.Supports(first, second, (first + second) * part)
        select new Operands(first, second, (first + second) * part));

    public static SignedGenerator CuboidVolume() => new(QuestionForms.CuboidVolume, [("length", Cuboid.MaxSide), ("width", Cuboid.MaxSide), ("height", Cuboid.MaxSide)], given =>
        from length in Range(given.Parameters["length"])
        from width in Range(given.Parameters["width"])
        from height in Range(given.Parameters["height"])
        where Cuboid.Supports(length, width, height)
        select new Operands(length, width, height));

    /// <summary>
    /// The mean (specs/033): <c>mean@1</c>, with the parameters <c>step</c>, which the numbers are multiples of, and
    /// <c>first</c>, <c>second</c>, and <c>third</c>, the numbers, enumerated in that order. A question that more than one
    /// step gives is kept where it first comes. Ranges that give more than <see cref="Explanations.Mean.PoolLimit"/>
    /// questions are refused as soon as the one past the limit comes, so a definition the content tool has not checked
    /// cannot make the service hold millions of them (PR 114 review).
    /// </summary>
    public static SignedGenerator Mean() => new(QuestionForms.Mean, [("step", 100), ("first", Explanations.Mean.MaxValue), ("second", Explanations.Mean.MaxValue), ("third", Explanations.Mean.MaxValue)], given =>
    {
        var questions = (from step in Range(given.Parameters["step"])
            where step > 0
            from first in Range(given.Parameters["first"])
            where first % step == 0
            from second in Range(given.Parameters["second"])
            where second % step == 0
            from third in Range(given.Parameters["third"])
            where third % step == 0 && Explanations.Mean.Supports(first, second, third)
            select new Operands(first, second, third)).Distinct().Take(Explanations.Mean.PoolLimit + 1).ToList();
        return questions.Count <= Explanations.Mean.PoolLimit
            ? questions
            : throw new InvalidOperationException($"the ranges give more than the {Explanations.Mean.PoolLimit} questions on the mean the service's seeds cover.");
    });

    /// <summary>
    /// Angles (specs/032): <c>missing-angle@1</c>, with the parameters <c>kind</c>, the figure (0 a line, 1 a triangle, 2 a
    /// point), <c>step</c>, which the angles given are multiples of, and <c>first</c> and <c>second</c>, the angles given,
    /// enumerated in that order. A line gives one angle, so only its <c>second</c> of 0 is kept. <c>a</c> and <c>b</c> are
    /// the angles, <c>c</c> the figure. A question that more than one step gives is kept where it first comes.
    /// </summary>
    public static SignedGenerator MissingAngle() => new(QuestionForms.MissingAngle, [("kind", Angles.Point), ("step", 90), ("first", Angles.MaxAngle), ("second", Angles.MaxAngle)], given =>
        (from kind in Range(given.Parameters["kind"])
        from step in Range(given.Parameters["step"])
        where step > 0
        from first in Range(given.Parameters["first"])
        where first % step == 0
        from second in Range(given.Parameters["second"])
        where second % step == 0 && Angles.Supports(first, second, kind)
        select new Operands(first, second, kind)).Distinct()); // steps 1 and 2 both give 30°: each question once (PR 113 review)

    /// <summary>
    /// Units of volume (specs/030): <c>volume-unit@1</c>, with the parameters of <see cref="LengthUnit"/>: <c>direction</c>,
    /// the exponents <c>large</c> and <c>small</c> of the two units in millilitres, 0 to 3, and <c>amount</c>, the volume in
    /// the larger unit, enumerated in that order.
    /// </summary>
    public static SignedGenerator VolumeUnit() => new(QuestionForms.VolumeUnit, [("direction", 1), ("large", 3), ("small", 3), ("amount", VolumeUnits.MaxAmount)], given =>
        from direction in Range(given.Parameters["direction"])
        from large in Range(given.Parameters["large"])
        from small in Range(given.Parameters["small"])
        from amount in Range(given.Parameters["amount"])
        let big = VolumeUnits.Unit(large)
        let little = VolumeUnits.Unit(small)
        where big > little && little > 0 && direction is 0 or 1
        let up = direction == 1
        let a = up ? amount * (big / little) : amount
        where VolumeUnits.Supports(a, up ? little : big, up ? big : little)
        select new Operands(a, up ? little : big, up ? big : little));

    /// <summary>
    /// A decimal plus a decimal (specs/061): <c>decimal-sum@1</c>, with the parameters <c>first</c> and <c>second</c>, both in
    /// hundredths, and <c>firstPlaces</c> and <c>secondPlaces</c>, how many decimals each is written with, enumerated by the
    /// first number, then the second. Bounds that give more than <see cref="Explanations.DecimalSum.PoolLimit"/> questions
    /// are refused, as for the mean.
    /// </summary>
    public static SignedGenerator DecimalSum() => Decimals(QuestionForms.DecimalSum, "adding", Explanations.DecimalSum.Supports);

    /// <summary>A decimal taken from a decimal (specs/062): <c>decimal-difference@1</c>, with the same parameters, order, and limit.</summary>
    public static SignedGenerator DecimalDifference() => Decimals(QuestionForms.DecimalDifference, "subtracting", Explanations.DecimalDifference.Supports);

    private static SignedGenerator Decimals(string form, string doing, Func<int, int, bool> supports) => new(form, [("first", Explanations.DecimalSum.MaxNumber), ("second", Explanations.DecimalSum.MaxNumber), ("firstPlaces", 2), ("secondPlaces", 2)], given =>
    {
        static bool Within(Bounds places, int n) => Explanations.DecimalSum.Places(n) >= places.Min && Explanations.DecimalSum.Places(n) <= places.Max;
        var questions = (from a in Range(given.Parameters["first"])
            where Within(given.Parameters["firstPlaces"], a)
            from b in Range(given.Parameters["second"])
            where Within(given.Parameters["secondPlaces"], b) && supports(a, b)
            select new Operands(a, b)).Take(Explanations.DecimalSum.PoolLimit + 1).ToList();
        return questions.Count <= Explanations.DecimalSum.PoolLimit
            ? questions
            : throw new InvalidOperationException($"the bounds give more than the {Explanations.DecimalSum.PoolLimit} questions on {doing} decimals the service's seeds cover.");
    });

    /// <summary>
    /// A decimal times a whole number or a decimal (specs/063): <c>decimal-product@1</c>, with the parameters <c>first</c> and
    /// <c>second</c>, both in hundredths, and <c>secondPlaces</c>, how many decimals the second has: 0 for a whole number and 1
    /// for tenths. Enumerated by the first number, then the second. There are never more than 2,200 questions.
    /// </summary>
    public static SignedGenerator DecimalProduct() => Tenths(QuestionForms.DecimalProduct, Explanations.DecimalProduct.Max, Explanations.DecimalProduct.Max, Explanations.DecimalProduct.Supports);

    /// <summary>
    /// A decimal divided by a whole number or a decimal (specs/064): <c>decimal-quotient@1</c>, with the same parameters and
    /// order. There are never more than 500 questions.
    /// </summary>
    public static SignedGenerator DecimalQuotient() => Tenths(QuestionForms.DecimalQuotient, Explanations.DecimalQuotient.MaxFirst, Explanations.DecimalQuotient.MaxSecond, Explanations.DecimalQuotient.Supports);

    /// <summary>
    /// A fraction as a decimal (specs/065): <c>fraction-decimal@1</c>, with the parameters <c>bottom</c> (<c>b</c>),
    /// <c>top</c> (<c>a</c>), <c>places</c>, 1 for tenths and 2 for hundredths, and <c>wholes</c>, 0 for a fraction below 1,
    /// enumerated by <c>b</c> and then <c>a</c>.
    /// </summary>
    public static SignedGenerator FractionDecimal() => new(
        QuestionForms.FractionDecimal,
        [("bottom", Explanations.FractionDecimal.MaxBottom), ("top", Explanations.FractionDecimal.MaxTop), ("places", 2), ("wholes", Explanations.FractionDecimal.MaxWholes)],
        given =>
            from b in Range(given.Parameters["bottom"])
            from a in Range(given.Parameters["top"])
            where Explanations.FractionDecimal.Supports(a, b)
            let places = Explanations.FractionDecimal.Places(b)
            where places >= given.Parameters["places"].Min && places <= given.Parameters["places"].Max
            where a / b >= given.Parameters["wholes"].Min && a / b <= given.Parameters["wholes"].Max
            select new Operands(a, b));

    /// <summary>
    /// A decimal as a fraction (specs/066): <c>decimal-fraction@1</c>, with the parameters <c>top</c> (<c>a</c>), <c>places</c>,
    /// 1 for tenths and 2 for hundredths, and <c>wholes</c>, 0 for a decimal below 1, enumerated by <c>places</c> and then
    /// <c>a</c>.
    /// </summary>
    public static SignedGenerator DecimalFraction() => new(
        QuestionForms.DecimalFraction,
        [("top", Explanations.DecimalFraction.MaxTop), ("places", 2), ("wholes", Explanations.DecimalFraction.MaxWholes)],
        given =>
            from places in Range(given.Parameters["places"])
            where places is 1 or 2
            let b = places == 1 ? 10 : Explanations.DecimalSum.One
            from a in Range(given.Parameters["top"])
            where Explanations.DecimalFraction.Supports(a, b)
            where a / b >= given.Parameters["wholes"].Min && a / b <= given.Parameters["wholes"].Max
            select new Operands(a, b));

    /// <summary>
    /// A decimal times 10 or 100 (specs/067): <c>decimal-shift@1</c>, with the parameters <c>first</c> (<c>a</c>, in
    /// hundredths), <c>places</c>, how many decimals it has, and <c>zeros</c>, 1 for 10 and 2 for 100, enumerated by
    /// <c>zeros</c> and then <c>a</c>. There are never more than 1980 questions.
    /// </summary>
    public static SignedGenerator DecimalShift() => new(QuestionForms.DecimalShift, [("first", Explanations.DecimalShift.MaxFirst), ("places", 2), ("zeros", 2)], given =>
        from zeros in Range(given.Parameters["zeros"])
        where zeros is 1 or 2
        let b = zeros == 1 ? Explanations.DecimalShift.Ten : Explanations.DecimalShift.Hundred
        from a in Range(given.Parameters["first"])
        let places = Explanations.DecimalSum.Places(a)
        where places >= given.Parameters["places"].Min && places <= given.Parameters["places"].Max && Explanations.DecimalShift.Supports(a, b)
        select new Operands(a, b));

    /// <summary>
    /// A number divided by 10 or 100 (specs/068): <c>place-quotient@1</c>, with the parameters <c>first</c> (<c>a</c>, in
    /// hundredths), <c>places</c>, how many decimals it has, none or one, and <c>zeros</c>, 1 for 10 and 2 for 100,
    /// enumerated by <c>zeros</c> and then <c>a</c>. There are never more than 2700 questions.
    /// </summary>
    public static SignedGenerator PlaceQuotient() => new(QuestionForms.PlaceQuotient, [("first", Explanations.PlaceQuotient.MaxFirst), ("places", 1), ("zeros", 2)], given =>
        from zeros in Range(given.Parameters["zeros"])
        where zeros is 1 or 2
        let b = zeros == 1 ? Explanations.DecimalShift.Ten : Explanations.DecimalShift.Hundred
        from a in Range(given.Parameters["first"])
        where Explanations.PlaceQuotient.Supports(a, b)
        let places = Explanations.PlaceQuotient.Decimals(a)
        where places >= given.Parameters["places"].Min && places <= given.Parameters["places"].Max
        select new Operands(a, b));

    /// <summary>
    /// A decimal to round (specs/069): <c>decimal-round@1</c>, with the parameters <c>number</c> (<c>a</c>, in hundredths),
    /// <c>places</c>, how many decimals it has, one or two, and <c>kept</c>, how many are left, none or one, enumerated by
    /// <c>kept</c> and then <c>a</c>. There are never more than 2592 questions.
    /// </summary>
    public static SignedGenerator DecimalRound() => new(QuestionForms.DecimalRound, [("number", DecimalRounding.MaxNumber), ("places", 2), ("kept", 1)], given =>
        from kept in Range(given.Parameters["kept"])
        where kept is 0 or 1
        let b = kept == 1 ? DecimalRounding.Tenth : Explanations.DecimalSum.One
        from a in Range(given.Parameters["number"])
        where DecimalRounding.Supports(a, b)
        let places = DecimalRounding.Decimals(a)
        where places >= given.Parameters["places"].Min && places <= given.Parameters["places"].Max
        select new Operands(a, b));

    /// <summary>
    /// A mixed number as one fraction (specs/070): <c>mixed-fraction@1</c>, with the parameters <c>wholes</c> (<c>a</c>) and
    /// <c>bottom</c> (<c>c</c>), enumerated in that order and then by the numerator <c>b</c>.
    /// </summary>
    public static SignedGenerator MixedFraction() => new(QuestionForms.MixedFraction, [("wholes", Explanations.MixedFraction.MaxWholes), ("bottom", Explanations.MixedFraction.MaxParts)], given =>
        from a in Range(given.Parameters["wholes"])
        from c in Range(given.Parameters["bottom"])
        from b in Enumerable.Range(1, Math.Max(c - 1, 0))
        where Explanations.MixedFraction.Supports(a, b, c)
        select new Operands(a, b, c));

    /// <summary>
    /// A fraction as a mixed number (specs/071): <c>fraction-mixed@1</c>, with the parameters <c>wholes</c> and <c>bottom</c>
    /// (<c>b</c>), enumerated in that order and then by the parts left over.
    /// </summary>
    public static SignedGenerator FractionMixed() => new(QuestionForms.FractionMixed, [("wholes", Explanations.MixedFraction.MaxWholes), ("bottom", Explanations.MixedFraction.MaxParts)], given =>
        from w in Range(given.Parameters["wholes"])
        from b in Range(given.Parameters["bottom"])
        from r in Enumerable.Range(1, Math.Max(b - 1, 0))
        where Explanations.MixedFraction.Supports(w, r, b)
        select new Operands((w * b) + r, b));

    /// <summary>
    /// A fraction in lowest terms (specs/072): <c>simplify-fraction@1</c>, with the parameters <c>factor</c>, the greatest common
    /// factor, and <c>bottom</c> (<c>b</c>), enumerated in that order and then by the numerator <c>a</c>.
    /// </summary>
    public static SignedGenerator SimplifyFraction() => new(QuestionForms.SimplifyFraction, [("factor", Explanations.SimplifyFraction.MaxFactor), ("bottom", Explanations.SimplifyFraction.MaxParts)], given =>
        from factor in Range(given.Parameters["factor"])
        from b in Range(given.Parameters["bottom"])
        from a in Enumerable.Range(1, Math.Max(b - 1, 0))
        where Explanations.SimplifyFraction.Supports(a, b) && Explanations.SimplifyFraction.Factor(a, b) == factor
        select new Operands(a, b));

    /// <summary>
    /// A whole number times a fraction (specs/073): <c>fraction-times@1</c>, with the parameters <c>times</c> (<c>a</c>),
    /// <c>top</c> (<c>b</c>), and <c>bottom</c> (<c>c</c>), enumerated in that order.
    /// </summary>
    public static SignedGenerator FractionTimes() => new(QuestionForms.FractionTimes, [("times", Explanations.FractionTimes.MaxTimes), ("top", Explanations.FractionTimes.MaxParts - 1), ("bottom", Explanations.FractionTimes.MaxParts)], given =>
        from a in Range(given.Parameters["times"])
        from b in Range(given.Parameters["top"])
        from c in Range(given.Parameters["bottom"])
        where Explanations.FractionTimes.Supports(a, b, c)
        select new Operands(a, b, c));

    /// <summary>
    /// A fraction divided by a whole number (specs/074): <c>fraction-share@1</c>, with the parameters <c>top</c> (<c>a</c>),
    /// <c>bottom</c> (<c>b</c>), <c>shares</c> (<c>c</c>), and <c>cut</c>, 1 when each part must be cut and 0 when the parts can be
    /// shared as they are, enumerated in that order.
    /// </summary>
    public static SignedGenerator FractionShare() => new(QuestionForms.FractionShare, [("top", Explanations.FractionShare.MaxParts - 1), ("bottom", Explanations.FractionShare.MaxParts), ("shares", Explanations.FractionShare.MaxShares), ("cut", 1)], given =>
        from a in Range(given.Parameters["top"])
        from b in Range(given.Parameters["bottom"])
        from c in Range(given.Parameters["shares"])
        where Explanations.FractionShare.Supports(a, b, c) && Range(given.Parameters["cut"]).Contains(Explanations.FractionShare.Cuts(a, c) ? 1 : 0)
        select new Operands(a, b, c));

    /// <summary>
    /// A whole number divided by a fraction (specs/075): <c>whole-by-fraction@1</c>, with the parameters <c>wholes</c>
    /// (<c>a</c>), <c>top</c> (<c>b</c>), <c>bottom</c> (<c>c</c>), and <c>rest</c>, 1 when parts are left over and 0 when the
    /// fraction fits a whole number of times, enumerated in that order.
    /// </summary>
    public static SignedGenerator WholeByFraction() => new(QuestionForms.WholeByFraction, [("wholes", Explanations.WholeByFraction.MaxWholes), ("top", Explanations.WholeByFraction.MaxParts - 1), ("bottom", Explanations.WholeByFraction.MaxParts), ("rest", 1)], given =>
        from a in Range(given.Parameters["wholes"])
        from b in Range(given.Parameters["top"])
        from c in Range(given.Parameters["bottom"])
        where Explanations.WholeByFraction.Supports(a, b, c) && Range(given.Parameters["rest"]).Contains(Explanations.WholeByFraction.Fits(a, b, c) ? 0 : 1)
        select new Operands(a, b, c));

    /// <summary>
    /// The area of a circle (specs/077): <c>circle-area@1</c>, with the parameters <c>length</c> (<c>a</c>) and <c>given</c>
    /// (<c>b</c>), 1 for the diameter and 2 for the radius, enumerated by <c>given</c> and then <c>length</c>.
    /// </summary>
    public static SignedGenerator CircleArea() => new(QuestionForms.CircleArea, [("length", Explanations.CircleArea.MaxDiameter), ("given", Explanations.CircleCircumference.Radius)], given =>
        from b in Range(given.Parameters["given"])
        from a in Range(given.Parameters["length"])
        where Explanations.CircleArea.Supports(a, b)
        select new Operands(a, b));

    /// <summary>
    /// A circle's diameter or radius from its circumference (specs/078): <c>circle-diameter@1</c>, with the parameters
    /// <c>diameter</c>, the circle's own, and <c>asked</c> (<c>b</c>), 1 for the diameter and 2 for the radius, enumerated by
    /// <c>asked</c> and then <c>diameter</c>. <c>a</c> is the circumference in hundredths.
    /// </summary>
    public static SignedGenerator CircleDiameter() => new(QuestionForms.CircleDiameter, [("diameter", Explanations.CircleMeasure.MaxDiameter), ("asked", Explanations.CircleCircumference.Radius)], given =>
        from b in Range(given.Parameters["asked"])
        from d in Range(given.Parameters["diameter"])
        let a = Explanations.CircleCircumference.Pi * d
        where Explanations.CircleMeasure.Supports(a, b)
        select new Operands(a, b));

    /// <summary>
    /// The volume of a cylinder (specs/079): <c>cylinder-volume@1</c>, with the parameters <c>length</c> (<c>a</c>), <c>height</c>
    /// (<c>b</c>), and <c>given</c> (<c>c</c>), 1 when <c>length</c> is the diameter and 2 when it is the radius, enumerated by
    /// <c>given</c>, <c>length</c>, and then <c>height</c>.
    /// </summary>
    public static SignedGenerator CylinderVolume() => new(QuestionForms.CylinderVolume, [("length", 2 * Explanations.Cylinder.MaxRadius), ("height", Explanations.Cylinder.MaxHeight), ("given", Explanations.CircleCircumference.Radius)], given =>
        from c in Range(given.Parameters["given"])
        from a in Range(given.Parameters["length"])
        from b in Range(given.Parameters["height"])
        where Explanations.Cylinder.Supports(a, b, c)
        select new Operands(a, b, c));

    /// <summary>
    /// The time from a distance and a speed (specs/080): <c>travel-time@1</c>, with the parameters <c>speed</c> (<c>b</c>) and
    /// <c>halves</c>, 1 for whole hours and 2 for half an hour more, enumerated by <c>halves</c>, <c>speed</c>, and then the
    /// distance (<c>a</c>).
    /// </summary>
    public static SignedGenerator TravelTime() => new(QuestionForms.TravelTime, [("speed", Explanations.TravelTime.MaxSpeed), ("halves", 2)], given =>
        from halves in Range(given.Parameters["halves"])
        from b in Range(given.Parameters["speed"])
        from half in Enumerable.Range(Explanations.TravelTime.MinHalves, Explanations.TravelTime.MaxHalves - Explanations.TravelTime.MinHalves + 1)
        where half % 2 == halves - 1 && half * b % 2 == 0 && Explanations.TravelTime.Supports(half * b / 2, b)
        select new Operands(half * b / 2, b));

    /// <summary>
    /// The speed from a distance and a time (specs/081): <c>travel-speed@1</c>, with the parameters <c>speed</c>, the answer, and
    /// <c>halves</c>, 1 for whole hours and 2 for half an hour more, enumerated by <c>halves</c>, <c>speed</c>, and then the time
    /// in half hours (<c>b</c>). The distance (<c>a</c>) follows from them.
    /// </summary>
    public static SignedGenerator TravelSpeed() => new(QuestionForms.TravelSpeed, [("speed", Explanations.TravelTime.MaxSpeed), ("halves", 2)], given =>
        from halves in Range(given.Parameters["halves"])
        from speed in Range(given.Parameters["speed"])
        from b in Enumerable.Range(Explanations.TravelTime.MinHalves, Explanations.TravelTime.MaxHalves - Explanations.TravelTime.MinHalves + 1)
        where b % 2 == halves - 1 && b * speed % 2 == 0 && Explanations.TravelSpeed.Supports(b * speed / 2, b)
        select new Operands(b * speed / 2, b));

    /// <summary>
    /// A length from the scale of a map or a drawing (specs/082): <c>map-scale@1</c>, with the parameters <c>paper</c>, the length
    /// on paper in cm, <c>scale</c> (<c>b</c>), and <c>asked</c> (<c>c</c>), 1 for the real length and 2 for the one on paper,
    /// enumerated by <c>asked</c>, <c>scale</c>, and then <c>paper</c>. <c>a</c> is the length the question gives.
    /// </summary>
    public static SignedGenerator MapScale() => new(QuestionForms.MapScale, [("paper", Explanations.MapScale.MaxPaper), ("scale", Explanations.MapScale.MaxScale), ("asked", Explanations.MapScale.Paper)], given =>
        from c in Range(given.Parameters["asked"])
        from b in Explanations.MapScale.Scales
        where Range(given.Parameters["scale"]).Contains(b)
        from paper in Range(given.Parameters["paper"])
        let a = Explanations.MapScale.Given(paper, b, c)
        where Explanations.MapScale.Supports(a, b, c)
        select new Operands(a, b, c));

    /// <summary>
    /// The interest on an amount (specs/083): <c>simple-interest@1</c>, with the parameters <c>amount</c> (<c>a</c>), <c>rate</c>
    /// (<c>b</c>), and <c>months</c> (<c>c</c>), enumerated by <c>amount</c>, <c>rate</c>, and then <c>months</c>.
    /// </summary>
    public static SignedGenerator SimpleInterest() => new(QuestionForms.SimpleInterest, [("amount", Explanations.SimpleInterest.MaxAmount), ("rate", Explanations.SimpleInterest.MaxRate), ("months", Explanations.SimpleInterest.MaxMonths)], given =>
        from a in Explanations.SimpleInterest.Amounts
        where Range(given.Parameters["amount"]).Contains(a)
        from b in Range(given.Parameters["rate"])
        from c in Range(given.Parameters["months"])
        where Explanations.SimpleInterest.Supports(a, b, c)
        select new Operands(a, b, c));

    /// <summary>
    /// The number of combinations (specs/084): <c>combinations@1</c>, with the parameters <c>first</c> (<c>a</c>), <c>second</c>
    /// (<c>b</c>), and <c>third</c> (<c>c</c>, 1 for two kinds of things), enumerated in that order.
    /// </summary>
    public static SignedGenerator Combinations() => new(QuestionForms.Combinations, [("first", Explanations.Combinations.MaxOfTwo), ("second", Explanations.Combinations.MaxOfTwo), ("third", Explanations.Combinations.MaxThird)], given =>
        from a in Range(given.Parameters["first"])
        from b in Range(given.Parameters["second"])
        from c in Range(given.Parameters["third"])
        where Explanations.Combinations.Supports(a, b, c)
        select new Operands(a, b, c));

    /// <summary>
    /// Powers of the same base multiplied or divided (specs/085): <c>power-rule@1</c>, with the parameters <c>base</c> (<c>a</c>),
    /// <c>first</c> (<c>b</c>), and <c>second</c> (<c>c</c>, negative to divide), enumerated in that order.
    /// </summary>
    public static SignedGenerator PowerRule() => new(QuestionForms.PowerRule, [("base", Explanations.PowerRule.MaxBase), ("first", Explanations.PowerRule.MaxExponent), ("second", Explanations.PowerRule.MaxExponent)], given =>
        from a in Range(given.Parameters["base"])
        from b in Range(given.Parameters["first"])
        from c in Range(given.Parameters["second"])
        where Explanations.PowerRule.Supports(a, b, c)
        select new Operands(a, b, c));

    /// <summary>
    /// Numbers in standard form (specs/086): <c>standard-form@1</c>, with the parameters <c>tenths</c> (<c>a</c>), <c>exponent</c>
    /// (<c>b</c>), and <c>find</c> (<c>c</c>), enumerated in that order.
    /// </summary>
    public static SignedGenerator StandardForm() => new(QuestionForms.StandardForm, [("tenths", Explanations.StandardForm.MaxTenths), ("exponent", Explanations.StandardForm.MaxExponent), ("find", Explanations.StandardForm.Exponent)], given =>
        from a in Range(given.Parameters["tenths"])
        from b in Range(given.Parameters["exponent"])
        from c in Range(given.Parameters["find"])
        where Explanations.StandardForm.Supports(a, b, c)
        select new Operands(a, b, c));

    /// <summary>
    /// Like terms (specs/087): <c>like-terms@1</c>, with the parameters <c>first</c> (<c>a</c>), <c>constant</c> (<c>b</c>), and
    /// <c>last</c> (<c>c</c>, negative to subtract), enumerated in that order.
    /// </summary>
    public static SignedGenerator LikeTerms() => new(QuestionForms.LikeTerms, [("first", Explanations.LikeTerms.MaxTiles), ("constant", Explanations.LikeTerms.MaxConstant), ("last", Explanations.LikeTerms.MaxTiles)], given =>
        from a in Range(given.Parameters["first"])
        from b in Range(given.Parameters["constant"])
        from c in Range(given.Parameters["last"])
        where Explanations.LikeTerms.Supports(a, b, c)
        select new Operands(a, b, c));

    /// <summary>
    /// Expanding brackets (specs/088): <c>expand-brackets@1</c>, with the parameters <c>factor</c> (<c>a</c>), <c>coefficient</c>
    /// (<c>b</c>), and <c>constant</c> (<c>c</c>, negative when it is subtracted), enumerated in that order.
    /// </summary>
    public static SignedGenerator ExpandBrackets() => new(QuestionForms.ExpandBrackets, [("factor", Explanations.ExpandBrackets.MaxFactor), ("coefficient", Explanations.ExpandBrackets.MaxCoefficient), ("constant", Explanations.ExpandBrackets.MaxConstant)], given =>
        from a in Range(given.Parameters["factor"])
        from b in Range(given.Parameters["coefficient"])
        from c in Range(given.Parameters["constant"])
        where Explanations.ExpandBrackets.Supports(a, b, c)
        select new Operands(a, b, c));

    /// <summary>
    /// A number outside brackets (specs/089): <c>factor-out@1</c>, with the parameters <c>factor</c>, the answer, and
    /// <c>constant</c> (<c>b</c>, negative when it is subtracted), enumerated in that order and then by the number before x, <c>a</c>.
    /// </summary>
    public static SignedGenerator FactorOut() => new(QuestionForms.FactorOut, [("factor", Explanations.FactorOut.MaxFactor), ("constant", Explanations.FactorOut.MaxNumber)], given =>
        from factor in Range(given.Parameters["factor"])
        from b in Range(given.Parameters["constant"])
        from left in Enumerable.Range(1, Explanations.FactorOut.MaxLeft)
        let a = factor * left
        where Explanations.FactorOut.Supports(a, b) && Explanations.FactorOut.Answer(a, b) == factor
        select new Operands(a, b));

    /// <summary>
    /// The growth factor of a change in percent (specs/090): <c>growth-factor@1</c>, with the parameters <c>percent</c>
    /// (<c>a</c>) and <c>direction</c> (<c>b</c>, 1 up and 2 down), enumerated in that order.
    /// </summary>
    public static SignedGenerator GrowthFactor() => new(QuestionForms.GrowthFactor, [("percent", Explanations.GrowthFactor.MaxPercent), ("direction", Explanations.GrowthFactor.Down)], given =>
        from a in Range(given.Parameters["percent"])
        from b in Range(given.Parameters["direction"])
        where Explanations.GrowthFactor.Supports(a, b)
        select new Operands(a, b));

    /// <summary>
    /// An amount after several years of growth (specs/091): <c>repeated-growth@1</c>, with the parameters <c>amount</c>
    /// (<c>a</c>), <c>rate</c> (<c>b</c>, below 0 for a fall), and <c>years</c> (<c>c</c>), enumerated in that order.
    /// </summary>
    public static SignedGenerator RepeatedGrowth() => new(QuestionForms.RepeatedGrowth, [("amount", Explanations.RepeatedGrowth.MaxAmount), ("rate", Explanations.RepeatedGrowth.MaxRate), ("years", Explanations.RepeatedGrowth.MaxYears)], given =>
        from a in Explanations.RepeatedGrowth.Amounts
        where Range(given.Parameters["amount"]).Contains(a)
        from b in Range(given.Parameters["rate"])
        from c in Range(given.Parameters["years"])
        where Explanations.RepeatedGrowth.Supports(a, b, c)
        select new Operands(a, b, c));

    /// <summary>
    /// Two equations with two unknowns (specs/092): <c>equation-pair@1</c>, with the parameters <c>first</c> (<c>a</c>),
    /// <c>second</c> (<c>b</c>, below 0 when y is subtracted), <c>total</c> (<c>c</c>), and <c>secondTotal</c> (<c>d</c>), enumerated in that order.
    /// </summary>
    public static SignedGenerator EquationPair() => new(QuestionForms.EquationPair, [("first", Explanations.EquationPair.MaxFirst), ("second", Explanations.EquationPair.MaxSecond), ("total", Explanations.EquationPair.MaxTotal), ("secondTotal", Explanations.EquationPair.MaxSecondTotal)], given =>
        from a in Range(given.Parameters["first"])
        from b in Range(given.Parameters["second"])
        from c in Range(given.Parameters["total"])
        from d in Range(given.Parameters["secondTotal"])
        where Explanations.EquationPair.Supports(a, b, c, d)
        select new Operands(a, b, c, d));

    /// <summary>
    /// Subtraction within 20 (specs/093): <c>take-away@1</c>, with the parameters <c>first</c> (<c>a</c>) and <c>left</c>, what is
    /// left when <c>b</c> is taken away, enumerated in that order.
    /// </summary>
    public static SignedGenerator TakeAway() => new(QuestionForms.TakeAway, [("first", Explanations.TakeAway.Max), ("left", Explanations.TakeAway.Max)], given =>
        from a in Range(given.Parameters["first"])
        from left in Range(given.Parameters["left"])
        where Explanations.TakeAway.Supports(a, a - left)
        select new Operands(a, a - left));

    /// <summary>
    /// Adding two-digit numbers (specs/094): <c>two-digit-sum@1</c>, with the parameters <c>first</c> (<c>a</c>), <c>ones</c>, what the
    /// ones come to, and <c>sum</c>, enumerated by the first number and the sum.
    /// </summary>
    public static SignedGenerator TwoDigitSum() => new(QuestionForms.TwoDigitSum, [("first", Explanations.TwoDigitSum.Max), ("ones", Explanations.TwoDigitSum.MaxOnes), ("sum", 2 * Explanations.TwoDigitSum.Max)], given =>
        from a in Range(given.Parameters["first"])
        from sum in Range(given.Parameters["sum"])
        where Explanations.TwoDigitSum.Supports(a, sum - a) && Range(given.Parameters["ones"]).Contains(Explanations.TwoDigitSum.Ones(a, sum - a))
        select new Operands(a, sum - a));

    /// <summary>
    /// Subtracting two-digit numbers (specs/095): <c>two-digit-difference@1</c>, with the parameters <c>first</c> (<c>a</c>),
    /// <c>missing</c>, how many ones <c>a</c> lacks to take away those of <c>b</c>, and <c>left</c>, enumerated by the first number
    /// and what is left.
    /// </summary>
    public static SignedGenerator TwoDigitDifference() => new(QuestionForms.TwoDigitDifference, [("first", Explanations.TwoDigitDifference.Max), ("missing", 9), ("left", Explanations.TwoDigitDifference.Max)], given =>
        from a in Range(given.Parameters["first"])
        from left in Range(given.Parameters["left"])
        where Explanations.TwoDigitDifference.Supports(a, a - left) && Range(given.Parameters["missing"]).Contains(Explanations.TwoDigitDifference.Missing(a, a - left))
        select new Operands(a, a - left));

    /// <summary>
    /// Multiplying two-digit numbers (specs/096): <c>two-digit-product@1</c>, with the parameters <c>first</c> (<c>a</c>), <c>times</c>
    /// (<c>b</c>), and <c>ones</c>, what the ones come to, enumerated by the two numbers.
    /// </summary>
    public static SignedGenerator TwoDigitProduct() => new(QuestionForms.TwoDigitProduct, [("first", Explanations.TwoDigitProduct.Max), ("times", Explanations.TwoDigitProduct.MaxTimes), ("ones", Explanations.TwoDigitProduct.MaxOnes)], given =>
        from a in Range(given.Parameters["first"])
        from b in Range(given.Parameters["times"])
        where Explanations.TwoDigitProduct.Supports(a, b) && Range(given.Parameters["ones"]).Contains(Explanations.TwoDigitProduct.Ones(a, b))
        select new Operands(a, b));

    /// <summary>
    /// Division with a remainder (specs/097): <c>division-remainder@1</c>, with the parameters <c>by</c> (<c>b</c>), <c>times</c>, how
    /// many times <c>b</c> goes into <c>a</c>, and <c>rest</c>, the remainder, enumerated in that order.
    /// </summary>
    public static SignedGenerator DivisionRemainder() => new(QuestionForms.DivisionRemainder, [("by", Explanations.DivisionRemainder.MaxBy), ("times", Explanations.DivisionRemainder.MaxTimes), ("rest", Explanations.DivisionRemainder.MaxRest)], given =>
        from b in Range(given.Parameters["by"])
        from times in Range(given.Parameters["times"])
        from rest in Range(given.Parameters["rest"])
        where rest < b && Explanations.DivisionRemainder.Supports((times * b) + rest, b)
        select new Operands((times * b) + rest, b));

    /// <summary>
    /// Dividing larger numbers (specs/098): <c>two-digit-quotient@1</c>, with the parameters <c>whole</c> (<c>a</c>), <c>by</c>
    /// (<c>b</c>), and <c>over</c>, how many tens are left when the tens of <c>a</c> are shared, enumerated by the two numbers.
    /// </summary>
    public static SignedGenerator TwoDigitQuotient() => new(QuestionForms.TwoDigitQuotient, [("whole", Explanations.TwoDigitQuotient.Max), ("by", Explanations.TwoDigitQuotient.MaxBy), ("over", Explanations.TwoDigitQuotient.MaxOver)], given =>
        from a in Range(given.Parameters["whole"])
        from b in Range(given.Parameters["by"])
        where Explanations.TwoDigitQuotient.Supports(a, b) && Range(given.Parameters["over"]).Contains(Explanations.TwoDigitQuotient.Over(a, b))
        select new Operands(a, b));

    /// <summary>
    /// Sides of similar triangles (specs/099): <c>similar-triangles@1</c>, with the parameters <c>side</c> and <c>other</c>, two sides of
    /// the smaller triangle, and <c>change</c>, how many tenths as large the second is, or below 0 how many times smaller, in tenths;
    /// enumerated in that order.
    /// </summary>
    public static SignedGenerator SimilarTriangles() => new(QuestionForms.SimilarTriangles, [("side", Explanations.SimilarTriangles.MaxSmall), ("other", Explanations.SimilarTriangles.MaxSmall), ("change", Explanations.SimilarTriangles.MaxChange)], given =>
        from side in Range(given.Parameters["side"])
        from other in Range(given.Parameters["other"])
        from change in Explanations.SimilarTriangles.Changes
        where Range(given.Parameters["change"]).Contains(change)
        let question = Explanations.SimilarTriangles.Sides(side, other, change)
        where question is not null && Explanations.SimilarTriangles.Supports(question.Value.A, question.Value.B, question.Value.C)
        select new Operands(question.Value.A, question.Value.B, question.Value.C));

    /// <summary>
    /// Multiplying two two-digit numbers (specs/100): <c>long-product@1</c>, with the parameters <c>first</c> (<c>a</c>) and
    /// <c>second</c> (<c>b</c>), enumerated in that order.
    /// </summary>
    public static SignedGenerator LongProduct() => new(QuestionForms.LongProduct, [("first", Explanations.LongProduct.Max), ("second", Explanations.LongProduct.Max)], given =>
        from a in Range(given.Parameters["first"])
        from b in Range(given.Parameters["second"])
        where Explanations.LongProduct.Supports(a, b)
        select new Operands(a, b));

    /// <summary>
    /// Expected numbers (specs/101): <c>expected-count@1</c>, with the parameters <c>red</c> (<c>a</c>), <c>blue</c> (<c>b</c>), and
    /// <c>draws</c> (<c>c</c>), enumerated in that order.
    /// </summary>
    public static SignedGenerator ExpectedCount() => new(QuestionForms.ExpectedCount, [("red", Explanations.ExpectedCount.MaxColour), ("blue", Explanations.ExpectedCount.MaxColour), ("draws", Explanations.ExpectedCount.MaxDraws)], given =>
        from a in Range(given.Parameters["red"])
        from b in Range(given.Parameters["blue"])
        from c in Range(given.Parameters["draws"])
        where Explanations.ExpectedCount.Supports(a, b, c)
        select new Operands(a, b, c));

    /// <summary>
    /// The angles of a polygon (specs/102): <c>polygon-angles@1</c>, with the parameters <c>sides</c> (<c>a</c>) and <c>known</c>
    /// (<c>b</c>: 0 for the sum, 1 for each of equal angles, or the degrees of all the angles but the last), enumerated in that order.
    /// </summary>
    public static SignedGenerator PolygonAngles() => new(QuestionForms.PolygonAngles, [("sides", Explanations.PolygonAngles.MaxSides), ("known", Explanations.PolygonAngles.MaxKnown)], given =>
        from a in Range(given.Parameters["sides"])
        from b in Range(given.Parameters["known"])
        where Explanations.PolygonAngles.Supports(a, b)
        select new Operands(a, b));

    /// <summary>
    /// A speed in another unit (specs/103): <c>speed-unit@1</c>, with the parameters <c>speed</c> (<c>a</c>) and <c>direction</c>
    /// (<c>b</c>, 1 to kilometres per hour and 2 to metres per second), enumerated in that order.
    /// </summary>
    public static SignedGenerator SpeedUnit() => new(QuestionForms.SpeedUnit, [("speed", Explanations.SpeedUnit.MaxKilometres), ("direction", Explanations.SpeedUnit.ToMetres)], given =>
        from a in Range(given.Parameters["speed"])
        from b in Range(given.Parameters["direction"])
        where Explanations.SpeedUnit.Supports(a, b)
        select new Operands(a, b));

    /// <summary>
    /// Where a line crosses the x-axis (specs/104): <c>line-zero@1</c>, with the parameters <c>slope</c> (<c>a</c>) and
    /// <c>constant</c> (<c>b</c>), enumerated in that order.
    /// </summary>
    public static SignedGenerator LineZero() => new(QuestionForms.LineZero, [("slope", Explanations.LineZero.MaxSlope), ("constant", Explanations.LineZero.MaxConstant)], given =>
        from a in Range(given.Parameters["slope"])
        from b in Range(given.Parameters["constant"])
        where Explanations.LineZero.Supports(a, b)
        select new Operands(a, b));

    /// <summary>
    /// An area in another unit (specs/106): <c>area-unit@1</c>, with the parameters <c>direction</c>, 0 to a smaller unit and 1 to a
    /// larger; <c>large</c>, the larger unit from 1 for cm² to 3 for m²; <c>steps</c>, how many units down the smaller is; and
    /// <c>amount</c>, how many of the larger unit it is, enumerated in that order.
    /// </summary>
    public static SignedGenerator AreaUnit() => new(QuestionForms.AreaUnit, [("direction", 1), ("large", 3), ("steps", 2), ("amount", AreaUnits.MaxAmount)], given =>
        from direction in Range(given.Parameters["direction"])
        from large in Range(given.Parameters["large"])
        from steps in Range(given.Parameters["steps"])
        from amount in Range(given.Parameters["amount"])
        where direction is 0 or 1 && steps >= 1 && large - steps >= 0 && amount is >= 1 and <= AreaUnits.MaxAmount
        let big = LengthUnits.Unit(large)
        let little = LengthUnits.Unit(large - steps)
        let q = direction == 1 ? new Operands(amount * AreaUnits.Squares(big, little), little, big) : new Operands(amount, big, little)
        where AreaUnits.Supports(q.A, q.B, q.C ?? 0)
        select q);

    /// <summary>
    /// The volume of a pyramid (specs/107): <c>pyramid-volume@1</c>, with the parameters <c>kind</c>, 0 for a square base and 1 for a longer
    /// one, both with a height that 3 divides, and 2 for any other height; then <c>length</c>, <c>width</c>, and <c>height</c>, enumerated in
    /// that order.
    /// </summary>
    public static SignedGenerator PyramidVolume() => new(QuestionForms.PyramidVolume, [("kind", 2), ("length", Pyramid.MaxSide), ("width", Pyramid.MaxSide), ("height", Pyramid.MaxHeight)], given =>
        from kind in Range(given.Parameters["kind"])
        from length in Range(given.Parameters["length"])
        from width in Range(given.Parameters["width"])
        from height in Range(given.Parameters["height"])
        where Pyramid.Supports(length, width, height) && Pyramid.Kind(length, width, height) == kind
        select new Operands(length, width, height));

    /// <summary>
    /// The circumference of a circle (specs/076): <c>circle-circumference@1</c>, with the parameters <c>length</c> (<c>a</c>) and
    /// <c>given</c> (<c>b</c>), 1 for the diameter and 2 for the radius, enumerated by <c>given</c> and then <c>length</c>.
    /// </summary>
    public static SignedGenerator CircleCircumference() => new(QuestionForms.CircleCircumference, [("length", Explanations.CircleCircumference.MaxDiameter), ("given", Explanations.CircleCircumference.Radius)], given =>
        from b in Range(given.Parameters["given"])
        from a in Range(given.Parameters["length"])
        where Explanations.CircleCircumference.Supports(a, b)
        select new Operands(a, b));

    private static SignedGenerator Tenths(string form, int maxFirst, int maxSecond, Func<int, int, bool> supports) => new(form, [("first", maxFirst), ("second", maxSecond), ("secondPlaces", 1)], given =>
        from a in Range(given.Parameters["first"])
        from b in Range(given.Parameters["second"])
        let places = b % Explanations.DecimalSum.One == 0 ? 0 : 1
        where places >= given.Parameters["secondPlaces"].Min && places <= given.Parameters["secondPlaces"].Max && supports(a, b)
        select new Operands(a, b));

    /// <summary>
    /// Units of time (specs/029): <c>time-unit@1</c>, with the parameters <c>direction</c> (0 down the ladder to the smaller
    /// unit, 1 up to the larger), <c>large</c>, the larger unit (1 a minute, 2 an hour, 3 a day) over the one below it, and
    /// <c>amount</c>, the time in the larger unit, enumerated in that order. <c>a</c> is the time in the unit <c>b</c>
    /// asked from, <c>c</c> the unit asked for.
    /// </summary>
    public static SignedGenerator TimeUnit() => new(QuestionForms.TimeUnit, [("direction", 1), ("large", 3), ("amount", TimeUnits.MaxAmount)], given =>
        from direction in Range(given.Parameters["direction"])
        from large in Range(given.Parameters["large"])
        from amount in Range(given.Parameters["amount"])
        let big = TimeUnits.Unit(large)
        where big > 1 && direction is 0 or 1
        let little = TimeUnits.Unit(large - 1) is > 0 and var below ? below : 1
        let up = direction == 1
        let a = up ? amount * (big / little) : amount
        where TimeUnits.Supports(a, up ? little : big, up ? big : little)
        select new Operands(a, up ? little : big, up ? big : little));

    public static SignedGenerator PlaceValue() => new(QuestionForms.PlaceValue, [("number", Explanations.PlaceValue.MaxNumber), ("digits", 3)], given =>
        from digits in Range(given.Parameters["digits"])
        from a in Range(given.Parameters["number"])
        let b = Explanations.PlaceValue.Place(digits)
        where Explanations.PlaceValue.Supports(a, b)
        select new Operands(a, b, Explanations.PlaceValue.Digit(a, b)));

    public static SignedGenerator Order(string form) => new(
        form,
        [("first", OrderOfOperations.MaxFirst), ("second", OrderOfOperations.MaxFactor), ("third", OrderOfOperations.MaxFactor)],
        given =>
            from a in Range(given.Parameters["first"])
            from b in Range(given.Parameters["second"])
            from c in Range(given.Parameters["third"])
            where OrderOfOperations.Supports(form, a, b, c)
            select new Operands(a, b, c));

    public string Name { get; }

    public int Version => 1;

    public (int A, int B) Generate(ExerciseDefinition definition, Seed seed)
    {
        var drawn = GenerateOperands(definition, seed);
        return (drawn.A, drawn.B);
    }

    public Operands GenerateOperands(ExerciseDefinition definition, Seed seed)
    {
        var pool = EnumerateOperands(definition);
        if (pool.Count == 0)
        {
            throw new InvalidOperationException($"{definition.Key} admits no question; the content check should have refused it.");
        }

        return pool[(int)BoundedSampler.NextBelow(new SplitMix64(seed), (ulong)pool.Count)];
    }

    public int PoolSize(ExerciseDefinition definition) => EnumerateOperands(definition).Count;

    public IReadOnlyList<(int A, int B)> Enumerate(ExerciseDefinition definition) => EnumerateOperands(definition).Select(q => (q.A, q.B)).ToList();

    /// <summary>The canonical enumeration: part of the contract; changing it is a new generator version.</summary>
    public IReadOnlyList<Operands> EnumerateOperands(ExerciseDefinition definition)
    {
        var key = ((IGenerator)this).Key;
        if (definition.Generator is null || definition.Generator.Key != key)
        {
            throw new ArgumentException($"{definition.Key} does not use {key}.", nameof(definition));
        }

        foreach (var (name, limit) in _parameters)
        {
            if (!definition.Generator.Parameters.TryGetValue(name, out var bounds))
            {
                throw new ArgumentException($"{definition.Key} must give {name} bounds.", nameof(definition));
            }

            if (bounds.Min < -limit || bounds.Max > limit)
            {
                throw new ArgumentException($"{definition.Key}: {name} runs {bounds.Min} to {bounds.Max}, beyond −{limit} to {limit}.", nameof(definition));
            }
        }

        foreach (var constraint in definition.Generator.Constraints ?? [])
        {
            if (!_constraints.Contains(constraint))
            {
                throw new ArgumentException($"{definition.Key}: {key} has no constraint {constraint}.", nameof(definition));
            }
        }

        var spec = definition.Generator;
        try
        {
            return _enumerations.GetValue(definition, _ => _questions(spec).ToList().AsReadOnly());
        }
        catch (InvalidOperationException refused)
        {
            // A generator that refuses its ranges says why; the definition is named here.
            throw new InvalidOperationException($"{definition.Key}: {refused.Message}", refused);
        }
    }

    private static IEnumerable<int> Range(Bounds bounds) => Enumerable.Range(bounds.Min, Math.Max(0, bounds.Max - bounds.Min + 1));
}
