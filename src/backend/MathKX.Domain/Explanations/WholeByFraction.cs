using System.Globalization;

namespace MathKX.Domain.Explanations;

/// <summary>
/// A whole number divided by a fraction (specs/075 FR-001, FR-002): <c>a : b/c</c>, as 4 : 2/3, how many times the fraction
/// fits in the wholes. Every whole is cut in <c>c</c>, which makes <c>a · c</c> parts, and the fraction is <c>b</c> of them. The
/// answer is a whole number when they go evenly, as 6, and otherwise a fraction, as 8/3 for 2 : 3/4. The numerator is never
/// the whole number itself, as the parts would then answer the question by themselves.
/// </summary>
public static class WholeByFraction
{
    public const int MinWholes = 2;
    public const int MaxWholes = 10;
    public const int MinParts = 2;
    public const int MaxParts = 10;

    /// <summary>As many parts as one bar can show.</summary>
    public const int MaxAll = 40;

    /// <summary>A whole number from 2 to 10 divided by a proper fraction in lowest terms, with at most 40 parts in all.</summary>
    public static bool Supports(int a, int b, int c) =>
        a is >= MinWholes and <= MaxWholes && c is >= MinParts and <= MaxParts && b >= 1 && b < c && a != b && a * c <= MaxAll && CommonFactors.Gcd(b, c) == 1;

    /// <summary>Whether the fraction fits a whole number of times.</summary>
    public static bool Fits(int a, int b, int c) => a * c % b == 0;

    /// <summary>The quotient as the help writes it: the parts over the numerator, or a whole number over 1.</summary>
    public static (int Numerator, int Denominator) Answer(int a, int b, int c) => Fits(a, b, c) ? (a * c / b, 1) : (a * c, b);

    /// <summary>The quotient in lowest terms.</summary>
    public static (int Numerator, int Denominator) Lowest(int a, int b, int c)
    {
        var (top, bottom) = Answer(a, b, c);
        var shared = CommonFactors.Gcd(top, bottom);
        return (top / shared, bottom / shared);
    }

    /// <summary>The question in running text, <c>4 : 2/3</c>.</summary>
    public static string Written(int a, int b, int c) => string.Create(CultureInfo.InvariantCulture, $"{a} : {b}/{c}");

    /// <summary>
    /// The code of a wrong answer (specs/075 FR-001), by its value, simplified or not. For 2 : 3/4, all the parts, 8, is
    /// <c>parts</c>; the numbers multiplied, 6/4, <c>multiplied</c>; divided by the numerator alone, 2/3, <c>numerator</c>; the
    /// fraction divided by the whole number, 3/8, <c>flipped</c>; the fraction taken away, 5/4, <c>subtracted</c>; the whole times
    /// it fits, 2, <c>wholes</c>; and those with the parts left over as parts of a whole, 2 + 2/4 = 10/4, <c>remainder</c>.
    /// </summary>
    public static string Slip(int a, int b, int c, long numerator, int? denominator)
    {
        bool Is(long top, long bottom) => (Int128)numerator * bottom == (Int128)top * (denominator ?? 1);
        var all = a * c;
        return b > 1 && Is(all, 1) ? "parts"
            : Is(a * b, c) ? "multiplied"
            : Is(a, b) ? "numerator"
            : Is(b, all) ? "flipped"
            : Is(all - b, c) ? "subtracted"
            : !Fits(a, b, c) && Is(all / b, 1) ? "wholes"
            : !Fits(a, b, c) && Is((all / b * c) + (all % b), c) ? "remainder"
            : "generic";
    }
}
