using MathKX.Domain.Content;
using MathKX.Domain.Instances;
using MathKX.Domain.Results;

namespace MathKX.Domain.Validators;

/// <summary>
/// <c>equal-fraction-answer@1</c> (specs/016 FR-004): judges the whole number above the line in <c>a/b = ?/c</c>, with
/// exactly one code in this precedence: correct, kept (the number above did not change), added (the same number was added
/// or subtracted above and below), factor (the number to multiply or divide by), off by one, generic.
/// </summary>
public sealed class EqualFractionAnswerValidator : IAnswerValidator
{
    public NamedVersion Identity { get; } = new("equal-fraction-answer", 1);

    public string Form => QuestionForms.EqualFraction;

    public int ExpectedAnswer(Instance instance)
    {
        var (a, b, c) = (instance.A, instance.B, instance.C ?? 0);
        if (c < 1 || b < 1 || (long)a * c % b != 0)
        {
            throw new InvalidOperationException($"{instance.Identity.DefinitionKey}: {a}/{b} = ?/{c} has no whole-number answer.");
        }

        return checked((int)((long)a * c / b));
    }

    public ValidationResult Validate(Instance instance, ResponseArtifact artifact)
    {
        if (artifact.Value is not int v)
        {
            var code = artifact.IsEmpty ? FeedbackCodes.InvalidEmpty : FeedbackCodes.InvalidNotAnInteger;
            return new ValidationResult(ValidationStatus.InvalidResponse, code, new Dictionary<string, object> { ["text"] = artifact.OriginalText }, Identity);
        }

        var expected = ExpectedAnswer(instance);
        var (a, b, c) = (instance.A, instance.B, instance.C!.Value);
        var values = new Dictionary<string, object> { ["a"] = a, ["b"] = b, ["c"] = c, ["v"] = v };
        if (v == expected)
        {
            values["x"] = expected; // only a correct result carries the answer
            return new ValidationResult(ValidationStatus.Correct, "same.correct", values, Identity);
        }

        var factor = Math.Max(b, c) / Math.Min(b, c);
        var slip = v == a ? "kept"
            : v == (long)a + c - b ? "added"
            : v == factor ? "factor"
            : Math.Abs((long)v - expected) == 1 ? "offByOne"
            : "generic";
        return new ValidationResult(ValidationStatus.Incorrect, $"same.{slip}", values, Identity);
    }
}
