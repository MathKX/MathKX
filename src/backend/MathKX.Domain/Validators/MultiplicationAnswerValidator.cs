using MathKX.Domain.Content;
using MathKX.Domain.Explanations;
using MathKX.Domain.Instances;
using MathKX.Domain.Results;

namespace MathKX.Domain.Validators;

/// <summary>
/// The validators for multiplication and division (specs/020 FR-001, FR-005): <c>groups-of-answer@1</c>,
/// <c>times-answer@1</c>, and <c>quotient-answer@1</c>. Every answer is a whole number with no unit, and a wrong one gets
/// exactly one code, the first slip that gives the same number.
/// </summary>
public sealed class MultiplicationAnswerValidator : IAnswerValidator
{
    private readonly string _codes;
    private readonly Func<Instance, int?> _answer;
    private readonly Func<Instance, long, int, string> _slip;

    private MultiplicationAnswerValidator(string form, string codes, Func<Instance, int?> answer, Func<Instance, long, int, string> slip)
    {
        Identity = new NamedVersion($"{form}-answer", 1);
        Form = form;
        _codes = codes;
        _answer = answer;
        _slip = slip;
    }

    public NamedVersion Identity { get; }

    public string Form { get; }

    /// <summary><c>a</c> equal groups of <c>b</c>: the answer is how many there are in all.</summary>
    public static MultiplicationAnswerValidator GroupsOf() => new(QuestionForms.GroupsOf, "groups", q => Multiplication.GroupsSupports(q.A, q.B) ? q.A * q.B : null, (q, v, x) =>
        v == (long)q.A + q.B ? "added"
        : v == q.A ? "count"
        : v == q.B ? "size"
        : Math.Abs(v - x) == q.B ? "extra"
        : Math.Abs(v - x) == 1 ? "offByOne"
        : "generic");

    /// <summary><c>a · b</c>: <c>a</c> rows of <c>b</c>.</summary>
    public static MultiplicationAnswerValidator Times() => new(QuestionForms.Times, "times", q => Multiplication.TimesSupports(q.A, q.B) ? q.A * q.B : null, (q, v, x) =>
        v == (long)q.A + q.B ? "added"
        : Math.Abs(v - x) == q.A || Math.Abs(v - x) == q.B ? "row"
        : Math.Abs(v - x) == 1 ? "offByOne"
        : "generic");

    /// <summary><c>a : b</c>: how many rows of <c>b</c> make <c>a</c>.</summary>
    public static MultiplicationAnswerValidator Quotient() => new(QuestionForms.Quotient, "quotient", q => Multiplication.QuotientSupports(q.A, q.B) ? q.A / q.B : null, (q, v, x) =>
        v == (long)q.A * q.B ? "multiplied"
        : v == (long)q.A - q.B ? "subtracted"
        : v == q.B ? "divisor"
        : Math.Abs(v - x) == 1 ? "offByOne"
        : "generic");

    public int ExpectedAnswer(Instance instance) => _answer(instance)
        ?? throw new InvalidOperationException($"{instance.Identity.DefinitionKey}: {instance.Prompt} is no question these validators judge.");

    public ResponseArtifact Read(string? text) => ResponseArtifact.ReadInteger(text);

    public ValidationResult Validate(Instance instance, ResponseArtifact artifact)
    {
        if (artifact.Value is not int v)
        {
            var code = artifact.IsEmpty ? FeedbackCodes.InvalidEmpty : FeedbackCodes.InvalidNotAnInteger;
            return new ValidationResult(ValidationStatus.InvalidResponse, code, new Dictionary<string, object> { ["text"] = artifact.OriginalText }, Identity);
        }

        var expected = ExpectedAnswer(instance);
        var values = new Dictionary<string, object> { ["a"] = instance.A, ["b"] = instance.B, ["v"] = v };
        if (v == expected)
        {
            values["x"] = expected; // only a correct result carries the answer
            return new ValidationResult(ValidationStatus.Correct, $"{_codes}.correct", values, Identity);
        }

        return new ValidationResult(ValidationStatus.Incorrect, $"{_codes}.{_slip(instance, v, expected)}", values, Identity);
    }
}
