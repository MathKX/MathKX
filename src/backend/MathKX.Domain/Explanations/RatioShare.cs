namespace MathKX.Domain.Explanations;

/// <summary>
/// Sharing in a ratio (specs/038 FR-001, FR-002): Ada and Ben share <c>c</c> kr in the ratio <c>a : b</c>, and the
/// question asks what Ada gets. <c>a</c> and <c>b</c> are different whole numbers from 1 to <see cref="MaxShare"/> with
/// no common factor, so the ratio is in its simplest form and the two shares differ; one part, <c>c : (a + b)</c>, is a
/// whole number of kroner from 1 to <see cref="MaxPart"/>.
/// </summary>
public static class RatioShare
{
    public const int MaxShare = 7;

    public const int MaxPart = 50;

    public static bool Supports(int a, int b, int c) =>
        a is >= 1 and <= MaxShare && b is >= 1 and <= MaxShare && a != b && Gcd(a, b) == 1
        && c >= a + b && c % (a + b) == 0 && c / (a + b) <= MaxPart;

    /// <summary>One part: the whole shared by the number of parts.</summary>
    public static int Part(int a, int b, int c) => c / (a + b);

    /// <summary>What Ada gets: one part, <c>a</c> times.</summary>
    public static int Answer(int a, int b, int c) => a * Part(a, b, c);

    /// <summary>
    /// The code of a wrong answer (specs/038 FR-001), by what the answer is, not by how it was reached: Ben's share; one
    /// part; or half the whole.
    /// </summary>
    public static string Slip(int a, int b, int c, long v)
    {
        var part = Part(a, b, c);
        if (v == (long)b * part)
        {
            return "other";
        }

        if (v == part)
        {
            return "part";
        }

        if (2 * v == c)
        {
            return "half";
        }

        return "generic";
    }

    private static int Gcd(int a, int b) => b == 0 ? a : Gcd(b, a % b);
}
