namespace MathKX.Profiles.Record;

// The two resume documents (specs/007 research R11, FR-024). They are screen state: what is open and typed. Anything else
// the app sends, an outcome or a validation result among it, has no field here, so it is dropped. A result on screen is
// named by its submission ID, and the record returns the service's stored response to it.

/// <summary>Practice's resume state: one document per profile.</summary>
public sealed record PracticeState(
    string? SkillId,
    PracticeLadder? Ladder,
    string? CurrentDeliveryId,
    string? Draft,
    bool HelpOpen,
    int HelpStep,
    bool ExplanationOpen,
    int ExplanationStep,
    string? ShownSubmissionId,
    ResumableQuestion? Resumable,
    PracticeSessionState? Session);

/// <summary>Where the learner is on the skill's ladder, and a change they asked for. The entries are content.</summary>
public sealed record PracticeLadder(LadderPosition? Current, LadderChange? Pending);

public sealed record LadderPosition(string? Definition, int Version);

public sealed record LadderChange(string? Definition, int Version, string? Request);

/// <summary>An unanswered question the learner left, to come back to.</summary>
public sealed record ResumableQuestion(
    string? DeliveryId,
    string? Draft,
    bool HelpOpen,
    int HelpStep,
    bool ExplanationOpen,
    int ExplanationStep);

/// <summary>The current session's deliveries, and the last finished one.</summary>
public sealed record PracticeSessionState(IReadOnlyList<string?>? Current, FinishedSession? Last);

public sealed record FinishedSession(DateTimeOffset FinishedAt, IReadOnlyList<FinishedQuestion?>? Questions);

/// <summary>
/// One question of a finished session. Its outcome is derived from the first <paramref name="Events"/> events of its
/// delivery, so answering it later does not change the summary already shown (spec 005 contracts/session.md). The service
/// counts them when the session is first saved: the app may not know of events another device recorded. What the app
/// sends is ignored.
/// </summary>
public sealed record FinishedQuestion(string? Id, string? Repeat, int Events);

/// <summary>A check run's resume state. It belongs to the question at <paramref name="Position"/> and no other.</summary>
public sealed record CheckResumeState(
    int Position,
    string? Draft,
    bool HelpOpen,
    int HelpStep,
    bool ExplanationOpen,
    int ExplanationStep,
    string? ShownSubmissionId);

public abstract record SaveOutcome
{
    /// <summary>Kept, with this number now.</summary>
    public sealed record Saved(long Seq) : SaveOutcome;

    /// <summary>Not kept: the stored number is another one, so something newer was saved (FR-024).</summary>
    public sealed record Stale(long Seq) : SaveOutcome;

    public sealed record Refused(string Code) : SaveOutcome;

    public sealed record ProfileGone : SaveOutcome;
}
