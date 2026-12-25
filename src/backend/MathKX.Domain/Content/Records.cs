using System.Text.Json;

namespace MathKX.Domain.Content;

// Record types mirroring the 0.1-pilot content schemas (schemas/*.schema.json). No I/O here;
// MathKX.Content loads them. Property names follow the JSON (camelCase) under web defaults.

public sealed record Bounds(int Min, int Max);

public sealed record NamedVersion(string Name, int Version)
{
    public string Key => $"{Name}@{Version}";
}

public sealed record GeneratorSpec(string Name, int Version, IReadOnlyDictionary<string, Bounds> Parameters, IReadOnlyList<string>? Constraints)
{
    public string Key => $"{Name}@{Version}";
}

public sealed record InstanceSpec(IReadOnlyDictionary<string, int> Prompt, IReadOnlyDictionary<string, JsonElement> Validation);

public sealed record RepresentationRoles(IReadOnlyList<string> Help, IReadOnlyList<string> Explanation);

public sealed record ExerciseDefinition(
    string Id,
    int Version,
    string Skill,
    string Source,
    NamedVersion Validator,
    GeneratorSpec? Generator,
    InstanceSpec? Instance,
    RepresentationRoles Representations,
    IReadOnlyList<string> MisconceptionCodes)
{
    public string Key => $"{Id}@{Version}";

    public bool IsFixed => string.Equals(Source, "fixed", StringComparison.Ordinal);
}

public sealed record ParameterDomain(string Quantity, int Min, int Max);

public sealed record GeneratorEntry(
    string Name,
    int Version,
    string? Relation,
    IReadOnlyList<string>? Constraints,
    IReadOnlyDictionary<string, ParameterDomain> Parameters,
    IReadOnlyList<string> Produces)
{
    public string Key => $"{Name}@{Version}";
}

public sealed record ArtifactSpec(string Type, int? Min, int? Max);

/// <summary>A registered validator; <see cref="Form"/> is the question form it judges (specs/009).</summary>
public sealed record ValidatorEntry(string Name, int Version, string Form, ArtifactSpec Artifact, IReadOnlyList<string> Emits)
{
    public string Key => $"{Name}@{Version}";
}

/// <summary>A registered representation; <see cref="Forms"/> are the question forms whose steps it draws (PR 65 review).</summary>
public sealed record RepresentationEntry(
    string Name,
    IReadOnlyList<string> Role,
    IReadOnlyList<string> Forms,
    IReadOnlyList<string> Reads,
    IReadOnlyDictionary<string, Bounds> Supports);

public sealed record AttributeSpec(string Type, int? Min, int? Max, bool? Required);

/// <summary>A registered visual component; <see cref="Form"/> is the question form its <c>a</c> and <c>b</c> make, addition when absent (specs/015).</summary>
public sealed record VisualComponentEntry(string Type, IReadOnlyDictionary<string, AttributeSpec> Attributes, string? Representation, string? Form = null);

public sealed record MisconceptionCodeEntry(string Code, string Validator);

public sealed record Localized(string Nb, string En)
{
    public string For(string language) => language == "nb" ? Nb : En;
}

public sealed record LadderEntry(string Definition, int Version, Localized Description)
{
    public string Key => $"{Definition}@{Version}";
}

/// <summary>A skill: its stable ID, its learner-facing name per language (specs/004; never an identity), its prerequisites, and its optional ladder.</summary>
/// <summary>An area of the lesson list (specs/105), with its lessons in the order shown. It is for finding a lesson, never evidence or a prerequisite.</summary>
public sealed record LessonArea(string Id, Localized Name, IReadOnlyList<string> Lessons);

public sealed record Skill(string Id, Localized Name, IReadOnlyList<string> Prerequisites, IReadOnlyList<LadderEntry>? Ladder);

public sealed record PracticeRef(string Definition, int Version)
{
    public string Key => $"{Definition}@{Version}";
}

public sealed record Translations(string Nb, string En);

public sealed record LessonMetadata(
    string Id,
    int Version,
    string Status,
    IReadOnlyList<string> Skills,
    IReadOnlyList<string>? Prerequisites,
    IReadOnlyList<string>? RelatedSkills,
    IReadOnlyList<string>? RelatedLessons,
    IReadOnlyList<PracticeRef> Practice,
    IReadOnlyList<string>? Visuals,
    Translations Translations);

public sealed record LessonFrontMatter(string Title, string Objective);

/// <summary>
/// One translation of a lesson as authored: its file, full Markdown (front matter included), front matter, and the
/// facts the disclosure rule reads (specs/003), all from the same snapshot so the notice and the shown lesson agree.
/// </summary>
public sealed record LessonTranslation(string Language, string File, string Markdown, LessonFrontMatter FrontMatter, MathKX.Domain.Lessons.LessonFacts Facts);

/// <summary>One question of a self-check: a pilot definition and, for a generated one, the seed of the question (specs/006). Never operands.</summary>
public sealed record CheckQuestion(string Definition, int Version, string? Seed)
{
    public string Key => $"{Definition}@{Version}";
}

/// <summary>A self-check as authored in content/checks/ (specs/006): one skill, its title and scope per language, and its questions in order.</summary>
public sealed record SelfCheck(string Id, int Version, string Skill, Localized Title, Localized Scope, IReadOnlyList<CheckQuestion> Questions)
{
    public string Key => $"{Id}@{Version}";
}
