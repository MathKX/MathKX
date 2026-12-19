using MathKX.Domain.Content;
using MathKX.Domain.Explanations;
using MathKX.Domain.Instances;
using MathKX.Domain.Results;

namespace MathKX.Domain.Validators;

/// <summary>
/// The validators for area and perimeter (specs/018 FR-001, FR-005): <c>grid-perimeter-answer@1</c>,
/// <c>side-perimeter-answer@1</c>, <c>grid-area-answer@1</c>, <c>side-area-answer@1</c>, <c>l-area-answer@1</c>, and
/// <c>l-perimeter-answer@1</c>. Every answer is a whole number, and a wrong one gets exactly one code, the first slip that
/// gives the same number.
/// </summary>
public sealed class ShapeAnswerValidator : IAnswerValidator
{
    /// <summary>What may follow a perimeter in cm.</summary>
    public static readonly IReadOnlyList<string> Centimetres = ["cm"];

    /// <summary>What may follow an area in cm², longest first, so <c>cm2</c> is not read as <c>cm</c> after 2.</summary>
    public static readonly IReadOnlyList<string> SquareCentimetres = ["cm^2", "cm²", "cm2"];

    /// <summary>The ways to write cm³ after a volume (specs/034, PR 116 review).</summary>
    public static readonly IReadOnlyList<string> CubicCentimetres = ["cm^3", "cm³", "cm3"];

    private readonly string _codes;
    private readonly IReadOnlyList<string> _units;
    private readonly Func<Instance, long?> _answer;
    private readonly Func<Instance, long, long, string> _slip;

    private ShapeAnswerValidator(string form, string codes, IReadOnlyList<string> units, Func<Instance, long?> answer, Func<Instance, long, long, string> slip)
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

    /// <summary>The perimeter of a rectangle on a grid.</summary>
    public static ShapeAnswerValidator GridPerimeter() => new(QuestionForms.GridPerimeter, "around", [], q => Perimeter(q), (q, v, x) =>
        v == RectangleFigure.Area(q.A, q.B) ? "area"
        : v == q.A + q.B ? "half"
        : v == EdgeSquares(q.A, q.B) ? "squares"
        : Math.Abs(v - x) == 1 ? "offByOne"
        : "generic");

    /// <summary>The perimeter of a rectangle with its sides in cm.</summary>
    public static ShapeAnswerValidator SidePerimeter() => new(QuestionForms.SidePerimeter, "perimeter", Centimetres, q => Perimeter(q), (q, v, x) =>
        v == RectangleFigure.Area(q.A, q.B) ? "area"
        : v == q.A + q.B ? "half"
        : v == x - q.A || v == x - q.B ? "threeSides"
        : Math.Abs(v - x) == 1 ? "offByOne"
        : "generic");

    /// <summary>The area of a rectangle on a grid.</summary>
    public static ShapeAnswerValidator GridArea() => new(QuestionForms.GridArea, "squares", [], q => Area(q), (q, v, x) =>
        v == RectangleFigure.Perimeter(q.A, q.B) ? "perimeter"
        : v == q.A + q.B ? "added"
        : v == EdgeSquares(q.A, q.B) ? "edge"
        : Math.Abs(v - x) == q.A || Math.Abs(v - x) == q.B ? "row"
        : Math.Abs(v - x) == 1 ? "offByOne"
        : "generic");

    /// <summary>The area of a rectangle with its sides in cm.</summary>
    public static ShapeAnswerValidator SideArea() => new(QuestionForms.SideArea, "area", SquareCentimetres, q => Area(q), (q, v, x) =>
        v == RectangleFigure.Perimeter(q.A, q.B) ? "perimeter"
        : v == q.A + q.B ? "added"
        : Math.Abs(v - x) == q.A || Math.Abs(v - x) == q.B ? "row"
        : Math.Abs(v - x) == 1 ? "offByOne"
        : "generic");

    /// <summary>The area of an L-shape.</summary>
    public static ShapeAnswerValidator LArea() => new(QuestionForms.LArea, "split", [], q => LShape(q) is var (a, b, c, d) ? LShapeFigure.Area(a, b, c, d) : null, (q, v, x) =>
    {
        var (a, b, c, d) = LShape(q)!.Value;
        var (bottom, top) = LShapeFigure.Cut(a, b, c, d);
        var (left, right) = LShapeFigure.UprightCut(a, b, c, d);
        long[] parts = [Product(bottom), Product(top), Product(left), Product(right)];
        return v == (long)a * b ? "whole"
            : v == (long)c * d ? "cut"
            : v == ((long)a * b) + ((long)c * d) ? "added"
            : parts.Contains(v) ? "onePart"
            : v == RectangleFigure.Perimeter(a, b) ? "perimeter"
            : Math.Abs(v - x) == 1 ? "offByOne"
            : "generic";
    });

    /// <summary>The perimeter of an L-shape, which is that of the rectangle around it.</summary>
    public static ShapeAnswerValidator LPerimeter() => new(QuestionForms.LPerimeter, "outline", [], q => LShape(q) is var (a, b, _, _) ? RectangleFigure.Perimeter(a, b) : null, (q, v, x) =>
    {
        var (a, b, c, d) = LShape(q)!.Value;
        // A side missed at the cut comes before the rectangle's area, which it can equal (PR 99 review): 4 by 3 without 2 by
        // 1 has perimeter 14, and 12 is both 14 − 2 and 4 · 3.
        return v == LShapeFigure.Area(a, b, c, d) ? "area"
            : v == x - c || v == x - d || v == x - c - d ? "missed"
            : v == (long)a * b ? "area"
            : Math.Abs(v - x) == 1 ? "offByOne"
            : "generic";
    });

    public int ExpectedAnswer(Instance instance) => _answer(instance) is long answer
        ? checked((int)answer)
        : throw new InvalidOperationException($"{instance.Identity.DefinitionKey}: {instance.Prompt} is no figure these questions draw.");

    /// <summary>An answer in cm or cm² may have its unit, which the field writes after it (specs/018 FR-003).</summary>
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
        if (instance.C is int c && instance.D is int d)
        {
            values["c"] = c;
            values["d"] = d;
        }

        if (v == expected)
        {
            values["x"] = expected; // only a correct result carries the answer
            return new ValidationResult(ValidationStatus.Correct, $"{_codes}.correct", values, Identity);
        }

        return new ValidationResult(ValidationStatus.Incorrect, $"{_codes}.{_slip(instance, v, expected)}", values, Identity);
    }

    /// <summary>
    /// The squares along the edge of a rectangle on a grid, or null when every square is on the edge (a side of 1 or 2), so
    /// counting them is counting the area (PR 99 review).
    /// </summary>
    private static long? EdgeSquares(int a, int b) => Math.Min(a, b) >= 3 ? RectangleFigure.Perimeter(a, b) - 4 : null;

    private static long? Perimeter(Instance q) => q.A >= 1 && q.B >= 1 ? RectangleFigure.Perimeter(q.A, q.B) : null;

    private static long? Area(Instance q) => q.A >= 1 && q.B >= 1 ? RectangleFigure.Area(q.A, q.B) : null;

    private static long Product((int Width, int Height) rectangle) => (long)rectangle.Width * rectangle.Height;

    private static (int A, int B, int C, int D)? LShape(Instance q) =>
        q.C is int c && q.D is int d && LShapeFigure.Supports(q.A, q.B, c, d) ? (q.A, q.B, c, d) : null;
}
