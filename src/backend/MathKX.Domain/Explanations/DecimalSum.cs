using System.Globalization;

namespace MathKX.Domain.Explanations;

/// <summary>
/// <c>a + b</c> for two decimals (specs/061 FR-001, FR-002). Every number is a whole number of hundredths, so 0.3 is 30 and
/// 1.25 is 125, and nothing is ever rounded. Each number has one or two decimals, and the sum is below 10, so the working
/// has a column for ones, tenths, and hundredths.
/// </summary>
public static class DecimalSum
{
    public const int One = 100;
    public const int MaxNumber = 998;
    public const int MaxSum = 999;
    public const int PoolLimit = 4500;

    public static bool Supports(int a, int b) => a is >= 1 and <= MaxNumber && b is >= 1 and <= MaxNumber && a % One != 0 && b % One != 0 && a + b <= MaxSum;

    /// <summary>How many decimals the number is written with: 1 for 0.3, 2 for 0.25.</summary>
    public static int Places(int n) => n % 10 == 0 ? 1 : 2;

    /// <summary>The digits of the ones, the tenths, and the hundredths.</summary>
    public static int[] Digits(int n) => [n / 100, n / 10 % 10, n % 10];

    /// <summary>What is carried into the ones, the tenths, and the hundredths, the last of which is always 0.</summary>
    public static int[] Carried(int a, int b)
    {
        var (x, y) = (Digits(a), Digits(b));
        var tenths = (x[2] + y[2]) / 10;
        return [(x[1] + y[1] + tenths) / 10, tenths, 0];
    }

    /// <summary>
    /// The code of a wrong answer (specs/061 FR-001), by its value. The digits after the points added as whole numbers, as
    /// 0.7 + 0.5 = 0.12, are <c>wholes</c> when both numbers have as many decimals; when they have not, that, or the digits
    /// lined up from the right, as 0.3 + 0.25 = 0.28, is <c>lined</c>. A ten that was not carried, as 0.7 + 0.5 = 0.2, is
    /// <c>carry</c>, also when another was, as 0.68 + 0.75 = 0.43, and the right digits with the point elsewhere <c>point</c>. None is ever right.
    /// </summary>
    public static string Slip(int a, int b, decimal value)
    {
        bool Is(long top, long bottom) => value * bottom == top;

        var (first, second) = (Decimals(a), Decimals(b));
        var joined = (first + second).ToString(CultureInfo.InvariantCulture);
        var scale = joined.Length switch { 1 => 10L, 2 => 100L, _ => 1000L };
        var wholes = Is(((a / One) + (b / One)) * scale + first + second, scale);
        if (Places(a) == Places(b))
        {
            if (wholes)
            {
                return "wholes";
            }
        }
        else
        {
            var together = WithoutPoint(a) + WithoutPoint(b);
            if (wholes || Is(together, 100) || Is(together, 10))
            {
                return "lined";
            }
        }

        var (x, y) = (Digits(a), Digits(b));
        long sum = a + b;
        var intoTenths = Carried(a, b)[1];
        foreach (var kept in new[] { intoTenths, 0 }.Distinct())
        {
            // What was carried into the tenths, or lost; and then the same for the ones.
            var tenths = x[1] + y[1] + kept;
            foreach (var ones in new[] { tenths / 10, 0 }.Distinct())
            {
                var got = ((x[0] + y[0] + ones) * 100) + (tenths % 10 * 10) + ((x[2] + y[2]) % 10);
                if (got != sum && Is(got, One))
                {
                    return "carry";
                }
            }
        }

        return SameDigits(value, sum) ? "point" : "generic";
    }

    /// <summary>
    /// Whether the value is a longer number, such as a quotient that does not come out, rounded or cut off after <c>places</c>
    /// decimals or more. An answer is read with at most 6 (PR 161 review).
    /// </summary>
    internal static bool IsShort(decimal value, decimal exact, int places) =>
        Enumerable.Range(places, 7 - places).Any(n => value == Math.Round(exact, n, MidpointRounding.AwayFromZero) || value == Math.Round(exact, n, MidpointRounding.ToZero));

    /// <summary>
    /// Whether the value has the digits of the answer, a positive whole number, with the point anywhere (PR 146 review). An
    /// answer is read with at most 12 digits before the point and 6 after, so its millionths are a whole number.
    /// </summary>
    internal static bool SameDigits(decimal value, long answer)
    {
        static long Significant(long n)
        {
            while (n % 10 == 0)
            {
                n /= 10;
            }

            return n;
        }

        return value > 0 && Significant((long)(value * 1_000_000)) == Significant(answer);
    }

    /// <summary>The digits after the point as they are written, read as a whole number: 3 in 0.3, 25 in 0.25, 5 in 0.05.</summary>
    internal static int Decimals(int n) => Places(n) == 1 ? n % One / 10 : n % One;

    /// <summary>All the digits as they are written, read as a whole number: 3 in 0.3 and 125 in 1.25.</summary>
    internal static int WithoutPoint(int n) => Places(n) == 1 ? n / 10 : n;
}
