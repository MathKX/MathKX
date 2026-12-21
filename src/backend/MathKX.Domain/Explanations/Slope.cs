namespace MathKX.Domain.Explanations;

/// <summary>
/// The slope of a line through two points (specs/053 FR-001, FR-002): the line goes through <c>(a, b)</c> and
/// <c>(c, d)</c>, and the question asks for its slope, how much <c>y</c> changes when <c>x</c> grows by 1. Every
/// coordinate is a whole number from 0 to <see cref="MaxCoordinate"/>, so both points lie on the help's grid; the
/// second point lies 2 to <see cref="MaxRun"/> to the right of the first; and the slope is a whole number from
/// −<see cref="MaxSlope"/> to <see cref="MaxSlope"/>, never 0. The slope is also none of the numbers the working shows
/// before its last step: the four coordinates, how far x grows, and how far y changes.
/// </summary>
public static class Slope
{
    public const int MaxCoordinate = 10;
    public const int MaxRun = 5;
    public const int MaxSlope = 5;

    public static bool Supports(int a, int b, int c, int d)
    {
        if (!new[] { a, b, c, d }.All(n => n is >= 0 and <= MaxCoordinate))
        {
            return false;
        }

        var (run, rise) = (c - a, d - b);
        if (run is < 2 or > MaxRun || rise % run != 0)
        {
            return false;
        }

        var m = rise / run;
        return m != 0 && Math.Abs(m) <= MaxSlope && m != a && m != b && m != c && m != d && m != run;
    }

    /// <summary>How far x grows from the first point to the second.</summary>
    public static int Run(int a, int c) => c - a;

    /// <summary>How far y changes from the first point to the second: below 0 when the line goes down.</summary>
    public static int Rise(int b, int d) => d - b;

    /// <summary>The slope: the change in y shared by the change in x.</summary>
    public static int Answer(int a, int b, int c, int d) => Rise(b, d) / Run(a, c);

    /// <summary>
    /// The code of a wrong answer (specs/053 FR-001), by what the answer is, not by how it was reached: how far y
    /// changes, not shared by how far x grows; how far x grows; the slope with the wrong sign; or one point's y shared
    /// by its x, as if the line went through (0, 0).
    /// </summary>
    public static string Slip(int a, int b, int c, int d, long v)
    {
        if (v == Rise(b, d))
        {
            return "rise";
        }

        if (v == Run(a, c))
        {
            return "run";
        }

        if (v == -Answer(a, b, c, d))
        {
            return "sign";
        }

        if ((a != 0 && b % a == 0 && v == b / a) || (c != 0 && d % c == 0 && v == d / c))
        {
            return "point";
        }

        return "generic";
    }
}
