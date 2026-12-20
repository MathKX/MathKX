namespace MathKX.Domain.Explanations;

/// <summary>
/// The whole from a part and its percent (specs/046 FR-001, FR-002): <c>b</c> % of the pupils cycle to school, which is
/// <c>a</c> pupils, and the question asks how many pupils there are in all. <c>b</c> is from 1 to 99 and <c>a</c> at least
/// 2; the answer, <c>a · 100 : b</c>, is a whole number of pupils up to <see cref="MaxWhole"/>; the percent as a fraction
/// in lowest terms, <c>p/q</c>, has at most <see cref="MaxParts"/> parts, so the working can draw them; and the answer
/// differs from <c>a</c>, <c>b</c>, <c>p</c>, <c>q</c>, one part, <c>a : p</c>, and 100, so no number the working shows
/// before its last step is the answer.
/// </summary>
public static class PercentWhole
{
    public const int MaxWhole = 400;

    public const int MaxParts = 25;

    public static bool Supports(int a, int b) =>
        b is >= 1 and <= 99 && a is >= 2 and <= MaxWhole && a * 100 % b == 0 && Answer(a, b) <= MaxWhole && Bottom(b) <= MaxParts && a % Top(b) == 0
        && Answer(a, b) is var x && x != a && x != b && x != Top(b) && x != Bottom(b) && x != Each(a, b) && x != 100;

    /// <summary>The numerator of <c>b/100</c> in lowest terms: the parts the pupils who cycle are.</summary>
    public static int Top(int b) => b / Gcd(b, 100);

    /// <summary>The denominator of <c>b/100</c> in lowest terms: the number of equal parts the working draws.</summary>
    public static int Bottom(int b) => 100 / Gcd(b, 100);

    /// <summary>The pupils in one part: <c>a : p</c>.</summary>
    public static int Each(int a, int b) => a / Top(b);

    /// <summary>All the pupils: <c>a · 100 : b</c>.</summary>
    public static int Answer(int a, int b) => a * 100 / b;

    /// <summary>
    /// The code of a wrong answer (specs/046 FR-001), by what the answer is, not by how it was reached: the pupils who
    /// cycle; one part, when they are more than one; the pupils who do not cycle; or <c>b</c> % of <c>a</c>.
    /// </summary>
    public static string Slip(int a, int b, long v)
    {
        if (v == a)
        {
            return "given";
        }

        if (Top(b) > 1 && v == Each(a, b))
        {
            return "one";
        }

        if (v == Answer(a, b) - a)
        {
            return "rest";
        }

        if (a * b % 100 == 0 && v == a * b / 100)
        {
            return "percentOf";
        }

        return "generic";
    }

    private static int Gcd(int a, int b) => b == 0 ? a : Gcd(b, a % b);
}
