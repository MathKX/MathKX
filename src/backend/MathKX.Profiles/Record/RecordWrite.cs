using System.Text.Json.Nodes;
using MathKX.Domain.Content;

namespace MathKX.Profiles.Record;

/// <summary>
/// One logical change to a profile's record, as the app sends it (specs/007 contracts/api.md, "Write"). Its ID is made
/// once, when the learner acts, and is the same on every retry (FR-022).
/// </summary>
public abstract record RecordWrite(string WriteId, string Kind);

/// <summary>A question was delivered. Only its identity counts; the service resolves the operands itself.</summary>
public sealed record DeliveryWrite(
    string WriteId,
    string Id,
    string Purpose,
    string DefinitionId,
    int Version,
    string? Seed,
    DateTimeOffset StartedAt,
    string? OriginLessonId = null,
    string? RepeatOf = null,
    string? RepeatReason = null,
    string? CheckRunId = null,
    int? Position = null) : RecordWrite(WriteId, "delivery");

/// <summary>
/// Something that happened on a delivery, other than an answer: support, a challenge request, skipped, or ended. Answers
/// go through <see cref="RecordWriter.SubmitAsync"/> only, so a result is never accepted from the app (FR-023).
/// </summary>
public sealed record EventWrite(
    string WriteId,
    string DeliveryId,
    string Type,
    string? SupportKind = null,
    int? Step = null,
    string? Request = null,
    string? Outcome = null) : RecordWrite(WriteId, "event");

public sealed record LessonViewWrite(string WriteId, string LessonId, string Language, DateTimeOffset At)
    : RecordWrite(WriteId, "lesson-view");

/// <summary>A self-check was started. An unfinished run of the same skill ends with it (spec 006 FR-003).</summary>
public sealed record CheckRunWrite(
    string WriteId,
    string Id,
    string CheckId,
    int CheckVersion,
    string SkillId,
    IReadOnlyList<CheckQuestion> Questions,
    DateTimeOffset StartedAt) : RecordWrite(WriteId, "check-run");

public sealed record CheckRunChangeWrite(
    string WriteId,
    string RunId,
    int? Position = null,
    int? SwitchAt = null,
    DateTimeOffset? FinishedAt = null,
    DateTimeOffset? EndedAt = null) : RecordWrite(WriteId, "check-run-change");

/// <summary>Why a write, a submission, or a save was refused.</summary>
public static class RecordRefusals
{
    /// <summary>A field is missing, out of range, or does not fit the record as it is.</summary>
    public const string Invalid = "invalid-write";

    /// <summary>The delivery, run, or submission ID is already used for something else.</summary>
    public const string IdUsed = "id-used";

    /// <summary>The identity does not resolve to a question, or no longer to the one that was delivered.</summary>
    public const string Unresolvable = "unresolvable";

    public const string UnknownDelivery = "unknown-delivery";

    public const string UnknownRun = "unknown-run";

    public const string UnknownCheck = "unknown-check";

    public const string UnknownLesson = "unknown-lesson";

    /// <summary>The question has no such help or explanation step.</summary>
    public const string UnknownStep = "unknown-step";

    /// <summary>The check run is finished or ended, so it does not change any more.</summary>
    public const string RunOver = "run-over";

    /// <summary>The check run has moved on from that question, perhaps in another tab.</summary>
    public const string NotCurrent = "not-current";

    /// <summary>The resume document has a value the app never makes, or counts more events than a delivery has.</summary>
    public const string InvalidState = "invalid-state";

    /// <summary>A guest record beyond an import's caps (R12).</summary>
    public const string TooLarge = "import-too-large";
}

public abstract record WriteOutcome
{
    public sealed record Applied(IReadOnlyList<string> WriteIds) : WriteOutcome;

    /// <summary>Nothing in the batch was applied.</summary>
    public sealed record Refused(string Code, string WriteId) : WriteOutcome;

    /// <summary>The profile was deleted while the request was on its way.</summary>
    public sealed record ProfileGone : WriteOutcome;
}

public abstract record SubmissionOutcome
{
    /// <summary>The validation response, as stored.</summary>
    public sealed record Recorded(JsonObject Response) : SubmissionOutcome;

    public sealed record Refused(string Code) : SubmissionOutcome;

    public sealed record ProfileGone : SubmissionOutcome;
}
