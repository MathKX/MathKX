using MathKX.Profiles.Storage;

namespace MathKX.Profiles.Rules;

/// <summary>
/// When a session ends (specs/007 FR-009, research R4). A session that is not kept ends after 30 minutes without use.
/// A kept one ends 30 days after its last use, and never more than 90 days after sign-in. No I/O.
/// </summary>
public static class SessionLifetime
{
    public static readonly TimeSpan IdleLimit = TimeSpan.FromMinutes(30);

    public static readonly TimeSpan KeptIdleLimit = TimeSpan.FromDays(30);

    public static readonly TimeSpan KeptCap = TimeSpan.FromDays(90);

    /// <summary><c>last_used_at</c> is written at most this often.</summary>
    public static readonly TimeSpan TouchInterval = TimeSpan.FromMinutes(1);

    public static bool IsAlive(SessionRow session, DateTimeOffset now) => session.Kept
        ? now <= session.LastUsedAt + KeptIdleLimit && now <= session.CreatedAt + KeptCap
        : now <= session.LastUsedAt + IdleLimit;

    /// <summary>
    /// The cookie's <c>Max-Age</c>: up to the 90-day cap for a kept session, whose idle limit the server enforces.
    /// <c>null</c> for a session that is not kept, so its cookie lasts only as long as the browser session.
    /// </summary>
    public static TimeSpan? MaxAge(SessionRow session, DateTimeOffset now)
    {
        if (!session.Kept)
        {
            return null;
        }

        var left = session.CreatedAt + KeptCap - now;
        return left > TimeSpan.Zero ? left : TimeSpan.Zero;
    }

    /// <summary>Whether <c>last_used_at</c> is due for an update.</summary>
    public static bool TouchDue(SessionRow session, DateTimeOffset now) => now - session.LastUsedAt >= TouchInterval;
}
