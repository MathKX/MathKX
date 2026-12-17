namespace MathKX.Domain.Explanations;

/// <summary>
/// A percentage as equal parts of a bar (specs/017 FR-002): 75 % is 3 of 4 parts. The bar has the fewest parts that show
/// it, and only bars where one part is a whole number of percent, and at most 12 parts, can be drawn: 2, 4, 5, and 10.
/// </summary>
public static class PercentParts
{
    public const int Whole = 100;

    public static bool Supports(int parts) => FractionFigure.Supports(parts) && Whole % parts == 0;

    /// <summary>The parts coloured and the parts in all, in lowest terms.</summary>
    public static (int Coloured, int Parts) Of(int percent)
    {
        var divisor = Divisor(percent, Whole);
        return (percent / divisor, Whole / divisor);
    }

    public static int Divisor(int a, int b) => b == 0 ? a : Divisor(b, a % b);
}

/// <summary>How large one part of a number is in these questions (specs/017 FR-002).</summary>
public static class PartSize
{
    public const int Min = 2;
    public const int Max = 20;

    /// <summary>Whether <paramref name="whole"/> can be cut into <paramref name="parts"/> equal whole numbers of a size the questions use.</summary>
    public static bool Supports(int whole, int parts) => whole % parts == 0 && whole / parts is >= Min and <= Max;
}

/// <summary>One state of the percent-bar explorer: a percentage of the whole, and how much that is.</summary>
public sealed record PercentBarState(int Percent, int Value);

/// <summary>
/// The lesson's explorer for percent of a number (specs/017 FR-007): the learner colours a bar 10 % at a time, and the
/// domain supplies every value, so the app computes no mathematics.
/// </summary>
public static class PercentBarExplorer
{
    public const int Step = 10;

    public static bool Supports(int whole) => PartSize.Supports(whole, PercentParts.Whole / Step);

    public static IReadOnlyList<PercentBarState> States(int whole)
    {
        if (!Supports(whole))
        {
            throw new ArgumentOutOfRangeException(nameof(whole), $"The explorer cannot cut {whole} into ten parts.");
        }

        return Enumerable.Range(0, (PercentParts.Whole / Step) + 1).Select(i => new PercentBarState(i * Step, i * whole / (PercentParts.Whole / Step))).ToList();
    }
}
