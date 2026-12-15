using System.Linq.Expressions;
using MathKX.Profiles.Setup;
using MathKX.Profiles.Storage;

namespace MathKX.Profiles.Rules;

/// <summary>
/// How long each thing is kept (specs/007 FR-031, FR-032; research R9). Each rule is an expression, so the hourly sweep
/// deletes in the database by the same rule the tests check without one. What is due here already fails when it is read,
/// so nothing depends on when the sweep runs. No I/O.
/// </summary>
public static class RetentionRules
{
    /// <summary>A profile whose deletion was asked for can be signed in to, which cancels it, for this long.</summary>
    public static readonly TimeSpan DeletionGrace = TimeSpan.FromDays(7);

    /// <summary>A profile with no sign-in for this many years is deleted (DL-042).</summary>
    public const int InactiveYears = 3;

    /// <summary>The notice is sent this long before an inactive profile is deleted, and never later than this before it.</summary>
    public static readonly TimeSpan InactivityNotice = TimeSpan.FromDays(30);

    /// <summary>
    /// An expired email code keeps its row this long, so a learner who types it late is told that it has expired, whether or
    /// not the sweep has run.
    /// </summary>
    public static readonly TimeSpan ExpiredCodeKept = TimeSpan.FromDays(1);

    /// <summary>
    /// A profile a learner can still reach: active, or in its deletion grace. In the grace it answers a sign-in, which
    /// cancels the deletion, and a password reset, for the learner whose password someone else changed.
    /// </summary>
    public static Expression<Func<Profile, bool>> Reachable(DateTimeOffset now)
    {
        var asked = now - DeletionGrace;
        return p => p.DeletionRequestedAt == null || p.DeletionRequestedAt > asked;
    }

    /// <summary>Past its deletion grace: gone to the learner, whenever the sweep deletes it.</summary>
    public static bool IsGone(Profile profile, DateTimeOffset now) => now >= profile.DeletionRequestedAt + DeletionGrace;

    public static Expression<Func<Profile, bool>> DeletionDue(DateTimeOffset now)
    {
        var asked = now - DeletionGrace;
        return p => p.DeletionRequestedAt <= asked;
    }

    /// <summary>
    /// No sign-in for 3 years. With a verified address, the notice must also have been sent 30 days ago. When no notice
    /// could be sent in 60 days of hourly tries, the profile is deleted all the same, so that a dead address does not keep
    /// it for ever.
    /// </summary>
    public static Expression<Func<Profile, bool>> InactiveDue(DateTimeOffset now)
    {
        var signedIn = now.AddYears(-InactiveYears);
        var noticed = now - InactivityNotice;
        var unsendable = signedIn - InactivityNotice;
        return p => p.LastSignInAt <= signedIn
            && (p.VerifiedEmail == null
                || p.InactivityNoticeSentAt <= noticed
                || (p.InactivityNoticeSentAt == null && p.LastSignInAt <= unsendable));
    }

    /// <summary>
    /// The notice, once in an inactive period: a sign-in clears <see cref="Profile.InactivityNoticeSentAt"/>. A profile that
    /// is being deleted gets none.
    /// </summary>
    public static Expression<Func<Profile, bool>> NoticeDue(DateTimeOffset now)
    {
        var signedIn = (now + InactivityNotice).AddYears(-InactiveYears);
        return p => p.LastSignInAt <= signedIn && p.VerifiedEmail != null && p.InactivityNoticeSentAt == null && p.DeletionRequestedAt == null;
    }

    /// <summary>When an inactive profile is deleted if its notice is sent at <paramref name="now"/>.</summary>
    public static DateTimeOffset InactiveDeletion(DateTimeOffset lastSignIn, DateTimeOffset now)
    {
        var inactive = lastSignIn.AddYears(InactiveYears);
        var noticed = now + InactivityNotice;
        return inactive > noticed ? inactive : noticed;
    }

    public static Expression<Func<PendingSetupRow, bool>> SetupDue(DateTimeOffset now)
    {
        var made = now - SetupService.PendingLifetime;
        return s => s.CreatedAt < made;
    }

    /// <summary>A pending address, discarded; the verified one stays (FR-019).</summary>
    public static Expression<Func<Profile, bool>> PendingEmailDue(DateTimeOffset now)
    {
        var set = now - EmailAddress.PendingLifetime;
        return p => p.PendingEmailSince <= set;
    }

    /// <summary>The sessions <see cref="SessionLifetime.IsAlive"/> says have ended.</summary>
    public static Expression<Func<SessionRow, bool>> SessionDue(DateTimeOffset now)
    {
        var idle = now - SessionLifetime.IdleLimit;
        var keptIdle = now - SessionLifetime.KeptIdleLimit;
        var keptCap = now - SessionLifetime.KeptCap;
        return s => s.Kept ? s.LastUsedAt < keptIdle || s.CreatedAt < keptCap : s.LastUsedAt < idle;
    }

    public static Expression<Func<EmailCodeRow, bool>> EmailCodeDue(DateTimeOffset now)
    {
        var expired = now - ExpiredCodeKept;
        return c => c.ExpiresAt <= expired;
    }
}
