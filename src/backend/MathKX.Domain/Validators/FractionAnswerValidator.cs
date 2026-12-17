using System.Globalization;
using MathKX.Domain.Content;
using MathKX.Domain.Instances;
using MathKX.Domain.Results;

namespace MathKX.Domain.Validators;

/// <summary>
/// The validators whose answer is a fraction (specs/016 FR-002, FR-004): <c>fraction-part-answer@1</c>,
/// <c>fraction-point-answer@1</c>, <c>fraction-sum-answer@1</c>, and <c>fraction-difference-answer@1</c>. An answer is
/// compared as an exact number, so every equivalent fraction is correct. A wrong answer gets exactly one code; a slip is
/// recognised by the numbers the learner wrote, because 2/8 and 1/4 tell different stories.
/// </summary>
public sealed class FractionAnswerValidator : IAnswerValidator
{
    private readonly string _codes;
    private readonly Func<Instance, (long Numerator, int Denominator)> _answer;
    private readonly Func<Instance, long, int?, string> _slip;

    private FractionAnswerValidator(string name, string form, string codes, Func<Instance, (long, int)> answer, Func<Instance, long, int?, string> slip)
    {
        Identity = new NamedVersion(name, 1);
        Form = form;
        _codes = codes;
        _answer = answer;
        _slip = slip;
    }

    public static FractionAnswerValidator Part() => new("fraction-part-answer", QuestionForms.FractionPart, "part", q => (q.A, q.B), (q, p, d) =>
        d is null ? "count"
        : (p, d) == (q.B, q.A) ? "flipped"
        : (p, d) == (q.B - q.A, q.B) ? "rest"
        : (p, d) == (q.A, q.B - q.A) ? "toRest"
        : "generic");

    public static FractionAnswerValidator Point() => new("fraction-point-answer", QuestionForms.FractionPoint, "point", q => (q.A, q.B), (q, p, d) =>
        d is null ? "count"
        : (p, d) == (q.B, q.A) ? "flipped"
        : (p, d) == (q.B - q.A, q.B) ? "fromEnd"
        // All the marks are one more than the spaces, and the marks between 0 and 1 are one fewer.
        : (d == q.B + 1 || d == q.B - 1) && (p == q.A || p == q.A + 1) ? "marks"
        : "generic");

    public static FractionAnswerValidator Sum() => new("fraction-sum-answer", QuestionForms.FractionSum, "fsum", q => ((long)q.A + q.B, Parts(q)), (q, p, d) =>
        d is null ? "count"
        : p == (long)q.A + q.B && d == 2L * Parts(q) ? "denominators"
        // Subtracted in the order shown, or the smaller from the larger.
        : d == Parts(q) && (p == (long)q.A - q.B || p == Math.Abs((long)q.A - q.B)) ? "operation"
        : d == Parts(q) && Math.Abs(p - q.A - q.B) == 1 ? "offByOne"
        : "generic");

    public static FractionAnswerValidator Difference() => new("fraction-difference-answer", QuestionForms.FractionDifference, "fdiff", q => ((long)q.A - q.B, Parts(q)), (q, p, d) =>
        d is null ? "count"
        : d == Parts(q) && p == (long)q.A + q.B ? "operation"
        : d == Parts(q) && Math.Abs(p - q.A + q.B) == 1 ? "offByOne"
        : "generic");

    public NamedVersion Identity { get; }

    public string Form { get; }

    public string AnswerKind => ResponseArtifact.Fraction;

    public int ExpectedAnswer(Instance instance) => checked((int)_answer(instance).Numerator);

    public int? ExpectedDenominator(Instance instance) => _answer(instance).Denominator;

    public ResponseArtifact Read(string? text) => ResponseArtifact.ReadFraction(text);

    public ValidationResult Validate(Instance instance, ResponseArtifact artifact)
    {
        if (artifact.Value is not int p)
        {
            var code = artifact.IsEmpty ? FeedbackCodes.InvalidEmpty : artifact.Denominator == 0 ? FeedbackCodes.InvalidZeroDenominator : FeedbackCodes.InvalidNotAFraction;
            return new ValidationResult(ValidationStatus.InvalidResponse, code, new Dictionary<string, object> { ["text"] = artifact.OriginalText }, Identity);
        }

        var (numerator, denominator) = _answer(instance);
        var written = Written(p, artifact.Denominator);
        var values = new Dictionary<string, object> { ["a"] = instance.A, ["b"] = instance.B, ["v"] = written };
        if (instance.C is int c)
        {
            values["c"] = c;
        }

        if ((Int128)p * denominator == (Int128)numerator * (artifact.Denominator ?? 1))
        {
            values["x"] = written; // only a correct result carries the answer, as the learner wrote it
            return new ValidationResult(ValidationStatus.Correct, $"{_codes}.correct", values, Identity);
        }

        return new ValidationResult(ValidationStatus.Incorrect, $"{_codes}.{_slip(instance, p, artifact.Denominator)}", values, Identity);
    }

    /// <summary>A fraction in running text, <c>3/4</c>; a whole number is written alone.</summary>
    public static string Written(long numerator, int? denominator) =>
        denominator is null ? string.Create(CultureInfo.InvariantCulture, $"{numerator}") : string.Create(CultureInfo.InvariantCulture, $"{numerator}/{denominator}");

    private static int Parts(Instance instance) =>
        instance.C ?? throw new InvalidOperationException($"{instance.Identity.DefinitionKey} has no number of parts c.");
}
