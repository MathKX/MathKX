namespace MathKX.Domain.Explanations;

/// <summary>
/// Units of length (specs/028 FR-001, FR-002): the length <c>a</c> in the unit <c>b</c>, written in the unit <c>c</c>. A
/// unit is given as its length in millimetres: mm 1, cm 10, dm 100, m 1000, and km 1 000 000. The two units differ by
/// 10, 100, or 1000, so kilometres go to metres only, and the answer is whole: <c>a · b / c</c>. The length in the larger
/// of the two units, the generator's <c>amount</c>, is from <see cref="MinAmount"/> to <see cref="MaxAmount"/>.
/// </summary>
public static class LengthUnits
{
    public const int MaxAmount = 1000;

    /// <summary>
    /// At least 2 of the larger unit: 1 m in cm is the fact the ladder's step and the help's second step state, and the
    /// lesson lists, so it is never asked (PR 109 review).
    /// </summary>
    public const int MinAmount = 2;

    /// <summary>The ladder of units, from the top: km, m, dm, cm, mm.</summary>
    public static readonly IReadOnlyList<int> Ladder = [1_000_000, 1000, 100, 10, 1];

    /// <summary>The unit of the generator's exponents: 10 to that power in millimetres, for the units in use.</summary>
    public static int Unit(int exponent) => exponent switch { 0 => 1, 1 => 10, 2 => 100, 3 => 1000, 6 => 1_000_000, _ => 0 };

    public static bool IsUnit(int unit) => unit is 1 or 10 or 100 or 1000 or 1_000_000;

    /// <summary>The unit's symbol, the same in every language the platform speaks.</summary>
    public static string Symbol(int unit) => unit switch
    {
        1 => "mm",
        10 => "cm",
        100 => "dm",
        1000 => "m",
        1_000_000 => "km",
        _ => throw new ArgumentOutOfRangeException(nameof(unit), unit, "not a unit of length"),
    };

    /// <summary>How many of the smaller unit make one of the larger: 10, 100, or 1000.</summary>
    public static int Factor(int b, int c) => b > c ? b / c : c / b;

    /// <summary>Whether the numbers make a question: two units 10, 100, or 1000 apart, and a whole length in each, at most <see cref="MaxAmount"/> in the larger.</summary>
    public static bool Supports(int a, int b, int c)
    {
        if (!IsUnit(b) || !IsUnit(c) || b == c || a < 1)
        {
            return false;
        }

        var factor = Factor(b, c);
        if (factor > 1000)
        {
            return false;
        }

        return b > c ? a is >= MinAmount and <= MaxAmount : a % factor == 0 && a / factor is >= MinAmount and <= MaxAmount;
    }

    /// <summary>Down the ladder to a smaller unit, the number grows: times the factor. Up to a larger one, divided by it.</summary>
    public static int Answer(int a, int b, int c) => b > c ? a * Factor(b, c) : a / Factor(b, c);

    /// <summary>
    /// The code of a wrong answer (specs/028 FR-004): the number unchanged; the other way, divided where it should be
    /// multiplied or the other way round; or the right way with another factor, such as 10 for 100 from m to cm.
    /// </summary>
    public static string Slip(int a, int b, int c, long v)
    {
        if (v == a)
        {
            return "same";
        }

        var down = b > c;
        var factor = Factor(b, c);
        foreach (var f in new[] { 10, 100, 1000 })
        {
            var reversed = down ? a % f == 0 && v == a / f : v == (long)a * f;
            if (reversed)
            {
                return "wrongWay";
            }
        }

        foreach (var f in new[] { 10, 100, 1000 }.Where(f => f != factor))
        {
            var other = down ? v == (long)a * f : a % f == 0 && v == a / f;
            if (other)
            {
                return "factor";
            }
        }

        return "generic";
    }
}
