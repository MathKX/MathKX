namespace MathKX.Domain.Explanations;

/// <summary>
/// <c>a/b · c/d</c> (specs/059 FR-001, FR-002): both fractions proper and in lowest terms, with denominators the figure can
/// draw as the columns and rows of one rectangle. A half times a half is not asked: there, adding the denominators gives
/// the right answer by chance.
/// </summary>
public static class FractionProduct
{
    public const int MinParts = 2;
    public const int MaxParts = 8;

    public static bool Supports(int a, int b, int c, int d) => Proper(a, b) && Proper(c, d) && (b, d) != (MinParts, MinParts);

    /// <summary>The product as the help writes it, numerator times numerator over denominator times denominator.</summary>
    public static (int Numerator, int Denominator) Answer(int a, int b, int c, int d) => (a * c, b * d);

    /// <summary>The product in lowest terms.</summary>
    public static (int Numerator, int Denominator) Lowest(int a, int b, int c, int d)
    {
        var (top, bottom) = Answer(a, b, c, d);
        var shared = CommonFactors.Gcd(top, bottom);
        return (top / shared, bottom / shared);
    }

    /// <summary>
    /// The code of a wrong answer (specs/059 FR-001), by its value, so a slip that was simplified is recognised too: a whole
    /// number; the numerators multiplied over the denominators added, or over the one denominator both share; both
    /// numerators and both denominators added; the fractions added; or one divided by the other. None is ever right. Written
    /// as it comes, 2/6 for a third times a third is both parts added, though its value is also that of 1/3, the
    /// denominator kept (PR 142 review); with numerators 2 and 2 the two cannot be told apart.
    /// </summary>
    public static string Slip(int a, int b, int c, int d, long numerator, int? denominator)
    {
        if (denominator is not int below)
        {
            return "count";
        }

        bool Is(int top, int bottom) => (Int128)numerator * bottom == (Int128)top * below;
        var added = (numerator, below) == (a + c, b + d) && a + c != a * c;
        return added ? "parts"
            : Is(a * c, b + d) || (b == d && Is(a * c, b)) ? "denominators"
            : Is(a + c, b + d) ? "parts"
            : Is((a * d) + (c * b), b * d) ? "sum"
            : Is(a * d, b * c) || Is(b * c, a * d) ? "crossed"
            : "generic";
    }

    private static bool Proper(int top, int bottom) => bottom is >= MinParts and <= MaxParts && top >= 1 && top < bottom && CommonFactors.Gcd(top, bottom) == 1;
}
