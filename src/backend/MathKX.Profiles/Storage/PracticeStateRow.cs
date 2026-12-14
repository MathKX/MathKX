namespace MathKX.Profiles.Storage;

/// <summary>The practice screen and session (specs/007 data-model.md, <c>practice_states</c>; R11). It holds no result.</summary>
public sealed class PracticeStateRow
{
    public Guid ProfileId { get; set; }

    /// <summary>JSON.</summary>
    public required string State { get; set; }

    /// <summary>A save is kept only if its base number equals this; it then becomes this plus one (FR-024).</summary>
    public long Seq { get; set; }
}
