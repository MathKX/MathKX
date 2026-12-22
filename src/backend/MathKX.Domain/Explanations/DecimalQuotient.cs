namespace MathKX.Domain.Explanations;

/// <summary>
/// <c>a : b</c> (specs/064 FR-001, FR-002): a number with tenths shared into a whole number of equal parts, as 1.2 : 3, or
/// how many times a number with tenths goes into another, as 1.2 : 0.3. Both are whole numbers of hundredths, as in
/// <see cref="DecimalSum"/>, and the answer is a whole number of tenths, or a whole number.
/// </summary>
public static class DecimalQuotient
{
    public const int MinFirst = 40;
    public const int MaxFirst = 990;
    public const int MinSecond = 20;
    public const int MaxSecond = 900;

    /// <summary>
    /// The first has at most one decimal, and one when it is shared; the second is a whole number from 2 to 9, or has one
    /// decimal. It comes out even, each part is at least 2 tenths, and it goes in at least twice. The answer is neither the
    /// number of tenths in <c>b</c>, which the help shows, nor what subtracting gives, as for 4.5 and 1.5 or 4.5 and 3.
    /// </summary>
    public static bool Supports(int a, int b)
    {
        if (a is < MinFirst or > MaxFirst || b is < MinSecond or > MaxSecond || a % 10 != 0 || b % 10 != 0 || b == DecimalSum.One)
        {
            return false;
        }

        var (tenths, by) = (Tenths(a), By(b));
        return tenths % by == 0 && tenths / by >= 2 && (IsWhole(b) ? !IsWhole(a) : tenths / by != by) && a - b != Answer(a, b);
    }

    public static bool IsWhole(int n) => n % DecimalSum.One == 0;

    /// <summary>How many tenths the first number is.</summary>
    public static int Tenths(int a) => a / 10;

    /// <summary>The number of parts when <c>b</c> is whole, or how many tenths it is.</summary>
    public static int By(int b) => IsWhole(b) ? b / DecimalSum.One : b / 10;

    /// <summary>The quotient in hundredths.</summary>
    public static int Answer(int a, int b) => a * DecimalSum.One / b;

    /// <summary>
    /// The code of a wrong answer (specs/064 FR-001), by its value: a number of tenths given as a whole number, as
    /// 1.2 : 3 = 4, is <c>tenths</c>; a number of times given in tenths, as 1.2 : 0.3 = 0.4, <c>kept</c>; the second number
    /// divided by the first <c>turned</c>; the product <c>multiplied</c>; the difference <c>subtracted</c>; and the right
    /// digits with the point elsewhere <c>point</c>.
    /// </summary>
    public static string Slip(int a, int b, decimal value)
    {
        var count = Tenths(a) / By(b);
        if (IsWhole(b) ? value == count : value * 10 == count)
        {
            return IsWhole(b) ? "tenths" : "kept";
        }

        return value * a == b ? "turned"
            : value * DecimalSum.One * DecimalSum.One == (long)a * b ? "multiplied"
            : value * DecimalSum.One == a - b ? "subtracted"
            : DecimalSum.SameDigits(value, count) ? "point"
            : "generic";
    }
}
