using MathKX.Domain.Content;
using MathKX.Domain.Instances;
using MathKX.Domain.Results;

namespace MathKX.Domain.Validators;

/// <summary>
/// <c>missing-part-answer@1</c> (specs/014 FR-001): judges an integer as the missing part in <c>a + ? = b</c>, where
/// the instance's A is the part <c>a</c> and its B the whole <c>b</c>, with exactly one feedback code in this
/// precedence: correct, total (b), added (a + b), part (a), off by one, generic.
/// </summary>
public sealed class MissingPartAnswerValidator : IAnswerValidator
{
    public NamedVersion Identity { get; } = new("missing-part-answer", 1);

    public string Form => QuestionForms.MissingPart;

    public int ExpectedAnswer(Instance instance) => instance.B - instance.A;

    public ValidationResult Validate(Instance instance, ResponseArtifact artifact)
    {
        if (artifact.Value is not int v)
        {
            var code = artifact.IsEmpty ? FeedbackCodes.InvalidEmpty : FeedbackCodes.InvalidNotAnInteger;
            return new ValidationResult(ValidationStatus.InvalidResponse, code, new Dictionary<string, object> { ["text"] = artifact.OriginalText }, Identity);
        }

        var (a, b) = (instance.A, instance.B);
        var missing = ExpectedAnswer(instance);
        if (v == missing)
        {
            return Result(ValidationStatus.Correct, FeedbackCodes.BondCorrect, a, b, v, missing);
        }

        // Widened: v spans the whole Int32 range, so sums and differences with it can overflow.
        var code2 = v == b ? FeedbackCodes.BondTotal
            : (long)v == (long)a + b ? FeedbackCodes.BondAdded
            : v == a ? FeedbackCodes.BondPart
            : Math.Abs((long)v - missing) == 1 ? FeedbackCodes.BondOffByOne
            : FeedbackCodes.BondGeneric;
        return Result(ValidationStatus.Incorrect, code2, a, b, v);
    }

    private ValidationResult Result(ValidationStatus status, string code, int a, int b, int v, int? missing = null)
    {
        var values = new Dictionary<string, object> { ["a"] = a, ["b"] = b, ["v"] = v };
        if (missing is int part)
        {
            values["x"] = part; // only a correct result carries the missing part
        }

        return new ValidationResult(status, code, values, Identity);
    }
}
