namespace MathKX.Domain.Explanations;

/// <summary>
/// Subtraction within 20 (specs/093 FR-001, FR-002): <c>a − b</c>, where <c>b</c> has one digit and something is left. Across ten,
/// the working goes by way of ten: <c>13 − 5 = 13 − 3 − 2</c>.
/// </summary>
public static class TakeAway
{
    public const int Max = 20;
    public const int MaxTaken = 9;
    private const int Ten = 10;

    public static bool Supports(int a, int b) => a is >= 2 and <= Max && b is >= 1 and <= MaxTaken && b < a;

    public static int Answer(int a, int b) => a - b;

    /// <summary>How many of <c>a</c> are over ten, when more than those are taken away; otherwise 0.</summary>
    public static int OverTen(int a, int b) => a > Ten && a - b < Ten ? a - Ten : 0;

    /// <summary>How many are left to take away when those over ten are gone.</summary>
    public static int Rest(int a, int b) => b - OverTen(a, b);

    /// <summary>
    /// The code of a wrong answer (specs/093 FR-001): the numbers <c>added</c>; across ten, the smaller <c>ones</c> taken from the
    /// larger, as 12 for 13 − 5; or one too many or too few, <c>near</c>.
    /// </summary>
    public static string Slip(int a, int b, long value) =>
        value == a + b ? "added"
        : OverTen(a, b) is > 0 and var over && value == Ten + b - over ? "ones"
        : Math.Abs((decimal)value - Answer(a, b)) == 1 ? "near"
        : "generic";
}
