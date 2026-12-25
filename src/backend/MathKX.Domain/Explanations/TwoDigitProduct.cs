namespace MathKX.Domain.Explanations;

/// <summary>
/// Multiplying two-digit numbers (specs/096 FR-001, FR-002): <c>a · b</c> with <c>b</c> of one digit. The tens and the ones of <c>a</c>
/// are multiplied by themselves and then added: <c>23 · 4 = 80 + 12</c>.
/// </summary>
public static class TwoDigitProduct
{
    public const int Max = 99;
    public const int MaxTimes = 9;
    public const int MaxOnes = 81;
    private const int Ten = 10;

    public static bool Supports(int a, int b) => a is > Ten and <= Max && a % Ten != 0 && b is >= 2 and <= MaxTimes;

    public static int Answer(int a, int b) => a * b;

    /// <summary>What the tens come to, as 80 for 23 · 4.</summary>
    public static int Tens(int a, int b) => (a - (a % Ten)) * b;

    /// <summary>What the ones come to, as 12 for 23 · 4.</summary>
    public static int Ones(int a, int b) => a % Ten * b;

    /// <summary>
    /// The code of a wrong answer (specs/096 FR-001): the numbers <c>added</c>; the tens from the ones forgotten, as 82 for 23 · 4,
    /// <c>carry</c>; the two parts written side by side, as 812 or 8012, <c>joined</c>; only the tens or only the ones multiplied, <c>part</c>; or
    /// <c>a</c> counted <c>once</c> too many or too few.
    /// </summary>
    public static string Slip(int a, int b, long value)
    {
        var (tens, ones, x, down) = (Tens(a, b), Ones(a, b), Answer(a, b), a % Ten);
        return value == a + b ? "added"
            : ones >= Ten && value == x - (ones - (ones % Ten)) ? "carry"
            : ones >= Ten && (value == (tens * Ten) + ones || value == (tens * Ten * Ten) + ones) ? "joined"
            : value == tens || value == ones || value == tens + down || value == a - down + ones ? "part"
            : value == x + a || value == x - a ? "once"
            : "generic";
    }
}
