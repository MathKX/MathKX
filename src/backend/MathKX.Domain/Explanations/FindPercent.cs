namespace MathKX.Domain.Explanations;

/// <summary>
/// Finding the percent (specs/045 FR-001, FR-002): of <c>b</c> pupils, <c>a</c> cycle to school, and the question asks what
/// percentage of the pupils cycle. <c>b</c> is from 3 to <see cref="MaxWhole"/> and <c>a</c> from 2 to <c>b − 1</c>, so the pupils who cycle are always more than one; the
/// answer, <c>a · 100 : b</c>, is a whole percent; the fraction <c>a/b</c> in lowest terms, <c>p/q</c>, has at most
/// <see cref="MaxParts"/> parts, so the working can draw them; and the answer differs from <c>a</c>, <c>b</c>, <c>p</c>, and
/// <c>q</c>, so no number the working shows before its last step is the answer.
/// </summary>
public static class FindPercent
{
    public const int MaxWhole = 400;

    public const int MaxParts = 25;

    public static bool Supports(int a, int b) =>
        b is >= 3 and <= MaxWhole && a >= 2 && a < b && a * 100 % b == 0 && Bottom(a, b) <= MaxParts
        && Answer(a, b) is var x && x != a && x != b && x != Top(a, b) && x != Bottom(a, b);

    /// <summary>The numerator of <c>a/b</c> in lowest terms.</summary>
    public static int Top(int a, int b) => a / Gcd(a, b);

    /// <summary>The denominator of <c>a/b</c> in lowest terms: the number of equal parts the working draws.</summary>
    public static int Bottom(int a, int b) => b / Gcd(a, b);

    /// <summary>The percent each of those parts is: <c>100 : q</c>.</summary>
    public static int Each(int a, int b) => 100 / Bottom(a, b);

    /// <summary>The percentage: <c>a · 100 : b</c>.</summary>
    public static int Answer(int a, int b) => a * 100 / b;

    /// <summary>
    /// The code of a wrong answer (specs/045 FR-001), by what the answer is, not by how it was reached: the number of pupils
    /// who cycle; the percentage of the others; or the whole divided by the part.
    /// </summary>
    public static string Slip(int a, int b, long v)
    {
        if (v == a)
        {
            return "count";
        }

        if (v == 100 - Answer(a, b))
        {
            return "other";
        }

        if (b % a == 0 && v == b / a)
        {
            return "flipped";
        }

        return "generic";
    }

    private static int Gcd(int a, int b) => b == 0 ? a : Gcd(b, a % b);
}
