using System.Globalization;

namespace MathKX.Domain.Explanations;

/// <summary>
/// Putting a number in an expression (specs/051 FR-001, FR-002): the value of <c>a · x + b</c> when <c>x = c</c>, with the
/// coefficient <c>a</c> from 2 to <see cref="MaxCoefficient"/>, the constant <c>b</c> from 1 to <see cref="MaxConstant"/>,
/// and the value <c>c</c> from 2 to <see cref="MaxValue"/>. The answer is larger than every number the help gives before
/// its last step, so no step names it early. At most 9 · 50 · 9 questions.
/// </summary>
public static class Substitution
{
    public const int MaxCoefficient = 10;

    public const int MaxConstant = 50;

    public const int MaxValue = 10;

    public static bool Supports(int a, int b, int c) =>
        a is >= 2 and <= MaxCoefficient && b is >= 1 and <= MaxConstant && c is >= 2 and <= MaxValue;

    /// <summary>The product worked first, <c>a · c</c>.</summary>
    public static int Product(int a, int c) => a * c;

    public static int Answer(int a, int b, int c) => (a * c) + b;

    /// <summary>The coefficient and the value written side by side, as <c>3x</c> with <c>x = 4</c> read as 34.</summary>
    public static long Joined(int a, int c) => long.Parse(string.Create(CultureInfo.InvariantCulture, $"{a}{c}"), CultureInfo.InvariantCulture);

    /// <summary>
    /// The code of a wrong answer (specs/051 FR-001), by what the answer is, not by how it was reached: the coefficient
    /// and the value written side by side, with or without the constant; the three numbers added, reading <c>3x</c> as
    /// <c>3 + x</c>; or the product alone, without the constant.
    /// </summary>
    public static string Slip(int a, int b, int c, long v)
    {
        var joined = Joined(a, c);
        if (v == joined + b || v == joined)
        {
            return "joined";
        }

        if (v == a + b + c)
        {
            return "added";
        }

        if (v == Product(a, c))
        {
            return "product";
        }

        return "generic";
    }
}
