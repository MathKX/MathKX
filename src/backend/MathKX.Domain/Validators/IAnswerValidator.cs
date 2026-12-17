using MathKX.Domain.Content;
using MathKX.Domain.Instances;
using MathKX.Domain.Results;

namespace MathKX.Domain.Validators;

/// <summary>The question forms practice knows (specs/009 FR-003). A validator decides its instance's form.</summary>
public static class QuestionForms
{
    /// <summary><c>a + b = ?</c>: the answer is the sum.</summary>
    public const string Addition = "addition";

    /// <summary><c>x + a = b</c>: the answer is the unknown addend, <c>b − a</c>.</summary>
    public const string UnknownAddend = "unknown-addend";

    /// <summary><c>ax = b</c>: the answer is the unknown factor, <c>b / a</c> (specs/010).</summary>
    public const string UnknownFactor = "unknown-factor";

    /// <summary><c>ax + c = b</c>: the answer is <c>(b − c) / a</c>, the one form with a third number (specs/011).</summary>
    public const string TwoStep = "two-step";

    /// <summary>
    /// <c>ax + c = dx + b</c>: the answer is <c>(b − c) / (a − d)</c>, the one form with a fourth number, the boxes
    /// <c>d</c> on the right (specs/012).
    /// </summary>
    public const string BothSides = "both-sides";

    /// <summary><c>a + ? = b</c>: the answer is the missing part, <c>b − a</c>; for a number bond to ten, b is 10 (specs/014).</summary>
    public const string MissingPart = "missing-part";

    /// <summary><c>a + b = ?</c> where either number may be negative (specs/015); practice of positive sums keeps <see cref="Addition"/>.</summary>
    public const string IntegerSum = "integer-sum";

    /// <summary><c>a − b = ?</c> where either number may be negative (specs/015).</summary>
    public const string IntegerDifference = "integer-difference";

    /// <summary>
    /// The third number of a fixed prompt: <c>c</c> for a two-step or a both-sides equation, and none for another form,
    /// whatever the prompt carries, so a stray <c>c</c> never turns a question into one the help cannot explain (PR 65
    /// review).
    /// </summary>
    public static int? ThirdNumber(string form, IReadOnlyDictionary<string, int> prompt) =>
        (form == TwoStep || form == BothSides) && prompt.TryGetValue("c", out var c) ? c : null;

    /// <summary>The fourth number of a fixed prompt: <c>d</c> for a both-sides equation only, as for <see cref="ThirdNumber"/> (specs/012 FR-001).</summary>
    public static int? FourthNumber(string form, IReadOnlyDictionary<string, int> prompt) =>
        form == BothSides && prompt.TryGetValue("d", out var d) ? d : null;
}

/// <summary>A registered, versioned answer validator. The implementation must match its registry entry.</summary>
public interface IAnswerValidator
{
    NamedVersion Identity { get; }

    /// <summary>The question form this validator judges; the learner app draws the prompt by it.</summary>
    string Form { get; }

    /// <summary>The answer this validator accepts for the instance; served only to the check summary (specs/006 research R5).</summary>
    int ExpectedAnswer(Instance instance);

    ValidationResult Validate(Instance instance, ResponseArtifact artifact);
}

/// <summary>Validators by <c>name@version</c>; definitions pin the one they use.</summary>
public sealed class ValidatorRegistry
{
    private readonly Dictionary<string, IAnswerValidator> _validators = new(StringComparer.Ordinal);

    public static ValidatorRegistry Default()
    {
        var registry = new ValidatorRegistry();
        registry.Register(new IntegerAnswerValidator());
        registry.Register(new EquationAnswerValidator());
        registry.Register(new FactorAnswerValidator());
        registry.Register(new TwoStepAnswerValidator());
        registry.Register(new BothSidesAnswerValidator());
        registry.Register(new MissingPartAnswerValidator());
        registry.Register(IntegerPairAnswerValidator.Sum());
        registry.Register(IntegerPairAnswerValidator.Difference());
        return registry;
    }

    public void Register(IAnswerValidator validator)
    {
        _validators[validator.Identity.Key] = validator;
    }

    public bool TryGet(NamedVersion identity, out IAnswerValidator validator) => _validators.TryGetValue(identity.Key, out validator!);

    /// <summary>The validator a definition pins; throws when content names one that is not implemented.</summary>
    public IAnswerValidator Get(NamedVersion identity) =>
        TryGet(identity, out var validator) ? validator : throw new UnknownValidatorException(identity.Key);

    public IReadOnlyCollection<string> Keys => _validators.Keys;
}

public sealed class UnknownValidatorException(string key) : Exception($"Validator {key} is registered in content but not implemented.")
{
    public string Key { get; } = key;
}
