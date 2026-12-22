namespace MathKX.Domain.Explanations;

/// <summary>
/// <c>a/b : c/d</c> (specs/060 FR-001, FR-002): how many times the second fraction fits in the first. Both are proper and
/// in lowest terms, with denominators from <see cref="MinParts"/> to <see cref="MaxParts"/> and a common denominator of at
/// most <see cref="MaxCommon"/>, so two bars can show them. The answer is none of the numbers or fractions the working
/// shows before its last step, and never 1.
/// </summary>
public static class FractionQuotient
{
    public const int MinParts = 2;
    public const int MaxParts = 8;
    public const int MaxCommon = 24;

    public static bool Supports(int a, int b, int c, int d)
    {
        if (!Proper(a, b) || !Proper(c, d) || (a, b) == (c, d) || UnlikeFractions.Common(b, d) > MaxCommon)
        {
            return false;
        }

        var (parts, first, second) = UnlikeFractions.Rewritten(a, b, c, d);
        // A whole answer among the numbers shown, as 6 in 3/4 = 6/8 and 1/8; or the second fraction itself, as 1/4 : 1/2.
        return first % second == 0
            ? !new[] { a, b, c, d, parts, first, second }.Contains(first / second)
            : first * d != second * c;
    }

    /// <summary>
    /// How finely the common denominator cuts the two fractions' parts: into how many it cuts each part of the first, times
    /// the same for the second. 1 when the denominators are the same, and 2 to 4 when one goes into the other.
    /// </summary>
    public static int Cuts(int b, int d)
    {
        var parts = UnlikeFractions.Common(b, d);
        return parts / b * (parts / d);
    }

    /// <summary>The quotient as the help writes it: the first number of equal parts over the second, or a whole number over 1.</summary>
    public static (int Numerator, int Denominator) Answer(int a, int b, int c, int d)
    {
        var (_, first, second) = UnlikeFractions.Rewritten(a, b, c, d);
        return first % second == 0 ? (first / second, 1) : (first, second);
    }

    /// <summary>
    /// The code of a wrong answer (specs/060 FR-001), by its value, simplified or not: the fractions multiplied; the second
    /// divided by the first; only the numerators divided, when the denominators differ; or the common denominator kept
    /// under the right number. None is ever right.
    /// </summary>
    public static string Slip(int a, int b, int c, int d, long numerator, int? denominator)
    {
        bool Is(int top, int bottom) => (Int128)numerator * bottom == (Int128)top * (denominator ?? 1);
        var (parts, first, second) = UnlikeFractions.Rewritten(a, b, c, d);
        return Is(a * c, b * d) ? "product"
            : Is(second, first) ? "flipped"
            : b != d && Is(a, c) ? "numerators"
            : Is(first, second * parts) ? "kept"
            : "generic";
    }

    private static bool Proper(int top, int bottom) => bottom is >= MinParts and <= MaxParts && top >= 1 && top < bottom && CommonFactors.Gcd(top, bottom) == 1;
}
