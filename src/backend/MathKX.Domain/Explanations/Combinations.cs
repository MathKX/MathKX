namespace MathKX.Domain.Explanations;

/// <summary>
/// In how many ways one of <c>a</c> things can go with one of <c>b</c>, and with one of <c>c</c> (specs/084 FR-001, FR-002). With
/// two kinds of things, <c>c</c> is 1.
/// </summary>
public static class Combinations
{
    public const int NoThird = 1;
    public const int MaxOfTwo = 9;
    public const int MaxThird = 4;
    private const int Min = 2;
    private const int MaxOfThree = 6;

    /// <summary>Two and two things are left out, since adding them gives the answer; and three numbers whose slips do not differ.</summary>
    public static bool Supports(int a, int b, int c) => c == NoThird
        ? a is >= Min and <= MaxOfTwo && b is >= Min and <= MaxOfTwo && a + b != a * b
        : a is >= Min and <= MaxOfThree && b is >= Min and <= MaxOfThree && c is >= Min and <= MaxThird && SlipsDiffer(a, b, c);

    public static int Ways(int a, int b, int c) => a * b * c;

    /// <summary>
    /// The code of a wrong answer (specs/084 FR-001): the numbers added <c>added</c>; one of them <c>one</c>; with three kinds, two of
    /// them multiplied <c>pair</c>, or two multiplied and the third added <c>partly</c>; and every way counted twice <c>twice</c>.
    /// </summary>
    public static string Slip(int a, int b, int c, long value) =>
        Slips(a, b, c).Where(slip => slip.Values.Any(v => v == value)).Select(slip => slip.Code).FirstOrDefault("generic");

    private static (string Code, int[] Values)[] Slips(int a, int b, int c)
    {
        var twice = ("twice", new[] { 2 * Ways(a, b, c) });
        return c == NoThird
            ? [("added", [a + b]), ("one", [a, b]), twice]
            : [("added", [a + b + c]), ("one", [a, b, c]), ("pair", [a * b, a * c, b * c]), ("partly", [(a * b) + c, (a * c) + b, (b * c) + a]), twice];
    }

    /// <summary>Whether no slip gives the answer or the number of another slip.</summary>
    private static bool SlipsDiffer(int a, int b, int c)
    {
        var numbers = Slips(a, b, c).SelectMany(slip => slip.Values.Distinct()).Append(Ways(a, b, c)).ToArray();
        return numbers.Distinct().Count() == numbers.Length;
    }
}
