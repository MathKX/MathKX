namespace MathKX.Domain.Explanations;

/// <summary>
/// A fraction in lowest terms (specs/072 FR-001, FR-002): <c>a/b</c>, below 1, as 8/12, answered with 2/3 and with no other
/// fraction equal to it.
/// </summary>
public static class SimplifyFraction
{
    /// <summary>The most parts the bar is drawn with.</summary>
    public const int MaxParts = 36;
    public const int MinFactor = 2;
    public const int MaxFactor = 12;

    /// <summary>A proper fraction in at most 36 parts, whose greatest common factor is from 2 to 12.</summary>
    public static bool Supports(int a, int b) => a >= 1 && a < b && b <= MaxParts && Factor(a, b) is >= MinFactor and <= MaxFactor;

    /// <summary>The greatest common factor, which both numbers are divided by.</summary>
    public static int Factor(int a, int b) => CommonFactors.Gcd(a, b);

    public static (int Numerator, int Denominator) Answer(int a, int b) => (a / Factor(a, b), b / Factor(a, b));

    /// <summary>
    /// The code of a wrong answer (specs/072 FR-001), where a common factor is one other than 1. As much as the fraction, but not
    /// in lowest terms, is <c>partly</c> with fewer parts, as 4/6 for 8/12, and <c>kept</c> with as many or more; a common factor
    /// alone is <c>factor</c>; by the numbers written, only one of them divided by a common factor, as 2/12, is <c>oneSide</c>;
    /// by value, the fraction upside down <c>flipped</c>, also as a whole number, as 3 for 8/24; and by the numbers written, both divided, but by different common
    /// factors, as 4/3, <c>different</c>, and a common factor subtracted from both, as 4/8, <c>subtracted</c>.
    /// </summary>
    public static string Slip(int a, int b, long numerator, int? denominator)
    {
        int[] shared = CommonFactors.Factors(Factor(a, b)).Where(k => k > 1).ToArray();
        if (denominator is not int d)
        {
            return shared.Any(k => k == numerator) ? "factor" : (Int128)numerator * a == b ? "flipped" : "generic";
        }

        bool Is(long top, long bottom) => (Int128)numerator * bottom == (Int128)top * d;
        bool Over(long top) => shared.Any(k => top * k == a);
        bool Under(long bottom) => shared.Any(k => bottom * k == b);
        return Is(a, b) ? (Math.Abs((long)d) < b ? "partly" : "kept")
            : (Over(numerator) && d == b) || (numerator == a && Under(d)) ? "oneSide"
            : Is(b, a) ? "flipped"
            : Over(numerator) && Under(d) ? "different"
            : shared.Any(k => numerator == a - k && d == b - k) ? "subtracted"
            : "generic";
    }
}
