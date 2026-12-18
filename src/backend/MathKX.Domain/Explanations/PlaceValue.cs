using System.Globalization;

namespace MathKX.Domain.Explanations;

/// <summary>
/// Place value (specs/027 FR-001, FR-002): what the digit <c>c</c> is worth in <c>a</c>, where it stands in the place
/// <c>b</c>: tens, hundreds, or thousands. The digit is not 0, stands once in <c>a</c>, so the question names one place,
/// and <c>a</c> is at most 9999. The answer is <c>c · b</c>.
/// </summary>
public static class PlaceValue
{
    public const int MaxNumber = 9999;

    /// <summary>The places asked: 10¹ to 10³, as the generator's <c>digits</c> 1 to 3.</summary>
    public static int Place(int digits) => digits switch { 1 => 10, 2 => 100, 3 => 1000, _ => 0 };

    /// <summary>The digit of <c>a</c> in the place <c>b</c>.</summary>
    public static int Digit(int a, int b) => b > 0 ? a / b % 10 : 0;

    /// <summary>Whether the numbers make a question: a place of a, with a digit other than 0 that stands once in a.</summary>
    public static bool Supports(int a, int b)
    {
        if (b is not (10 or 100 or 1000) || a < b || a > MaxNumber)
        {
            return false;
        }

        var digit = Digit(a, b);
        return digit != 0 && a.ToString(CultureInfo.InvariantCulture).Count(ch => ch - '0' == digit) == 1;
    }

    public static int Answer(int a, int b) => Digit(a, b) * b;

    /// <summary>
    /// The code of a wrong answer (specs/027 FR-004): the digit alone; the digit in the place before or after; or the
    /// number from that place on, as 47 for the 4 in 347.
    /// </summary>
    public static string Slip(int a, int b, long v)
    {
        var digit = Digit(a, b);
        if (v == digit)
        {
            return "digit";
        }

        if (v == digit * b * 10L || v == digit * (b / 10))
        {
            return "shifted";
        }

        return v == a % (b * 10) ? "tail" : "generic";
    }
}
