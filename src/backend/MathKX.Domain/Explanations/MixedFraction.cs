using System.Globalization;

namespace MathKX.Domain.Explanations;

/// <summary>
/// A mixed number as one fraction (specs/070 FR-001, FR-002): <c>a</c> wholes and <c>b/c</c>, as 2 3/4, answered with 11/4 or
/// any fraction equal to it.
/// </summary>
public static class MixedFraction
{
    public const int MaxWholes = 5;
    public const int MaxParts = 10;

    /// <summary>From 1 to 5 wholes and a proper fraction in lowest terms, in at most tenths.</summary>
    public static bool Supports(int a, int b, int c) =>
        a is >= 1 and <= MaxWholes && c is >= 2 and <= MaxParts && b >= 1 && b < c && CommonFactors.Gcd(b, c) == 1;

    /// <summary>All the parts, over how many there are in one whole.</summary>
    public static (int Numerator, int Denominator) Answer(int a, int b, int c) => ((a * c) + b, c);

    /// <summary>
    /// The mixed number in running text, <c>2 3/4</c>. The space never breaks a line, and by it the app knows the wholes from
    /// a number that only stands before a fraction.
    /// </summary>
    public static string Written(int a, int b, int c) => string.Create(CultureInfo.InvariantCulture, $"{a}\u00a0{b}/{c}");

    /// <summary>
    /// The code of a wrong answer (specs/070 FR-001). A whole number is <c>count</c>; by value, the fraction without the wholes
    /// is <c>rest</c>; by the numbers written, the wholes added to the numerator, as 5/4, <c>added</c>, multiplied by it, as 6/4,
    /// <c>multiplied</c>, or set before it, as 23/4, <c>joined</c>; and by value, the wholes alone, as 8/4, <c>wholes</c>, and the
    /// answer upside down <c>flipped</c>.
    /// </summary>
    public static string Slip(int a, int b, int c, long numerator, int? denominator)
    {
        if (denominator is not int d)
        {
            return "count";
        }

        var top = Answer(a, b, c).Numerator;
        bool Is(long over, long under) => (Int128)numerator * under == (Int128)over * d;
        return Is(b, c) ? "rest"
            : (numerator, d) == (a + b, c) ? "added"
            : (numerator, d) == (a * b, c) ? "multiplied"
            : (numerator, d) == ((a * 10) + b, c) ? "joined"
            : Is(a, 1) ? "wholes"
            : Is(c, top) ? "flipped"
            : "generic";
    }
}
