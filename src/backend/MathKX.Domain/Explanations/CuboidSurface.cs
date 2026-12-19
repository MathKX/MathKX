namespace MathKX.Domain.Explanations;

/// <summary>
/// The surface area of a box, a cuboid (specs/035 FR-001, FR-002): the same boxes as for its volume, <see cref="Cuboid"/>,
/// <c>a</c> long, <c>b</c> wide, and <c>c</c> high in whole centimetres, whose six faces come in three pairs of the same
/// size, so it can be drawn with a square for each square centimetre.
/// </summary>
public static class CuboidSurface
{
    public static bool Supports(int a, int b, int c) => Cuboid.Supports(a, b, c);

    /// <summary>The area of one face of a pair: the top and the bottom are <c>a · b</c>, the front and the back <c>a · c</c>, the two ends <c>b · c</c>.</summary>
    public static int Face(int first, int second) => first * second;

    /// <summary>The surface area: the three pairs of faces, each twice.</summary>
    public static int Answer(int a, int b, int c) => 2 * (a * b + a * c + b * c);

    /// <summary>
    /// The code of a wrong answer (specs/035 FR-001), by what the answer is, not by how it was reached: the area of three
    /// faces, one from each pair; the volume; the area of one face; the area of one pair of faces.
    /// </summary>
    public static string Slip(int a, int b, int c, long v)
    {
        long ab = (long)a * b, ac = (long)a * c, bc = (long)b * c;
        if (v == ab + ac + bc)
        {
            return "half";
        }

        if (v == ab * c)
        {
            return "volume";
        }

        if (v == ab || v == ac || v == bc)
        {
            return "face";
        }

        if (v == 2 * ab || v == 2 * ac || v == 2 * bc)
        {
            return "pair";
        }

        return "generic";
    }
}
