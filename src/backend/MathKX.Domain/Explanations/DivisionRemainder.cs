namespace MathKX.Domain.Explanations;

/// <summary>
/// Division with a remainder (specs/097 FR-001, FR-002): <c>a</c> is divided by <c>b</c>, and the question asks what is left over, 2 for
/// 17 divided by 5.
/// </summary>
public static class DivisionRemainder
{
    public const int Max = 99;
    public const int MaxBy = 9;
    public const int MaxTimes = 49;
    public const int MaxRest = 8;

    /// <summary>Something is left over, and it is not also the number of groups, where answering with the groups would be right.</summary>
    public static bool Supports(int a, int b) => a is > 0 and <= Max && b is >= 2 and <= MaxBy && Times(a, b) >= 2 && a % b != 0 && a % b != Times(a, b);

    public static int Answer(int a, int b) => a % b;

    /// <summary>How many whole groups of <c>b</c> there are in <c>a</c>, as 3 for 17 and 5.</summary>
    public static int Times(int a, int b) => a / b;

    /// <summary>What the whole groups take, as 15 for 17 and 5.</summary>
    public static int Used(int a, int b) => a - (a % b);

    /// <summary>
    /// The code of a wrong answer (specs/097 FR-001): the number of groups is <c>count</c>, what they take <c>used</c>, and anything else
    /// from <c>b</c> up <c>large</c>; 0 is <c>none</c>, and how much another group lacks <c>missing</c>.
    /// </summary>
    public static string Slip(int a, int b, long value) =>
        value == Times(a, b) ? "count"
        : value == Used(a, b) ? "used"
        : value >= b ? "large"
        : value == 0 ? "none"
        : value == b - Answer(a, b) ? "missing"
        : "generic";
}
