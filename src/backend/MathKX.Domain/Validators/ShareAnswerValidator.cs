using MathKX.Domain.Content;
using MathKX.Domain.Explanations;
using MathKX.Domain.Instances;
using MathKX.Domain.Results;

namespace MathKX.Domain.Validators;

/// <summary>
/// The validators for a part of a whole (specs/017 FR-001, FR-005): <c>fraction-of-answer@1</c>,
/// <c>hundred-grid-answer@1</c>, <c>fraction-percent-answer@1</c>, and <c>percent-of-answer@1</c>. Every answer is a whole
/// number, and a wrong one gets exactly one code, the first slip that gives the same number.
/// </summary>
public sealed class ShareAnswerValidator : IAnswerValidator
{
    private readonly string _codes;
    private readonly bool _inPercent;
    private readonly Func<Instance, long?> _answer;
    private readonly Func<Instance, long, long, string> _slip;

    private ShareAnswerValidator(string form, string codes, bool inPercent, Func<Instance, long?> answer, Func<Instance, long, long, string> slip)
    {
        Identity = new NamedVersion($"{form}-answer", 1);
        Form = form;
        _codes = codes;
        _inPercent = inPercent;
        _answer = answer;
        _slip = slip;
    }

    public NamedVersion Identity { get; }

    public string Form { get; }

    /// <summary><c>a/b</c> of <c>c</c>.</summary>
    public static ShareAnswerValidator FractionOf() => new(QuestionForms.FractionOf, "share", inPercent: false, q => Share(q.A, q.B, q.C ?? 0), (q, v, x) =>
        v * q.B == q.C ? "onePart"
        : v == q.C - x ? "rest"
        : v == (long)q.A * q.C!.Value ? "notShared"
        : v == q.C - q.B ? "subtracted"
        : Math.Abs(v - x) == 1 ? "offByOne"
        : "generic");

    /// <summary><c>a</c> of <c>b</c> = 100 squares coloured.</summary>
    public static ShareAnswerValidator HundredGrid() => new(QuestionForms.HundredGrid, "grid", inPercent: true, q => q.B == PercentParts.Whole ? q.A : null, (q, v, x) =>
        v == PercentParts.Whole - x ? "rest"
        : q.A >= 10 && v == q.A / 10 ? "rows"
        : Math.Abs(v - x) == 1 ? "offByOne"
        : "generic");

    /// <summary><c>a/b = ? %</c>.</summary>
    public static ShareAnswerValidator FractionPercent() => new(QuestionForms.FractionPercent, "convert", inPercent: true, q => Share(q.A, q.B, PercentParts.Whole), (q, v, x) =>
        v * q.B == PercentParts.Whole ? "onePart"
        : v == PercentParts.Whole - x ? "rest"
        : v == q.A || v == q.B ? "number"
        : v == 10L * q.A ? "tenths"
        : "generic");

    /// <summary><c>a %</c> of <c>b</c>.</summary>
    public static ShareAnswerValidator PercentOf() => new(QuestionForms.PercentOf, "percent", inPercent: false, q => Share(q.A, PercentParts.Whole, q.B), (q, v, x) =>
        v == q.A ? "percentage"
        : v * PercentParts.Of(q.A).Parts == q.B ? "onePart"
        : v == q.B - x ? "rest"
        : v * q.A == q.B ? "divided"
        : v == q.B - q.A ? "subtracted"
        : Math.Abs(v - x) == 1 ? "offByOne"
        : "generic");

    public int ExpectedAnswer(Instance instance) => _answer(instance) is long answer
        ? checked((int)answer)
        : throw new InvalidOperationException($"{instance.Identity.DefinitionKey}: {instance.Prompt} has no whole-number answer.");

    /// <summary>An answer in percent may have its sign, because the question writes it (specs/017 FR-003).</summary>
    public ResponseArtifact Read(string? text) => _inPercent ? ResponseArtifact.ReadPercent(text) : ResponseArtifact.ReadInteger(text);

    public ValidationResult Validate(Instance instance, ResponseArtifact artifact)
    {
        if (artifact.Value is not int v)
        {
            var code = artifact.IsEmpty ? FeedbackCodes.InvalidEmpty : FeedbackCodes.InvalidNotAnInteger;
            return new ValidationResult(ValidationStatus.InvalidResponse, code, new Dictionary<string, object> { ["text"] = artifact.OriginalText }, Identity);
        }

        var expected = ExpectedAnswer(instance);
        var values = new Dictionary<string, object> { ["a"] = instance.A, ["b"] = instance.B, ["v"] = v };
        if (instance.C is int c)
        {
            values["c"] = c;
        }

        if (v == expected)
        {
            values["x"] = expected; // only a correct result carries the answer
            return new ValidationResult(ValidationStatus.Correct, $"{_codes}.correct", values, Identity);
        }

        var slip = _slip(instance, v, expected);
        if (Form == QuestionForms.PercentOf && slip == "onePart")
        {
            values["part"] = PercentParts.Whole / PercentParts.Of(instance.A).Parts; // what the learner did find: this many percent
        }

        return new ValidationResult(ValidationStatus.Incorrect, $"{_codes}.{slip}", values, Identity);
    }

    private static long? Share(int part, int parts, int whole) => parts > 0 && whole > 0 && (long)part * whole % parts == 0 ? (long)part * whole / parts : null;
}
