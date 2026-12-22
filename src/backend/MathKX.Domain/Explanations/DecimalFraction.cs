namespace MathKX.Domain.Explanations;

/// <summary>
/// A decimal as a fraction (specs/066 FR-001, FR-002): <c>a</c> tenths or hundredths, with <c>b</c> 10 or 100, shown as the
/// decimal, as 75 hundredths is 0.75, and answered with <c>a/b</c> or any fraction equal to it.
/// </summary>
public static class DecimalFraction
{
    /// <summary>The most wholes in a decimal above 1.</summary>
    public const int MaxWholes = 2;
    public const int MaxTop = (DecimalSum.One * (MaxWholes + 1)) - 1;

    /// <summary>Tenths or hundredths below 3 whose last digit is not a zero, so 0.4 is asked as 4 tenths only.</summary>
    public static bool Supports(int a, int b) => b is 10 or DecimalSum.One && a >= 1 && a < b * (MaxWholes + 1) && a % 10 != 0;

    /// <summary>How many digits the decimal has after its point.</summary>
    public static int Places(int b) => b == 10 ? 1 : 2;

    /// <summary>The decimal in running text, <c>0.75</c>.</summary>
    public static string Decimal(int a, int b) => DecimalText.OfHundredths(a * DecimalSum.One / b);

    /// <summary>The fraction in lowest terms.</summary>
    public static (int Numerator, int Denominator) Lowest(int a, int b)
    {
        var shared = CommonFactors.Gcd(a, b);
        return (a / shared, b / shared);
    }

    /// <summary>
    /// The code of a wrong answer (specs/066 FR-001). A whole number is <c>count</c>; the digits of the decimal over each other,
    /// as 0.75 = 7/5, 0.4 = 1/4, or 1.4 = 1/4, <c>digits</c>, by the numbers written; and by value, only the digits after the
    /// point, as 1.4 = 4/10, <c>whole</c>; the fraction upside down <c>flipped</c>; and tenths taken for hundredths or the other
    /// way, as 0.75 = 75/10, <c>place</c>.
    /// </summary>
    public static string Slip(int a, int b, long numerator, int? denominator)
    {
        if (denominator is not int d)
        {
            return "count";
        }

        var (wholes, rest) = (a / b, a % b);
        bool Is(long top, long bottom) => (Int128)numerator * bottom == (Int128)top * d;
        return (d == rest && (numerator == wholes || (wholes == 0 && numerator == 1))) || (wholes == 0 && b == DecimalSum.One && (numerator, d) == (a / 10, a % 10)) ? "digits"
            : wholes > 0 && Is(rest, b) ? "whole"
            : Is(b, a) ? "flipped"
            : Is(a * 10L, b) || Is(a, b * 10L) || Is(a, b * 100L) ? "place"
            : "generic";
    }
}
