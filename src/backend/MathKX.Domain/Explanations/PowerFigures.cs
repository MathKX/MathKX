namespace MathKX.Domain.Explanations;

/// <summary>Powers <c>a^b</c> (specs/019 FR-002): a square number has a side that fits a grid, and a power a value of at most 1000.</summary>
public static class PowerFigure
{
    /// <summary>The largest side of a square on a grid, as for a rectangle (specs/018).</summary>
    public const int SideMax = RectangleFigure.GridMax;

    public const int BaseMin = 2;

    public const int BaseMax = 10;

    public const int ExponentMin = 2;

    /// <summary>The most factors the help writes out, one step each.</summary>
    public const int ExponentMax = 6;

    public const long ValueMax = 1000;

    /// <summary>A square number <c>a²</c> on a grid.</summary>
    public static bool SquareSupports(int side, int exponent) => side is >= 1 and <= SideMax && exponent == 2;

    /// <summary>A square root <c>√a</c> whose root is a side of 1 to 10, so <c>a</c> is a square number up to 100.</summary>
    public static bool RootSupports(int square, int index) => index == 2 && Root(square) is not null;

    public static bool PowerSupports(int a, int b) =>
        a is >= BaseMin and <= BaseMax && b is >= ExponentMin and <= ExponentMax && Value(a, b) <= ValueMax;

    /// <summary><c>a^b</c>, or long.MaxValue past it, so a large exponent is refused rather than overflowing.</summary>
    public static long Value(int a, int b)
    {
        if (b < 0)
        {
            return long.MaxValue;
        }

        long value = 1;
        for (var i = 0; i < b; i++)
        {
            if (a != 0 && Math.Abs(value) > long.MaxValue / Math.Abs((long)a))
            {
                return long.MaxValue;
            }

            value *= a;
        }

        return value;
    }

    /// <summary>The products the help writes, one more factor each: <c>a</c>, <c>a²</c>, up to <c>a^b</c>.</summary>
    public static long[] Products(int a, int b) => Enumerable.Range(1, b).Select(n => Value(a, n)).ToArray();

    /// <summary>The whole number from 1 to 10 whose square is <paramref name="square"/>, or null.</summary>
    public static int? Root(int square) => Enumerable.Range(1, SideMax).Cast<int?>().FirstOrDefault(r => r * r == square);
}

/// <summary>
/// A right triangle with whole sides (specs/019 FR-002): <c>a</c> across and <c>b</c> up around the right angle, and
/// the hypotenuse <c>c</c>, at most 30 cm, with short sides of at least 3 cm.
/// </summary>
public static class RightTriangle
{
    public const int SideMin = 3;

    public const int SideMax = 30;

    /// <summary>The hypotenuse of short sides <c>a</c> and <c>b</c>, or null when it is no whole number of at most 30.</summary>
    public static int? Hypotenuse(int a, int b) => a is >= SideMin and <= SideMax && b is >= SideMin and <= SideMax
        ? WholeRoot(((long)a * a) + ((long)b * b)) is int c && c <= SideMax ? c : null
        : null;

    /// <summary>The other short side, from short side <c>a</c> and hypotenuse <c>c</c>, or null when it is no whole number of at least 3.</summary>
    public static int? Leg(int a, int c) => a is >= SideMin and <= SideMax && c > a && c <= SideMax
        ? WholeRoot(((long)c * c) - ((long)a * a)) is int b && b >= SideMin ? b : null
        : null;

    /// <summary>The whole square root of <paramref name="n"/>, or null when it has none.</summary>
    public static int? WholeRoot(long n)
    {
        if (n < 0)
        {
            return null;
        }

        var root = (long)Math.Round(Math.Sqrt(n));
        return root * root == n ? checked((int)root) : null;
    }
}

/// <summary>One state of the square explorer: the side, the square number, and so the square root of it.</summary>
public sealed record SquareState(int Side, int Square);

/// <summary>
/// The lesson's square explorer (specs/019 FR-007): the learner makes a square on a grid one square larger or smaller,
/// and the domain supplies every value, so the app computes no mathematics.
/// </summary>
public static class SquareExplorer
{
    public static bool Supports(int side) => side is >= 1 and <= PowerFigure.SideMax;

    public static IReadOnlyList<SquareState> States() =>
        Enumerable.Range(1, PowerFigure.SideMax).Select(side => new SquareState(side, side * side)).ToList();
}
