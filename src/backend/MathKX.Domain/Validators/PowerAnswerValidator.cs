using MathKX.Domain.Content;
using MathKX.Domain.Explanations;
using MathKX.Domain.Instances;
using MathKX.Domain.Results;

namespace MathKX.Domain.Validators;

/// <summary>
/// The validators for powers, square roots, and Pythagoras (specs/019 FR-001, FR-005): <c>square-number-answer@1</c>,
/// <c>power-answer@1</c>, <c>square-root-answer@1</c>, <c>hypotenuse-answer@1</c>, and <c>leg-answer@1</c>. Every answer
/// is a whole number, and a wrong one gets exactly one code, the first slip that gives the same number.
/// </summary>
public sealed class PowerAnswerValidator : IAnswerValidator
{
    private readonly string _codes;
    private readonly IReadOnlyList<string> _units;
    private readonly Func<Instance, long?> _answer;
    private readonly Func<Instance, long, long, string> _slip;

    private PowerAnswerValidator(string form, string codes, IReadOnlyList<string> units, Func<Instance, long?> answer, Func<Instance, long, long, string> slip)
    {
        Identity = new NamedVersion($"{form}-answer", 1);
        Form = form;
        _codes = codes;
        _units = units;
        _answer = answer;
        _slip = slip;
    }

    public NamedVersion Identity { get; }

    public string Form { get; }

    /// <summary><c>a²</c>, the area of a square <c>a</c> by <c>a</c>.</summary>
    public static PowerAnswerValidator SquareNumber() => new(QuestionForms.SquareNumber, "square", [], q => PowerFigure.SquareSupports(q.A, q.B) ? PowerFigure.Value(q.A, 2) : null, (q, v, x) =>
        v == 2L * q.A ? "doubled"
        : v == q.A + 2L ? "added"
        : Math.Abs(v - x) == q.A ? "row"
        : Math.Abs(v - x) == 1 ? "offByOne"
        : "generic");

    /// <summary><c>a^b</c>: <c>b</c> factors of <c>a</c>.</summary>
    public static PowerAnswerValidator Power() => new(QuestionForms.Power, "power", [], q => PowerFigure.PowerSupports(q.A, q.B) ? PowerFigure.Value(q.A, q.B) : null, (q, v, x) =>
        v == (long)q.A * q.B ? "multiplied"
        : v == (long)q.A + q.B ? "added"
        : v == PowerFigure.Value(q.B, q.A) ? "swapped"
        : v == PowerFigure.Value(q.A, q.B - 1) || v == PowerFigure.Value(q.A, q.B + 1) ? "factor"
        : Math.Abs(v - x) == 1 ? "offByOne"
        : "generic");

    /// <summary><c>√a</c>: the side of a square of <c>a</c> squares.</summary>
    public static PowerAnswerValidator SquareRoot() => new(QuestionForms.SquareRoot, "root", [], q => PowerFigure.RootSupports(q.A, q.B) ? PowerFigure.Root(q.A) : null, (q, v, x) =>
        q.A % 2 == 0 && v == q.A / 2 ? "halved"
        : v == q.A ? "same"
        : Math.Abs(v - x) == 1 ? "offByOne"
        : "generic");

    /// <summary>The hypotenuse of a right triangle with short sides <c>a</c> and <c>b</c> in cm.</summary>
    public static PowerAnswerValidator Hypotenuse() => new(QuestionForms.Hypotenuse, "hypotenuse", ShapeAnswerValidator.Centimetres, q => RightTriangle.Hypotenuse(q.A, q.B), (q, v, x) =>
        v == Square(q.A) + Square(q.B) ? "squares"
        : v == (long)q.A + q.B ? "added"
        : v == Math.Abs((long)q.A - q.B) ? "subtracted" // one leg from the other; the root of the squares' difference is never whole here (PR 100 review)
        : Math.Abs(v - x) == 1 ? "offByOne"
        : "generic");

    /// <summary>The other short side of a right triangle with short side <c>a</c> and hypotenuse <c>b</c> in cm.</summary>
    public static PowerAnswerValidator Leg() => new(QuestionForms.Leg, "leg", ShapeAnswerValidator.Centimetres, q => RightTriangle.Leg(q.A, q.B), (q, v, x) =>
        v == Square(q.B) - Square(q.A) ? "squares"
        : v == (long)q.B - q.A ? "subtracted"
        : v == RightTriangle.WholeRoot(Square(q.A) + Square(q.B)) || v == (long)q.A + q.B ? "added"
        : Math.Abs(v - x) == 1 ? "offByOne"
        : "generic");

    public int ExpectedAnswer(Instance instance) => _answer(instance) is long answer
        ? checked((int)answer)
        : throw new InvalidOperationException($"{instance.Identity.DefinitionKey}: {instance.Prompt} is no question these validators judge.");

    /// <summary>A side in cm may have its unit, which the field writes after it (specs/019 FR-003).</summary>
    public ResponseArtifact Read(string? text) => _units.Count > 0 ? ResponseArtifact.ReadMeasure(text, _units) : ResponseArtifact.ReadInteger(text);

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

    private static long Square(int n) => (long)n * n;
}
