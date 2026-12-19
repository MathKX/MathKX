namespace MathKX.Domain.Explanations;

/// <summary>
/// A price raised by a percent (specs/044 FR-001, FR-002): a bike costs <c>a</c> kr and its price is raised by
/// <c>b</c> %, and the question asks what it costs now. <c>a</c> is a whole number of tens of kroner from 10 to
/// <see cref="MaxPrice"/>; <c>b</c> is a whole number of tens of percent from 10 to 100, or 25 or 75; the rise,
/// <c>a · b : 100</c>, is a whole number of kroner; and the new price differs from <c>b</c> and from 100, so no number the
/// working shows before its last step is the answer (PR 125 review: the working writes 100 % and : 100).
/// </summary>
public static class Markup
{
    public const int MaxPrice = 1000;

    public static bool Percent(int b) => b is >= 10 and <= 100 && (b % 10 == 0 || b is 25 or 75);

    public static bool Supports(int a, int b) =>
        a is >= 10 and <= MaxPrice && a % 10 == 0 && Percent(b) && a * b % 100 == 0 && Answer(a, b) != b && Answer(a, b) != 100;

    /// <summary>The rise: <c>b</c> % of the price.</summary>
    public static int Rise(int a, int b) => a * b / 100;

    /// <summary>The new price: the price with the rise added.</summary>
    public static int Answer(int a, int b) => a + Rise(a, b);

    /// <summary>
    /// The code of a wrong answer (specs/044 FR-001), by what the answer is, not by how it was reached: the rise itself;
    /// the price less the rise; or the price with the percent added as kroner.
    /// </summary>
    public static string Slip(int a, int b, long v)
    {
        if (v == Rise(a, b))
        {
            return "rise";
        }

        if (v == a - Rise(a, b))
        {
            return "lowered";
        }

        if (v == a + b)
        {
            return "plus";
        }

        return "generic";
    }
}
