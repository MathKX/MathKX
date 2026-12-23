namespace MathKX.Domain.Explanations;

/// <summary>
/// The interest on <c>a</c> kr at <c>b</c> percent a year for <c>c</c> months (specs/083 FR-001, FR-002): whole years, with the
/// interest taken out every year, so that it is the same each year, or part of one year.
/// </summary>
public static class SimpleInterest
{
    public const int InYear = 12;
    public const int MaxAmount = 6000;
    public const int MaxRate = 8;
    public const int MaxMonths = 60;
    private const int MinRate = 2;

    /// <summary>For some months the interest may be 12 kr on a smaller amount, the number of months in a year.</summary>
    private const int MinForMonths = 1200;

    /// <summary>Not 600 or 1000: a slip then has the digits of the answer, or the answer is a number the question gives.</summary>
    public static readonly IReadOnlyList<int> Amounts = [700, 800, 900, 1200, 1500, 2000, 2500, 3000, 4000, 5000, 6000];

    private static readonly int[] Months = [3, 4, 6, 8, 9];

    /// <summary>When <c>b</c> · <c>c</c> is 12, the interest is 1 percent of the amount, which the help finds on its way.</summary>
    public static bool Supports(int a, int b, int c) => Amounts.Contains(a) && b is >= MinRate and <= MaxRate
        && (c is 24 or 36 or 48 or 60 || (Months.Contains(c) && a >= MinForMonths && b * c != InYear && Year(a, b) * c % InYear == 0));

    public static bool IsYears(int c) => c >= InYear;

    /// <summary>The interest for one year, in kroner.</summary>
    public static int Year(int a, int b) => a / 100 * b;

    /// <summary>The interest for the whole time, in kroner.</summary>
    public static int Kroner(int a, int b, int c) => Year(a, b) * c / InYear;

    /// <summary>The interest for the whole time, in hundredths of a krone.</summary>
    public static int Answer(int a, int b, int c) => Kroner(a, b, c) * DecimalSum.One;

    /// <summary>Months as equal parts of a year: 8 months are 2 of 3.</summary>
    public static (int Taken, int Parts) Part(int c) => c switch { 3 => (1, 4), 4 => (1, 3), 6 => (1, 2), 8 => (2, 3), 9 => (3, 4), _ => (c / InYear, 1) };

    /// <summary>
    /// The code of a wrong answer (specs/083 FR-001), by its value: a year's interest <c>year</c>; the amount with the interest
    /// <c>total</c>; for years, with interest on the interest <c>compound</c>; for months, a year's interest times them <c>months</c>,
    /// or times tenths of a year <c>tenths</c>; the percent for the whole time <c>rate</c>; without dividing by 100 <c>hundred</c>;
    /// and the right digits with the point elsewhere <c>point</c>.
    /// </summary>
    public static string Slip(int a, int b, int c, decimal value)
    {
        var (year, x) = (Year(a, b), Kroner(a, b, c));
        return value == year ? "year"
            : value == a + x ? "total"
            : IsYears(c) && DecimalSum.IsShort(value, Compound(a, b, c / InYear), 0) ? "compound"
            : !IsYears(c) && value == year * c ? "months"
            : !IsYears(c) && value == year * c / 10m ? "tenths"
            : DecimalSum.IsShort(value, (decimal)b * c / InYear, 2) ? "rate"
            : value == x * 100 ? "hundred"
            : DecimalSum.SameDigits(value, Answer(a, b, c)) ? "point"
            : "generic";
    }

    /// <summary>The interest when it is left in the bank, and gives interest too.</summary>
    private static decimal Compound(int a, int b, int years) =>
        Enumerable.Range(0, years).Aggregate((decimal)a, (amount, _) => amount * (100 + b) / 100) - a;
}
