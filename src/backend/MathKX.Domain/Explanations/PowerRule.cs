namespace MathKX.Domain.Explanations;

/// <summary>
/// Two powers of the same base multiplied or divided, written as one power (specs/085 FR-001, FR-002): <c>a^b · a^c</c>, or
/// <c>a^b : a^−c</c> when <c>c</c> is negative. The question asks for the exponent.
/// </summary>
public static class PowerRule
{
    public const int MaxBase = 10;
    public const int MaxExponent = 9;
    private const int Min = 2;
    private const int MostDivided = -7;

    /// <summary>A learner may answer with the whole power, so it must have few enough digits to be read as a number.</summary>
    private const long MaxPower = 999_999_999;

    /// <summary>The answer is not the base either, which the help names from its first step.</summary>
    public static bool Supports(int a, int b, int c) =>
        a is >= Min and <= MaxBase && b is >= Min and <= MaxExponent && c is (>= Min and <= MaxExponent) or (>= MostDivided and <= -Min)
        && Exponent(b, c) >= Min && Exponent(b, c) != a && Power(a, Exponent(b, c)) <= MaxPower && SlipsDiffer(a, b, c);

    /// <summary>The exponent of the one power: <c>b + c</c>, which subtracts when <c>c</c> is negative.</summary>
    public static int Exponent(int b, int c) => b + c;

    /// <summary>
    /// The code of a wrong answer (specs/085 FR-001). For powers multiplied: the exponents <c>multiplied</c> or <c>subtracted</c>;
    /// for powers divided: the exponents <c>divided</c> or <c>added</c>; for both: the exponent of <c>one</c> of them, or the
    /// <c>value</c> of the whole power.
    /// </summary>
    public static string Slip(int a, int b, int c, long value) =>
        Slips(a, b, c).Where(slip => slip.Values.Contains(value)).Select(slip => slip.Code).FirstOrDefault("generic");

    private static long Power(int a, int n) => Enumerable.Repeat((long)a, n).Aggregate((product, factor) => product * factor);

    private static (string Code, long[] Values)[] Slips(int a, int b, int c)
    {
        var second = Math.Abs(c);
        (string, long[])[] either = [("one", [b, second]), ("value", [Power(a, Exponent(b, c))])];
        return c > 0
            ? [("multiplied", [b * second]), ("subtracted", [b - second, second - b]), .. either]
            : [("divided", b % second == 0 ? [b / second] : []), ("added", [b + second]), .. either];
    }

    /// <summary>Whether no slip gives the answer or the number of another slip.</summary>
    private static bool SlipsDiffer(int a, int b, int c)
    {
        var numbers = Slips(a, b, c).SelectMany(slip => slip.Values.Distinct()).Append(Exponent(b, c)).ToArray();
        return numbers.Distinct().Count() == numbers.Length;
    }
}
