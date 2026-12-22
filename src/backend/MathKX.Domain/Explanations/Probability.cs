namespace MathKX.Domain.Explanations;

/// <summary>
/// The probability of one draw (specs/057 FR-001, FR-002): a bag holds <c>a</c> red and <c>b</c> blue balls, one is drawn
/// at random, and the question asks for the probability that it is red, <c>a/(a + b)</c>. Each colour has at least
/// <see cref="MinBalls"/> balls, so the question reads right in both languages, and the bag at most <see cref="MaxTotal"/>,
/// so the figure can draw every ball.
/// </summary>
public static class Probability
{
    public const int MinBalls = 2;
    public const int MaxTotal = 20;

    public static bool Supports(int a, int b) => a is >= MinBalls and <= MaxTotal && b is >= MinBalls and <= MaxTotal && a + b <= MaxTotal;

    /// <summary>All the balls, each as likely to be drawn: the denominator.</summary>
    public static int Total(int a, int b) => a + b;

    /// <summary>The probability in lowest terms.</summary>
    public static (int Numerator, int Denominator) Lowest(int a, int b)
    {
        var shared = CommonFactors.Gcd(a, a + b);
        return (a / shared, (a + b) / shared);
    }

    /// <summary>
    /// The code of a wrong answer (specs/057 FR-001), by its value, so a slip that was simplified is recognised too: a whole
    /// number; the red against the blue, <c>a/b</c>; the probability of blue, <c>b/(a + b)</c>; the fraction upside down;
    /// or one ball of them all, <c>1/(a + b)</c>. No two of these are ever equal.
    /// </summary>
    public static string Slip(int a, int b, long numerator, int? denominator)
    {
        if (denominator is not int d)
        {
            return "count";
        }

        var total = Total(a, b);
        bool Is(int top, int bottom) => (Int128)numerator * bottom == (Int128)top * d;
        return Is(a, b) ? "toOther"
            : Is(b, total) ? "other"
            : Is(total, a) ? "flipped"
            : Is(1, total) ? "one"
            : "generic";
    }
}
