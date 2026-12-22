namespace MathKX.Domain.Explanations;

/// <summary>
/// <c>a · b</c> with <c>b</c> 10 or 100 (specs/067 FR-001, FR-002): every digit of a decimal moves one or two places to the
/// left. Both are whole numbers of hundredths, as in <see cref="DecimalSum"/>, so 10 is 1000, and the product is a whole
/// number of hundredths too.
/// </summary>
public static class DecimalShift
{
    public const int MaxFirst = 999;
    public const int Ten = 10 * DecimalSum.One;
    public const int Hundred = 100 * DecimalSum.One;

    /// <summary>A number below 10 with one or two decimals, times 10 or 100.</summary>
    public static bool Supports(int a, int b) => a is >= 1 and <= MaxFirst && a % DecimalSum.One != 0 && b is Ten or Hundred;

    /// <summary>The number of zeros in 10 or 100, which is how many places each digit moves.</summary>
    public static int Moves(int b) => b == Ten ? 1 : 2;

    /// <summary>The product in hundredths.</summary>
    public static int Answer(int a, int b) => a * (b / DecimalSum.One);

    /// <summary>The highest place of the answer: 0 for ones, 1 for tens, and 2 for hundreds.</summary>
    public static int Top(int a, int b) => Answer(a, b) switch { >= Hundred => 2, >= Ten => 1, _ => 0 };

    /// <summary>
    /// The digits of a number of hundredths, from the place <paramref name="top"/> to the last of <paramref name="places"/>
    /// decimals. A place is empty before the first digit, unless it is the ones, and after the last of the number's <paramref name="written"/> decimals.
    /// </summary>
    public static int?[] Digits(int n, int top, int places, int written)
    {
        var digits = new int?[top + places + 1];
        for (var i = 0; i < digits.Length; i++)
        {
            var place = top - i;
            var worth = 1;
            for (var step = -2; step < place; step++)
            {
                worth *= 10;
            }

            digits[i] = (place > 0 && n < worth) || -place > written ? null : n / worth % 10;
        }

        return digits;
    }

    /// <summary>
    /// The code of a wrong answer (specs/067 FR-001), by its value: the same number, as when a zero is written after it,
    /// 3.5 · 10 = 3.50, is <c>unchanged</c>; the digits moved the other way <c>smaller</c>, and too many or too few places
    /// <c>places</c>; only the wholes multiplied, as 3.5 · 10 = 30.5, <c>parts</c>; and the sum <c>added</c>. None is ever right.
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
            return got < a ? "smaller" : "places";
        }

        var decimals = a % DecimalSum.One;
        return a > DecimalSum.One && got == Answer(a - decimals, b) + decimals ? "parts" : got == a + b ? "added" : "generic";
    }
}
