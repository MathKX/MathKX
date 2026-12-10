namespace MathKX.Profiles.Storage;

/// <summary>
/// A setup whose password was accepted and that is not yet confirmed (specs/007 data-model.md, <c>pending_setups</c>).
/// It reserves its learner ID, cannot be signed in to, and cannot be confirmed after 24 hours (FR-003).
/// </summary>
public sealed class PendingSetupRow
{
    public Guid Id { get; set; }

    /// <summary>SHA-256 of the setup token the page holds; unique.</summary>
    public required byte[] TokenHash { get; set; }

    /// <summary>The reserved learner ID's normalized form; unique, and never a profile's (research R13).</summary>
    public required string NormalizedUserName { get; set; }

    /// <summary>As <c>profiles.password_hash</c> (research R2).</summary>
    public required string PasswordHash { get; set; }

    /// <summary>The recovery code set's salt (research R3).</summary>
    public required byte[] RecoverySalt { get; set; }

    /// <summary>The ten codes' digests; the index is the slot.</summary>
    public required byte[][] RecoveryDigests { get; set; }

    public DateTimeOffset CreatedAt { get; set; }
}
