namespace MathKX.Domain.Explanations;

/// <summary>One state of the equal-fractions explorer: every part cut into <see cref="Pieces"/>, and the fraction that gives.</summary>
public sealed record EqualFractionState(int Pieces, int Numerator, int Denominator);

/// <summary>How many equal parts the fraction figures can draw (specs/016 FR-005).</summary>
public static class FractionFigure
{
    public const int MinParts = 2;
    public const int MaxParts = 12;

    public static bool Supports(int parts) => parts is >= MinParts and <= MaxParts;
}

/// <summary>
/// The lesson's explorer for equal fractions (specs/016 FR-006): the learner cuts every part of <c>a/b</c> into more
/// pieces, and the domain supplies every fraction that gives, so the app computes no mathematics.
/// </summary>
public static class EqualFractionsExplorer
{
    /// <summary>A proper fraction whose parts can be cut at least once and still be drawn.</summary>
    public static bool Supports(int a, int b) => b >= FractionFigure.MinParts && 2 * b <= FractionFigure.MaxParts && a >= 1 && a < b;

    public static IReadOnlyList<EqualFractionState> States(int a, int b)
    {
        if (!Supports(a, b))
        {
            throw new ArgumentOutOfRangeException(nameof(b), $"The explorer cannot cut the parts of {a}/{b}.");
        }

        return Enumerable.Range(1, FractionFigure.MaxParts / b).Select(k => new EqualFractionState(k, a * k, b * k)).ToList();
    }
}
