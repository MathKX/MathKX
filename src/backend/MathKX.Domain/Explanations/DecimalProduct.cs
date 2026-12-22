using System.Globalization;

namespace MathKX.Domain.Explanations;

/// <summary>
/// <c>a · b</c> (specs/063 FR-001, FR-002): a number with tenths times a whole number, or times another number with tenths.
/// Both are whole numbers of hundredths, as in <see cref="DecimalSum"/>, so the product is a whole number of hundredths too.
/// </summary>
public static class DecimalProduct
{
    public const int Min = 20;
    public const int Max = 500;

    /// <summary>
    /// From 0.2 to 5, the first with one decimal and the second with one or none. Neither is 1, whose product the question
    /// shows, and their sum is not also their product, as for 1.5 and 3, so adding is never right.
    /// </summary>
    public static bool Supports(int a, int b) =>
        a is >= Min and <= Max && b is >= Min and <= Max && a % 10 == 0 && b % 10 == 0 && a % DecimalSum.One != 0 && b != DecimalSum.One && a * b != (a + b) * DecimalSum.One;

    public static bool IsWhole(int b) => b % DecimalSum.One == 0;

    /// <summary>The product in hundredths.</summary>
    public static int Answer(int a, int b) => a * b / DecimalSum.One;

    /// <summary>How many tenths the first number is, which is how many rows the figure has.</summary>
    public static int Rows(int a) => a / 10;

    /// <summary>The second number when it is whole, or how many tenths it is.</summary>
    public static int Columns(int b) => IsWhole(b) ? b / DecimalSum.One : b / 10;

    /// <summary>
    /// The code of a wrong answer (specs/063 FR-001), by its value: tenths times tenths called tenths, as 0.3 · 0.4 = 1.2, is
    /// <c>tenths</c>; more than nine tenths written after the point, as 0.4 · 3 = 0.12, <c>joined</c>; the sum <c>added</c>;
    /// ones and tenths multiplied each by themselves, as 1.2 · 1.4 = 1.08, or only one of them, as 1.4 · 3 = 3.4,
    /// <c>parts</c>; and the right digits with the point elsewhere <c>point</c>.
    /// </summary>
    public static string Slip(int a, int b, decimal value)
    {
        bool Is(long top, long bottom) => value * bottom == top;

        var (rows, columns) = (Rows(a), Columns(b));
        var (ones, tenths) = (rows / 10, rows % 10);
        long count = rows * columns;
        if (IsWhole(b))
        {
            var written = (tenths * columns).ToString(CultureInfo.InvariantCulture);
            if (written.Length > 1 && Is((ones * columns * 100) + (tenths * columns), 100))
            {
                return "joined";
            }
        }
        else if (Is(count, 10))
        {
            return "tenths";
        }

        if (Is(a + b, DecimalSum.One))
        {
            return "added";
        }

        if (IsWhole(b))
        {
            if (ones > 0 && (Is((ones * columns * 10) + tenths, 10) || Is((ones * 10) + (tenths * columns), 10)))
            {
                return "parts";
            }
        }
        else
        {
            var (otherOnes, otherTenths) = (columns / 10, columns % 10);
            var (whole, small) = (ones * otherOnes, tenths * otherTenths);
            if ((ones > 0 || otherOnes > 0) && (Is((whole * 100) + small, 100) || Is((whole * 10) + small, 10)))
            {
                return "parts";
            }
        }

        return DecimalSum.SameDigits(value, count) ? "point" : "generic";
    }
}
