using MathKX.Domain.Content;
using MathKX.Domain.Explanations;
using MathKX.Domain.Instances;
using MathKX.Domain.Results;

namespace MathKX.Domain.Validators;

/// <summary>
/// Judges an answer that is a decimal: <c>decimal-sum-answer@1</c> (specs/061 FR-001),
/// <c>decimal-difference-answer@1</c> (specs/062 FR-001), <c>decimal-product-answer@1</c> (specs/063 FR-001),
/// <c>decimal-quotient-answer@1</c> (specs/064 FR-001), <c>fraction-decimal-answer@1</c> (specs/065 FR-001),
/// <c>decimal-shift-answer@1</c> (specs/067 FR-001), <c>place-quotient-answer@1</c> (specs/068 FR-001),
/// <c>decimal-round-answer@1</c> (specs/069 FR-001), and <c>circle-circumference-answer@1</c> (specs/076 FR-001). The operands are
/// whole numbers of hundredths, except those of a fraction and a circle, and an answer is compared as an exact number, so 1.2, 1,2, and 1.20 are the same answer. A wrong answer gets exactly one
/// code.
/// </summary>
public sealed class DecimalAnswerValidator : IAnswerValidator
{
    private readonly string _codes;
    private readonly Func<Instance, int> _hundredths;
    private readonly Func<Instance, decimal, string> _slip;
    private readonly Func<int, object> _operand;
    private readonly IReadOnlyList<string> _units;
    private readonly Func<decimal, string> _shown;

    private DecimalAnswerValidator(string form, string codes, Func<Instance, int> hundredths, Func<Instance, decimal, string> slip, Func<int, object>? operand = null, IReadOnlyList<string>? units = null, Func<decimal, string>? shown = null)
    {
        _units = units ?? [];
        _shown = shown ?? DecimalText.Written;
        Identity = new NamedVersion($"{form}-answer", 1);
        Form = form;
        _codes = codes;
        _hundredths = hundredths;
        _slip = slip;
        _operand = operand ?? DecimalText.OfHundredths;
    }

    /// <summary><c>a + b</c> (specs/061).</summary>
    public static DecimalAnswerValidator Sum() => new(QuestionForms.DecimalSum, "decsum", q => q.A + q.B, (q, number) => DecimalSum.Slip(q.A, q.B, number));

    /// <summary><c>a − b</c> (specs/062).</summary>
    public static DecimalAnswerValidator Difference() => new(QuestionForms.DecimalDifference, "decdiff", q => q.A - q.B, (q, number) => DecimalDifference.Slip(q.A, q.B, number));

    /// <summary><c>a · b</c> (specs/063).</summary>
    public static DecimalAnswerValidator Product() => new(QuestionForms.DecimalProduct, "decprod", q => DecimalProduct.Answer(q.A, q.B), (q, number) => DecimalProduct.Slip(q.A, q.B, number));

    /// <summary><c>a : b</c> (specs/064).</summary>
    public static DecimalAnswerValidator Quotient() => new(QuestionForms.DecimalQuotient, "decquot", q => DecimalQuotient.Answer(q.A, q.B), (q, number) => DecimalQuotient.Slip(q.A, q.B, number));

    /// <summary><c>a/b</c> as a decimal (specs/065).</summary>
    public static DecimalAnswerValidator Fraction() => new(QuestionForms.FractionDecimal, "fdec", q => FractionDecimal.Answer(q.A, q.B), (q, number) => FractionDecimal.Slip(q.A, q.B, number), n => n);

    /// <summary><c>a · b</c> with <c>b</c> 10 or 100 (specs/067).</summary>
    public static DecimalAnswerValidator Shift() => new(QuestionForms.DecimalShift, "decshift", q => DecimalShift.Answer(q.A, q.B), (q, number) => DecimalShift.Slip(q.A, q.B, number));

    /// <summary><c>a : b</c> with <c>b</c> 10 or 100 (specs/068).</summary>
    public static DecimalAnswerValidator PlaceQuotient() => new(QuestionForms.PlaceQuotient, "placequot", q => Explanations.PlaceQuotient.Answer(q.A, q.B), (q, number) => Explanations.PlaceQuotient.Slip(q.A, q.B, number));

    /// <summary><c>a</c> rounded to the nearest tenth or whole number (specs/069).</summary>
    public static DecimalAnswerValidator Round() => new(QuestionForms.DecimalRound, "decround", q => DecimalRounding.Answer(q.A, q.B), (q, number) => DecimalRounding.Slip(q.A, q.B, number));

    /// <summary>The circumference of a circle, with 3.14 for π (specs/076).</summary>
    public static DecimalAnswerValidator Circumference() => new(QuestionForms.CircleCircumference, "circ", q => CircleCircumference.Answer(q.A, q.B), (q, number) => CircleCircumference.Slip(q.A, q.B, number), n => n, ShapeAnswerValidator.Centimetres);

    /// <summary>The area of a circle (specs/077).</summary>
    public static DecimalAnswerValidator CircleArea() => new(QuestionForms.CircleArea, "carea", q => Explanations.CircleArea.Answer(q.A, q.B), (q, number) => Explanations.CircleArea.Slip(q.A, q.B, number), n => n, ShapeAnswerValidator.SquareCentimetres);

    /// <summary>The diameter or the radius of a circle from its circumference (specs/078).</summary>
    public static DecimalAnswerValidator CircleMeasure() => new(QuestionForms.CircleDiameter, "cdiam", q => Explanations.CircleMeasure.Answer(q.A, q.B) * DecimalSum.One, (q, number) => Explanations.CircleMeasure.Slip(q.A, q.B, number), n => n, ShapeAnswerValidator.Centimetres);

    /// <summary>The volume of a cylinder (specs/079).</summary>
    public static DecimalAnswerValidator CylinderVolume() => new(QuestionForms.CylinderVolume, "cyl", q => Explanations.Cylinder.Answer(q.A, q.B, q.C ?? 0), (q, number) => Explanations.Cylinder.Slip(q.A, q.B, q.C ?? 0, number), n => n, ShapeAnswerValidator.CubicCentimetres);

    /// <summary>The time from a distance and a speed (specs/080).</summary>
    public static DecimalAnswerValidator TravelTime() => new(QuestionForms.TravelTime, "trip", q => Explanations.TravelTime.Answer(q.A, q.B), (q, number) => Explanations.TravelTime.Slip(q.A, q.B, number), n => n, Explanations.TravelTime.Units);

    /// <summary>The speed from a distance and a time (specs/081).</summary>
    public static DecimalAnswerValidator TravelSpeed() => new(QuestionForms.TravelSpeed, "kmh", q => Explanations.TravelSpeed.Answer(q.A, q.B) * DecimalSum.One, (q, number) => Explanations.TravelSpeed.Slip(q.A, q.B, number), n => n, Explanations.TravelSpeed.Units);

    /// <summary>A length from the scale of a map or a drawing (specs/082).</summary>
    public static DecimalAnswerValidator MapScale() => new(QuestionForms.MapScale, "scale", q => Explanations.MapScale.Answer(q.A, q.B, q.C ?? 0), (q, number) => Explanations.MapScale.Slip(q.A, q.B, q.C ?? 0, number), n => n);

    /// <summary>The interest on an amount (specs/083).</summary>
    public static DecimalAnswerValidator SimpleInterest() => new(QuestionForms.SimpleInterest, "interest", q => Explanations.SimpleInterest.Answer(q.A, q.B, q.C ?? 0), (q, number) => Explanations.SimpleInterest.Slip(q.A, q.B, q.C ?? 0, number), n => n, SignedAnswerValidator.Kroner);

    /// <summary>The growth factor of a change in percent (specs/090).</summary>
    public static DecimalAnswerValidator GrowthFactor() => new(QuestionForms.GrowthFactor, "growth", q => Explanations.GrowthFactor.After(q.A, q.B), (q, number) => Explanations.GrowthFactor.Slip(q.A, q.B, number), n => n);

    /// <summary>An amount after several years of growth (specs/091).</summary>
    public static DecimalAnswerValidator RepeatedGrowth() => new(QuestionForms.RepeatedGrowth, "regrow", q => Explanations.RepeatedGrowth.Answer(q.A, q.B, q.C ?? 0), (q, number) => Explanations.RepeatedGrowth.Slip(q.A, q.B, q.C ?? 0, number), n => n, SignedAnswerValidator.Kroner, number => Explanations.RepeatedGrowth.Written((int)number));

    /// <summary>A speed in another unit (specs/103).</summary>
    public static DecimalAnswerValidator SpeedUnit() => new(QuestionForms.SpeedUnit, "speedunit", q => Explanations.SpeedUnit.Answer(q.A, q.B), (q, number) => Explanations.SpeedUnit.Slip(q.A, q.B, number), n => n);

    public NamedVersion Identity { get; }

    public string Form { get; }

    public string AnswerKind => ResponseArtifact.Decimal;

    public int ExpectedAnswer(Instance instance) => _hundredths(instance);

    public int? ExpectedDenominator(Instance instance) => DecimalSum.One;

    /// <summary>A decimal, after a unit when the answer has one, as a circle's circumference in cm (specs/077).</summary>
    public ResponseArtifact Read(string? text) => ResponseArtifact.ReadDecimal(text, _units);

    public ValidationResult Validate(Instance instance, ResponseArtifact artifact)
    {
        if (artifact.Number is not decimal number)
        {
            return new ValidationResult(ValidationStatus.InvalidResponse, artifact.IsEmpty ? FeedbackCodes.InvalidEmpty : FeedbackCodes.InvalidNotADecimal, new Dictionary<string, object> { ["text"] = artifact.OriginalText }, Identity);
        }

        var written = DecimalText.Written(number);
        var values = new Dictionary<string, object> { ["a"] = _operand(instance.A), ["b"] = _operand(instance.B), ["v"] = written };
        if (number * DecimalSum.One == _hundredths(instance))
        {
            values["x"] = _shown(number); // only a correct result carries the answer: as the learner wrote it, or as the topic writes its numbers
            return new ValidationResult(ValidationStatus.Correct, $"{_codes}.correct", values, Identity);
        }

        return new ValidationResult(ValidationStatus.Incorrect, $"{_codes}.{_slip(instance, number)}", values, Identity);
    }
}
