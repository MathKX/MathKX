namespace MathKX.Profiles.Storage;

/// <summary>
/// One run of a self-check (specs/007 data-model.md, <c>check_runs</c>; spec 006). Its questions are the run's
/// deliveries. A profile has at most one unfinished run per skill.
/// </summary>
public sealed class CheckRunRow
{
    public Guid ProfileId { get; set; }

    /// <summary>The app's run ID.</summary>
    public required string Id { get; set; }

    /// <summary>The order rows were stored in; it orders runs with the same start time.</summary>
    public long Ordinal { get; set; }

    public required string Provenance { get; set; }

    public required string CheckId { get; set; }

    public int CheckVersion { get; set; }

    public required string SkillId { get; set; }

    /// <summary>A copy of the check's identities at the start, as a JSON array.</summary>
    public required string Questions { get; set; }

    /// <summary>1-based: the question on screen.</summary>
    public int Position { get; set; }

    /// <summary>1-based position of the one-way switch to supported practice.</summary>
    public int? SwitchAt { get; set; }

    public DateTimeOffset StartedAt { get; set; }

    public DateTimeOffset? FinishedAt { get; set; }

    /// <summary>Set when a new run of the same skill was started while this one was unfinished.</summary>
    public DateTimeOffset? EndedAt { get; set; }

    /// <summary>The current question's screen state, as JSON (R11).</summary>
    public string? Resume { get; set; }

    /// <summary>A save of <see cref="Resume"/> is kept only if its base number equals this (FR-024).</summary>
    public long ResumeSeq { get; set; }

    public bool IsOver => FinishedAt is not null || EndedAt is not null;

    /// <summary>Whether the question on screen is supported practice rather than answered independently (spec 006 FR-008).</summary>
    public bool IsSupported => Position >= SwitchAt;
}
