using MathKX.Domain.Content;
using MathKX.Domain.Instances;
using MathKX.Domain.Results;

namespace MathKX.Domain.Validators;

/// <summary>
/// <c>integer-sum-answer@1</c> and <c>integer-difference-answer@1</c> (specs/015 FR-001): judge an integer against
/// <c>a + b</c> or <c>a − b</c>, where either number may be negative, with exactly one feedback code in this precedence:
/// correct, sign (the other side of zero), direction (the other operation), dropped sign (worked out without the minus
/// signs of the numbers), off by one, generic.
/// </summary>
public sealed class IntegerPairAnswerValidator : IAnswerValidator
{
    private readonly bool _difference;
    private readonly string _codes;

    private IntegerPairAnswerValidator(string name, string form, string codes, bool difference)
    {
        Identity = new NamedVersion(name, 1);
        Form = form;
        _codes = codes;
        _difference = difference;
    }

    public static IntegerPairAnswerValidator Sum() => new("integer-sum-answer", QuestionForms.IntegerSum, "sum", difference: false);

    public static IntegerPairAnswerValidator Difference() => new("integer-difference-answer", QuestionForms.IntegerDifference, "diff", difference: true);

    public NamedVersion Identity { get; }

    public string Form { get; }

    public int ExpectedAnswer(Instance instance) => Calculate(instance.A, instance.B);

    public ValidationResult Validate(Instance instance, ResponseArtifact artifact)
    {
        if (artifact.Value is not int v)
        {
            var code = artifact.IsEmpty ? FeedbackCodes.InvalidEmpty : FeedbackCodes.InvalidNotAnInteger;
            return new ValidationResult(ValidationStatus.InvalidResponse, code, new Dictionary<string, object> { ["text"] = artifact.OriginalText }, Identity);
        }

        var (a, b) = (instance.A, instance.B);
        var expected = ExpectedAnswer(instance);
        var values = new Dictionary<string, object> { ["a"] = a, ["b"] = b, ["v"] = v };
        if (v == expected)
        {
            values["x"] = expected; // only a correct result carries the answer
            return new ValidationResult(ValidationStatus.Correct, $"{_codes}.correct", values, Identity);
        }

        // Widened: the answer, and a fixed task's numbers, span the whole Int32 range.
        var slip = v == -(long)expected ? "sign"
            : v == Wide(a, -(long)b) ? "direction"
            : v == Wide(Math.Abs((long)a), Math.Abs((long)b)) ? "droppedSign"
            : Math.Abs((long)v - expected) == 1 ? "offByOne"
            : "generic";
        return new ValidationResult(ValidationStatus.Incorrect, $"{_codes}.{slip}", values, Identity);
    }

    private int Calculate(int a, int b) => _difference ? a - b : a + b;

    private long Wide(long a, long b) => _difference ? a - b : a + b;
}
