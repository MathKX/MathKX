using System.Globalization;

namespace MathKX.Domain.Explanations;

/// <summary>
/// A fraction above 1 as a mixed number (specs/071 FR-001, FR-002): <c>a/b</c>, as 11/4, answered with 2 3/4 or any whole number
/// and proper fraction equal to it. The same numbers as <see cref="MixedFraction"/>, the other way.
/// </summary>
public static class FractionMixed
{
    /// <summary>The fractions of the mixed numbers <see cref="MixedFraction"/> asks: never a whole number, and in lowest terms.</summary>
    public static bool Supports(int a, int b) => b is >= 2 and <= MixedFraction.MaxParts && a > 0 && MixedFraction.Supports(a / b, a % b, b);

    /// <summary>The wholes, and the parts left over.</summary>
    public static (int Wholes, int Top) Answer(int a, int b) => (a / b, a % b);

    /// <summary>The fraction in running text, <c>11/4</c>.</summary>
    public static string Written(int a, int b) => string.Create(CultureInfo.InvariantCulture, $"{a}/{b}");

    /// <summary>Whether an answer is worth as much as the fraction, however it is written.</summary>
    public static bool IsEqual(int a, int b, int? wholes, int top, int? bottom) => Is(wholes, top, bottom, a, b);

    /// <summary>
    /// The code of a wrong answer (specs/071 FR-001), of <c>wholes</c> and <c>top/bottom</c>, either of which may be missing. As
    /// much as the fraction, but with a whole left in its fraction part, as 1 7/4, is <c>improper</c>; by value, the parts left
    /// over alone are <c>rest</c>, and the wholes alone <c>wholes</c>; by the numbers written, 3 2/4 for 2 3/4 is <c>swapped</c>,
    /// 2 3/11 <c>parts</c>, and 2 1/4 <c>remainder</c>; and the right fraction after the wrong wholes is <c>count</c>.
    /// </summary>
    public static string Slip(int a, int b, int? wholes, int top, int? bottom)
    {
        var (w, r) = Answer(a, b);
        return Is(wholes, top, bottom, a, b) ? "improper"
            : Is(wholes, top, bottom, r, b) ? "rest"
            : Is(wholes, top, bottom, w, 1) ? "wholes"
            : (wholes, top, bottom) == (r, w, b) ? "swapped"
            : (wholes, top) == (w, r) ? "parts"
            : (wholes, bottom) == (w, b) ? "remainder"
            : wholes is not null && Is(null, top, bottom, r, b) ? "count"
            : "generic";
    }

    private static bool Is(int? wholes, int top, int? bottom, int over, int under)
    {
        Int128 parts = bottom ?? 1;
        return (((wholes ?? 0) * parts) + top) * under == over * parts;
    }
}
