using MathKX.Profiles.Rules;
using MathKX.Profiles.Storage;
using Microsoft.Extensions.Time.Testing;

namespace MathKX.Profiles.Tests.Rules;

/// <summary>
/// Session expiry (specs/007 FR-009, research R4): 30 minutes idle when not kept; when kept, 30 days idle or 90 days
/// from sign-in, whichever comes first. The cookie of a kept session lasts to the cap; <c>last_used_at</c> is written
/// at most once a minute.
/// </summary>
public sealed class SessionLifetimeTests
{
    private readonly FakeTimeProvider _time = new(new DateTimeOffset(2026, 12, 1, 8, 0, 0, TimeSpan.Zero));

    [Fact]
    public void A_session_that_is_not_kept_ends_after_30_minutes_idle()
    {
        var session = Started(kept: false);

        _time.Advance(TimeSpan.FromMinutes(30));
        Assert.True(SessionLifetime.IsAlive(session, _time.GetUtcNow()));

        _time.Advance(TimeSpan.FromSeconds(1));
        Assert.False(SessionLifetime.IsAlive(session, _time.GetUtcNow()));
    }

    [Fact]
    public void Use_moves_the_idle_limit()
    {
        var session = Started(kept: false);

        _time.Advance(TimeSpan.FromMinutes(29));
        session.LastUsedAt = _time.GetUtcNow();
        _time.Advance(TimeSpan.FromMinutes(29));

        Assert.True(SessionLifetime.IsAlive(session, _time.GetUtcNow()));
    }

    [Fact]
    public void A_kept_session_ends_after_30_days_idle()
    {
        var session = Started(kept: true);

        _time.Advance(TimeSpan.FromDays(30));
        Assert.True(SessionLifetime.IsAlive(session, _time.GetUtcNow()));

        _time.Advance(TimeSpan.FromSeconds(1));
        Assert.False(SessionLifetime.IsAlive(session, _time.GetUtcNow()));
    }

    [Fact]
    public void A_kept_session_used_every_day_ends_90_days_after_sign_in()
    {
        var session = Started(kept: true);

        for (var day = 1; day <= 90; day++)
        {
            _time.Advance(TimeSpan.FromDays(1));
            Assert.True(SessionLifetime.IsAlive(session, _time.GetUtcNow()));
            session.LastUsedAt = _time.GetUtcNow();
        }

        _time.Advance(TimeSpan.FromSeconds(1));
        Assert.False(SessionLifetime.IsAlive(session, _time.GetUtcNow()));
    }

    [Fact]
    public void A_kept_sessions_cookie_lasts_to_the_90_day_cap()
    {
        var session = Started(kept: true);
        Assert.Equal(TimeSpan.FromDays(90), SessionLifetime.MaxAge(session, _time.GetUtcNow()));

        _time.Advance(TimeSpan.FromDays(10));
        Assert.Equal(TimeSpan.FromDays(80), SessionLifetime.MaxAge(session, _time.GetUtcNow()));

        _time.Advance(TimeSpan.FromDays(81));
        Assert.Equal(TimeSpan.Zero, SessionLifetime.MaxAge(session, _time.GetUtcNow()));
    }

    [Fact]
    public void A_session_that_is_not_kept_has_a_browser_session_cookie() =>
        Assert.Null(SessionLifetime.MaxAge(Started(kept: false), _time.GetUtcNow()));

    [Fact]
    public void Last_used_at_is_due_for_an_update_only_after_a_minute()
    {
        var session = Started(kept: false);

        _time.Advance(TimeSpan.FromSeconds(59));
        Assert.False(SessionLifetime.TouchDue(session, _time.GetUtcNow()));

        _time.Advance(TimeSpan.FromSeconds(1));
        Assert.True(SessionLifetime.TouchDue(session, _time.GetUtcNow()));
    }

    private SessionRow Started(bool kept) => new()
    {
        Id = Guid.NewGuid(),
        ProfileId = Guid.NewGuid(),
        TokenHash = new byte[32],
        Kept = kept,
        CreatedAt = _time.GetUtcNow(),
        LastUsedAt = _time.GetUtcNow(),
    };
}
