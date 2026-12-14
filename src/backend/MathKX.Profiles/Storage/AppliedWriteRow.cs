namespace MathKX.Profiles.Storage;

/// <summary>
/// A logical write that has been applied (specs/007 data-model.md, <c>applied_writes</c>; FR-022). It is inserted in the
/// transaction that applies the write, so a retry with the same ID finds it and changes nothing.
/// </summary>
public sealed class AppliedWriteRow
{
    public Guid ProfileId { get; set; }

    /// <summary>The app's write ID; a submission's is its submission ID.</summary>
    public required string WriteId { get; set; }

    /// <summary>For diagnosis only.</summary>
    public required string Kind { get; set; }

    public DateTimeOffset AppliedAt { get; set; }

    /// <summary>For an import, its answer, returned again to a retry (R12). JSON.</summary>
    public string? Result { get; set; }
}
