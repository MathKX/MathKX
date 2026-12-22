namespace MathKX.Domain.Explanations;

/// <summary>
/// A sequence that changes by the same amount each time (specs/058 FR-001, FR-002): its first three terms <c>a</c>,
/// <c>b</c>, and <c>c</c>, and the question asks for term number <c>d</c>, <c>a + (d − 1) · (b − a)</c>. Every term asked
/// about or shown is above 0, and the answer is none of the numbers the figure and the working show before their last step.
/// </summary>
public static class NumberSequence
{
    public const int MaxFirst = 200;
    public const int MinChange = 2;
    public const int MaxChange = 10;

    /// <summary>Term 4 is the next one, which needs no steps counted.</summary>
    public const int MinPosition = 5;
    public const int MaxPosition = 20;

    /// <summary>The most questions a family may cover, as the content tool checks, so the service's seeds reach every one (PR 141 review).</summary>
    public const int PoolLimit = 4500;

    /// <summary>The terms the question gives, whose numbers, 1 to 3, the figure writes under them.</summary>
    public const int Given = 3;

    public static bool Supports(int a, int b, int c, int d)
    {
        if (a is < 1 or > MaxFirst || b is < 1 or > MaxFirst + (2 * MaxChange) || c is < 1 or > MaxFirst + (2 * MaxChange) || d is < MinPosition or > MaxPosition)
        {
            return false;
        }

        var size = Size(a, b);
        var x = Answer(a, b, d);
        return c - b == b - a && size is >= MinChange and <= MaxChange && x > Given
            && x != d && x != Steps(d) && x != size
            // So a learner who leaves out the first term is never right by chance, as in 3, 6, 9.
            && x != Moved(a, b, d) && x != size * d;
    }

    /// <summary>From one term to the next: above 0 when the sequence rises, below 0 when it falls.</summary>
    public static int Change(int a, int b) => b - a;

    /// <summary>How much the terms change, whichever way.</summary>
    public static int Size(int a, int b) => Math.Abs(b - a);

    /// <summary>The steps from the first term to term number <c>d</c>: one fewer than its number.</summary>
    public static int Steps(int d) => d - 1;

    /// <summary>What all the steps come to together, whichever way.</summary>
    public static int Moved(int a, int b, int d) => Steps(d) * Size(a, b);

    public static int Answer(int a, int b, int d) => a + (Steps(d) * Change(a, b));

    /// <summary>
    /// The code of a wrong answer (specs/058 FR-001), judged in this order: one step too many; all the steps without the
    /// first term; the change times the term's number; or term number 4, the next one.
    /// </summary>
    public static string Slip(int a, int b, int c, int d, long v) =>
        v == a + (d * Change(a, b)) ? "extra"
        : v == Moved(a, b, d) ? "start"
        : v == Size(a, b) * d ? "times"
        : v == c + Change(a, b) ? "next"
        : "generic";
}
