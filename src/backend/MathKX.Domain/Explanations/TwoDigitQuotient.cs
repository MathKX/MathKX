using System.Globalization;

namespace MathKX.Domain.Explanations;

/// <summary>
/// Dividing larger numbers (specs/098 FR-001, FR-002): <c>a : b</c>, where the answer has two digits. <c>a</c> is split in two parts
/// that <c>b</c> goes into, one of them a whole number of tens times <c>b</c>: <c>84 : 6 = 60 : 6 + 24 : 6 = 10 + 4</c>.
/// </summary>
public static class TwoDigitQuotient
{
    public const int Max = 999;
    public const int MaxBy = 9;
    public const int MaxOver = 8;
    private const int Ten = 10;

    public static bool Supports(int a, int b) => a is > 0 and <= Max && b is >= 2 and <= MaxBy && a % b == 0 && a / b is > Ten and < Ten * Ten && a / b % Ten != 0;

    public static int Answer(int a, int b) => a / b;

    /// <summary>What the first part gives, as 10 for 84 : 6.</summary>
    public static int Tens(int a, int b) => (a / b) - (a / b % Ten);

    /// <summary>What the second part gives, as 4 for 84 : 6.</summary>
    public static int Ones(int a, int b) => a / b % Ten;

    /// <summary>How many tens are left when the tens of <c>a</c> are divided, as 2 for 84 : 6.</summary>
    public static int Over(int a, int b) => a / Ten % b;

    /// <summary>
    /// The code of a wrong answer (specs/098 FR-001): the numbers multiplied, <c>times</c>; only one <c>part</c> divided; the tens left
    /// over forgotten, as 21 for 96 : 4, <c>regroup</c>; the two parts of the answer written side by side, as 104, <c>joined</c>; a
    /// <c>ten</c> too many or too few; or one too many or too few, <c>near</c>.
    /// </summary>
    public static string Slip(int a, int b, long value)
    {
        var (tens, ones, x) = (Tens(a, b), Ones(a, b), Answer(a, b));
        return value == (long)a * b ? "times"
            : value == tens || value == ones ? "part"
            : Over(a, b) > 0 && value == tens + (a % Ten / b) ? "regroup"
            : value.ToString(CultureInfo.InvariantCulture) == string.Create(CultureInfo.InvariantCulture, $"{tens}{ones}") ? "joined"
            : Math.Abs((decimal)value - x) == Ten ? "ten"
            : Math.Abs((decimal)value - x) == 1 ? "near"
            : "generic";
    }
}
