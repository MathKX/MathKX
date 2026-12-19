namespace MathKX.Domain.Explanations;

/// <summary>
/// The area of a triangle (specs/036 FR-001, FR-002): its base <c>g</c>, from 2 to <see cref="MaxBase"/> cm, and its
/// height <c>h</c>, from 2 to <see cref="MaxHeight"/> cm, in whole centimetres with an even product, so the area is a
/// whole number of square centimetres and the triangle can be drawn on a centimetre grid.
/// </summary>
public static class TriangleArea
{
    public const int MaxBase = 12;

    public const int MaxHeight = 10;

    public static bool Supports(int g, int h) =>
        g is >= 2 and <= MaxBase && h is >= 2 and <= MaxHeight && (g * h) % 2 == 0;

    /// <summary>
    /// Where the top corner stands above the base, in centimetres from its left end: a third of the way along, at least
    /// one and short of the far end, so its height falls inside it and is never one of its sides. Most triangles are then
    /// neither the same on both sides nor right-angled, but not all: a base of 2 puts the corner in the middle, and a
    /// base of 5 with a height of 2 makes a right angle at the top (PR 117 review).
    /// </summary>
    public static int Apex(int g) => Math.Max(1, g / 3);

    /// <summary>The rectangle around the triangle: base times height.</summary>
    public static int Rectangle(int g, int h) => g * h;

    /// <summary>The area: half the rectangle around the triangle.</summary>
    public static int Answer(int g, int h) => g * h / 2;

    /// <summary>
    /// The code of a wrong answer (specs/036 FR-001), by what the answer is, not by how it was reached: the area of the
    /// whole rectangle around the triangle; or the base and the height added.
    /// </summary>
    public static string Slip(int g, int h, long v)
    {
        if (v == (long)g * h)
        {
            return "whole";
        }

        if (v == (long)g + h)
        {
            return "sum";
        }

        return "generic";
    }
}
