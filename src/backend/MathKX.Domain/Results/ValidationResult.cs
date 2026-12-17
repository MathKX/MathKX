using System.Globalization;
using System.Text.RegularExpressions;
using MathKX.Domain.Content;

namespace MathKX.Domain.Results;

/// <summary>The capability model's status set. Only the first three are produced by the pilot validator.</summary>
public enum ValidationStatus
{
    Correct,
    Incorrect,
    InvalidResponse,
    PartiallyCorrect,
    ReviewNeeded,
}

public static class ValidationStatusNames
{
    public static string ToWire(this ValidationStatus status) => status switch
    {
        ValidationStatus.Correct => "correct",
        ValidationStatus.Incorrect => "incorrect",
        ValidationStatus.InvalidResponse => "invalid-response",
        ValidationStatus.PartiallyCorrect => "partially-correct",
        ValidationStatus.ReviewNeeded => "review-needed",
        _ => throw new ArgumentOutOfRangeException(nameof(status)),
    };
}

/// <summary>Feedback codes: the registered misconception codes plus the correct and input-guidance codes.</summary>
public static class FeedbackCodes
{
    public const string Correct = "correct";
    public const string OneGroup = "add.oneGroup";
    public const string Concat = "add.concat";
    public const string OffByOne = "add.offByOne";
    public const string Subtracted = "add.subtracted";
    public const string Generic = "add.generic";
    public const string EquationCorrect = "eq.correct";
    public const string EquationAdded = "eq.added";
    public const string EquationTotal = "eq.total";
    public const string EquationAddend = "eq.addend";
    public const string EquationOffByOne = "eq.offByOne";
    public const string EquationGeneric = "eq.generic";
    public const string FactorCorrect = "fac.correct";
    public const string FactorMultiplied = "fac.multiplied";
    public const string FactorTotal = "fac.total";
    public const string FactorSubtracted = "fac.subtracted";
    public const string FactorFactor = "fac.factor";
    public const string FactorOffByOne = "fac.offByOne";
    public const string FactorGeneric = "fac.generic";
    public const string TwoStepCorrect = "two.correct";
    public const string TwoStepNotShared = "two.notShared";
    public const string TwoStepAddedFirst = "two.addedFirst";
    public const string TwoStepDivideFirst = "two.divideFirst";
    public const string TwoStepFactorAsAddend = "two.factorAsAddend";
    public const string TwoStepOffByOne = "two.offByOne";
    public const string TwoStepGeneric = "two.generic";
    public const string BothSidesCorrect = "both.correct";
    public const string BothSidesNotShared = "both.notShared";
    public const string BothSidesIgnoredRight = "both.ignoredRight";
    public const string BothSidesAddedBoxes = "both.addedBoxes";
    public const string BothSidesAddedWeights = "both.addedWeights";
    public const string BothSidesOffByOne = "both.offByOne";
    public const string BothSidesGeneric = "both.generic";
    public const string BondCorrect = "bond.correct";
    public const string BondTotal = "bond.total";
    public const string BondAdded = "bond.added";
    public const string BondPart = "bond.part";
    public const string BondOffByOne = "bond.offByOne";
    public const string BondGeneric = "bond.generic";
    public const string SumCorrect = "sum.correct";
    public const string DifferenceCorrect = "diff.correct";
    public const string InvalidEmpty = "invalid.empty";
    public const string InvalidNotAnInteger = "invalid.notAnInteger";

    /// <summary>The codes <c>integer-answer@1</c> emits for a wrong answer.</summary>
    public static readonly IReadOnlyList<string> Misconceptions = [OneGroup, Concat, OffByOne, Subtracted, Generic];

    /// <summary>The codes <c>equation-answer@1</c> emits for a wrong answer (specs/009).</summary>
    public static readonly IReadOnlyList<string> EquationMisconceptions = [EquationAdded, EquationTotal, EquationAddend, EquationOffByOne, EquationGeneric];

    /// <summary>The codes <c>factor-answer@1</c> emits for a wrong answer (specs/010).</summary>
    public static readonly IReadOnlyList<string> FactorMisconceptions = [FactorMultiplied, FactorTotal, FactorSubtracted, FactorFactor, FactorOffByOne, FactorGeneric];

    /// <summary>The codes <c>two-step-answer@1</c> emits for a wrong answer (specs/011).</summary>
    public static readonly IReadOnlyList<string> TwoStepMisconceptions = [TwoStepNotShared, TwoStepAddedFirst, TwoStepDivideFirst, TwoStepFactorAsAddend, TwoStepOffByOne, TwoStepGeneric];

    /// <summary>The codes <c>both-sides-answer@1</c> emits for a wrong answer (specs/012).</summary>
    public static readonly IReadOnlyList<string> BothSidesMisconceptions = [BothSidesNotShared, BothSidesIgnoredRight, BothSidesAddedBoxes, BothSidesAddedWeights, BothSidesOffByOne, BothSidesGeneric];

    /// <summary>The codes <c>missing-part-answer@1</c> emits for a wrong answer (specs/014).</summary>
    public static readonly IReadOnlyList<string> BondMisconceptions = [BondTotal, BondAdded, BondPart, BondOffByOne, BondGeneric];

    /// <summary>The codes <c>integer-sum-answer@1</c> emits for a wrong answer (specs/015).</summary>
    public static readonly IReadOnlyList<string> SumMisconceptions = ["sum.sign", "sum.direction", "sum.droppedSign", "sum.offByOne", "sum.generic"];

    /// <summary>The codes <c>integer-difference-answer@1</c> emits for a wrong answer (specs/015).</summary>
    public static readonly IReadOnlyList<string> DifferenceMisconceptions = ["diff.sign", "diff.direction", "diff.droppedSign", "diff.offByOne", "diff.generic"];
}

/// <summary>What the learner submitted. Reading is input guidance, not a mathematical judgement.</summary>
public sealed partial record ResponseArtifact(string Kind, string OriginalText, int? Value)
{
    /// <summary>A hyphen, a minus sign (U+2212), or an en dash may stand before the digits (specs/015 FR-005).</summary>
    [GeneratedRegex("^[-−–]?[0-9]+$")]
    private static partial Regex Integer();

    public static ResponseArtifact ReadInteger(string? text)
    {
        var original = text ?? string.Empty;
        var trimmed = original.Trim();
        if (trimmed.Length > 0 && Integer().IsMatch(trimmed) && int.TryParse(trimmed.Replace('−', '-').Replace('–', '-'), NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var value))
        {
            return new ResponseArtifact("integer", original, value);
        }

        return new ResponseArtifact("integer", original, null);
    }

    /// <summary>Whether the text is a number only because a minus sign or an en dash is accepted, which it was not before specs/015.</summary>
    public bool IsReadByItsSign => Value is not null && OriginalText.Trim()[0] is '−' or '–';

    public bool IsEmpty => OriginalText.Trim().Length == 0;
}

/// <summary>Typed result: status, code, the values the feedback text needs, and the validator identity. Never prose.</summary>
public sealed record ValidationResult(
    ValidationStatus Status,
    string Code,
    IReadOnlyDictionary<string, object> Values,
    NamedVersion Validator);
