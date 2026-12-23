using System.Globalization;

namespace MathKX.Domain.Explanations;

/// <summary>
/// A number in standard form (specs/086 FR-001, FR-002): <c>a</c> tenths, from 1.1 to 9.9, times 10 to the power of <c>b</c>.
/// The question asks for the number written out, <c>c</c> is <see cref="WriteOut"/>, or for the exponent of a number given
/// written out, <c>c</c> is <see cref="Exponent"/>.
/// </summary>
public static class StandardForm
{
    public const int MaxTenths = 99;
    public const int MaxExponent = 8;
    public const int WriteOut = 1;
    public const int Exponent = 2;
    private const int MinTenths = 11;

    /// <summary>An exponent to find is not the number in front, which the question gives.</summary>
    public static bool Supports(int a, int b, int c) =>
        a is >= MinTenths and <= MaxTenths && c switch { WriteOut => b is >= 3 and <= 6, Exponent => b is (>= 3 and <= MaxExponent) or (>= -5 and <= -3) && a != 10 * b, _ => false };

    /// <summary>The number itself.</summary>
    public static decimal Value(int a, int b) => a / 10m * PowerOfTen(b);

    /// <summary>10 to the power of <paramref name="b"/>, from −28 to 28.</summary>
    public static decimal PowerOfTen(int b) => Enumerable.Repeat(b < 0 ? 0.1m : 10m, Math.Abs(b)).Aggregate(1m, (product, factor) => product * factor);

    public static int Answer(int a, int b, int c) => c == WriteOut ? (int)Value(a, b) : b;

    /// <summary>The number in front, as 4.5 or 3.</summary>
    public static string Front(int a) => Plain(a, 0);

    /// <summary>The number without spaces, as 3200000 or 0.00072.</summary>
    public static string Plain(int a, int b) => Value(a, b).ToString("0.######", CultureInfo.InvariantCulture);

    /// <summary>The number as a learner reads it, with a space between the thousands of a large one, as 3 200 000.</summary>
    public static string Written(int a, int b) => b > 0 && Value(a, b) is var value && value == decimal.Truncate(value) ? MapScale.Spaced((int)value) : Plain(a, b);

    /// <summary>
    /// Whether the working of the first number passes the second: 3.2 · 10^6 passes 3.2 · 10^3 = 3200, and 7.2 · 10^-4 passes
    /// 7.2 · 10^-3 (PR 169 review).
    /// </summary>
    public static bool Passes(int b, int other) => Math.Sign(b) == Math.Sign(other) && Math.Abs(other) <= Math.Abs(b);

    /// <summary>
    /// The code of a wrong answer (specs/086 FR-001). For the number written out: as many zeros <c>added</c> as the exponent says; the
    /// right digits in the wrong <c>place</c>; multiplied by the exponent, <c>times</c>, with or without the 10; or the <c>power</c> of ten alone. For the
    /// exponent: the <c>zeros</c>, the <c>digits</c>, or the <c>decimals</c> counted, or the <c>sign</c> turned.
    /// </summary>
    public static string Slip(int a, int b, int c, long value)
    {
        var tenths = a % 10 != 0;
        if (c == WriteOut)
        {
            var number = (long)Value(a, b);
            return tenths && value == number * 10 ? "added"
                : value > 0 && SameDigits(value, number) ? "place"
                : value * 10 == (long)a * b || value == (long)a * b ? "times" // 3 · 4, and 3 · 10 · 4
                : value == (long)PowerOfTen(b) ? "power"
                : "generic";
        }

        // The zeros after the first digits of a large number, or between the decimal mark and the first digit of a small one.
        var (count, size) = (Math.Abs(b), Math.Abs(value));
        return value == -b ? "sign"
            : (b > 0 ? value : size) == count - 1 && (b < 0 || tenths) ? "zeros"
            : b > 0 && value == count + 1 ? "digits"
            : b < 0 && tenths && size == count + 1 ? "decimals"
            : "generic";
    }

    private static bool SameDigits(long one, long other)
    {
        static long Digits(long n)
        {
            while (n % 10 == 0)
            {
                n /= 10;
            }

            return n;
        }

        return Digits(one) == Digits(other);
    }
}
