namespace MathKX.Profiles.Storage;

/// <summary>
/// One question as it was delivered (specs/007 data-model.md, <c>deliveries</c>). The identity is the replay identity
/// (FR-026, ADR 0004). The operands and versions are the ones the service resolved from it, never the ones sent.
/// </summary>
public sealed class DeliveryRow
{
    public Guid ProfileId { get; set; }

    /// <summary>The app's delivery ID: opaque, and unique per profile.</summary>
    public required string Id { get; set; }

    /// <summary>The order rows were stored in; it orders deliveries with the same start time.</summary>
    public long Ordinal { get; set; }

    /// <summary><c>practice</c> or <c>check</c>.</summary>
    public required string Purpose { get; set; }

    /// <summary><c>own</c> or <c>guest-import</c> (FR-029).</summary>
    public required string Provenance { get; set; }

    /// <summary>Set when <see cref="Purpose"/> is <c>check</c>.</summary>
    public string? CheckRunId { get; set; }

    /// <summary>1-based position in the check run; set with <see cref="CheckRunId"/>.</summary>
    public int? Position { get; set; }

    public required string DefinitionId { get; set; }

    public int DefinitionVersion { get; set; }

    /// <summary>Null for a fixed task.</summary>
    public string? Seed { get; set; }

    public int? GeneratorVersion { get; set; }

    public required string ValidatorName { get; set; }

    public int ValidatorVersion { get; set; }

    public required string Form { get; set; }

    public int A { get; set; }

    public int B { get; set; }

    public int? C { get; set; }

    public int? D { get; set; }

    public DateTimeOffset StartedAt { get; set; }

    public string? OriginLessonId { get; set; }

    public string? RepeatOf { get; set; }

    public string? RepeatReason { get; set; }

    /// <summary>
    /// The events in order, as a JSON array in the guest record's <c>Event</c> shape, plus <c>writeId</c> on each, and
    /// the full validation response on a submission or input guidance.
    /// </summary>
    public required string Events { get; set; }
}
