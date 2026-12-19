namespace MathKX.Domain.Explanations;

/// <summary>
/// Going through one, a unit rate (specs/037 FR-001, FR-002): <c>a</c> things cost <c>b</c> kr, and the question asks
/// what <c>c</c> of them cost. <c>a</c> is from 2 to <see cref="MaxCount"/>, the price of one, <c>b : a</c>, a whole
/// number of kroner from 1 to <see cref="MaxPrice"/>, and <c>c</c> from 2 to <see cref="MaxAsked"/>, never <c>a</c>
/// itself, so the price of one is never the answer and the answer is never the price given.
/// </summary>
public static class UnitRate
{
    public const int MaxCount = 10;

    public const int MaxPrice = 50;

    public const int MaxAsked = 12;

    public static bool Supports(int a, int b, int c) =>
        a is >= 2 and <= MaxCount && b >= a && b % a == 0 && b / a <= MaxPrice && c is >= 2 and <= MaxAsked && c != a;

    /// <summary>The price of one: the price given shared by the number given.</summary>
    public static int One(int a, int b) => b / a;

    /// <summary>What <c>c</c> cost: the price of one, <c>c</c> times.</summary>
    public static int Answer(int a, int b, int c) => c * (b / a);

    /// <summary>
    /// The code of a wrong answer (specs/037 FR-001), by what the answer is, not by how it was reached: the price of one;
    /// the price given times the number asked about; or the price given with the difference in number added.
    /// </summary>
    public static string Slip(int a, int b, int c, long v)
    {
        if (v == b / a)
        {
            return "unit";
        }

        if (v == (long)b * c)
        {
            return "times";
        }

        if (v == (long)b + c - a)
        {
            return "added";
        }

        return "generic";
    }
}
