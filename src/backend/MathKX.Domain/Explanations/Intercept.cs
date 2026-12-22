namespace MathKX.Domain.Explanations;

/// <summary>
/// The intercept of a line through two points (specs/055 FR-001, FR-002): the line goes through <c>(a, b)</c> and
/// <c>(c, d)</c>, and the question asks where it crosses the y axis, the value of y where x is 0. Every coordinate is a
/// whole number from 0 to <see cref="MaxCoordinate"/>, so both points lie on the help's grid, and the first lies at
/// least one step right of the y axis; the second point lies 2 to <see cref="MaxRun"/> to the right of the first; the
/// slope is a whole number from −<see cref="MaxSlope"/> to <see cref="MaxSlope"/>, never 0; and the intercept is a whole
/// number from 1 to <see cref="MaxCoordinate"/>, so the line crosses the y axis on the grid, above 0. The intercept is
/// also none of the numbers the working shows before its last step: the four coordinates, how far x grows, how far y
/// changes, and the slope.
/// </summary>
public static class Intercept
{
    public const int MaxCoordinate = 10;
    public const int MaxRun = 5;
    public const int MaxSlope = 5;

    public static bool Supports(int a, int b, int c, int d)
    {
        if (!new[] { a, b, c, d }.All(n => n is >= 0 and <= MaxCoordinate) || a < 1)
        {
            return false;
        }

        var (run, rise) = (c - a, d - b);
        if (run is < 2 or > MaxRun || rise % run != 0)
        {
            return false;
        }

        var m = rise / run;
        if (m == 0 || Math.Abs(m) > MaxSlope)
        {
            return false;
        }

        var n = b - (m * a);
        return n is >= 1 and <= MaxCoordinate && !new[] { a, b, c, d, run, rise, m }.Contains(n);
    }

    /// <summary>How far x grows from the first point to the second.</summary>
    public static int Run(int a, int c) => c - a;

    /// <summary>How far y changes from the first point to the second: below 0 when the line goes down.</summary>
    public static int Rise(int b, int d) => d - b;

    /// <summary>The slope: the change in y shared by the change in x.</summary>
    public static int Slope(int a, int b, int c, int d) => Rise(b, d) / Run(a, c);

    /// <summary>The intercept: from the first point, a steps left to the y axis, so y changes by the slope a times the other way.</summary>
    public static int Answer(int a, int b, int c, int d) => b - (Slope(a, b, c, d) * a);

    /// <summary>
    /// The code of a wrong answer (specs/055 FR-001), by what the answer is, not by how it was reached: one point's y, as
    /// if a point lay on the y axis; the slope; the first point's y changed by the slope a times the wrong way, as if the
    /// y axis lay to the right; or the first point's y changed by the slope once, as if the first point lay one step
    /// from the y axis.
    /// </summary>
    public static string Slip(int a, int b, int c, int d, long v)
    {
        var m = Slope(a, b, c, d);
        if (v == b || v == d)
        {
            return "point";
        }

        if (v == m)
        {
            return "slope";
        }

        if (v == b + (m * a))
        {
            return "direction";
        }

        if (v == b - m)
        {
            return "onestep";
        }

        return "generic";
    }
}
