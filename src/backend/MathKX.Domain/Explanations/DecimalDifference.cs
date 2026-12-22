namespace MathKX.Domain.Explanations;

/// <summary>
/// <c>a − b</c> for two decimals (specs/062 FR-001, FR-002), both whole numbers of hundredths, as in
/// <see cref="DecimalSum"/>. The first is the greater, and the answer is never <c>b</c> itself, which the question shows.
/// </summary>
public static class DecimalDifference
{
    public static bool Supports(int a, int b) =>
        a is >= 1 and <= DecimalSum.MaxNumber && b >= 1 && b < a && a % DecimalSum.One != 0 && b % DecimalSum.One != 0 && a - b != b;

    /// <summary>
    /// The first number's ones, tenths, and hundredths after the exchanges that let <c>b</c> be taken away column by column,
    /// null where a digit stays as it is: 1.2 − 0.5 makes 0 ones and 12 tenths.
    /// </summary>
    public static int?[] Exchanged(int a, int b)
    {
        var (x, y) = (DecimalSum.Digits(a), DecimalSum.Digits(b));
        var fromTenths = x[2] < y[2] ? 1 : 0;
        var fromOnes = x[1] - fromTenths < y[1] ? 1 : 0;
        return
        [
            fromOnes == 1 ? x[0] - 1 : null,
            fromOnes + fromTenths > 0 ? x[1] - fromTenths + (10 * fromOnes) : null,
            fromTenths == 1 ? x[2] + 10 : null,
        ];
    }

    /// <summary>
    /// The code of a wrong answer (specs/062 FR-001), by its value: the sum is <c>added</c>; the smaller digit taken from
    /// the greater in every column, as 1.2 − 0.5 = 1.3, is <c>turned</c>; the digits not lined up by their place, as
    /// 0.75 − 0.3 = 0.72, are <c>lined</c>; an exchange that did not make the column to the left one less, as
    /// 1.2 − 0.5 = 1.7, is <c>exchange</c>; and the right digits with the point elsewhere are <c>point</c>.
    /// </summary>
    public static string Slip(int a, int b, decimal value)
    {
        bool Is(long top, long bottom) => value * bottom == top;

        if (Is(a + b, DecimalSum.One))
        {
            return "added";
        }

        var (x, y) = (DecimalSum.Digits(a), DecimalSum.Digits(b));
        if (Is((Math.Abs(x[0] - y[0]) * 100) + (Math.Abs(x[1] - y[1]) * 10) + Math.Abs(x[2] - y[2]), DecimalSum.One))
        {
            return "turned";
        }

        if (DecimalSum.Places(a) != DecimalSum.Places(b))
        {
            // The digits after the points as whole numbers, taken the way they stand, 1.05 − 0.73 for 1.5 − 0.73, or the smaller
            // from the greater (PR 145 review).
            var straight = DecimalSum.Decimals(a) - DecimalSum.Decimals(b);
            var apart = Math.Abs(straight);
            var together = Math.Abs(DecimalSum.WithoutPoint(a) - DecimalSum.WithoutPoint(b));
            var ones = (x[0] - y[0]) * 100;
            if (Is(ones + straight, 100) || Is(ones + apart, 100) || (apart < 10 && Is(ones + (apart * 10), 100)) || Is(together, 100) || Is(together, 10))
            {
                return "lined";
            }
        }

        // Each exchange may have left the column to its left as it was; the right answer was judged before this.
        var hundredths = x[2] - y[2];
        var fromTenths = hundredths < 0 ? 1 : 0;
        foreach (var takenFromTenths in new[] { fromTenths, 0 }.Distinct())
        {
            var tenths = x[1] - y[1] - takenFromTenths;
            var fromOnes = tenths < 0 ? 1 : 0;
            foreach (var takenFromOnes in new[] { fromOnes, 0 }.Distinct())
            {
                var got = ((x[0] - y[0] - takenFromOnes) * 100) + ((tenths + (10 * fromOnes)) * 10) + hundredths + (10 * fromTenths);
                if (got != a - b && Is(got, DecimalSum.One))
                {
                    return "exchange";
                }
            }
        }

        long difference = a - b;
        return Is(difference, 1) || Is(difference, 10) || Is(difference, 1000) || Is(difference, 10000) ? "point" : "generic";
    }
}
