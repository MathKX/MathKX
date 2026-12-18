namespace MathKX.Domain.Explanations;

/// <summary>
/// Products and quotients with negative numbers (specs/021 FR-002, FR-003): every number from −10 to 10, so the list of
/// products that leads to an answer has at most 13 rows and fits a phone.
/// </summary>
public static class SignedArithmetic
{
    public const int Max = 10;

    /// <summary>The factor a list of products starts from: 2, 1, and 0 times a number are products a learner knows.</summary>
    public const int PatternStart = 2;

    private static bool InRange(int n) => n is >= -Max and <= Max && n != 0;

    /// <summary><c>a · b</c> with two factors other than 0, at least one of them negative.</summary>
    public static bool ProductSupports(int a, int b) => InRange(a) && InRange(b) && (a < 0 || b < 0);

    /// <summary><c>a : b</c> with a divisor from 2 to 10 away from 0, a whole answer other than 0, and a negative number.</summary>
    public static bool QuotientSupports(int a, int b) =>
        InRange(b) && Math.Abs(b) >= 2 && a % b == 0 && InRange(a / b) && (a < 0 || b < 0);

    /// <summary>
    /// The list of products that leads to <c>a · b</c>: the negative factor counts down from 2, past 0, to itself, while the
    /// other stays. When both are negative, the first counts down, so the list starts with products of a positive and a
    /// negative number, which the learner has met first. Each row is <c>[first, second, product]</c>, in the order the
    /// question writes its factors.
    /// </summary>
    public static int[][] Pattern(int a, int b)
    {
        var first = a < 0;
        var to = first ? a : b;
        return Enumerable.Range(0, PatternStart - to + 1)
            .Select(i => PatternStart - i)
            .Select(k => first ? new[] { k, b, k * b } : new[] { a, k, a * k })
            .ToArray();
    }

    /// <summary>How much the product changes from one row to the next: the factor that stays, with its sign turned.</summary>
    public static int PatternChange(int a, int b) => a < 0 ? -b : -a;
}
