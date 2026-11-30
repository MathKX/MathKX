using MathKX.Domain.Content;
using MathKX.Domain.Instances;
using MathKX.Domain.Results;

namespace MathKX.Domain.Validators;

/// <summary>
/// <c>both-sides-answer@1</c> (specs/012 FR-004): judges an integer as <c>x</c> in <c>ax + c = dx + b</c>, where the
/// instance's A is <c>a</c>, its B is <c>b</c>, its C is <c>c</c>, and its D is <c>d</c>, with exactly one feedback code
/// in this precedence: correct, not shared (b − c), the boxes on the right ignored ((b − c) / a), the boxes added
/// ((b − c) / (a + d)), the weights added ((b + c) / (a − d)), off by one, generic.
/// </summary>
public sealed class BothSidesAnswerValidator : IAnswerValidator
{
    public NamedVersion Identity { get; } = new("both-sides-answer", 1);

    public string Form => QuestionForms.BothSides;

    /// <remarks>Never rounds: an instance without a whole-number x is refused, as for <c>two-step-answer@1</c>.</remarks>
    public int ExpectedAnswer(Instance instance)
    {
        var (a, b, c, d) = Numbers(instance);
        var boxes = a - d;
        if (d <= 0 || boxes <= 0 || b - c <= 0 || (b - c) % boxes != 0)
        {
            throw new InvalidOperationException($"{a}x + {c} = {d}x + {b} has no whole-number solution of at least 1; the content check should have refused it.");
        }

        return (b - c) / boxes;
    }

    public ValidationResult Validate(Instance instance, ResponseArtifact artifact)
    {
        if (artifact.Value is not int v)
        {
            var code = artifact.IsEmpty ? FeedbackCodes.InvalidEmpty : FeedbackCodes.InvalidNotAnInteger;
            return new ValidationResult(ValidationStatus.InvalidResponse, code, new Dictionary<string, object> { ["text"] = artifact.OriginalText }, Identity);
        }

        var (a, b, c, d) = Numbers(instance);
        var x = ExpectedAnswer(instance);
        if (v == x)
        {
            return Result(ValidationStatus.Correct, FeedbackCodes.BothSidesCorrect, a, b, c, d, v, x);
        }

        // Widened: v spans the whole Int32 range, so products and sums with it can overflow.
        long lv = v;
        var rest = (long)b - c;
        var wrong = lv == rest ? FeedbackCodes.BothSidesNotShared
            : lv * a == rest ? FeedbackCodes.BothSidesIgnoredRight
            : lv * ((long)a + d) == rest ? FeedbackCodes.BothSidesAddedBoxes
            : lv * ((long)a - d) == (long)b + c ? FeedbackCodes.BothSidesAddedWeights
            : Math.Abs(lv - x) == 1 ? FeedbackCodes.BothSidesOffByOne
            : FeedbackCodes.BothSidesGeneric;
        return Result(ValidationStatus.Incorrect, wrong, a, b, c, d, v);
    }

    private static (int A, int B, int C, int D) Numbers(Instance instance) =>
        (instance.A,
         instance.B,
         instance.C ?? throw new InvalidOperationException($"{instance.Identity.DefinitionKey} is a both-sides question without c."),
         instance.D ?? throw new InvalidOperationException($"{instance.Identity.DefinitionKey} is a both-sides question without d."));

    private ValidationResult Result(ValidationStatus status, string code, int a, int b, int c, int d, int v, int? x = null)
    {
        // Only the question's numbers and the answer, so a replay can fill the same text from what it recorded (PR 65 review).
        var values = new Dictionary<string, object> { ["a"] = a, ["b"] = b, ["c"] = c, ["d"] = d, ["v"] = v };
        if (x is int solved)
        {
            values["x"] = solved; // only a correct result carries the solution
        }

        return new ValidationResult(status, code, values, Identity);
    }
}
