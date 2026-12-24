namespace MathKX.Domain.Explanations;

/// <summary>
/// Adding two-digit numbers (specs/094 FR-001, FR-002): the tens and the ones are added by themselves, and then together. Neither
/// number is whole tens, so there are always ones to add.
/// </summary>
public static class TwoDigitSum
{
    public const int Max = 89;
    public const int MaxOnes = 18;
    private const int Ten = 10;

    public static bool Supports(int a, int b) => IsNumber(a) && IsNumber(b);

    public static int Answer(int a, int b) => a + b;

    /// <summary>What the tens come to, as 70 for 38 + 45.</summary>
    public static int Tens(int a, int b) => Answer(a, b) - Ones(a, b);

    /// <summary>What the ones come to, as 13 for 38 + 45.</summary>
    public static int Ones(int a, int b) => (a % Ten) + (b % Ten);

    /// <summary>
    /// The code of a wrong answer (specs/094 FR-001): the ten from the ones forgotten, <c>carry</c>; the two sums written side by side,
    /// as 713, <c>joined</c>; only <c>part</c> of the numbers added; <c>subtracted</c>; or one too many or too few, <c>near</c>.
    /// </summary>
    public static string Slip(int a, int b, long value)
    {
        var (tens, ones, sum) = (Tens(a, b), Ones(a, b), Answer(a, b));
        return ones >= Ten && value == sum - Ten ? "carry"
            : ones >= Ten && value == (tens * Ten) + ones ? "joined"
            : value == tens || value == ones || value == sum - (a % Ten) || value == sum - (b % Ten) || value == a + (b % Ten) || value == b + (a % Ten) ? "part"
            : value == Math.Abs(a - b) ? "subtracted"
            : Math.Abs((decimal)value - sum) == 1 ? "near"
            : "generic";
    }

    private static bool IsNumber(int n) => n is > Ten and <= Max && n % Ten != 0;
}
