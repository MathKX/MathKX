using System.Globalization;

namespace MathKX.Domain.Explanations;

/// <summary>
/// A fraction divided by a whole number (specs/074 FR-001, FR-002): <c>a/b : c</c>, as 3/4 : 2, answered with 3/8 or any
/// fraction equal to it. When <c>c</c> goes into <c>a</c>, the parts are shared as they are, as 6/7 : 3 = 2/7; otherwise each
/// part is cut in <c>c</c>. Two questions a slip would answer right by chance are not asked: 1/2 : 2, where 2 + 2 is also
/// 2 · 2, and four parts divided by 2, where 4 − 2 is also 4 : 2.
/// </summary>
public static class FractionShare
{
    public const int MinParts = 2;
    public const int MaxParts = 10;
    public const int MinShares = 2;
    public const int MaxShares = 5;

    /// <summary>A proper fraction in lowest terms, in at most tenths, divided by a whole number from 2 to 5.</summary>
    public static bool Supports(int a, int b, int c) =>
        b is >= MinParts and <= MaxParts && c is >= MinShares and <= MaxShares && a >= 1 && a < b && CommonFactors.Gcd(a, b) == 1 && (a, c) != (4, 2) && (b, c) != (2, 2);

    /// <summary>Whether each part must be cut, as the numerator cannot be shared equally.</summary>
    public static bool Cuts(int a, int c) => a % c != 0;

    /// <summary>The quotient as the help writes it: the numerator shared, or the denominator multiplied.</summary>
    public static (int Numerator, int Denominator) Answer(int a, int b, int c) => Cuts(a, c) ? (a, b * c) : (a / c, b);

    /// <summary>The quotient in lowest terms.</summary>
    public static (int Numerator, int Denominator) Lowest(int a, int b, int c)
    {
        var (top, bottom) = Answer(a, b, c);
        var shared = CommonFactors.Gcd(top, bottom);
        return (top / shared, bottom / shared);
    }

    /// <summary>The question in running text, <c>3/4 : 2</c>.</summary>
    public static string Written(int a, int b, int c) => string.Create(CultureInfo.InvariantCulture, $"{a}/{b} : {c}");

    /// <summary>
    /// The code of a wrong answer (specs/074 FR-001). The number of parts alone, as 3 for 3/4 : 2, is <c>count</c>. By value,
    /// the fraction multiplied, as 6/4, is <c>multiplied</c>, and the fraction itself, which both its numbers multiplied give, as
    /// 6/8, <c>same</c>. By the numbers written, the whole number taken from the numerator, as 1/4, or 0/3 for 2/3 : 2, is <c>subtracted</c>, and
    /// added to the denominator, as 3/6, <c>added</c>. By value, the answer upside down is <c>flipped</c>.
    /// </summary>
    public static string Slip(int a, int b, int c, long numerator, int? denominator)
    {
        var d = denominator ?? 1;
        bool Is(long top, long bottom) => (Int128)numerator * bottom == (Int128)top * d;
        return (numerator, d) == (Answer(a, b, c).Numerator, 1) ? "count"
            : Is(a * c, b) ? "multiplied"
            : Is(a, b) ? "same"
            : (numerator, d) == (a - c, b) ? "subtracted"
            : (numerator, d) == (a, b + c) ? "added"
            : Is(b * c, a) ? "flipped"
            : "generic";
    }
}
