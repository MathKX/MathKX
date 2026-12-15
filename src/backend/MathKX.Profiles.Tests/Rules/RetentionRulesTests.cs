using System.Linq.Expressions;
using MathKX.Profiles.Rules;
using MathKX.Profiles.Setup;
using MathKX.Profiles.Storage;
using Microsoft.Extensions.Time.Testing;

namespace MathKX.Profiles.Tests.Rules;

/// <summary>
/// What is due for deletion or notice at a time (specs/007 FR-031, FR-032; research R9). Nothing is due while whoever reads
/// it still takes it as good.
/// </summary>
public sealed class RetentionRulesTests
{
    private static readonly TimeSpan Tick = TimeSpan.FromSeconds(1);

    private readonly FakeTimeProvider _time = new(new DateTimeOffset(2026, 12, 1, 8, 0, 0, TimeSpan.Zero));

    private DateTimeOffset Now => _time.GetUtcNow();

    [Fact]
    public void A_pending_setup_is_due_after_24_hours()
    {
        var setup = new PendingSetupRow
        {
            TokenHash = [], NormalizedUserName = "X", PasswordHash = "x", RecoverySalt = [], RecoveryDigests = [], CreatedAt = Now,
        };

        _time.Advance(SetupService.PendingLifetime);
        Assert.False(Due(RetentionRules.SetupDue(Now), setup)); // can still be confirmed

        _time.Advance(Tick);
        Assert.True(Due(RetentionRules.SetupDue(Now), setup));
    }

    [Fact]
    public void A_pending_address_is_due_after_7_days()
    {
        var profile = Profile();
        Assert.False(Due(RetentionRules.PendingEmailDue(Now), profile)); // none
        profile.PendingEmailSince = Now;

        _time.Advance(TimeSpan.FromDays(7) - Tick);
        Assert.True(EmailAddress.PendingStands(profile.PendingEmailSince, Now));
        Assert.False(Due(RetentionRules.PendingEmailDue(Now), profile));

        _time.Advance(Tick);
        Assert.False(EmailAddress.PendingStands(profile.PendingEmailSince, Now));
        Assert.True(Due(RetentionRules.PendingEmailDue(Now), profile));
    }

    [Theory]
    [InlineData(false, 0)]
    [InlineData(true, 0)]
    [InlineData(true, 80)] // the 90-day cap comes first
    public void A_session_is_due_exactly_when_it_has_ended(bool kept, int usedAfterDays)
    {
        var session = new SessionRow { TokenHash = [], Kept = kept, CreatedAt = Now, LastUsedAt = Now.AddDays(usedAfterDays) };
        var ends = kept
            ? new[] { session.LastUsedAt + SessionLifetime.KeptIdleLimit, session.CreatedAt + SessionLifetime.KeptCap }.Min()
            : session.LastUsedAt + SessionLifetime.IdleLimit;

        foreach (var at in new[] { session.LastUsedAt, ends - Tick, ends, ends + Tick })
        {
            Assert.Equal(at <= ends, SessionLifetime.IsAlive(session, at));
            Assert.Equal(!SessionLifetime.IsAlive(session, at), Due(RetentionRules.SessionDue(at), session));
        }
    }

    [Fact]
    public void An_email_code_is_due_a_day_after_it_expired()
    {
        var code = new EmailCodeRow { Purpose = EmailCode.Reset, Salt = [], Digest = [], ExpiresAt = Now };

        _time.Advance(TimeSpan.FromDays(1) - Tick);
        Assert.False(Due(RetentionRules.EmailCodeDue(Now), code));

        _time.Advance(Tick);
        Assert.True(Due(RetentionRules.EmailCodeDue(Now), code));
    }

    [Fact]
    public void A_deletion_is_due_7_days_after_it_was_asked_for_and_until_then_the_profile_can_be_reached()
    {
        var profile = Profile();
        AssertReachable(profile);
        profile.DeletionRequestedAt = Now;
        AssertReachable(profile);

        _time.Advance(TimeSpan.FromDays(7) - Tick);
        AssertReachable(profile);

        _time.Advance(Tick);
        Assert.False(Due(RetentionRules.Reachable(Now), profile));
        Assert.True(RetentionRules.IsGone(profile, Now));
        Assert.True(Due(RetentionRules.DeletionDue(Now), profile));
    }

    [Fact]
    public void Without_a_verified_address_a_profile_is_due_after_3_years_without_notice()
    {
        var profile = Profile();
        profile.PendingEmail = "kari@example.no";
        var end = Now.AddYears(3);

        Assert.False(Due(RetentionRules.NoticeDue(end), profile));
        Assert.False(Due(RetentionRules.InactiveDue(end - Tick), profile));
        Assert.True(Due(RetentionRules.InactiveDue(end), profile));
    }

    [Fact]
    public void With_a_verified_address_the_notice_is_due_once_30_days_before()
    {
        var profile = Profile("kari@example.no");
        var end = Now.AddYears(3);
        var notice = end - TimeSpan.FromDays(30);

        Assert.False(Due(RetentionRules.NoticeDue(notice - Tick), profile));
        Assert.True(Due(RetentionRules.NoticeDue(notice), profile));
        Assert.Equal(end, RetentionRules.InactiveDeletion(profile.LastSignInAt, notice));

        profile.InactivityNoticeSentAt = notice;
        Assert.False(Due(RetentionRules.NoticeDue(notice + Tick), profile));
        Assert.False(Due(RetentionRules.InactiveDue(end - Tick), profile));
        Assert.True(Due(RetentionRules.InactiveDue(end), profile));
    }

    [Fact]
    public void A_late_notice_still_gives_30_days()
    {
        var profile = Profile("kari@example.no");
        var sent = Now.AddYears(3).AddDays(12); // the service was away

        Assert.False(Due(RetentionRules.InactiveDue(sent), profile));
        var end = RetentionRules.InactiveDeletion(profile.LastSignInAt, sent);
        Assert.Equal(sent.AddDays(30), end);

        profile.InactivityNoticeSentAt = sent;
        Assert.False(Due(RetentionRules.InactiveDue(end - Tick), profile));
        Assert.True(Due(RetentionRules.InactiveDue(end), profile));
    }

    [Fact]
    public void An_address_that_takes_no_notice_does_not_keep_a_profile_for_ever()
    {
        var profile = Profile("gone@example.no");
        var end = Now.AddYears(3).AddDays(30);

        Assert.False(Due(RetentionRules.InactiveDue(end - Tick), profile));
        Assert.True(Due(RetentionRules.InactiveDue(end), profile));
    }

    [Fact]
    public void A_sign_in_after_the_notice_starts_a_new_period_with_a_notice_of_its_own()
    {
        var profile = Profile("kari@example.no");
        profile.LastSignInAt = Now.AddYears(3) - TimeSpan.FromDays(10); // a sign-in also clears the notice
        profile.InactivityNoticeSentAt = null;
        var end = profile.LastSignInAt.AddYears(3);

        Assert.False(Due(RetentionRules.InactiveDue(Now.AddYears(3)), profile));
        Assert.False(Due(RetentionRules.NoticeDue(end - TimeSpan.FromDays(30) - Tick), profile));
        Assert.True(Due(RetentionRules.NoticeDue(end - TimeSpan.FromDays(30)), profile));
    }

    [Fact]
    public void A_profile_that_is_being_deleted_gets_no_notice()
    {
        var profile = Profile("kari@example.no");
        profile.DeletionRequestedAt = Now;

        Assert.False(Due(RetentionRules.NoticeDue(Now.AddYears(3)), profile));
    }

    private void AssertReachable(Profile profile)
    {
        Assert.True(Due(RetentionRules.Reachable(Now), profile));
        Assert.False(RetentionRules.IsGone(profile, Now));
        Assert.False(Due(RetentionRules.DeletionDue(Now), profile));
    }

    private Profile Profile(string? verified = null) => new() { VerifiedEmail = verified, CreatedAt = Now, LastSignInAt = Now };

    private static bool Due<T>(Expression<Func<T, bool>> rule, T row) => rule.Compile()(row);
}
