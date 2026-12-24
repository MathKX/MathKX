using System.Globalization;

namespace MathKX.Domain.Explanations;

/// <summary>
/// An amount after several years of growth (specs/091 FR-001, FR-002): <c>a</c> kr that grows by <c>b</c> percent every year for
/// <c>c</c> years, or falls when <c>b</c> is below 0. Every year the percent is of the new amount.
/// </summary>
public static class RepeatedGrowth
{
    public const int MinYears = 2;
    public const int MaxYears = 3;
    public const int MaxRate = 20;
    public const int MaxAmount = 400_000;

    private static readonly int[] Rises = [2, 3, 4, 5, 6, 8, 10, 15, 20];
    private static readonly int[] Falls = [-5, -10, -15, -20];
    private static readonly int[] Savings = [.. Enumerable.Range(2, 19).Select(n => n * 1000)];
    private static readonly int[] Values = [.. Enumerable.Range(10, 31).Select(n => n * 10_000)];

    /// <summary>Money in a fund, which grows, and what a car is worth, which falls.</summary>
    public static readonly IReadOnlyList<int> Amounts = [.. Savings, .. Values];

    public static bool Supports(int a, int b, int c) => c is >= MinYears and <= MaxYears
        && ((Savings.Contains(a) && Rises.Contains(b)) || (Values.Contains(a) && Falls.Contains(b)))
        && After(a, b, c) % 1 == 0;

    /// <summary>The amount now and after each year, all in whole kroner: when the last is, so is every one before it here.</summary>
    public static int[] Amount(int a, int b, int c) => [.. Enumerable.Range(0, c + 1).Select(year => (int)After(a, b, year))];

    /// <summary>The last amount, in hundredths of a krone.</summary>
    public static int Answer(int a, int b, int c) => (int)(After(a, b, c) * DecimalSum.One);

    /// <summary>A number of kroner as it is written: with a no-break space between its thousands from 10 000.</summary>
    public static string Written(int n) => n < 10_000 ? n.ToString(CultureInfo.InvariantCulture) : MapScale.Spaced(n);

    /// <summary>
    /// The code of a wrong answer (specs/091 FR-001), by its value: the factor used once, or a year too few or too many,
    /// <c>years</c>; the same change every year <c>simple</c>; the change alone <c>change</c>; the opposite change
    /// <c>direction</c>; the factor used once and then the number of years <c>times</c>; and the percent read as tenths <c>place</c>.
    /// An amount that is not in whole kroner may be rounded.
    /// </summary>
    public static string Slip(int a, int b, int c, decimal value)
    {
        bool Is(decimal exact) => DecimalSum.IsShort(value, exact, 0);
        var x = After(a, b, c);
        return Is(After(a, b, 1)) || Is(After(a, b, c - 1)) || Is(After(a, b, c + 1)) ? "years"
            : Is(a + (a * b / 100m * c)) ? "simple"
            : Is(Math.Abs(x - a)) ? "change"
            : Is(After(a, -b, c)) ? "direction"
            : Is(After(a, b, 1) * c) ? "times"
            : Math.Abs(b) < 10 && Is(After(a, b * 10, c)) ? "place"
            : "generic";
    }

    private static decimal After(int a, int b, int years) =>
        Enumerable.Range(0, years).Aggregate((decimal)a, (amount, _) => amount * (100 + b) / 100);
}
