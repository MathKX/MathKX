namespace MathKX.Domain.Explanations;

/// <summary>
/// A side from the perimeter (specs/040 FR-001, FR-002): a rectangle has a perimeter of <c>a</c> cm and one side of
/// <c>b</c> cm, and the question asks for the other side. Both sides are whole numbers of centimetres from 1 to
/// <see cref="MaxSide"/>, and they differ, so the answer is never the side given.
/// </summary>
public static class PerimeterSide
{
    public const int MaxSide = 25;

    public static bool Supports(int a, int b) =>
        b is >= 1 and <= MaxSide && a % 2 == 0 && a / 2 - b is >= 1 and <= MaxSide && a / 2 - b != b;

    /// <summary>Half the perimeter: one side of each length.</summary>
    public static int Half(int a) => a / 2;

    /// <summary>The other side: half the perimeter less the side given.</summary>
    public static int Answer(int a, int b) => a / 2 - b;

    /// <summary>
    /// The code of a wrong answer (specs/040 FR-001), by what the answer is, not by how it was reached: the perimeter
    /// less one side; the perimeter less both sides given; half the perimeter; or the side given.
    /// </summary>
    public static string Slip(int a, int b, long v)
    {
        if (v == a - b)
        {
            return "oneSide";
        }

        if (v == a - 2 * b)
        {
            return "notHalved";
        }

        if (v == a / 2)
        {
            return "half";
        }

        if (v == b)
        {
            return "given";
        }

        return "generic";
    }
}
