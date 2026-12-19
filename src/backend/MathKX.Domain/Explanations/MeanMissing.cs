namespace MathKX.Domain.Explanations;

/// <summary>
/// The missing number from the mean (specs/043 FR-001, FR-002): three whole numbers have the mean <c>a</c>; two of them
/// are <c>b</c> and <c>c</c>, and the question asks for the third, <c>3 · a − b − c</c>. Every number is from 1 to
/// <see cref="MaxValue"/>. The third differs from the mean, from both numbers given, and from their sum, so no number
/// the working shows before its last step is the answer; the total, <c>3 · a</c>, is always larger than it.
/// </summary>
public static class MeanMissing
{
    public const int MaxValue = 100;

    /// <summary>The most questions a family may cover, as the content tool checks.</summary>
    public const int PoolLimit = 4500;

    public static bool Supports(int a, int b, int c)
    {
        if (a is < 1 or > MaxValue || b is < 1 or > MaxValue || c is < 1 or > MaxValue)
        {
            return false;
        }

        var x = Answer(a, b, c);
        return x is >= 1 and <= MaxValue && x != a && x != b && x != c && x != Known(b, c);
    }

    /// <summary>The sum of all three numbers: three times the mean.</summary>
    public static int Total(int a) => 3 * a;

    /// <summary>The sum of the two numbers given.</summary>
    public static int Known(int b, int c) => b + c;

    /// <summary>The third number: the total less the two given.</summary>
    public static int Answer(int a, int b, int c) => Total(a) - Known(b, c);

    /// <summary>
    /// The code of a wrong answer (specs/043 FR-001), by what the answer is, not by how it was reached: the total of all
    /// three; the sum of the two given; the mean itself; the mean of the two given; or one of the two given.
    /// </summary>
    public static string Slip(int a, int b, int c, long v)
    {
        if (v == Total(a))
        {
            return "total";
        }

        if (v == Known(b, c))
        {
            return "known";
        }

        if (v == a)
        {
            return "mean";
        }

        if (Known(b, c) % 2 == 0 && v == Known(b, c) / 2)
        {
            return "pair";
        }

        if (v == b || v == c)
        {
            return "given";
        }

        return "generic";
    }
}
