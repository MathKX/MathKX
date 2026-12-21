namespace MathKX.Domain.Explanations;

/// <summary>
/// The range of a set of numbers (specs/054 FR-001, FR-002): four different whole numbers <c>a</c>, <c>b</c>, <c>c</c>,
/// and <c>d</c>, each from <see cref="MinValue"/> to <see cref="MaxValue"/>, and the question asks for their range, the
/// largest less the smallest. The range is none of the four numbers, so the help's number line, which names them, never
/// names it before its last step.
/// </summary>
public static class DataRange
{
    public const int MinValue = -20;
    public const int MaxValue = 100;

    /// <summary>The most questions a family may cover, as the content tool checks, as for the mean.</summary>
    public const int PoolLimit = 4500;

    public static bool Supports(int a, int b, int c, int d)
    {
        int[] numbers = [a, b, c, d];
        return numbers.All(n => n is >= MinValue and <= MaxValue) && numbers.Distinct().Count() == 4 && !numbers.Contains(Answer(a, b, c, d));
    }

    /// <summary>The smallest of the four.</summary>
    public static int Low(int a, int b, int c, int d) => Math.Min(Math.Min(a, b), Math.Min(c, d));

    /// <summary>The largest of the four.</summary>
    public static int High(int a, int b, int c, int d) => Math.Max(Math.Max(a, b), Math.Max(c, d));

    /// <summary>The range: the largest less the smallest.</summary>
    public static int Answer(int a, int b, int c, int d) => High(a, b, c, d) - Low(a, b, c, d);

    /// <summary>
    /// The code of a wrong answer (specs/054 FR-001), by what the answer is, not by how it was reached: the largest number
    /// alone; the largest less the smallest without its minus sign, when the smallest is below 0; the largest and the
    /// smallest added; or the last number less the first, as they stand and with the sign that gives, not the largest less the
    /// smallest (Codex review).
    /// </summary>
    public static string Slip(int a, int b, int c, int d, long v)
    {
        var (low, high) = (Low(a, b, c, d), High(a, b, c, d));
        if (v == high)
        {
            return "largest";
        }

        if (low < 0 && (v == high + low || v == -(high + low)))
        {
            return "sign";
        }

        if (v == high + low)
        {
            return "sum";
        }

        if (v == d - a)
        {
            return "ends";
        }

        return "generic";
    }
}
