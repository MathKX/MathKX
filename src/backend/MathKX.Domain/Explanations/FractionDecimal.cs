namespace MathKX.Domain.Explanations;

/// <summary>
/// <c>a/b</c> as a decimal (specs/065 FR-001, FR-002): the parts are cut into tenths or hundredths of a whole, so the decimal
/// is exact, as 3/4 = 75/100 = 0.75.
/// </summary>
public static class FractionDecimal
{
    /// <summary>The most wholes in a fraction above 1.</summary>
    public const int MaxWholes = 2;
    public const int MaxBottom = 50;
    public const int MaxTop = (MaxBottom * (MaxWholes + 1)) - 1;

    /// <summary>The numbers of parts that can be cut into tenths, and those that can only be cut into hundredths.</summary>
    public static readonly IReadOnlyList<int> Bottoms = [2, 4, 5, 10, 20, 25, 50];

    /// <summary>A fraction below 3 that is not a whole number.</summary>
    public static bool Supports(int a, int b) => Bottoms.Contains(b) && a >= 1 && a < b * (MaxWholes + 1) && a % b != 0;

    /// <summary>How many decimals the parts are cut for: 1 for tenths, 2 for hundredths.</summary>
    public static int Places(int b) => 10 % b == 0 ? 1 : 2;

    /// <summary>10 or 100, the parts each whole is cut into.</summary>
    public static int Cells(int b) => Places(b) == 1 ? 10 : 100;

    /// <summary>The decimal in hundredths.</summary>
    public static int Answer(int a, int b) => a * DecimalSum.One / b;

    /// <summary>
    /// The code of a wrong answer (specs/065 FR-001), by its value. The numbers of the fraction written as the digits of a
    /// decimal, as 3/4 = 3.4 or 0.34 or 1/4 = 0.4, is <c>digits</c>; the parts written straight after the point, as 3/4 = 0.3 or
    /// 7/4 = 1.3, <c>rest</c>; one part, as 3/4 = 0.25, <c>part</c>; <c>b</c> divided by <c>a</c> <c>flipped</c>; and the right
    /// digits with the point elsewhere, as 75, <c>point</c>.
    /// </summary>
    public static string Slip(int a, int b, decimal value)
    {
        if (value == Joined(a, b) || value == Joined(0, (a * Scale(b)) + b) || (a == 1 && value == Joined(0, b)))
        {
            return "digits";
        }

        return value == Joined(a / b, a % b) ? "rest"
            : a > 1 && value * b == 1 ? "part"
            : value * a == b ? "flipped"
            : DecimalSum.SameDigits(value, Answer(a, b)) ? "point"
            : "generic";
    }

    /// <summary><c>whole</c> before the point and <c>decimals</c> after it, as they are written: 3 and 20 give 3.20.</summary>
    private static decimal Joined(int whole, int decimals) => whole + ((decimal)decimals / Scale(decimals));

    /// <summary>The power of ten with one more digit than the number: 10 for 4 and 100 for 34.</summary>
    private static int Scale(int n) => n < 10 ? 10 : n < 100 ? 100 : n < 1000 ? 1000 : n < 10_000 ? 10_000 : 100_000;
}
