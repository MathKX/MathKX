namespace MathKX.Domain.Explanations;

/// <summary>
/// Angles (specs/032 FR-001, FR-002): the missing angle of a figure, in whole degrees. The figure is the question's
/// <c>c</c>: <see cref="Line"/>, two angles side by side on a straight line, which make 180°; <see cref="Triangle"/>, the
/// three angles of a triangle, which make 180°; or <see cref="Point"/>, three angles around a point, which make 360°. The
/// angles given are <c>a</c> and, but on a line, <c>b</c>; a line has <c>b</c> = 0. Every angle of the figure, the one
/// asked for too, is at least <see cref="MinAngle"/>, so each can be drawn with its size written beside it,
/// clear of the others (PR 113 review).
/// </summary>
public static class Angles
{
    public const int Line = 0;
    public const int Triangle = 1;
    public const int Point = 2;

    public const int MinAngle = 30;

    /// <summary>The largest angle a question gives: a line's angle at most 150°, an angle around a point at most 300°.</summary>
    public const int MaxAngle = 300;

    public static bool IsKind(int kind) => kind is Line or Triangle or Point;

    /// <summary>What the figure's angles make together: 180° on a line and in a triangle, 360° around a point.</summary>
    public static int Total(int kind) => kind == Point ? 360 : 180;

    /// <summary>
    /// Whether the numbers make a question: a figure, a line with one angle given and the others with two, and every
    /// angle, the missing one too, at least <see cref="MinAngle"/>.
    /// </summary>
    public static bool Supports(int a, int b, int kind)
    {
        if (!IsKind(kind) || a < MinAngle || (kind == Line ? b != 0 : b < MinAngle))
        {
            return false;
        }

        return Total(kind) - (long)a - b >= MinAngle;
    }

    /// <summary>The missing angle: the total less the angles given.</summary>
    public static int Answer(int a, int b, int kind) => Total(kind) - a - b;

    /// <summary>
    /// The code of a wrong answer (specs/032 FR-001): the angles taken from the wrong total, 90°, 180°, or 360°; only one
    /// of two angles taken away; the two angles added and left there; or one of the angles given, as if the missing one
    /// were as large.
    /// </summary>
    public static string Slip(int a, int b, int kind, long v)
    {
        foreach (var total in new[] { 90, 180, 360 })
        {
            if (total != Total(kind) && v == total - (long)a - b && v > 0)
            {
                return "total";
            }
        }

        if (kind != Line && (v == Total(kind) - (long)a || v == Total(kind) - (long)b))
        {
            return "one";
        }

        if (kind != Line && v == (long)a + b)
        {
            return "added";
        }

        if (v == a || (kind != Line && v == b))
        {
            return "same";
        }

        return "generic";
    }
}
