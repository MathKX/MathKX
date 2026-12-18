namespace MathKX.Domain.Explanations;

/// <summary>
/// Products and quotients of whole numbers (specs/020 FR-002): equal groups that fit a phone, and arrays of rows of
/// squares that fit a grid of 10 by 10, as a rectangle does (specs/018).
/// </summary>
public static class Multiplication
{
    public const int GroupsMin = 2;

    public const int GroupsMax = 5;

    public const int SizeMax = 6;

    /// <summary>The largest factor, a row or a square in each row of a grid.</summary>
    public const int FactorMax = RectangleFigure.GridMax;

    public const int DivisorMin = 2;

    /// <summary><c>a</c> equal groups of <c>b</c>.</summary>
    public static bool GroupsSupports(int a, int b) => a is >= GroupsMin and <= GroupsMax && b is >= 1 and <= SizeMax;

    /// <summary><c>a · b</c>, as <c>a</c> rows of <c>b</c> squares.</summary>
    public static bool TimesSupports(int a, int b) => a is >= 1 and <= FactorMax && b is >= 1 and <= FactorMax;

    /// <summary><c>a : b</c> with a whole answer of 1 to 10 and a divisor of 2 to 10.</summary>
    public static bool QuotientSupports(int a, int b) => b is >= DivisorMin and <= FactorMax && a % b == 0 && a / b is >= 1 and <= FactorMax;

    /// <summary>The running totals the last step writes: <c>b</c>, <c>2b</c>, up to <c>a · b</c>.</summary>
    public static int[] Totals(int a, int b) => Enumerable.Range(1, a).Select(n => n * b).ToArray();
}
