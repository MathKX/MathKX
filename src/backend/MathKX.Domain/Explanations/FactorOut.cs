namespace MathKX.Domain.Explanations;

/// <summary>
/// A number outside brackets (specs/089 FR-001, FR-002): <c>a · x + b</c>, or <c>a · x − |b|</c> when <c>b</c> is negative, written
/// as a number times brackets. The question asks for the largest such number, the greatest common factor of the two.
/// </summary>
public static class FactorOut
{
    public const int MaxFactor = 9;

    /// <summary>The largest number left in the brackets.</summary>
    public const int MaxLeft = 9;
    public const int MaxNumber = 60;
    private const int Min = 2;

    /// <summary>
    /// Neither number is itself the answer, so at least 2 is left of both; and what the two come to together, as 18 − 12, is not
    /// the answer either, with or without a minus sign.
    /// </summary>
    public static bool Supports(int a, int b) =>
        a is >= Min and <= MaxNumber && b is >= -MaxNumber and <= MaxNumber && b != 0
        && Answer(a, b) is >= Min and <= MaxFactor and var x
        && a / x is >= Min and <= MaxLeft && Math.Abs(b) / x is >= Min and <= MaxLeft && Math.Abs(a + b) != x;

    /// <summary>The greatest common factor of the two numbers, whatever the sign of <c>b</c>.</summary>
    public static int Answer(int a, int b) => CommonFactors.Gcd(a, Math.Abs(b));

    /// <summary>
    /// The code of a wrong answer (specs/089 FR-001): the right number with a minus <c>sign</c>; a <c>smaller</c> number that goes
    /// into both, 1 too; the two numbers <c>collected</c>; or a number that goes into only one of them, <c>oneSide</c>.
    /// </summary>
    public static string Slip(int a, int b, long value) =>
        value == -Answer(a, b) ? "sign"
        : value >= 1 && Answer(a, b) % value == 0 ? "smaller"
        : value == a + b ? "collected"
        : value > 1 && (a % value == 0 || b % value == 0) ? "oneSide"
        : "generic";
}
