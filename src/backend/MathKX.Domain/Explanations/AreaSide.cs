namespace MathKX.Domain.Explanations;

/// <summary>
/// A side from the area (specs/041 FR-001, FR-002): a rectangle has an area of <c>a</c> cm² and one side of <c>b</c>
/// cm, and the question asks for the other side. Both sides are whole numbers of centimetres from 1 to
/// <see cref="MaxSide"/>, and they differ, so the answer is never the side given.
/// </summary>
public static class AreaSide
{
    public const int MaxSide = 12;

    public static bool Supports(int a, int b) =>
        b is >= 1 and <= MaxSide && a >= 1 && a % b == 0 && a / b is >= 1 and <= MaxSide && a / b != b;

    /// <summary>The other side: the area divided by the side given.</summary>
    public static int Answer(int a, int b) => a / b;

    /// <summary>
    /// The code of a wrong answer (specs/041 FR-001), by what the answer is, not by how it was reached: the area less
    /// the side; the other side if the area were the perimeter; the area times the side; or the side given.
    /// </summary>
    public static string Slip(int a, int b, long v)
    {
        if (v == a - b)
        {
            return "minus";
        }

        if (a % 2 == 0 && v == a / 2 - b)
        {
            return "perimeter";
        }

        if (v == (long)a * b)
        {
            return "times";
        }

        if (v == b)
        {
            return "given";
        }

        return "generic";
    }
}
