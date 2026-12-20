namespace MathKX.Domain.Explanations;

/// <summary>
/// The percentage a price is raised by (specs/048 FR-001, FR-002): a bike cost <c>a</c> kr and now costs <c>b</c> kr, and
/// the question asks how many percent the price is raised by. Both prices are multiples of 10, <c>a</c> from 20 and
/// <c>b</c> from <c>a + 10</c> to below <c>2a</c> and at most <see cref="MaxPrice"/>; the rise, <c>d = b − a</c>, is a
/// whole percent of <c>a</c>; the fraction <c>d/a</c> in lowest terms, <c>p/q</c>, has at most <see cref="MaxParts"/>
/// parts, so the working can draw them; and the answer differs from <c>a</c>, <c>b</c>, <c>d</c>, <c>p</c>, <c>q</c>,
/// one part's percent when the rise is more than one part, and 100, so no number the working shows before its last step
/// is the answer.
/// </summary>
public static class RisePercent
{
    public const int MaxPrice = 1000;

    public const int MaxParts = 25;

    public static bool Supports(int a, int b) =>
        a >= 20 && a % 10 == 0 && b > a && b < 2 * a && b <= MaxPrice && b % 10 == 0
        && Rise(a, b) * 100 % a == 0 && Bottom(a, b) <= MaxParts
        && Answer(a, b) is var x && x != a && x != b && x != Rise(a, b) && x != Top(a, b) && x != Bottom(a, b) && x != 100
        && (Top(a, b) == 1 || x != Each(a, b));

    /// <summary>The rise in kroner: <c>b − a</c>.</summary>
    public static int Rise(int a, int b) => b - a;

    /// <summary>The numerator of <c>d/a</c> in lowest terms.</summary>
    public static int Top(int a, int b) => Rise(a, b) / Gcd(Rise(a, b), a);

    /// <summary>The denominator of <c>d/a</c> in lowest terms: the number of equal parts the old price is cut into.</summary>
    public static int Bottom(int a, int b) => a / Gcd(Rise(a, b), a);

    /// <summary>The percent each of those parts is: <c>100 : q</c>.</summary>
    public static int Each(int a, int b) => 100 / Bottom(a, b);

    /// <summary>The percentage raised: <c>d · 100 : a</c>.</summary>
    public static int Answer(int a, int b) => Rise(a, b) * 100 / a;

    /// <summary>
    /// The code of a wrong answer (specs/048 FR-001), by what the answer is, not by how it was reached: the rise in
    /// kroner; the new price as a percentage of the old; or the rise as a percentage of the new price.
    /// </summary>
    public static string Slip(int a, int b, long v)
    {
        if (v == Rise(a, b))
        {
            return "amount";
        }

        if (v == 100 + Answer(a, b))
        {
            return "total";
        }

        if (Rise(a, b) * 100 % b == 0 && v == Rise(a, b) * 100 / b)
        {
            return "newBase";
        }

        return "generic";
    }

    private static int Gcd(int a, int b) => b == 0 ? a : Gcd(b, a % b);
}
