namespace MathKX.Domain.Explanations;

/// <summary>
/// The area of a trapezoid (specs/050 FR-001, FR-002): its long parallel side <c>a</c>, the bottom, from 3 to
/// <see cref="MaxBottom"/> cm; its short parallel side <c>b</c>, the top, from 1 cm and shorter than the bottom; and its
/// height <c>c</c>, from 2 to <see cref="MaxHeight"/> cm, in whole centimetres, with <c>(a + b) · c</c> even, so the area
/// is a whole number of square centimetres.
/// </summary>
public static class TrapezoidArea
{
    public const int MaxBottom = 12;

    public const int MaxHeight = 10;

    /// <summary>
    /// A question the help can show: whole sides it can draw, a whole area, and an area that is none of the numbers the
    /// help gives before its last step, the sides, the height, where the top starts, and the two sides added.
    /// </summary>
    public static bool Supports(int a, int b, int c)
    {
        if (a is < 3 or > MaxBottom || b < 1 || b >= a || c is < 2 or > MaxHeight || (a + b) * c % 2 != 0)
        {
            return false;
        }

        var x = Answer(a, b, c);
        return x != a && x != b && x != c && x != a + b && x != Shift(a, b);
    }

    /// <summary>
    /// Where the top side starts above the bottom, in centimetres from its left end: half the difference, rounded down,
    /// and at least 1, so the dashed height never lies on the left side (PR 132 review). With a difference of 1 the
    /// right side stands upright instead.
    /// </summary>
    public static int Shift(int a, int b) => Math.Max(1, (a - b) / 2);

    /// <summary>Two copies, one turned upside down beside the other, make a parallelogram with base <c>a + b</c>: its area.</summary>
    public static int Whole(int a, int b, int c) => (a + b) * c;

    /// <summary>The area: half the parallelogram the two copies make.</summary>
    public static int Answer(int a, int b, int c) => Whole(a, b, c) / 2;

    /// <summary>
    /// The code of a wrong answer (specs/050 FR-001), by what the answer is, not by how it was reached: the whole
    /// parallelogram, not halved; one parallel side times the height; or the mean of the parallel sides without the height.
    /// </summary>
    public static string Slip(int a, int b, int c, long v)
    {
        if (v == Whole(a, b, c))
        {
            return "whole";
        }

        if (v == (long)a * c || v == (long)b * c)
        {
            return "side";
        }

        if ((a + b) % 2 == 0 && v == (a + b) / 2)
        {
            return "height";
        }

        return "generic";
    }
}
