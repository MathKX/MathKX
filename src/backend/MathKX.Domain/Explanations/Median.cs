namespace MathKX.Domain.Explanations;

/// <summary>
/// The median of four numbers (specs/056 FR-001, FR-002): four different whole numbers <c>a</c>, <c>b</c>, <c>c</c>, and
/// <c>d</c>, each from <see cref="MinValue"/> to <see cref="MaxValue"/>, and the question asks for their median, the
/// number midway between the two in the middle when they stand in order. The two in the middle add to an even number, so
/// the median is whole; it lies strictly between them, so it is none of the four numbers, and the help's number line,
/// which names them, never names it before its last step. The median is not 0, which the line names, and not the mean,
/// so a learner who works out the mean is not told they found the median.
/// </summary>
public static class Median
{
    public const int MinValue = -20;
    public const int MaxValue = 100;

    /// <summary>The most questions a family may cover, as the content tool checks, as for the mean.</summary>
    public const int PoolLimit = 4500;

    public static bool Supports(int a, int b, int c, int d)
    {
        int[] numbers = [a, b, c, d];
        if (!numbers.All(n => n is >= MinValue and <= MaxValue) || numbers.Distinct().Count() != 4)
        {
            return false;
        }

        var (low, high) = Middle(a, b, c, d);
        if ((low + high) % 2 != 0)
        {
            return false;
        }

        var x = (low + high) / 2;
        return x != 0 && 4 * x != a + b + c + d;
    }

    /// <summary>The four numbers in order, from the smallest.</summary>
    public static int[] Sorted(int a, int b, int c, int d) => [.. new[] { a, b, c, d }.Order()];

    /// <summary>The two numbers in the middle when the four stand in order: the second and the third.</summary>
    public static (int Low, int High) Middle(int a, int b, int c, int d)
    {
        var sorted = Sorted(a, b, c, d);
        return (sorted[1], sorted[2]);
    }

    /// <summary>The median: midway between the two numbers in the middle.</summary>
    public static int Answer(int a, int b, int c, int d)
    {
        var (low, high) = Middle(a, b, c, d);
        return (low + high) / 2;
    }

    /// <summary>
    /// The code of a wrong answer (specs/056 FR-001), by what the answer is, not by how it was reached: one of the two
    /// numbers in the middle; the two in the middle added and not halved; midway between the two in the middle of the
    /// question as it stands, not in order; or the mean.
    /// </summary>
    public static string Slip(int a, int b, int c, int d, long v)
    {
        var (low, high) = Middle(a, b, c, d);
        if (v == low || v == high)
        {
            return "middle";
        }

        if (v == low + high)
        {
            return "sum";
        }

        if ((b + c) % 2 == 0 && v == (b + c) / 2)
        {
            return "unsorted";
        }

        if ((a + b + c + d) % 4 == 0 && v == (a + b + c + d) / 4)
        {
            return "mean";
        }

        return "generic";
    }
}
