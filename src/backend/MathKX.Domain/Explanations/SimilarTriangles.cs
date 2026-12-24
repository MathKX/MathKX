namespace MathKX.Domain.Explanations;

/// <summary>
/// Sides of similar triangles (specs/099 FR-001, FR-002): the first has the sides <c>a</c> and <c>b</c>, and <c>c</c> is the side of the
/// second that matches <c>a</c>. The question asks for the one that matches <c>b</c>: 18 for 4, 6, and 12.
/// </summary>
public static class SimilarTriangles
{
    public const int MinSmall = 2;
    public const int MaxSmall = 20;
    public const int MaxSide = 60;
    public const int MaxChange = 50;
    private const int Ten = 10;

    /// <summary>How many times as large the second triangle is, in tenths; below 0, how many times as large the first is.</summary>
    public static readonly IReadOnlyList<int> Changes = [-50, -40, -30, -20, 15, 20, 30, 40, 50];

    /// <summary>The numbers of a question from two sides of the smaller triangle, or null when a side is not a whole number.</summary>
    public static (int A, int B, int C)? Sides(int side, int other, int change)
    {
        var (large, longer) = (side * Math.Abs(change), other * Math.Abs(change));
        return large % Ten != 0 || longer % Ten != 0 ? null
            : change > 0 ? (side, other, large / Ten)
            : (large / Ten, longer / Ten, side);
    }

    /// <summary>
    /// Two different sides, one of the <see cref="Changes"/>, and an answer that is neither a given side nor the number of times. <c>b</c>
    /// and <c>c</c> are different too, or "the side that matches 4 cm" would be said of both.
    /// </summary>
    public static bool Supports(int a, int b, int c)
    {
        if (a is < MinSmall or > MaxSide || b is < MinSmall or > MaxSide || c is < MinSmall or > MaxSide || a == b || b == c || Change(a, c) is not { } change || b * c % a != 0)
        {
            return false;
        }

        var x = b * c / a;
        return Math.Min(a, c) <= MaxSmall && Math.Min(b, x) is >= MinSmall and <= MaxSmall && x <= MaxSide && x != a && x * Ten != Math.Abs(change);
    }

    /// <summary>The side that matches <c>b</c>.</summary>
    public static int? Answer(int a, int b, int c) => Supports(a, b, c) ? b * c / a : null;

    /// <summary>How many times as long the sides of the larger triangle are, as <c>3</c> or <c>1.5</c>.</summary>
    public static string Times(int a, int c) => DecimalText.OfHundredths(Math.Max(a, c) * DecimalSum.One / Math.Min(a, c));

    /// <summary>
    /// The code of a wrong answer (specs/099 FR-001): as much <c>added</c> to the one side as to the other; the number of times itself,
    /// <c>factor</c>; the side made shorter when it should be longer, or the other way, <c>direction</c>; a side that is <c>given</c>; or
    /// the <c>product</c> of the two sides that are not a pair.
    /// </summary>
    public static string Slip(int a, int b, int c, long value) =>
        value == b + c - a ? "added"
        : value * Math.Min(a, c) == Math.Max(a, c) ? "factor"
        : (Int128)value * c == (long)b * a ? "direction"
        : value == a || value == b || value == c ? "given"
        : value == (long)b * c ? "product"
        : "generic";

    private static int? Change(int a, int c)
    {
        var tenths = Math.Max(a, c) * Ten;
        if (tenths % Math.Min(a, c) != 0)
        {
            return null;
        }

        var change = tenths / Math.Min(a, c) * (c > a ? 1 : -1);
        return Changes.Contains(change) ? change : null;
    }
}
