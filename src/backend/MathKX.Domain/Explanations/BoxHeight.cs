namespace MathKX.Domain.Explanations;

/// <summary>
/// The height of a box from its volume (specs/042 FR-001, FR-002): a box has a volume of <c>a</c> cm³ and a bottom
/// <c>b</c> cm long and <c>c</c> cm wide, and the question asks how high it is. The sides are whole centimetres from 1 to
/// <see cref="MaxSide"/>, the height at least 2, and the height differs from both sides and from the cubes in the bottom
/// layer, so no number the working shows before its last step is the answer.
/// </summary>
public static class BoxHeight
{
    public const int MaxSide = 10;

    public static bool Supports(int a, int b, int c)
    {
        if (b is < 1 or > MaxSide || c is < 1 or > MaxSide || a < 1)
        {
            return false;
        }

        var layer = b * c;
        if (layer < 2 || a % layer != 0)
        {
            return false;
        }

        var x = a / layer;
        return x is >= 2 and <= MaxSide && x != b && x != c && x != layer;
    }

    /// <summary>The cubes in the bottom layer: its length times its width.</summary>
    public static int Base(int b, int c) => b * c;

    /// <summary>The height: the volume divided by the cubes in one layer.</summary>
    public static int Answer(int a, int b, int c) => a / (b * c);

    /// <summary>
    /// The code of a wrong answer (specs/042 FR-001), by what the answer is, not by how it was reached: the cubes in the
    /// bottom layer; the volume divided by one side of the bottom only; the volume less the bottom layer; or a side given.
    /// </summary>
    public static string Slip(int a, int b, int c, long v)
    {
        if (v == (long)b * c)
        {
            return "base";
        }

        if ((a % b == 0 && v == a / b) || (a % c == 0 && v == a / c))
        {
            return "oneSide";
        }

        if (v == (long)a - (long)b * c)
        {
            return "minus";
        }

        if (v == b || v == c)
        {
            return "given";
        }

        return "generic";
    }
}
