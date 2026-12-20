namespace MathKX.Domain.Explanations;

/// <summary>
/// The area of a parallelogram (specs/049 FR-001, FR-002): its base <c>g</c>, from 2 to <see cref="MaxBase"/> cm, and its
/// height <c>h</c>, from 2 to <see cref="MaxHeight"/> cm, in whole centimetres, so it can be drawn on a centimetre grid
/// and its area is a whole number of square centimetres.
/// </summary>
public static class ParallelogramArea
{
    public const int MaxBase = 12;

    public const int MaxHeight = 10;

    public static bool Supports(int g, int h) => g is >= 2 and <= MaxBase && h is >= 2 and <= MaxHeight;

    /// <summary>
    /// How far the top side stands to the right of the base, in centimetres: a third of the base, at least one, so the
    /// figure always leans and the triangle the help moves is never empty.
    /// </summary>
    public static int Shift(int g) => Math.Max(1, g / 3);

    /// <summary>The area: base times height, the rectangle the parallelogram becomes when the triangle is moved.</summary>
    public static int Answer(int g, int h) => g * h;

    /// <summary>
    /// The code of a wrong answer (specs/049 FR-001), by what the answer is, not by how it was reached: half the area, as
    /// for a triangle; or the base and the height added.
    /// </summary>
    public static string Slip(int g, int h, long v)
    {
        if (g * h % 2 == 0 && v == g * h / 2)
        {
            return "half";
        }

        if (v == (long)g + h)
        {
            return "sum";
        }

        return "generic";
    }
}
