namespace MathKX.Domain.Explanations;

/// <summary>
/// Units of time (specs/029 FR-001, FR-002): the time <c>a</c> in the unit <c>b</c>, written in the unit <c>c</c>. A unit
/// is given as its length in seconds: a second 1, a minute 60, an hour 3600, and a day 86 400. The two units stand next
/// to each other on the ladder, so they are 60 or 24 apart, and the answer is whole: <c>a · b / c</c>. The time in the
/// larger of the two units, the generator's <c>amount</c>, is from <see cref="MinAmount"/> to <see cref="MaxAmount"/>.
/// </summary>
public static class TimeUnits
{
    public const int MaxAmount = 100;

    /// <summary>At least 2 of the larger unit: 1 hour in minutes is the fact the ladder and the help state, so it is never asked.</summary>
    public const int MinAmount = 2;

    /// <summary>The ladder of units, from the top: day, hour, minute, second.</summary>
    public static readonly IReadOnlyList<int> Ladder = [86_400, 3600, 60, 1];

    /// <summary>The larger unit of the generator's <c>large</c>, 1 to 3: a minute, an hour, or a day; the smaller is the one below it.</summary>
    public static int Unit(int large) => large is >= 1 and <= 3 ? Ladder[3 - large] : 0;

    public static bool IsUnit(int unit) => unit is 1 or 60 or 3600 or 86_400;

    /// <summary>The unit's language-neutral name, which the app turns into words: <c>s</c>, <c>min</c>, <c>h</c>, or <c>d</c>.</summary>
    public static string Name(int unit) => unit switch
    {
        1 => "s",
        60 => "min",
        3600 => "h",
        86_400 => "d",
        _ => throw new ArgumentOutOfRangeException(nameof(unit), unit, "not a unit of time"),
    };

    /// <summary>How many of the smaller unit make one of the larger: 60 or 24.</summary>
    public static int Factor(int b, int c) => b > c ? b / c : c / b;

    /// <summary>Whether two units stand next to each other on the ladder.</summary>
    private static bool Adjacent(int b, int c)
    {
        var (i, j) = (Ladder.ToList().IndexOf(b), Ladder.ToList().IndexOf(c));
        return i >= 0 && j >= 0 && Math.Abs(i - j) == 1;
    }

    /// <summary>Whether the numbers make a question: two units next to each other, and a whole time in each, from <see cref="MinAmount"/> to <see cref="MaxAmount"/> in the larger.</summary>
    public static bool Supports(int a, int b, int c)
    {
        if (!IsUnit(b) || !IsUnit(c) || !Adjacent(b, c) || a < 1)
        {
            return false;
        }

        var factor = Factor(b, c);
        return b > c ? a is >= MinAmount and <= MaxAmount : a % factor == 0 && a / factor is >= MinAmount and <= MaxAmount;
    }

    /// <summary>Down the ladder to a smaller unit, the number grows: times the factor. Up to a larger one, divided by it.</summary>
    public static int Answer(int a, int b, int c) => b > c ? a * Factor(b, c) : a / Factor(b, c);

    /// <summary>
    /// The code of a wrong answer (specs/029 FR-004): the number unchanged; the other way, divided where it should be
    /// multiplied or the other way round; or the right way with 100 or 10, as if there were 100 minutes in an hour.
    /// </summary>
    public static string Slip(int a, int b, int c, long v)
    {
        if (v == a)
        {
            return "same";
        }

        var down = b > c;
        var factor = Factor(b, c);
        var reversed = down ? a % factor == 0 && v == a / factor : v == (long)a * factor;
        if (reversed)
        {
            return "wrongWay";
        }

        foreach (var f in new[] { 10, 100 })
        {
            var tens = down ? v == (long)a * f : a % f == 0 && v == a / f;
            if (tens)
            {
                return "decimal";
            }
        }

        return "generic";
    }
}
