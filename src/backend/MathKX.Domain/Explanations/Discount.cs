namespace MathKX.Domain.Explanations;

/// <summary>
/// A price cut by a percent (specs/039 FR-001, FR-002): a jacket costs <c>a</c> kr and its price is cut by <c>b</c> %,
/// and the question asks what it costs now. <c>a</c> is a whole number of tens of kroner from 10 to
/// <see cref="MaxPrice"/>; <c>b</c> is a whole number of tens of percent from 10 to 90, or 25 or 75; and the cut,
/// <c>a · b : 100</c>, is a whole number of kroner. The new price is never the percent or 100, since the help shows
/// both before its last step.
/// </summary>
public static class Discount
{
    public const int MaxPrice = 1000;

    public static bool Percent(int b) => b is >= 10 and <= 90 && (b % 10 == 0 || b is 25 or 75);

    public static bool Supports(int a, int b) =>
        a is >= 10 and <= MaxPrice && a % 10 == 0 && Percent(b) && a * b % 100 == 0 && Answer(a, b) != b && Answer(a, b) != 100;

    /// <summary>The cut: <c>b</c> % of the price.</summary>
    public static int Cut(int a, int b) => a * b / 100;

    /// <summary>The new price: the price less the cut.</summary>
    public static int Answer(int a, int b) => a - Cut(a, b);

    /// <summary>
    /// The code of a wrong answer (specs/039 FR-001), by what the answer is, not by how it was reached: the cut itself;
    /// the price with the cut added; or the price less the percent taken as kroner.
    /// </summary>
    public static string Slip(int a, int b, long v)
    {
        if (v == Cut(a, b))
        {
            return "cut";
        }

        if (v == a + Cut(a, b))
        {
            return "raised";
        }

        if (v == a - b)
        {
            return "minus";
        }

        return "generic";
    }
}
