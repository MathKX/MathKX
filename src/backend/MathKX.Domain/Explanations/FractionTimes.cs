using System.Globalization;

namespace MathKX.Domain.Explanations;

/// <summary>
/// A whole number times a fraction (specs/073 FR-001, FR-002): <c>a · b/c</c>, as 3 · 2/5, answered with 6/5 or any fraction
/// equal to it. Two times two parts is not asked: there, adding gives the right answer by chance.
/// </summary>
public static class FractionTimes
{
    public const int MinTimes = 2;
    public const int MaxTimes = 6;
    public const int MinParts = 2;
    public const int MaxParts = 10;

    /// <summary>From 2 to 6 times a proper fraction in lowest terms, in at most tenths, whose product is not a whole number.</summary>
    public static bool Supports(int a, int b, int c) =>
        a is >= MinTimes and <= MaxTimes && c is >= MinParts and <= MaxParts && b >= 1 && b < c && CommonFactors.Gcd(b, c) == 1 && a % c != 0 && (a, b) != (2, 2);

    /// <summary>The product as the help writes it, only the numerator multiplied.</summary>
    public static (int Numerator, int Denominator) Answer(int a, int b, int c) => (a * b, c);

    /// <summary>The product in lowest terms.</summary>
    public static (int Numerator, int Denominator) Lowest(int a, int b, int c)
    {
        var shared = CommonFactors.Gcd(a * b, c);
        return (a * b / shared, c / shared);
    }

    /// <summary>The question in running text, <c>3 · 2/5</c>.</summary>
    public static string Written(int a, int b, int c) => string.Create(CultureInfo.InvariantCulture, $"{a} · {b}/{c}");

    /// <summary>
    /// The code of a wrong answer (specs/073 FR-001). The number of parts alone, as 6 for 3 · 2/5, is <c>count</c>. By value, the
    /// fraction itself, which both its numbers multiplied give, as 6/15, is <c>both</c>, and only the denominator multiplied, as
    /// 2/15, <c>denominator</c>; the whole number added to the numerator, as 5/5, is <c>added</c>, by the numbers written; and by
    /// value, the whole number and the fraction added, as 17/5, is <c>sum</c>, and the answer upside down <c>flipped</c>.
    /// </summary>
    public static string Slip(int a, int b, int c, long numerator, int? denominator)
    {
        if (denominator is null && numerator == a * b)
        {
            return "count";
        }

        // Any other whole number has a value too: 3 is 3/1, as 1/3 upside down.
        var d = denominator ?? 1;
        bool Is(long top, long bottom) => (Int128)numerator * bottom == (Int128)top * d;
        return Is(b, c) ? "both"
            : Is(b, a * c) ? "denominator"
            : (numerator, d) == (a + b, c) ? "added"
            : Is((a * c) + b, c) ? "sum"
            : Is(c, a * b) ? "flipped"
            : "generic";
    }
}
