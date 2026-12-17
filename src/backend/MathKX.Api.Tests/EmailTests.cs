using System.Net;
using System.Text;
using MathKX.Profiles.Mail;
using MathKX.Profiles.Rules;
using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;

namespace MathKX.Api.Tests;

/// <summary>
/// The recovery address in settings (specs/007 contracts/api.md, "Settings"; FR-018, FR-019, DL-022; US1 scenario 6;
/// US5 scenarios 1 and 2).
/// </summary>
public sealed class EmailTests(ProfilesApiFactory factory) : IClassFixture<ProfilesApiFactory>
{
    [Fact]
    public async Task A_new_address_waits_as_pending_and_the_verified_one_stays_until_the_code_is_typed()
    {
        using var client = factory.CreateProfileClient();
        await client.CreateProfileAsync();
        var first = EmailSteps.NewAddress("first");
        await factory.AddVerifiedEmailAsync(client, first);
        var second = EmailSteps.NewAddress("second");

        using (var request = await client.RequestEmailAsync(second, "en"))
        {
            Assert.Equal(HttpStatusCode.Accepted, request.StatusCode);
        }

        var pending = await client.SettingsEmailAsync();
        Assert.Equal(first, pending.Field("verified"));
        Assert.Equal(second, pending.Field("pending"));
        var message = Assert.Single(await factory.MailToAsync<VerificationCodeMessage>(second));
        Assert.Equal(MessageLanguage.En, message.Language);

        using (var verify = await client.VerifyEmailAsync(message.Code))
        {
            Assert.Equal(HttpStatusCode.OK, verify.StatusCode);
        }

        var verified = await client.SettingsEmailAsync();
        Assert.Equal(second, verified.Field("verified"));
        Assert.Null(verified.Field("pending"));
    }

    [Fact]
    public async Task Three_wrong_codes_spend_the_code_and_the_address_stays_unverified()
    {
        using var client = factory.CreateProfileClient();
        var learnerId = await client.CreateProfileAsync();
        var address = EmailSteps.NewAddress();
        (await client.RequestEmailAsync(address)).Dispose();
        var code = await factory.VerificationCodeAsync(address);
        var wrong = code == "000000" ? "111111" : "000000";

        foreach (var expected in new[] { "no-match", "no-match", "code-expired" })
        {
            using var response = await client.VerifyEmailAsync(wrong);
            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
            Assert.Equal(expected, await response.CodeAsync());
        }

        using (var right = await client.VerifyEmailAsync(code))
        {
            Assert.Equal("code-expired", await right.CodeAsync());
        }

        var email = await client.SettingsEmailAsync();
        Assert.Null(email.Field("verified"));
        Assert.Equal(address, email.Field("pending"));
        Assert.Empty(await factory.EmailCodesAsync(learnerId));

        // "Send a new code" starts again with three tries.
        (await client.RequestEmailAsync(address)).Dispose();
        using var again = await client.VerifyEmailAsync(await factory.VerificationCodeAsync(address));
        Assert.Equal(HttpStatusCode.OK, again.StatusCode);
    }

    [Fact]
    public async Task A_code_is_good_for_15_minutes()
    {
        using var client = factory.CreateProfileClient();
        await client.CreateProfileAsync();
        var address = EmailSteps.NewAddress();
        (await client.RequestEmailAsync(address)).Dispose();
        var code = await factory.VerificationCodeAsync(address);

        factory.Time.Advance(EmailCode.Lifetime);

        using var response = await client.VerifyEmailAsync(code);
        Assert.Equal("code-expired", await response.CodeAsync());
        Assert.Null((await client.SettingsEmailAsync()).Field("verified"));
    }

    [Fact]
    public async Task A_new_code_replaces_the_old_one()
    {
        using var client = factory.CreateProfileClient();
        var learnerId = await client.CreateProfileAsync();
        var address = EmailSteps.NewAddress();
        (await client.RequestEmailAsync(address)).Dispose();
        var old = await factory.VerificationCodeAsync(address);
        (await client.RequestEmailAsync(address)).Dispose();
        var current = await factory.VerificationCodeAsync(address);
        if (old == current)
        {
            return; // one in a million
        }

        Assert.Single(await factory.EmailCodesAsync(learnerId));
        using (var withOld = await client.VerifyEmailAsync(old))
        {
            Assert.Equal("no-match", await withOld.CodeAsync());
        }

        using var withCurrent = await client.VerifyEmailAsync(current);
        Assert.Equal(HttpStatusCode.OK, withCurrent.StatusCode);
    }

    [Fact]
    public async Task Changing_the_address_before_its_code_stops_the_code_sent_to_the_first()
    {
        using var client = factory.CreateProfileClient();
        await client.CreateProfileAsync();
        var mistyped = EmailSteps.NewAddress("mistyped");
        (await client.RequestEmailAsync(mistyped)).Dispose();
        var codeToMistyped = await factory.VerificationCodeAsync(mistyped);
        var meant = EmailSteps.NewAddress("meant");
        (await client.RequestEmailAsync(meant)).Dispose();
        var codeToMeant = await factory.VerificationCodeAsync(meant);
        if (codeToMistyped == codeToMeant)
        {
            return;
        }

        using (var withFirst = await client.VerifyEmailAsync(codeToMistyped))
        {
            Assert.Equal("no-match", await withFirst.CodeAsync());
        }

        using var withSecond = await client.VerifyEmailAsync(codeToMeant);
        Assert.Equal(HttpStatusCode.OK, withSecond.StatusCode);
        Assert.Equal(meant, (await client.SettingsEmailAsync()).Field("verified"));
    }

    [Fact]
    public async Task Cancelling_drops_the_pending_address_and_its_code_and_keeps_the_verified_one()
    {
        using var client = factory.CreateProfileClient();
        var learnerId = await client.CreateProfileAsync();
        var verified = EmailSteps.NewAddress("verified");
        await factory.AddVerifiedEmailAsync(client, verified);
        var other = EmailSteps.NewAddress("other");
        (await client.RequestEmailAsync(other)).Dispose();
        var code = await factory.VerificationCodeAsync(other);

        using (var cancel = await client.SendAsync(HttpMethod.Delete, "/api/profile/email/pending"))
        {
            Assert.Equal(HttpStatusCode.NoContent, cancel.StatusCode);
        }

        var email = await client.SettingsEmailAsync();
        Assert.Equal(verified, email.Field("verified"));
        Assert.Null(email.Field("pending"));
        Assert.DoesNotContain(await factory.EmailCodesAsync(learnerId), c => c.Purpose == EmailCode.Verify);
        using var late = await client.VerifyEmailAsync(code);
        Assert.Equal("code-expired", await late.CodeAsync());
        Assert.Equal(verified, (await client.SettingsEmailAsync()).Field("verified"));
    }

    [Fact]
    public async Task Removing_the_address_stops_a_reset_code_already_sent_to_it()
    {
        using var client = factory.CreateProfileClient();
        var learnerId = await client.CreateProfileAsync();
        var address = EmailSteps.NewAddress();
        await factory.AddVerifiedEmailAsync(client, address);
        using var stranger = factory.CreateProfileClient();
        (await stranger.PostAsync("/api/recovery/email-code", new { learnerId, language = "nb" })).Dispose();
        var resetCode = Assert.Single(await factory.MailToAsync<ResetCodeMessage>(address)).Code;

        using (var remove = await client.SendAsync(HttpMethod.Delete, "/api/profile/email"))
        {
            Assert.Equal(HttpStatusCode.NoContent, remove.StatusCode);
        }

        var email = await client.SettingsEmailAsync();
        Assert.Null(email.Field("verified"));
        Assert.Null(email.Field("pending"));
        Assert.Empty(await factory.EmailCodesAsync(learnerId));
        using var reset = await stranger.PostAsync("/api/recovery/email", new { learnerId, emailCode = resetCode, newPassword = "orchardlantern" });
        Assert.Equal("no-match", await reset.CodeAsync());
    }

    [Fact]
    public async Task Replacing_the_address_stops_a_reset_code_sent_to_the_old_one()
    {
        using var client = factory.CreateProfileClient();
        var learnerId = await client.CreateProfileAsync();
        var old = EmailSteps.NewAddress("old");
        await factory.AddVerifiedEmailAsync(client, old);
        using var stranger = factory.CreateProfileClient();
        (await stranger.PostAsync("/api/recovery/email-code", new { learnerId })).Dispose();
        var resetCode = Assert.Single(await factory.MailToAsync<ResetCodeMessage>(old)).Code;

        await factory.AddVerifiedEmailAsync(client, EmailSteps.NewAddress("new"));

        using var reset = await stranger.PostAsync("/api/recovery/email", new { learnerId, emailCode = resetCode, newPassword = "orchardlantern" });
        Assert.Equal("no-match", await reset.CodeAsync());
    }

    [Fact]
    public async Task An_address_gets_five_messages_an_hour()
    {
        var address = EmailSteps.NewAddress();
        for (var i = 0; i < EmailSendLimit.PerHour; i++)
        {
            using var client = factory.CreateProfileClient();
            await client.CreateProfileAsync();
            using var accepted = await client.RequestEmailAsync(i % 2 == 0 ? address : address.ToUpperInvariant());
            Assert.Equal(HttpStatusCode.Accepted, accepted.StatusCode);
        }

        using var sixth = factory.CreateProfileClient();
        await sixth.CreateProfileAsync(keep: true); // still signed in an hour later
        using (var refused = await sixth.RequestEmailAsync(address))
        {
            Assert.Equal(HttpStatusCode.TooManyRequests, refused.StatusCode);
            Assert.Equal("too-many-tries", await refused.CodeAsync());
        }

        Assert.Null((await sixth.SettingsEmailAsync()).Field("pending")); // nothing changed

        factory.Time.Advance(TimeSpan.FromHours(1));
        using var later = await sixth.RequestEmailAsync(address);
        Assert.Equal(HttpStatusCode.Accepted, later.StatusCode);
    }

    [Fact]
    public async Task A_profile_gets_five_messages_an_hour()
    {
        using var client = factory.CreateProfileClient();
        await client.CreateProfileAsync();
        for (var i = 0; i < EmailSendLimit.PerHour; i++)
        {
            using var accepted = await client.RequestEmailAsync(EmailSteps.NewAddress());
            Assert.Equal(HttpStatusCode.Accepted, accepted.StatusCode);
        }

        using var refused = await client.RequestEmailAsync(EmailSteps.NewAddress());
        Assert.Equal(HttpStatusCode.TooManyRequests, refused.StatusCode);
    }

    [Theory]
    [InlineData("not an address")]
    [InlineData("kari@example")]
    [InlineData("")]
    [InlineData(null)]
    public async Task What_is_not_an_address_is_refused_and_nothing_is_sent(string? address)
    {
        using var client = factory.CreateProfileClient();
        var learnerId = await client.CreateProfileAsync();
        var sent = (await factory.MailAsync()).Count;

        using var response = await client.PostAsync("/api/profile/email", new { address });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("invalid-email", await response.CodeAsync());
        Assert.Null((await client.SettingsEmailAsync()).Field("pending"));
        Assert.Empty(await factory.EmailCodesAsync(learnerId));
        Assert.Equal(sent, (await factory.MailAsync()).Count);
    }

    [Fact]
    public async Task A_pending_address_is_not_shown_after_7_days()
    {
        using var client = factory.CreateProfileClient();
        await client.CreateProfileAsync(keep: true);
        var address = EmailSteps.NewAddress();
        (await client.RequestEmailAsync(address)).Dispose();

        factory.Time.Advance(EmailAddress.PendingLifetime);
        await client.GetSessionAsync(); // a kept session lives 30 days, and asking renews it

        Assert.Null((await client.SettingsEmailAsync()).Field("pending"));
    }

    [Fact]
    public async Task No_email_code_holds_an_address()
    {
        using var client = factory.CreateProfileClient();
        var learnerId = await client.CreateProfileAsync();
        var address = EmailSteps.NewAddress();
        (await client.RequestEmailAsync(address)).Dispose();

        var columns = await factory.ReadAsync(db => db.Database
            .SqlQueryRaw<string>("SELECT column_name AS \"Value\" FROM information_schema.columns WHERE table_name = 'email_codes' ORDER BY ordinal_position")
            .ToListAsync());
        Assert.Equal(["profile_id", "purpose", "salt", "digest", "expires_at", "wrong_tries"], columns);

        var row = Assert.Single(await factory.EmailCodesAsync(learnerId));
        var bytes = Encoding.UTF8.GetBytes(address);
        Assert.False(row.Salt.AsSpan().IndexOf(bytes) >= 0 || row.Digest.AsSpan().IndexOf(bytes) >= 0);
        Assert.DoesNotContain("@", row.Purpose, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("POST", "/api/profile/email")]
    [InlineData("POST", "/api/profile/email/verify")]
    [InlineData("DELETE", "/api/profile/email/pending")]
    [InlineData("DELETE", "/api/profile/email")]
    public async Task The_email_routes_need_a_session_and_the_anti_forgery_token(string method, string path)
    {
        using var signedOut = factory.CreateProfileClient();
        using (var response = await signedOut.SendAsync(new HttpMethod(method), path, new { address = EmailSteps.NewAddress(), code = "123456" }))
        {
            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
            Assert.Equal("signed-out", await response.CodeAsync());
        }

        using var signedIn = factory.CreateProfileClient();
        await signedIn.CreateProfileAsync();
        using var forged = await signedIn.SendAsync(new HttpMethod(method), path, new { address = EmailSteps.NewAddress(), code = "123456" }, csrf: false);
        Assert.Equal(HttpStatusCode.BadRequest, forged.StatusCode);
        Assert.Equal("csrf", await forged.CodeAsync());
    }
}

/// <summary>
/// Outside Development, a service without a mailer has profiles but no email (specs/007 research R8): it says so, has no
/// route that takes an address, and everything else works.
/// </summary>
public sealed class ProfilesWithoutMailerTests(ProfilesWithoutMailerTests.Factory factory) : IClassFixture<ProfilesWithoutMailerTests.Factory>
{
    [Fact]
    public async Task The_session_says_whether_email_is_offered()
    {
        using var client = factory.CreateProfileClient();

        var guest = await client.GetSessionAsync();
        Assert.Equal("available", guest.GetProperty("profiles").GetString());
        Assert.False(guest.GetProperty("emailOffered").GetBoolean());

        await client.CreateProfileAsync();
        Assert.False((await client.GetSessionAsync()).GetProperty("emailOffered").GetBoolean());
    }

    [Theory]
    [InlineData("POST", "/api/recovery/email-code")]
    [InlineData("POST", "/api/recovery/email")]
    [InlineData("POST", "/api/recovery/forgotten-id")]
    [InlineData("POST", "/api/profile/email")]
    [InlineData("POST", "/api/profile/email/verify")]
    [InlineData("DELETE", "/api/profile/email/pending")]
    [InlineData("DELETE", "/api/profile/email")]
    public async Task Every_email_route_answers_404(string method, string path)
    {
        using var client = factory.CreateProfileClient();
        await client.CreateProfileAsync();

        using var response = await client.SendAsync(new HttpMethod(method), path, new { address = EmailSteps.NewAddress(), language = "en" });

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task A_recovery_code_resets_the_password_and_settings_have_no_address()
    {
        using var client = factory.CreateProfileClient();
        var (learnerId, codes) = await client.CreateProfileWithCodesAsync();
        using var signedOut = await client.SignOutAsync();
        await client.GetSessionAsync();

        using var reset = await client.PostAsync("/api/recovery/code", new { learnerId, recoveryCode = codes[0], newPassword = "seven quiet lakes", language = "en" });
        Assert.Equal(HttpStatusCode.NoContent, reset.StatusCode);
        using var signedIn = await client.SignInAsync(learnerId, "seven quiet lakes");
        Assert.Equal(HttpStatusCode.OK, signedIn.StatusCode);

        using var settings = await client.SendAsync(HttpMethod.Get, "/api/profile/settings");
        Assert.Equal(HttpStatusCode.OK, settings.StatusCode);
        Assert.DoesNotContain("@", await settings.Content.ReadAsStringAsync(), StringComparison.Ordinal);
    }

    public sealed class Factory : ProfilesApiFactory
    {
        protected override bool HasMailer => false;
    }
}
