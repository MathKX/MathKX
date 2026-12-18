namespace MathKX.Domain.Explanations;

/// <summary>
/// <c>a/b + c/d</c> and <c>a/b − c/d</c> with different denominators (specs/022 FR-001, FR-002): both fractions proper
/// and in lowest terms, since 6/12 is a half written with more parts, both denominators drawable, and a common denominator, the least common multiple, that a bar can still show. A sum is at
/// most one whole and a difference above 0, since the bars stand for one whole.
/// </summary>
public static class UnlikeFractions
{
    public static int Gcd(int p, int q) => q == 0 ? Math.Abs(p) : Gcd(q, p % q);

    /// <summary>The least number both denominators go into.</summary>
    public static int Common(int b, int d) => b / Gcd(b, d) * d;

    public static bool Supports(int a, int b, int c, int d, bool difference)
    {
        if (b == d || !FractionFigure.Supports(b) || !FractionFigure.Supports(d) || a < 1 || a >= b || c < 1 || c >= d || Gcd(a, b) != 1 || Gcd(c, d) != 1)
        {
            return false;
        }

        var parts = Common(b, d);
        if (parts > FractionFigure.MaxParts)
        {
            return false;
        }

        var (first, second) = (a * (parts / b), c * (parts / d));
        return difference ? first > second : first + second <= parts;
    }

    /// <summary>The common denominator, and both numerators written with it.</summary>
    public static (int Parts, int First, int Second) Rewritten(int a, int b, int c, int d)
    {
        var parts = Common(b, d);
        return (parts, a * (parts / b), c * (parts / d));
    }
}
