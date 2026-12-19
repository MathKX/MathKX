namespace MathKX.Domain.Explanations;

/// <summary>
/// The volume of a box, a cuboid (specs/034 FR-001, FR-002): its length <c>a</c>, width <c>b</c>, and height <c>c</c>, in
/// whole centimetres from 1 to <see cref="MaxSide"/>, so it can be drawn with a cube for each cubic centimetre. A box
/// of a single cube is left out.
/// </summary>
public static class Cuboid
{
    public const int MaxSide = 10;

    public static bool Supports(int a, int b, int c) =>
        a is >= 1 and <= MaxSide && b is >= 1 and <= MaxSide && c is >= 1 and <= MaxSide && (long)a * b * c >= 2;

    /// <summary>The cubes in one layer, on the bottom: length times width.</summary>
    public static int Base(int a, int b) => a * b;

    /// <summary>The volume: a layer times the number of layers, the height.</summary>
    public static int Answer(int a, int b, int c) => a * b * c;

    /// <summary>
    /// The code of a wrong answer (specs/034 FR-001): the area of one face, two sides multiplied and the third left out;
    /// the three sides added; or the area of all six faces, the surface.
    /// </summary>
    public static string Slip(int a, int b, int c, long v)
    {
        if (v == (long)a * b || v == (long)a * c || v == (long)b * c)
        {
            return "face";
        }

        if (v == (long)a + b + c)
        {
            return "added";
        }

        if (v == 2L * ((long)a * b + (long)b * c + (long)a * c))
        {
            return "surface";
        }

        return "generic";
    }
}
