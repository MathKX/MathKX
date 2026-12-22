namespace MathKX.Domain.Explanations;

/// <summary>
/// <c>a : b</c> with <c>b</c> 10 or 100 (specs/068 FR-001, FR-002): every digit moves one or two places to the right. Both are
/// whole numbers of hundredths, as in <see cref="DecimalShift"/>, so 10 is 1000, and so is the quotient.
/// </summary>
public static class PlaceQuotient
{
    /// <summary>999 in hundredths.</summary>
    public const int MaxFirst = MaxDigits * DecimalSum.One;
    private const int MaxDigits = 999;

    /// <summary>
    /// A whole number by 10 or 100, or a number with one decimal by 10. It has at most three digits, and the last one is not
    /// a zero, so every digit is seen to move and the answer has no zero to leave out.
    /// </summary>
    public static bool Supports(int a, int b) =>
        a is > 0 and <= MaxFirst && a % 10 == 0 && Number(a) is var digits && digits <= MaxDigits && digits % 10 != 0
        && (b == DecimalShift.Ten || (b == DecimalShift.Hundred && Decimals(a) == 0));

    /// <summary>How many decimals the number divided has: none or one.</summary>
    public static int Decimals(int a) => a % DecimalSum.One == 0 ? 0 : 1;

    /// <summary>The quotient in hundredths.</summary>
    public static int Answer(int a, int b) => a / (b / DecimalSum.One);

    /// <summary>The highest place of the number divided: 0 for ones, 1 for tens, and 2 for hundreds.</summary>
    public static int Top(int a) => a switch { >= DecimalShift.Hundred => 2, >= DecimalShift.Ten => 1, _ => 0 };

    /// <summary>
    /// The code of a wrong answer (specs/068 FR-001), by its value: the same number is <c>unchanged</c>; the digits moved the
    /// other way <c>greater</c>, and too many or too few places <c>places</c>; a zero inside the number lost, as
    /// 205 : 100 = 2.5, <c>zero</c>; the last digits left out, as 35 : 10 = 3, <c>dropped</c>; and the difference
    /// <c>subtracted</c>. None is ever right.
    /// </summary>
    public static string Slip(int a, int b, decimal value)
    {
        var got = value * DecimalSum.One;
        if (got == a)
        {
            return "unchanged";
        }

        if (DecimalSum.SameDigits(value, a))
        {
            return got > a ? "greater" : "places";
        }

        var (digits, answer) = (Number(a), Answer(a, b));
        if (digits > 100 && digits / 10 % 10 == 0 && DecimalSum.SameDigits(value, (digits / 100 * 10) + (digits % 10)))
        {
            return "zero";
        }

        return got > 0 && (got == answer - (answer % DecimalSum.One) || got == answer - (answer % 10)) ? "dropped"
            : got == a - b ? "subtracted"
            : "generic";
    }

    /// <summary>The number divided without its decimal point: 24.6 is 246.</summary>
    private static int Number(int a) => Decimals(a) == 0 ? a / DecimalSum.One : a / 10;
}
