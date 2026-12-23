namespace MathKX.Domain.Explanations;

/// <summary>
/// Expanding brackets (specs/088 FR-001, FR-002): <c>a(b · x + c)</c>, or <c>a(b · x − |c|)</c> when <c>c</c> is negative, written
/// as <c>a · b · x + a · c</c>. The question asks for the number without <c>x</c>, <c>a · c</c>.
/// </summary>
public static class ExpandBrackets
{
    public const int MaxFactor = 9;
    public const int MinFactor = -5;
    public const int MaxCoefficient = 5;
    public const int MaxConstant = 9;
    private const int Min = 2;

    public static bool Supports(int a, int b, int c) =>
        a is (>= Min and <= MaxFactor) or (>= MinFactor and <= -Min) && b is >= 1 and <= MaxCoefficient && c is (>= Min and <= MaxConstant) or (>= -MaxConstant and <= -Min)
        && Slips(a, b, c).Select(slip => slip.Value).Append(Answer(a, c)).Distinct().Count() == Slips(a, b, c).Length + 1;

    public static int Answer(int a, int c) => a * c;

    /// <summary>The number before <c>x</c> without the brackets.</summary>
    public static int First(int a, int b) => a * b;

    /// <summary>
    /// The code of a wrong answer (specs/088 FR-001): the last term <c>kept</c> as it was; the two numbers <c>added</c>; the
    /// <c>sign</c> turned; the number <c>before</c> x; or both terms <c>collected</c>.
    /// </summary>
    public static string Slip(int a, int b, int c, long value) =>
        Slips(a, b, c).Where(slip => slip.Value == value).Select(slip => slip.Code).FirstOrDefault("generic");

    private static (string Code, long Value)[] Slips(int a, int b, int c) =>
        [("kept", c), ("added", a + c), ("sign", -Answer(a, c)), ("before", First(a, b)), ("collected", First(a, b) + Answer(a, c))];
}
