using MathKX.Domain.Validators;

namespace MathKX.Domain.Explanations;

/// <summary>
/// Common factors and multiples (specs/025 FR-001, FR-002): the greatest common factor of <c>a</c> and <c>b</c>, with
/// <c>2 ≤ a &lt; b ≤ 60</c> and a common factor other than 1; and the least common multiple of <c>a</c> and <c>b</c>, with
/// <c>2 ≤ a &lt; b ≤ 12</c>, so each list of multiples up to <c>a · b</c> has at most 12 numbers.
/// </summary>
public static class CommonFactors
{
    public const int MaxFactorNumber = 60;

    public const int MaxMultipleNumber = 12;

    /// <summary>The forms this explains.</summary>
    public static bool IsForm(string form) => form is QuestionForms.CommonFactor or QuestionForms.CommonMultiple;

    /// <summary>Whether the numbers make a question of the form.</summary>
    public static bool Supports(string form, int a, int b) => form switch
    {
        QuestionForms.CommonFactor => a >= 2 && a < b && b <= MaxFactorNumber && Gcd(a, b) > 1,
        QuestionForms.CommonMultiple => a >= 2 && a < b && b <= MaxMultipleNumber,
        _ => false,
    };

    /// <summary>The prefix of each form's codes: <c>gcd.</c> and <c>lcm.</c>.</summary>
    public static string Codes(string form) => form == QuestionForms.CommonFactor ? "gcd" : "lcm";

    public static int Gcd(int a, int b) => b == 0 ? a : Gcd(b, a % b);

    public static int Lcm(int a, int b) => a / Gcd(a, b) * b;

    public static int Answer(string form, int a, int b) => form == QuestionForms.CommonFactor ? Gcd(a, b) : Lcm(a, b);

    /// <summary>Every factor of <c>n</c>, smallest first.</summary>
    public static int[] Factors(int n) => Enumerable.Range(1, n).Where(d => n % d == 0).ToArray();

    /// <summary>The multiples of <c>n</c> from <c>n</c> to <c>n · count</c>.</summary>
    public static int[] Multiples(int n, int count) => Enumerable.Range(1, count).Select(k => n * k).ToArray();

    /// <summary>
    /// The lists the help shows: the factors of each number, or the multiples of each up to <c>a · b</c>, which always
    /// reach the least common multiple without singling it out.
    /// </summary>
    public static int[][] Lists(string form, int a, int b) => form == QuestionForms.CommonFactor
        ? [Factors(a), Factors(b)]
        : [Multiples(a, b), Multiples(b, a)];

    /// <summary>The numbers in both lists, smallest first.</summary>
    public static int[] Common(string form, int a, int b)
    {
        var lists = Lists(form, a, b);
        return lists[0].Intersect(lists[1]).Order().ToArray();
    }

    /// <summary>
    /// The code of a wrong answer (specs/025 FR-004). The greatest common factor: the least common multiple instead, or
    /// a common factor that is not the greatest. The least common multiple: the product of two numbers with a common
    /// factor, the greatest common factor instead, or a common multiple that is not the least.
    /// </summary>
    public static string Slip(string form, int a, int b, long v)
    {
        var x = Answer(form, a, b);
        if (form == QuestionForms.CommonFactor)
        {
            return v == Lcm(a, b) ? "multiple" : v >= 1 && v < x && x % v == 0 ? "notLargest" : "generic";
        }

        return v == (long)a * b ? "product" : v == Gcd(a, b) ? "factor" : v > x && v % x == 0 ? "notLeast" : "generic";
    }
}
