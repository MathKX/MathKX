using System.Text.RegularExpressions;

namespace MathKX.Domain.Lessons;

/// <summary>A mathematics expression as authored in a lesson translation, with its comparison form.</summary>
public sealed record LessonExpression(string Source)
{
    /// <summary>The prototype's normalization: whitespace removed, the minus and en-dash read as a hyphen.</summary>
    public string Normalized { get; } = LessonFacts.Normalize(Source);
}

/// <summary>A <c>:::visual</c> directive: its registered type and its attributes read as integers.</summary>
public sealed record LessonVisual(string Type, IReadOnlyDictionary<string, int> Attributes);

/// <summary>
/// What the disclosure rule needs from one lesson translation (specs/003 contracts/disclosure.md): every
/// mathematics expression in document order and every visual, never anything inside code.
/// </summary>
public sealed partial record LessonFacts(IReadOnlyList<LessonExpression> Expressions, IReadOnlyList<LessonVisual> Visuals)
{
    public static LessonFacts Empty { get; } = new([], []);

    /// <summary>
    /// Whitespace removed, every dash a hyphen, and a fraction of two numbers written with a slash (specs/016). Both
    /// division signs are ÷, since Norwegian writes 12 : 4, and every multiplication sign is · (specs/017 FR-009).
    /// </summary>
    public static string Normalize(string source) =>
        NumberFraction().Replace(
            string.Concat(source.Where(c => !char.IsWhiteSpace(c))).Replace('−', '-').Replace('–', '-')
                .Replace(':', '÷').Replace("\\cdot", "·", StringComparison.Ordinal).Replace('×', '·').Replace('*', '·'),
            "$1/$2");

    [GeneratedRegex(@"\\frac\{([0-9]+)\}\{([0-9]+)\}", RegexOptions.CultureInvariant)]
    private static partial Regex NumberFraction();
}
