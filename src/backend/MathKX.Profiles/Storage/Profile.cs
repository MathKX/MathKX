using Microsoft.AspNetCore.Identity;

namespace MathKX.Profiles.Storage;

/// <summary>
/// A learner profile (specs/007 data-model.md, <c>profiles</c>): Identity's user, with the learner ID as its user
/// name and no email (ADR 0012). Identity's own email columns stay empty; a recovery address is
/// <see cref="VerifiedEmail"/>, the only place an email exists.
/// </summary>
public sealed class Profile : IdentityUser<Guid>
{
    /// <summary>A verified recovery address. Not unique (ADR 0012).</summary>
    public string? VerifiedEmail { get; set; }

    /// <summary>An address awaiting its code (DL-022).</summary>
    public string? PendingEmail { get; set; }

    /// <summary>When <see cref="PendingEmail"/> was set; it is discarded 7 days later (FR-019).</summary>
    public DateTimeOffset? PendingEmailSince { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    /// <summary>Starts the 3-year inactivity clock (FR-032).</summary>
    public DateTimeOffset LastSignInAt { get; set; }

    /// <summary>Set while the profile is in its 7-day deletion grace (FR-031).</summary>
    public DateTimeOffset? DeletionRequestedAt { get; set; }

    /// <summary>The inactivity notice is sent once per inactive period (R9).</summary>
    public DateTimeOffset? InactivityNoticeSentAt { get; set; }
}
