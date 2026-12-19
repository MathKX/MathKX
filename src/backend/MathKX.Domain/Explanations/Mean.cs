namespace MathKX.Domain.Explanations;

/// <summary>
/// The mean (specs/033 FR-001, FR-002): the mean of three whole numbers <c>a</c>, <c>b</c>, and <c>c</c>, each from 1 to
/// <see cref="MaxValue"/>, whose sum three divides, so the mean is whole. Three numbers all the same are left out, as
/// their mean needs no working.
/// </summary>
public static class Mean
{
    public const int MaxValue = 1000;

    /// <summary>The most questions a family may cover, as the content tool checks.</summary>
    public const int PoolLimit = 4500;

    /// <summary>Whether the numbers make a question: each from 1 to <see cref="MaxValue"/>, not all the same, and a whole mean.</summary>
    public static bool Supports(int a, int b, int c) =>
        a is >= 1 and <= MaxValue && b is >= 1 and <= MaxValue && c is >= 1 and <= MaxValue
        && !(a == b && b == c) && (a + b + c) % 3 == 0;

    public static int Sum(int a, int b, int c) => a + b + c;

    /// <summary>The mean: the sum shared equally among the three.</summary>
    public static int Answer(int a, int b, int c) => Sum(a, b, c) / 3;

    /// <summary>The middle number when the three are put in order, the median.</summary>
    public static int Middle(int a, int b, int c) => new[] { a, b, c }.Order().ElementAt(1);

    /// <summary>
    /// The code of a wrong answer (specs/033 FR-001): the sum, not shared; the sum shared between two, not three; the middle
    /// number, which is the median, not the mean; or the largest less the smallest, the range.
    /// </summary>
    public static string Slip(int a, int b, int c, long v)
    {
        var sum = Sum(a, b, c);
        if (v == sum)
        {
            return "sum";
        }

        if (sum % 2 == 0 && v == sum / 2)
        {
            return "half";
        }

        if (v == Middle(a, b, c))
        {
            return "middle";
        }

        if (v == Math.Max(a, Math.Max(b, c)) - Math.Min(a, Math.Min(b, c)))
        {
            return "range";
        }

        return "generic";
    }
}
