using MathKX.Domain.Content;
using MathKX.Domain.Explanations;
using MathKX.Domain.Instances;
using MathKX.Domain.Results;

namespace MathKX.Domain.Validators;

/// <summary>
/// Judges an answer that is a mixed number: <c>fraction-mixed-answer@1</c> (specs/071 FR-001). An answer is compared as an exact
/// number, so 1 1/2 and 1 2/4 are the same answer, and its fraction must be less than 1. The fraction of the question, written
/// again, answers nothing yet, so it gets input guidance. A wrong answer gets exactly one code.
/// </summary>
public sealed class MixedAnswerValidator : IAnswerValidator
{
    private const string Codes = "fmix";

    public NamedVersion Identity { get; } = new("fraction-mixed-answer", 1);

    public string Form => QuestionForms.FractionMixed;

    public string AnswerKind => ResponseArtifact.Mixed;

    /// <summary>The parts left over, after <see cref="ExpectedWholes"/> and over <see cref="ExpectedDenominator"/>.</summary>
    public int ExpectedAnswer(Instance instance) => FractionMixed.Answer(instance.A, instance.B).Top;

    public int? ExpectedDenominator(Instance instance) => instance.B;

    public int? ExpectedWholes(Instance instance) => FractionMixed.Answer(instance.A, instance.B).Wholes;

    public ResponseArtifact Read(string? text) => ResponseArtifact.ReadMixed(text);

    public ValidationResult Validate(Instance instance, ResponseArtifact artifact)
    {
        var (a, b) = (instance.A, instance.B);
        if (artifact.Value is not int top || (artifact.Wholes is null && FractionMixed.IsEqual(a, b, null, top, artifact.Denominator)))
        {
            var code = artifact.IsEmpty ? FeedbackCodes.InvalidEmpty : artifact.Denominator == 0 ? FeedbackCodes.InvalidZeroDenominator : FeedbackCodes.InvalidNotAMixedNumber;
            return new ValidationResult(ValidationStatus.InvalidResponse, code, new Dictionary<string, object> { ["text"] = artifact.OriginalText }, Identity);
        }

        var written = Written(artifact.Wholes, top, artifact.Denominator);
        var values = new Dictionary<string, object> { ["a"] = a, ["b"] = b, ["v"] = written };
        if (artifact.Wholes is not null && top < artifact.Denominator && FractionMixed.IsEqual(a, b, artifact.Wholes, top, artifact.Denominator))
        {
            values["x"] = written; // only a correct result carries the answer, as the learner wrote it
            return new ValidationResult(ValidationStatus.Correct, $"{Codes}.correct", values, Identity);
        }

        return new ValidationResult(ValidationStatus.Incorrect, $"{Codes}.{FractionMixed.Slip(a, b, artifact.Wholes, top, artifact.Denominator)}", values, Identity);
    }

    /// <summary>A mixed number in running text, <c>2 3/4</c>, with a space that never breaks a line; a fraction or a whole number is written alone.</summary>
    public static string Written(int? wholes, int top, int? denominator) =>
        wholes is int w && denominator is int parts ? MixedFraction.Written(w, top, parts) : FractionAnswerValidator.Written(top, denominator);
}
