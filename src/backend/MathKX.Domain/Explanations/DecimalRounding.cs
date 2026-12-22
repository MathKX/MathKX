namespace MathKX.Domain.Explanations;

/// <summary>
/// A decimal rounded to the nearest tenth or whole number (specs/069 FR-001, FR-002). The number <c>a</c> and the place
/// <c>b</c> are whole numbers of hundredths, so a tenth is 10 and a whole number 100. A number exactly halfway rounds up.
/// </summary>
public static class DecimalRounding
{
    public const int Tenth = 10;

    /// <summary>99.9 in hundredths.</summary>
    public const int MaxNumber = 9990;
    private const int MaxDigits = 999;

    /// <summary>
    /// A number above the place, with at most three digits, that has a decimal to round away: two decimals to the nearest
    /// tenth, and one or two to the nearest whole number.
    /// </summary>
    public static bool Supports(int a, int b) =>
        b is Tenth or DecimalSum.One && a > b && a <= MaxNumber && a % b != 0 && (a <= MaxDigits || a % 10 == 0);

    /// <summary>How many decimals the number has: one or two.</summary>
    public static int Decimals(int a) => a % 10 == 0 ? 1 : 2;

    /// <summary>How many decimals are left: none for a whole number, and one for a tenth.</summary>
    public static int Kept(int b) => b == Tenth ? 1 : 0;

    public static int Lower(int a, int b) => a / b * b;

    public static int Upper(int a, int b) => Lower(a, b) + b;

    public static int Half(int a, int b) => Lower(a, b) + (b / 2);

    /// <summary>The nearest multiple of the place in hundredths, halfway rounding up.</summary>
    public static int Answer(int a, int b) => a >= Half(a, b) ? Upper(a, b) : Lower(a, b);

    /// <summary>
    /// The code of a wrong answer (specs/069 FR-001), by its value: rounded down from exactly halfway is <c>half</c>; rounded
    /// to the nearest tenth first and then to the nearest whole number, as 3.46 to 3.5 to 4, <c>chained</c>; the other
    /// neighbour <c>wrongWay</c>; the number itself <c>unchanged</c>; rounded to the other place <c>place</c>; and the right
    /// digits with the point elsewhere <c>point</c>. None is ever right.
    /// </summary>
    public static string Slip(int a, int b, decimal value)
    {
        var got = value * DecimalSum.One;
        if (got == Lower(a, b) && a == Half(a, b))
        {
            return "half";
        }

        if (b == DecimalSum.One && got == Answer(Answer(a, Tenth), b))
        {
            return "chained";
        }

        return got == Lower(a, b) || got == Upper(a, b) ? "wrongWay"
            : got == a ? "unchanged"
            : got == Answer(a, b == Tenth ? DecimalSum.One : Tenth) ? "place"
            : DecimalSum.SameDigits(value, Answer(a, b)) ? "point"
            : "generic";
    }
}
