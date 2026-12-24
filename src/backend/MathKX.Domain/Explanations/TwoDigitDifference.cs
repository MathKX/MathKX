namespace MathKX.Domain.Explanations;

/// <summary>
/// Subtracting two-digit numbers (specs/095 FR-001, FR-002): <c>a − b</c>, the tens of <c>b</c> first and then its ones, by way of
/// whole tens when <c>a</c> has too few ones: <c>52 − 28 = 52 − 20 − 2 − 6</c>.
/// </summary>
public static class TwoDigitDifference
{
    public const int Max = 140;
    public const int MaxTaken = 89;
    private const int Ten = 10;

    public static bool Supports(int a, int b) => a is > 0 and <= Max && b is > Ten and <= MaxTaken && b % Ten != 0 && b < a;

    public static int Answer(int a, int b) => a - b;

    /// <summary>What is left when only the tens are gone, as 32 for 52 − 28.</summary>
    public static int WithoutTens(int a, int b) => a - b + (b % Ten);

    /// <summary>How many ones <c>a</c> lacks to take away those of <c>b</c>, as 6 for 52 − 28; 0 when it has enough.</summary>
    public static int Missing(int a, int b) => Math.Max(0, (b % Ten) - (a % Ten));

    /// <summary>
    /// The code of a wrong answer (specs/095 FR-001): the numbers <c>added</c>; a <c>ten</c> too many or too few; only the tens or only the
    /// ones taken away, <c>part</c>; the <c>ones</c> of <c>a</c> taken from those of <c>b</c>, as 36 for 52 − 28; or one too many or too
    /// few, <c>near</c>.
    /// </summary>
    public static string Slip(int a, int b, long value)
    {
        var (x, missing) = (Answer(a, b), Missing(a, b));
        return value == a + b ? "added"
            : Math.Abs((decimal)value - x) == Ten ? "ten"
            : value == WithoutTens(a, b) || value == a - (b % Ten) ? "part"
            : missing > 0 && value == x + (2 * missing) ? "ones"
            : Math.Abs((decimal)value - x) == 1 ? "near"
            : "generic";
    }
}
