using System.Globalization;
using MathKX.Domain.Content;
using MathKX.Domain.Explanations;
using MathKX.Domain.Instances;
using MathKX.Domain.Results;

namespace MathKX.Domain.Validators;

/// <summary>
/// The validators whose answer is a fraction (specs/016 FR-002, FR-004): <c>fraction-part-answer@1</c>,
/// <c>fraction-point-answer@1</c>, <c>fraction-sum-answer@1</c>, and <c>fraction-difference-answer@1</c>, and for
/// different denominators (specs/022 FR-001) <c>unlike-fraction-sum-answer@1</c> and
/// <c>unlike-fraction-difference-answer@1</c>, and for a probability (specs/057) <c>probability-answer@1</c>, and for a product
/// (specs/059) <c>fraction-product-answer@1</c>, for a quotient (specs/060) <c>fraction-quotient-answer@1</c>, for a decimal (specs/066)
/// <c>decimal-fraction-answer@1</c>, for a mixed number (specs/070) <c>mixed-fraction-answer@1</c>, for a fraction in lowest
/// terms (specs/072) <c>simplify-fraction-answer@1</c>, for a whole number times a fraction (specs/073)
/// <c>fraction-times-answer@1</c>, for a fraction divided by a whole number (specs/074) <c>fraction-share-answer@1</c>, and for a whole number divided by a
/// fraction (specs/075) <c>whole-by-fraction-answer@1</c>. An answer is compared as an exact number, so every equivalent fraction is
/// correct, except where lowest terms are what is asked for. A wrong answer gets exactly one code; a slip is recognised by the numbers the learner wrote, because 2/8 and 1/4 tell different stories.
/// </summary>
public sealed class FractionAnswerValidator : IAnswerValidator
{
    private readonly string _codes;
    private readonly Func<Instance, (long Numerator, int Denominator)> _answer;
    private readonly Func<Instance, long, int?, string> _slip;
    private readonly Func<Instance, object> _first;
    private readonly bool _asWritten;

    private FractionAnswerValidator(string name, string form, string codes, Func<Instance, (long, int)> answer, Func<Instance, long, int?, string> slip, Func<Instance, object>? first = null, bool asWritten = false)
    {
        Identity = new NamedVersion(name, 1);
        Form = form;
        _codes = codes;
        _answer = answer;
        _slip = slip;
        _first = first ?? (q => q.A);
        _asWritten = asWritten;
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

    /// <summary><c>a/b + c/d</c>: the answer is written over the common denominator, as the help writes it.</summary>
    public static FractionAnswerValidator UnlikeSum() => new("unlike-fraction-sum-answer", QuestionForms.UnlikeFractionSum, "usum", q => Unlike(q, difference: false), (q, p, d) =>
        d is null ? "count"
        : (p, d) == ((long)q.A + Second(q).Numerator, q.B + Second(q).Denominator) ? "parts"
        : p == (long)q.A + Second(q).Numerator && Denominators(q).Contains(d.Value) ? "numerators"
        : "generic");

    /// <summary><c>a/b − c/d</c>, the same way; a slip may be subtracted either way round, or keep its minus sign.</summary>
    public static FractionAnswerValidator UnlikeDifference() => new("unlike-fraction-difference-answer", QuestionForms.UnlikeFractionDifference, "udiff", q => Unlike(q, difference: true), (q, p, d) =>
        d is null ? "count"
        : Math.Abs((long)p) == Math.Abs((long)q.A - Second(q).Numerator) && d == Math.Abs(q.B - Second(q).Denominator) ? "parts"
        : Math.Abs((long)p) == Math.Abs((long)q.A - Second(q).Numerator) && Denominators(q).Contains(d.Value) ? "numerators"
        : "generic");

    /// <summary>The probability of a red ball (specs/057): <c>a/(a + b)</c>. A slip is recognised by its value, simplified or not.</summary>
    public static FractionAnswerValidator Probability() => new("probability-answer", QuestionForms.Probability, "chance", q => (q.A, Explanations.Probability.Total(q.A, q.B)), (q, p, d) =>
        Explanations.Probability.Slip(q.A, q.B, p, d));

    /// <summary><c>a/b · c/d</c> (specs/059), written over the product of the denominators, as the help writes it.</summary>
    public static FractionAnswerValidator Product() => new("fraction-product-answer", QuestionForms.FractionProduct, "fprod", q => Explanations.FractionProduct.Answer(q.A, q.B, Second(q).Numerator, Second(q).Denominator), (q, p, d) =>
        Explanations.FractionProduct.Slip(q.A, q.B, Second(q).Numerator, Second(q).Denominator, p, d));

    /// <summary><c>a/b : c/d</c> (specs/060), written as the help writes it; a whole answer has no denominator.</summary>
    public static FractionAnswerValidator Quotient() => new("fraction-quotient-answer", QuestionForms.FractionQuotient, "fquot", q => Explanations.FractionQuotient.Answer(q.A, q.B, Second(q).Numerator, Second(q).Denominator), (q, p, d) =>
        Explanations.FractionQuotient.Slip(q.A, q.B, Second(q).Numerator, Second(q).Denominator, p, d));

    /// <summary>A decimal as a fraction (specs/066); feedback gives <c>a</c> as the decimal the learner sees.</summary>
    public static FractionAnswerValidator Decimal() => new("decimal-fraction-answer", QuestionForms.DecimalFraction, "dfrac", q => (q.A, q.B), (q, p, d) =>
        DecimalFraction.Slip(q.A, q.B, p, d), q => DecimalFraction.Decimal(q.A, q.B));

    /// <summary>A mixed number as one fraction (specs/070); feedback gives <c>a</c> as the mixed number the learner sees.</summary>
    public static FractionAnswerValidator Mixed() => new("mixed-fraction-answer", QuestionForms.MixedFraction, "mixed", q => MixedFraction.Answer(q.A, q.B, Parts(q)), (q, p, d) =>
        MixedFraction.Slip(q.A, q.B, Parts(q), p, d), q => MixedFraction.Written(q.A, q.B, Parts(q)));

    /// <summary>A fraction in lowest terms (specs/072): only the answer itself is correct, not another fraction equal to it.</summary>
    public static FractionAnswerValidator Simplify() => new("simplify-fraction-answer", QuestionForms.SimplifyFraction, "simp", q => SimplifyFraction.Answer(q.A, q.B), (q, p, d) =>
        SimplifyFraction.Slip(q.A, q.B, p, d), asWritten: true);

    /// <summary>A whole number times a fraction (specs/073).</summary>
    public static FractionAnswerValidator Times() => new("fraction-times-answer", QuestionForms.FractionTimes, "ftimes", q => FractionTimes.Answer(q.A, q.B, Parts(q)), (q, p, d) =>
        FractionTimes.Slip(q.A, q.B, Parts(q), p, d));

    /// <summary>A fraction divided by a whole number (specs/074).</summary>
    public static FractionAnswerValidator Share() => new("fraction-share-answer", QuestionForms.FractionShare, "fshare", q => FractionShare.Answer(q.A, q.B, Parts(q)), (q, p, d) =>
        FractionShare.Slip(q.A, q.B, Parts(q), p, d));

    /// <summary>A whole number divided by a fraction (specs/075), written as the help writes it; a whole answer has no denominator.</summary>
    public static FractionAnswerValidator WholeByFraction() => new("whole-by-fraction-answer", QuestionForms.WholeByFraction, "wfrac", q => Explanations.WholeByFraction.Answer(q.A, q.B, Parts(q)), (q, p, d) =>
        Explanations.WholeByFraction.Slip(q.A, q.B, Parts(q), p, d));

    public NamedVersion Identity { get; }

    public string Form { get; }

    public string AnswerKind => ResponseArtifact.Fraction;

    public int ExpectedAnswer(Instance instance) => checked((int)_answer(instance).Numerator);

    public int? ExpectedDenominator(Instance instance) => _answer(instance).Denominator is > 1 and var denominator ? denominator : null;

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
        var values = new Dictionary<string, object> { ["a"] = _first(instance), ["b"] = instance.B, ["v"] = written };
        if (instance.C is int c)
        {
            values["c"] = c;
        }

        if (instance.D is int fourth)
        {
            values["d"] = fourth;
        }

        if (_asWritten ? (p, artifact.Denominator) == (numerator, denominator) : (Int128)p * denominator == (Int128)numerator * (artifact.Denominator ?? 1))
        {
            values["x"] = written; // only a correct result carries the answer, as the learner wrote it
            return new ValidationResult(ValidationStatus.Correct, $"{_codes}.correct", values, Identity);
        }

        return new ValidationResult(ValidationStatus.Incorrect, $"{_codes}.{_slip(instance, p, artifact.Denominator)}", values, Identity);
    }

    /// <summary>A fraction in running text, <c>3/4</c>; a whole number is written alone.</summary>
    public static string Written(long numerator, int? denominator) =>
        denominator is null ? string.Create(CultureInfo.InvariantCulture, $"{numerator}") : string.Create(CultureInfo.InvariantCulture, $"{numerator}/{denominator}");

    private static (long, int) Unlike(Instance q, bool difference)
    {
        var (second, denominator) = Second(q);
        var (parts, first, other) = Explanations.UnlikeFractions.Rewritten(q.A, q.B, second, denominator);
        return (difference ? (long)first - other : (long)first + other, parts);
    }

    /// <summary>The second fraction, <c>c/d</c>.</summary>
    private static (int Numerator, int Denominator) Second(Instance q) =>
        (q.C ?? throw new InvalidOperationException($"{q.Identity.DefinitionKey} has no c."), q.D ?? throw new InvalidOperationException($"{q.Identity.DefinitionKey} has no d."));

    /// <summary>Either denominator, or the common one: a slip that adds the numerators may keep any of them.</summary>
    private static int[] Denominators(Instance q) => [q.B, Second(q).Denominator, Explanations.UnlikeFractions.Common(q.B, Second(q).Denominator)];

    private static int Parts(Instance instance) =>
        instance.C ?? throw new InvalidOperationException($"{instance.Identity.DefinitionKey} has no number of parts c.");
}
