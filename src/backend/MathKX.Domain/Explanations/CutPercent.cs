namespace MathKX.Domain.Explanations;

/// <summary>
/// The percentage a price is cut by (specs/047 FR-001, FR-002): a jacket cost <c>a</c> kr and now costs <c>b</c> kr, and
/// the question asks how many percent the price is cut by. Both prices are multiples of 10, <c>a</c> from 20 to
/// <see cref="MaxPrice"/> and <c>b</c> from 10 to <c>a − 10</c>; the cut, <c>d = a − b</c>, is a whole percent of
/// <c>a</c>; the fraction <c>d/a</c> in lowest terms, <c>p/q</c>, has at most <see cref="MaxParts"/> parts, so the
/// working can draw them; and the answer differs from <c>a</c>, <c>b</c>, <c>d</c>, <c>p</c>, <c>q</c>, one part's
/// percent when the cut is more than one part, and 100, so no number the working shows before its last step is the
/// answer.
/// </summary>
public static class CutPercent
{
    public const int MaxPrice = 1000;

    public const int MaxParts = 25;

    public static bool Supports(int a, int b) =>
        a is >= 20 and <= MaxPrice && a % 10 == 0 && b >= 10 && b < a && b % 10 == 0
        && Cut(a, b) * 100 % a == 0 && Bottom(a, b) <= MaxParts
        && Answer(a, b) is var x && x != a && x != b && x != Cut(a, b) && x != Top(a, b) && x != Bottom(a, b) && x != 100
        && (Top(a, b) == 1 || x != Each(a, b));

    /// <summary>The cut in kroner: <c>a − b</c>.</summary>
    public static int Cut(int a, int b) => a - b;

    /// <summary>The numerator of <c>d/a</c> in lowest terms.</summary>
    public static int Top(int a, int b) => Cut(a, b) / Gcd(Cut(a, b), a);

    /// <summary>The denominator of <c>d/a</c> in lowest terms: the number of equal parts the working draws.</summary>
    public static int Bottom(int a, int b) => a / Gcd(Cut(a, b), a);

    /// <summary>The percent each of those parts is: <c>100 : q</c>.</summary>
    public static int Each(int a, int b) => 100 / Bottom(a, b);

    /// <summary>The percentage cut: <c>d · 100 : a</c>.</summary>
    public static int Answer(int a, int b) => Cut(a, b) * 100 / a;

    /// <summary>
    /// The code of a wrong answer (specs/047 FR-001), by what the answer is, not by how it was reached: the cut in kroner;
    /// the new price as a percentage of the old; or the cut as a percentage of the new price.
    /// </summary>
    public static string Slip(int a, int b, long v)
    {
        if (v == Cut(a, b))
        {
            return "amount";
        }

        if (v == 100 - Answer(a, b))
        {
            return "left";
        }

        if (Cut(a, b) * 100 % b == 0 && v == Cut(a, b) * 100 / b)
        {
            return "newBase";
        }

        return "generic";
    }

    private static int Gcd(int a, int b) => b == 0 ? a : Gcd(b, a % b);
}
