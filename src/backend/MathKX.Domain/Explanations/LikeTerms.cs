namespace MathKX.Domain.Explanations;

/// <summary>
/// Collecting like terms (specs/087 FR-001, FR-002): <c>a · x + b + c · x</c>, or <c>a · x + b − |c| · x</c> when <c>c</c> is
/// negative, written as <c>? · x + b</c>. The question asks for the number before <c>x</c>.
/// </summary>
public static class LikeTerms
{
    /// <summary>The most x's of one term, which is as many tiles as a row has room for.</summary>
    public const int MaxTiles = 10;
    public const int MaxConstant = 9;
    private const int Min = 2;

    /// <summary>
    /// The answer is not 0, 1, or −1, which are written without a number before <c>x</c>, and not <c>b</c>, which the question gives.
    /// </summary>
    public static bool Supports(int a, int b, int c) =>
        a is >= Min and <= MaxTiles && b is >= 1 and <= MaxConstant && c is (>= Min and < MaxTiles) or (>= -MaxTiles and <= -Min)
        && Math.Abs(Answer(a, c)) >= Min && Answer(a, c) != b && SlipsDiffer(a, b, c);

    public static int Answer(int a, int c) => a + c;

    /// <summary>How many pairs of an x and a −x there are when the last term is subtracted.</summary>
    public static int Pairs(int a, int c) => Math.Min(a, -c);

    /// <summary>
    /// The code of a wrong answer (specs/087 FR-001): the <c>constant</c> counted too; when the last term is subtracted, <c>added</c>
    /// instead, or the <c>sign</c> turned; the two numbers <c>multiplied</c>; or the number of <c>one</c> of the terms.
    /// </summary>
    public static string Slip(int a, int b, int c, long value) =>
        Slips(a, b, c).Where(slip => slip.Values.Contains(value)).Select(slip => slip.Code).FirstOrDefault("generic");

    private static (string Code, long[] Values)[] Slips(int a, int b, int c)
    {
        (string, long[])[] either = [("constant", [a + b + c]), ("multiplied", [a * c]), ("one", [a, c])];
        return c > 0 ? either : [.. either, ("multiplied", [-a * c]), ("one", [-a, -c]), ("added", [a - c]), ("sign", [-Answer(a, c)])];
    }

    /// <summary>Whether no slip gives the answer or the number of another slip.</summary>
    private static bool SlipsDiffer(int a, int b, int c)
    {
        var numbers = Slips(a, b, c).GroupBy(slip => slip.Code).SelectMany(slips => slips.SelectMany(slip => slip.Values).Distinct()).Append(Answer(a, c)).ToArray();
        return numbers.Distinct().Count() == numbers.Length;
    }
}
