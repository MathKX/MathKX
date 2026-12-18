using MathKX.Domain.Validators;

namespace MathKX.Domain.Explanations;

/// <summary>
/// The order of operations (specs/024 FR-001, FR-002): <c>a + b · c</c>, <c>a − b · c</c>, and <c>(a + b) · c</c>, with
/// <c>a</c> from 1 to 50, <c>b</c> from 1 to 10, and <c>c</c> from 2 to 10, so working left to right never gives the answer.
/// Every product comes from the times tables, so the sum in brackets is at most 10; and <c>a − b · c</c> is never below 0.
/// At most 50 · 10 · 9 questions, a pool the service covers within its seeds (PR 105 review).
/// </summary>
public static class OrderOfOperations
{
    public const int MaxFirst = 50;

    public const int MaxFactor = 10;

    /// <summary>The forms this explains.</summary>
    public static bool IsForm(string form) => form is QuestionForms.PlusTimes or QuestionForms.MinusTimes or QuestionForms.BracketsTimes;

    /// <summary>Whether the numbers make a question of the form.</summary>
    public static bool Supports(string form, int a, int b, int c) =>
        IsForm(form) && a >= 1 && a <= MaxFirst && b >= 1 && b <= MaxFactor && c >= 2 && c <= MaxFactor
        && (form != QuestionForms.MinusTimes || a >= b * c)
        && (form != QuestionForms.BracketsTimes || a + b <= MaxFactor);

    /// <summary>The prefix of each form's codes: <c>addtimes.</c>, <c>subtimes.</c>, and <c>brackets.</c>.</summary>
    public static string Codes(string form) => form switch
    {
        QuestionForms.PlusTimes => "addtimes",
        QuestionForms.MinusTimes => "subtimes",
        _ => "brackets",
    };

    /// <summary>The part worked first: the product <c>b · c</c>, or the sum in brackets <c>a + b</c>.</summary>
    public static int First(string form, int a, int b, int c) => form == QuestionForms.BracketsTimes ? a + b : b * c;

    public static int Answer(string form, int a, int b, int c) => form switch
    {
        QuestionForms.PlusTimes => a + (b * c),
        QuestionForms.MinusTimes => a - (b * c),
        _ => (a + b) * c,
    };

    /// <summary>What the other order gives: left to right, <c>(a ± b) · c</c>, or the brackets left out, <c>a + b · c</c>.</summary>
    public static int Slip(string form, int a, int b, int c) => form switch
    {
        QuestionForms.PlusTimes => (a + b) * c,
        QuestionForms.MinusTimes => (a - b) * c,
        _ => a + (b * c),
    };
}
