using System.Text.Json;

namespace MathKX.Profiles.Record;

/// <summary>
/// A browser's guest record as sent for an import (specs/007 FR-029, research R12; the app's <c>PersistedState</c>). It
/// is untrusted: it names questions and holds what was typed, and nothing it says about a result is read. Each item is
/// kept as sent and read on its own, so one that is malformed is left out and the rest is not.
/// </summary>
public sealed class GuestRecord
{
    public const int MaxDeliveries = 5_000;

    public const int MaxLessonViews = 5_000;

    public const int MaxRuns = 500;

    private GuestRecord(
        IReadOnlyList<JsonElement> deliveries,
        IReadOnlyList<JsonElement> lessonViews,
        IReadOnlyList<JsonElement> checkRuns,
        GuestPractice? practice)
    {
        Deliveries = deliveries;
        LessonViews = lessonViews;
        CheckRuns = checkRuns;
        Practice = practice;
    }

    internal IReadOnlyList<JsonElement> Deliveries { get; }

    internal IReadOnlyList<JsonElement> LessonViews { get; }

    internal IReadOnlyList<JsonElement> CheckRuns { get; }

    /// <summary>The practice screen and session, or <c>null</c> when they cannot be read.</summary>
    internal GuestPractice? Practice { get; }

    /// <summary>The record, or why it is refused: <see cref="RecordRefusals.Invalid"/> or <see cref="RecordRefusals.TooLarge"/>.</summary>
    public static (GuestRecord? Record, string? Refusal) Read(JsonElement sent)
    {
        if (sent.ValueKind != JsonValueKind.Object
            || !sent.TryGetProperty("deliveries", out var questionsSent)
            || questionsSent.ValueKind != JsonValueKind.Array // every guest record has them, so without them this is something else
            || List(sent, "deliveries") is not { } deliveries
            || List(sent, "lessonViews") is not { } views
            || List(sent, "checkRuns") is not { } runs)
        {
            return (null, RecordRefusals.Invalid);
        }

        var questions = deliveries.Count + runs.Where(r => r.ValueKind == JsonValueKind.Object).Sum(r => List(r, "deliveries")?.Count ?? 0);
        return questions > MaxDeliveries || views.Count > MaxLessonViews || runs.Count > MaxRuns
            ? (null, RecordRefusals.TooLarge)
            : (new GuestRecord(deliveries, views, runs, As<GuestPractice>(sent)), null);
    }

    /// <summary>One item, or <c>null</c> when it or a field of it has the wrong type.</summary>
    internal static T? As<T>(JsonElement sent)
        where T : class
    {
        try
        {
            return sent.Deserialize<T>(JsonSerializerOptions.Web);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    /// <summary>A list, empty when it is missing: a record from before spec 004 or 006 has no views or runs.</summary>
    private static List<JsonElement>? List(JsonElement record, string name)
    {
        if (!record.TryGetProperty(name, out var list) || list.ValueKind == JsonValueKind.Null)
        {
            return [];
        }

        return list.ValueKind == JsonValueKind.Array ? [.. list.EnumerateArray()] : null;
    }
}

internal sealed record GuestDelivery(
    string? Id,
    GuestQuestion? Instance,
    string? StartedAt,
    IReadOnlyList<JsonElement>? Events,
    string? OriginLessonId,
    string? RepeatOf,
    string? RepeatReason);

/// <summary>The identity, and the numbers the learner saw. The numbers are only compared, never stored.</summary>
internal sealed record GuestQuestion(string? DefinitionId, int Version, string? Seed, int? A, int? B, int? C, int? D, string? Form);

internal sealed record GuestEvent(
    string? Type,
    string? SubmissionId,
    string? OriginalText,
    string? Kind,
    int? Step,
    string? Request,
    string? Outcome);

internal sealed record GuestLessonView(string? LessonId, string? Language, string? At);

internal sealed record GuestRun(
    string? Id,
    string? CheckId,
    int CheckVersion,
    string? SkillId,
    IReadOnlyList<GuestRunQuestion?>? Questions,
    IReadOnlyList<GuestDelivery?>? Deliveries,
    int Position,
    int? SwitchAt,
    string? StartedAt,
    string? FinishedAt,
    string? EndedAt,
    GuestScreen? Resume);

internal sealed record GuestRunQuestion(string? DefinitionId, int Version, string? Seed);

/// <summary>A result on screen. Only its submission ID is read: the service shows its own result.</summary>
internal sealed record GuestResult(string? SubmissionId);

internal sealed record GuestScreen(
    string? DeliveryId,
    string? Draft,
    bool HelpOpen = false,
    int HelpStep = -1,
    bool ExplanationOpen = false,
    int ExplanationStep = -1,
    GuestResult? Result = null);

internal sealed record GuestPractice(
    string? SkillId,
    PracticeLadder? Ladder,
    string? CurrentDeliveryId,
    string? Draft,
    GuestResult? Result,
    GuestScreen? Resumable,
    GuestSession? Session,
    bool HelpOpen = false,
    int HelpStep = -1,
    bool ExplanationOpen = false,
    int ExplanationStep = -1);

internal sealed record GuestSession(IReadOnlyList<string?>? Current, GuestFinish? Last);

internal sealed record GuestFinish(string? FinishedAt, IReadOnlyList<GuestFinishedQuestion?>? Questions);

internal sealed record GuestFinishedQuestion(string? Id, string? Repeat);
