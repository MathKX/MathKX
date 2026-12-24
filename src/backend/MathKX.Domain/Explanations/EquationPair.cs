namespace MathKX.Domain.Explanations;

/// <summary>
/// Two equations with two unknowns (specs/092 FR-001, FR-002): <c>a · x + y = c</c>, and <c>b · x + y = d</c>, or
/// <c>|b| · x − y = d</c> when <c>b</c> is below 0. Subtracting the second from the first, or adding them, leaves
/// <c>a − b</c> times <c>x</c> in both cases. The question asks for <c>x</c>.
/// </summary>
public static class EquationPair
{
    public const int MaxFirst = 5;
    public const int MaxSecond = 4;
    public const int MaxUnknown = 12;
    public const int MaxTotal = (MaxFirst + 1) * MaxUnknown;
    public const int MaxSecondTotal = (MaxSecond + 1) * MaxUnknown;

    /// <summary>
    /// At least two x are left when y is gone, <c>x</c> and <c>y</c> are different whole numbers from 1 to 12, <c>x</c> is not the
    /// number of x left, which the help names first, and the slips can be told from each other and from the answer.
    /// </summary>
    public static bool Supports(int a, int b, int c, int d)
    {
        if (a is < 1 or > MaxFirst || b is < -MaxSecond or 0 or > MaxSecond || a - b < 2 || c is < 1 or > MaxTotal || d is < 1 or > MaxSecondTotal)
        {
            return false;
        }

        var (count, total) = Together(a, b, c, d);
        if (total % count != 0)
        {
            return false;
        }

        var (x, y) = (total / count, Other(a, b, c, d));
        return x is >= 1 and <= MaxUnknown && x != count && y is >= 1 and <= MaxUnknown && SlipsDiffer(a, b, c, d);
    }

    /// <summary>How many x are left when y is gone, and what they come to: 5 and 15 for 2x + y = 11 and 3x − y = 4.</summary>
    public static (int Count, int Total) Together(int a, int b, int c, int d) => (a - b, b < 0 ? c + d : c - d);

    public static int Answer(int a, int b, int c, int d) => Together(a, b, c, d) is var (count, total) ? total / count : 0;

    /// <summary>The other unknown, y.</summary>
    public static int Other(int a, int b, int c, int d) => c - (a * Answer(a, b, c, d));

    /// <summary>
    /// The code of a wrong answer (specs/092 FR-001): y, the <c>other</c> unknown; all the x together, <c>undivided</c>; the
    /// equations subtracted when they should be added, or added, <c>wrongway</c>, divided or not; or one equation with y
    /// <c>ignored</c>.
    /// </summary>
    public static string Slip(int a, int b, int c, int d, long value) =>
        Slips(a, b, c, d).Where(slip => slip.Values.Contains(value)).Select(slip => slip.Code).FirstOrDefault("generic");

    private static (string Code, long[] Values)[] Slips(int a, int b, int c, int d)
    {
        static long[] Shared(int total, int by) => by != 0 && total % by == 0 ? [total / by] : [];
        var wrong = b < 0 ? c - d : c + d;
        return
        [
            ("other", [Other(a, b, c, d)]),
            ("undivided", [Together(a, b, c, d).Total]),
            ("wrongway", [wrong, .. Shared(wrong, a + b)]),
            ("ignored", [.. Shared(c, a), .. Shared(d, Math.Abs(b))]),
        ];
    }

    /// <summary>Whether no slip gives the answer or the number of another slip.</summary>
    private static bool SlipsDiffer(int a, int b, int c, int d)
    {
        var numbers = Slips(a, b, c, d).SelectMany(slip => slip.Values.Distinct()).Append(Answer(a, b, c, d)).ToArray();
        return numbers.Distinct().Count() == numbers.Length;
    }
}
