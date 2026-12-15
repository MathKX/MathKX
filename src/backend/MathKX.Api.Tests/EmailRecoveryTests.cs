using System.Net;
using MathKX.Profiles.Mail;
using MathKX.Profiles.Rules;
using Microsoft.EntityFrameworkCore;

namespace MathKX.Api.Tests;

/// <summary>
/// A forgotten password or ID, by email (specs/007 contracts/api.md, "Recovery"; FR-014 to FR-016, FR-037; US3 scenarios
/// 2 to 4; SC-002 for email codes).
/// </summary>
public sealed class EmailRecoveryTests(ProfilesApiFactory factory) : IClassFixture<ProfilesApiFactory>
{
    private const string NewPassword = "orchardlantern";

    [Fact]
    public async Task Asking_for_a_reset_code_answers_202_whatever_the_ID_and_only_a_verified_address_gets_one()
    {
        var (withEmail, address) = await ProfileWithEmailAsync();
        using var withoutEmailClient = factory.CreateProfileClient();
        var withoutEmail = await withoutEmailClient.CreateProfileAsync();
        var pendingOnly = EmailSteps.NewAddress("pending");
        (await withoutEmailClient.RequestEmailAsync(pendingOnly)).Dispose();
        using var stranger = factory.CreateProfileClient();
        var sent = (await factory.MailAsync()).Count;

        foreach (var learnerId in new[] { withEmail, withoutEmail, LearnerId.New().Display, "not an ID", null })
        {
            using var response = await stranger.PostAsync("/api/recovery/email-code", new { learnerId, language = "en" });
            Assert.Equal(HttpStatusCode.Accepted, response.StatusCode);
            Assert.Equal(0, response.Content.Headers.ContentLength ?? 0);
        }

        var mail = (await factory.MailAsync()).Skip(sent).Select(entry => entry.Message).ToList();
        var message = Assert.IsType<ResetCodeMessage>(Assert.Single(mail));
        Assert.Equal(address, message.Address);
        Assert.Equal(withEmail, message.LearnerId);
        Assert.Equal(MessageLanguage.En, message.Language);
    }

    [Fact]
    public async Task A_reset_by_email_code_works_once_ends_every_session_and_sends_the_notice_in_the_requests_language()
    {
        var (learnerId, address, owner) = await SignedInProfileWithEmailAsync();
        using var stranger = factory.CreateProfileClient();
        (await stranger.PostAsync("/api/recovery/email-code", new { learnerId, language = "nb" })).Dispose();
        var code = Assert.Single(await factory.MailToAsync<ResetCodeMessage>(address)).Code;
        var before = await factory.ProfileAsync(learnerId);

        using (var reset = await stranger.PostAsync("/api/recovery/email", new { learnerId, emailCode = code, newPassword = NewPassword, language = "en" }))
        {
            Assert.Equal(HttpStatusCode.NoContent, reset.StatusCode);
        }

        Assert.NotEqual(before.SecurityStamp, (await factory.ProfileAsync(learnerId)).SecurityStamp);
        Assert.False((await owner.GetSessionAsync()).GetProperty("signedIn").GetBoolean());
        Assert.False((await stranger.GetSessionAsync()).GetProperty("signedIn").GetBoolean()); // the browser signs in again
        var notice = Assert.Single(await factory.MailToAsync<ResetNoticeMessage>(address));
        Assert.Equal(learnerId, notice.LearnerId);
        Assert.Equal(MessageLanguage.En, notice.Language);
        Assert.Equal(factory.Time.GetUtcNow(), notice.At);

        using (var again = await stranger.PostAsync("/api/recovery/email", new { learnerId, emailCode = code, newPassword = "secondnewpassword" }))
        {
            Assert.Equal("no-match", await again.CodeAsync());
        }

        using var signIn = await stranger.SignInAsync(learnerId, NewPassword);
        Assert.Equal(HttpStatusCode.OK, signIn.StatusCode);
    }

    [Fact]
    public async Task A_reset_by_recovery_code_also_sends_the_notice_to_a_verified_address()
    {
        using var client = factory.CreateProfileClient();
        var (learnerId, codes) = await client.CreateProfileWithCodesAsync();
        var address = EmailSteps.NewAddress();
        await factory.AddVerifiedEmailAsync(client, address);

        using var reset = await client.PostAsync("/api/recovery/code", new { learnerId, recoveryCode = codes[0], newPassword = NewPassword, language = "nb" });

        Assert.Equal(HttpStatusCode.NoContent, reset.StatusCode);
        var notice = Assert.Single(await factory.MailToAsync<ResetNoticeMessage>(address));
        Assert.Equal(MessageLanguage.Nb, notice.Language);
    }

    [Fact]
    public async Task Wrong_email_codes_give_no_match_and_the_third_spends_the_code()
    {
        var (learnerId, address) = await ProfileWithEmailAsync();
        using var stranger = factory.CreateProfileClient();
        (await stranger.PostAsync("/api/recovery/email-code", new { learnerId })).Dispose();
        var code = Assert.Single(await factory.MailToAsync<ResetCodeMessage>(address)).Code;
        var wrong = code == "000000" ? "111111" : "000000";

        foreach (var expected in new[] { "no-match", "no-match", "code-expired" })
        {
            using var response = await stranger.PostAsync("/api/recovery/email", new { learnerId, emailCode = wrong, newPassword = NewPassword });
            Assert.Equal(expected, await response.CodeAsync());
        }

        // The code is gone. Without one, the answer is the one a wrong ID gets, so it tells nothing about the profile.
        using var right = await stranger.PostAsync("/api/recovery/email", new { learnerId, emailCode = code, newPassword = NewPassword });
        Assert.Equal("no-match", await right.CodeAsync());
        Assert.Empty(await factory.EmailCodesAsync(learnerId));
    }

    [Fact]
    public async Task An_email_code_is_good_for_15_minutes()
    {
        var (learnerId, address) = await ProfileWithEmailAsync();
        using var stranger = factory.CreateProfileClient();
        (await stranger.PostAsync("/api/recovery/email-code", new { learnerId })).Dispose();
        var code = Assert.Single(await factory.MailToAsync<ResetCodeMessage>(address)).Code;

        factory.Time.Advance(EmailCode.Lifetime);

        using var response = await stranger.PostAsync("/api/recovery/email", new { learnerId, emailCode = code, newPassword = NewPassword });
        Assert.Equal("code-expired", await response.CodeAsync());
    }

    [Fact]
    public async Task A_refused_new_password_uses_up_neither_the_code_nor_a_try()
    {
        var (learnerId, address) = await ProfileWithEmailAsync();
        using var stranger = factory.CreateProfileClient();
        (await stranger.PostAsync("/api/recovery/email-code", new { learnerId })).Dispose();
        var code = Assert.Single(await factory.MailToAsync<ResetCodeMessage>(address)).Code;

        using (var refused = await stranger.PostAsync("/api/recovery/email", new { learnerId, emailCode = code, newPassword = "short" }))
        {
            Assert.Equal("too-short", await refused.CodeAsync());
        }

        Assert.Equal(0, Assert.Single(await factory.EmailCodesAsync(learnerId)).WrongTries);
        using var reset = await stranger.PostAsync("/api/recovery/email", new { learnerId, emailCode = code, newPassword = NewPassword });
        Assert.Equal(HttpStatusCode.NoContent, reset.StatusCode);
    }

    [Fact]
    public async Task A_forgotten_id_message_lists_every_active_profile_verified_with_the_address_each_with_its_own_code()
    {
        var address = EmailSteps.NewAddress();
        var (first, _) = await ProfileWithEmailAsync(address);
        var (second, _) = await ProfileWithEmailAsync(address);
        var (leaving, _) = await ProfileWithEmailAsync(address);
        await factory.ReadAsync(db => db.Users.Where(p => p.UserName == leaving).ExecuteUpdateAsync(set => set.SetProperty(p => p.DeletionRequestedAt, factory.Time.GetUtcNow())));
        using var pendingClient = factory.CreateProfileClient();
        await pendingClient.CreateProfileAsync();
        (await pendingClient.RequestEmailAsync(address)).Dispose(); // pending only, so not listed
        using var stranger = factory.CreateProfileClient();
        var sent = (await factory.MailAsync()).Count;

        // Typed in another case, with spaces: the fifth message to the address this hour, so still within the limit.
        using (var response = await stranger.PostAsync("/api/recovery/forgotten-id", new { address = $" {address.ToUpperInvariant()} ", language = "en" }))
        {
            Assert.Equal(HttpStatusCode.Accepted, response.StatusCode);
        }

        var messages = (await factory.MailAsync()).Skip(sent).Select(entry => entry.Message).OfType<ForgottenIdMessage>().ToList();
        var listed = messages.SelectMany(m => m.Profiles).ToList();
        Assert.Equal(new[] { first, second }.Order(), listed.Select(p => p.LearnerId).Order());
        Assert.All(messages, m => Assert.Equal(MessageLanguage.En, m.Language));
        Assert.Equal(address, Assert.Single(messages).Address); // as the profiles have it

        var firstCode = listed.Single(p => p.LearnerId == first).Code;
        var secondCode = listed.Single(p => p.LearnerId == second).Code;
        if (firstCode != secondCode)
        {
            using var crossed = await stranger.PostAsync("/api/recovery/email", new { learnerId = second, emailCode = firstCode, newPassword = NewPassword });
            Assert.Equal("no-match", await crossed.CodeAsync());
        }

        using var own = await stranger.PostAsync("/api/recovery/email", new { learnerId = first, emailCode = firstCode, newPassword = NewPassword });
        Assert.Equal(HttpStatusCode.NoContent, own.StatusCode);
    }

    [Theory]
    [InlineData("nobody")]
    [InlineData("not an address")]
    [InlineData(null)]
    public async Task Forgotten_id_answers_202_and_sends_nothing_when_nothing_matches(string? kind)
    {
        using var stranger = factory.CreateProfileClient();
        var sent = (await factory.MailAsync()).Count;
        var address = kind switch
        {
            "nobody" => EmailSteps.NewAddress("nobody"),
            "not an address" => "not an address",
            _ => null,
        };

        using var response = await stranger.PostAsync("/api/recovery/forgotten-id", new { address });

        Assert.Equal(HttpStatusCode.Accepted, response.StatusCode);
        Assert.Equal(sent, (await factory.MailAsync()).Count);
    }

    [Fact]
    public async Task A_profile_in_its_deletion_grace_gets_no_reset_code_and_takes_none()
    {
        var (learnerId, address) = await ProfileWithEmailAsync();
        using var stranger = factory.CreateProfileClient();
        (await stranger.PostAsync("/api/recovery/email-code", new { learnerId })).Dispose();
        var code = Assert.Single(await factory.MailToAsync<ResetCodeMessage>(address)).Code;
        await factory.ReadAsync(db => db.Users.Where(p => p.UserName == learnerId).ExecuteUpdateAsync(set => set.SetProperty(p => p.DeletionRequestedAt, factory.Time.GetUtcNow())));

        (await stranger.PostAsync("/api/recovery/email-code", new { learnerId })).Dispose();
        Assert.Single(await factory.MailToAsync<ResetCodeMessage>(address));
        using var reset = await stranger.PostAsync("/api/recovery/email", new { learnerId, emailCode = code, newPassword = NewPassword });
        Assert.Equal("no-match", await reset.CodeAsync());
    }

    [Fact]
    public async Task Reset_codes_by_ID_keep_to_the_send_limit_and_still_answer_202()
    {
        var (learnerId, address) = await ProfileWithEmailAsync(); // its verification was one send
        using var stranger = factory.CreateProfileClient();

        for (var i = 0; i < EmailSendLimit.PerHour; i++)
        {
            using var response = await stranger.PostAsync("/api/recovery/email-code", new { learnerId });
            Assert.Equal(HttpStatusCode.Accepted, response.StatusCode);
        }

        Assert.Equal(EmailSendLimit.PerHour - 1, (await factory.MailToAsync<ResetCodeMessage>(address)).Count);
    }

    [Fact]
    public async Task The_recovery_routes_need_the_anti_forgery_token()
    {
        using var client = factory.CreateProfileClient();
        foreach (var path in new[] { "/api/recovery/email-code", "/api/recovery/email", "/api/recovery/forgotten-id" })
        {
            using var response = await client.PostAsync(path, new { }, csrf: false);
            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
            Assert.Equal("csrf", await response.CodeAsync());
        }
    }

    private async Task<(string LearnerId, string Address)> ProfileWithEmailAsync(string? address = null)
    {
        var (learnerId, verified, client) = await SignedInProfileWithEmailAsync(address);
        client.Dispose();
        return (learnerId, verified);
    }

    private async Task<(string LearnerId, string Address, ProfileClient Client)> SignedInProfileWithEmailAsync(string? address = null)
    {
        var client = factory.CreateProfileClient();
        var learnerId = await client.CreateProfileAsync();
        address ??= EmailSteps.NewAddress();
        await factory.AddVerifiedEmailAsync(client, address);
        return (learnerId, address, client);
    }
}
