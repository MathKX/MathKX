namespace MathKX.Domain.Explanations;

/// <summary>One place on the number line: where it is, and how many steps it is from the start, to the left or to the right.</summary>
public sealed record NumberLineState(int Position, int Steps, bool Left);

/// <summary>
/// The lesson's number-line explorer (specs/015 FR-003). The learner moves one step at a time; the domain supplies
/// every place with its distance from the start, so the app computes no mathematics.
/// </summary>
public static class NumberLineExplorer
{
    public const int Min = -10;
    public const int Max = 10;

    public static bool Supports(int start) => start is >= Min and <= Max;

    /// <summary>Every place on the line, from left to right.</summary>
    public static IReadOnlyList<NumberLineState> States(int start)
    {
        if (!Supports(start))
        {
            throw new ArgumentOutOfRangeException(nameof(start), $"The number line has no {start}.");
        }

        return Enumerable.Range(Min, Max - Min + 1).Select(p => new NumberLineState(p, Math.Abs(p - start), p < start)).ToList();
    }
}
