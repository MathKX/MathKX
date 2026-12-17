using System.Globalization;
using MathKX.Domain.Content;
using MathKX.Domain.Random;
using MathKX.Domain.Validators;

namespace MathKX.Domain.Instances;

/// <summary>(definition ID, definition version, seed). Fixed tasks have no seed.</summary>
public sealed record InstanceIdentity(string DefinitionId, int Version, Seed? Seed)
{
    public string DefinitionKey => $"{DefinitionId}@{Version}";
}

/// <summary>
/// A resolved question: presentation data only. There is deliberately no Sum member. <see cref="Form"/> says how A
/// and B are asked (specs/009 FR-003): <c>A + B = ?</c> for addition, <c>x + A = B</c> for an unknown addend,
/// <c>Ax = B</c> for an unknown factor (specs/010), <c>Ax + C = B</c> for a two-step equation (specs/011), and
/// <c>Ax + C = Dx + B</c> for an equation with x on both sides (specs/012), and <c>A + ? = B</c> for the missing part
/// of a number bond (specs/014), and <c>A + B</c> or <c>A − B</c> with numbers that may be negative (specs/015). Only the two-step and both-sides forms have a third number
/// <see cref="C"/>, and only the last a fourth <see cref="D"/>, the boxes on the right.
/// </summary>
public sealed record Instance(
    InstanceIdentity Identity,
    string Skill,
    int A,
    int B,
    RepresentationRoles Representations,
    NamedVersion? Generator,
    NamedVersion Validator,
    string Form = QuestionForms.Addition,
    int? C = null,
    int? D = null)
{
    public string Prompt => Form switch
    {
        QuestionForms.UnknownAddend => string.Create(CultureInfo.InvariantCulture, $"x + {A} = {B}"),
        QuestionForms.UnknownFactor => string.Create(CultureInfo.InvariantCulture, $"{A}x = {B}"),
        QuestionForms.TwoStep => string.Create(CultureInfo.InvariantCulture, $"{A}x + {C} = {B}"),
        // One box on the right is written x, not 1x (specs/012 edge cases).
        QuestionForms.BothSides => string.Create(CultureInfo.InvariantCulture, $"{A}x + {C} = {(D == 1 ? "" : D)}x + {B}"),
        QuestionForms.MissingPart => string.Create(CultureInfo.InvariantCulture, $"{A} + ? = {B}"),
        QuestionForms.IntegerSum => $"{Signed(A)} + {Bracketed(B)}",
        QuestionForms.IntegerDifference => $"{Signed(A)} − {Bracketed(B)}",
        _ => string.Create(CultureInfo.InvariantCulture, $"{A} + {B}"),
    };

    /// <summary>A number with a minus sign (U+2212) rather than a hyphen, as mathematics writes it.</summary>
    public static string Signed(int n) => n.ToString(CultureInfo.InvariantCulture).Replace('-', '−');

    /// <summary>A number after an operator: a negative one is in brackets, as in 4 − (−2).</summary>
    public static string Bracketed(int n) => n < 0 ? $"({Signed(n)})" : Signed(n);
}

public sealed class UnknownDefinitionException(string key) : Exception($"Definition {key} is not defined.")
{
    public string Key { get; } = key;
}

public sealed class MissingSeedException(string key) : Exception($"Definition {key} is generated and needs a seed.")
{
    public string Key { get; } = key;
}

public sealed class UnknownGeneratorException(string key) : Exception($"Generator {key} is registered in content but not implemented.")
{
    public string Key { get; } = key;
}
