namespace MathKX.Domain.Explanations;

/// <summary>
/// One state of the both-sides explorer for <c>ax + c = dx + b</c> (specs/012 FR-003): the boxes on each pan, the loose
/// weights still beside the boxes on the left, the weights on the right, the weights in each of the <c>a − d</c> groups,
/// the right's weights not shared yet, and whether one box and one group are kept. Every move keeps the scale level.
/// </summary>
public sealed record BothSidesState(int LeftBoxes, int RightBoxes, int Left, int Right, int Each, int Loose, bool Kept, bool Solved);

/// <summary>
/// The lesson's both-sides explorer (specs/012 FR-002, FR-003). The learner takes one box off both pans at a time and
/// one loose weight off both pans at a time, in either order, until the boxes stand alone on the left; then shares the
/// right pan into equal groups and keeps one box and one group. The domain supplies every state, so the app computes
/// no mathematics.
/// </summary>
public static class BothSidesExplorer
{
    public const int MinGroups = 2;
    public const int MaxGroups = 3;
    public const int MaxRightBoxes = 2;
    public const int MaxAddend = 5;
    public const int MaxUnknown = 5;

    /// <summary>
    /// True when <c>ax + c = dx + b</c> leaves 2 or 3 boxes on the left once the <c>d</c> boxes are off, and has a
    /// whole-number solution from 1 to 5 that the explorer can draw.
    /// </summary>
    public static bool Supports(int a, int c, int d, int b) =>
        d is >= 1 and <= MaxRightBoxes && a - d is >= MinGroups and <= MaxGroups && c is >= 1 and <= MaxAddend
        && b - c > 0 && (b - c) % (a - d) == 0 && (b - c) / (a - d) is >= 1 and <= MaxUnknown;

    /// <summary>The weight of each side once x is found, <c>a · x + c</c>, for the explorer's check (specs/012 User Story 1).</summary>
    public static int Sides(int a, int c, int d, int b) =>
        Supports(a, c, d, b) ? (a * ((b - c) / (a - d))) + c : throw new ArgumentOutOfRangeException(nameof(b), $"The both-sides explorer cannot show {a}x + {c} = {d}x + {b}.");

    /// <summary>
    /// The states: every way of taking the boxes and the loose weights off (boxes taken off, then weights taken off,
    /// each from none to all), then the sharing round by round, then the kept state.
    /// </summary>
    public static IReadOnlyList<BothSidesState> States(int a, int c, int d, int b)
    {
        if (!Supports(a, c, d, b))
        {
            throw new ArgumentOutOfRangeException(nameof(b), $"The both-sides explorer cannot show {a}x + {c} = {d}x + {b}.");
        }

        var groups = a - d;
        var rest = b - c;
        var x = rest / groups;
        var states = new List<BothSidesState>(((d + 1) * (c + 1)) + x + 1);
        for (var boxes = 0; boxes <= d; boxes++)
        {
            for (var weights = 0; weights <= c; weights++)
            {
                states.Add(new BothSidesState(a - boxes, d - boxes, c - weights, b - weights, 0, b - weights, false, false));
            }
        }

        for (var each = 1; each <= x; each++)
        {
            states.Add(new BothSidesState(groups, 0, 0, rest, each, rest - (groups * each), false, false));
        }

        states.Add(new BothSidesState(groups, 0, 0, rest, x, 0, true, true));
        return states;
    }
}
