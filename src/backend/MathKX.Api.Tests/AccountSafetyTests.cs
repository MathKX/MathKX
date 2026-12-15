using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using MathKX.Profiles.Rules;

namespace MathKX.Api.Tests;

/// <summary>
/// A signed-in learner's recovery codes, password, and devices (specs/007 contracts/api.md, "Settings"; US5 scenarios 3
/// to 5, FR-011 to FR-013).
/// </summary>
public sealed class AccountSafetyTests(ProfilesApiFactory factory) : IClassFixture<ProfilesApiFactory>
{
    private const string NewPassword = "orchardlantern";

    [Fact]
    public async Task New_codes_are_ten_and_stop_every_earlier_one()
    {
        using var client = factory.CreateProfileClient();
        var (learnerId, oldCodes) = await client.CreateProfileWithCodesAsync();

        using var response = await client.PostAsync("/api/profile/recovery-codes", new { password = ProfileClient.Password });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.True(response.Headers.CacheControl?.NoStore);
        var codes = (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("recoveryCodes").EnumerateArray().Select(code => code.GetString()!).ToArray();
        Assert.Equal(10, codes.Distinct().Count());
        Assert.Empty(codes.Intersect(oldCodes));

        using var signedOut = factory.CreateProfileClient();
        using var withOld = await ResetAsync(signedOut, learnerId, oldCodes[0]);
        using var withNew = await ResetAsync(signedOut, learnerId, codes[9]);
        Assert.Equal("no-match", await withOld.CodeAsync());
        Assert.Equal(HttpStatusCode.NoContent, withNew.StatusCode);
    }

    [Fact]
    public async Task New_codes_need_the_password()
    {
        using var client = factory.CreateProfileClient();
        var (learnerId, codes) = await client.CreateProfileWithCodesAsync();

        using var wrong = await client.PostAsync("/api/profile/recovery-codes", new { password = "not the password" });
        using var missing = await client.PostAsync("/api/profile/recovery-codes", new { });

        Assert.Equal(HttpStatusCode.BadRequest, wrong.StatusCode);
        Assert.Equal("no-match", await wrong.CodeAsync());
        Assert.Equal("no-match", await missing.CodeAsync());
        using var signedOut = factory.CreateProfileClient();
        using var withOld = await ResetAsync(signedOut, learnerId, codes[0]);
        Assert.Equal(HttpStatusCode.NoContent, withOld.StatusCode);
    }

    [Fact]
    public async Task A_password_change_ends_every_other_session_and_keeps_this_one()
    {
        using var here = factory.CreateProfileClient();
        var learnerId = await here.CreateProfileAsync();
        using var elsewhere = await SignedInAsync(learnerId);

        using var response = await here.PostAsync("/api/profile/password", new { currentPassword = ProfileClient.Password, newPassword = NewPassword });

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);

        // The page goes on with the token it has.
        using var next = await here.PostAsync("/api/profile/writes", new { writes = Array.Empty<object>() });
        Assert.Equal(HttpStatusCode.OK, next.StatusCode);
        Assert.False((await elsewhere.GetSessionAsync()).GetProperty("signedIn").GetBoolean());
        using var withOld = await elsewhere.SignInAsync(learnerId, ProfileClient.Password);
        using var withNew = await elsewhere.SignInAsync(learnerId, NewPassword);
        Assert.Equal(HttpStatusCode.Unauthorized, withOld.StatusCode);
        Assert.Equal(HttpStatusCode.OK, withNew.StatusCode);
    }

    [Theory]
    [InlineData("not the password", NewPassword, "no-match")]
    [InlineData(null, NewPassword, "no-match")]
    [InlineData(ProfileClient.Password, "short", "too-short")]
    [InlineData(ProfileClient.Password, "PASSWORD1", "too-common")]
    public async Task A_refused_change_changes_nothing(string? currentPassword, string newPassword, string code)
    {
        using var here = factory.CreateProfileClient();
        var learnerId = await here.CreateProfileAsync();
        using var elsewhere = await SignedInAsync(learnerId);

        using var response = await here.PostAsync("/api/profile/password", new { currentPassword, newPassword });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(code, await response.CodeAsync());
        Assert.True((await elsewhere.GetSessionAsync()).GetProperty("signedIn").GetBoolean());
        using var signIn = await elsewhere.SignInAsync(learnerId, ProfileClient.Password);
        Assert.Equal(HttpStatusCode.OK, signIn.StatusCode);
    }

    [Fact]
    public async Task Guesses_at_the_current_password_are_slowed()
    {
        using var client = factory.CreateProfileClient();
        await client.CreateProfileAsync();
        for (var i = 0; i < FailureThrottle.IdLimit; i++)
        {
            using var wrong = await client.PostAsync("/api/profile/password", new { currentPassword = $"wrong-guess-{i}", newPassword = NewPassword });
            Assert.Equal("no-match", await wrong.CodeAsync());
        }

        using var password = await client.PostAsync("/api/profile/password", new { currentPassword = ProfileClient.Password, newPassword = NewPassword });
        using var codes = await client.PostAsync("/api/profile/recovery-codes", new { password = ProfileClient.Password });

        Assert.Equal((HttpStatusCode)429, password.StatusCode);
        Assert.Equal((HttpStatusCode)429, codes.StatusCode);
    }

    [Fact]
    public async Task Settings_shows_how_many_devices_and_when_each_was_last_used_and_nothing_more()
    {
        using var first = factory.CreateProfileClient();
        var learnerId = await first.CreateProfileAsync(keep: true);
        var firstUsed = factory.Time.GetUtcNow();
        using (await SignedInAsync(learnerId))
        {
            // Not kept: it has expired by the time settings is read, though its row is still there.
        }

        factory.Time.Advance(TimeSpan.FromDays(2));
        using var second = await SignedInAsync(learnerId);
        var secondUsed = factory.Time.GetUtcNow();

        using var response = await second.Http.GetAsync("/api/profile/settings");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.True(response.Headers.CacheControl?.NoStore);
        var settings = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(["learnerId", "email", "devices"], settings.EnumerateObject().Select(p => p.Name));
        Assert.Empty(settings.GetProperty("email").EnumerateObject()); // no address yet
        Assert.Equal(learnerId, settings.GetProperty("learnerId").GetString());
        var devices = settings.GetProperty("devices");
        Assert.Equal(["count", "lastUsed"], devices.EnumerateObject().Select(p => p.Name));
        Assert.Equal(2, devices.GetProperty("count").GetInt32());
        Assert.Equal([secondUsed, firstUsed], devices.GetProperty("lastUsed").EnumerateArray().Select(used => used.GetDateTimeOffset()));
    }

    [Fact]
    public async Task Signing_out_everywhere_ends_every_session_this_one_included_and_no_other_profiles()
    {
        using var here = factory.CreateProfileClient();
        var learnerId = await here.CreateProfileAsync();
        using var elsewhere = await SignedInAsync(learnerId);
        using var other = factory.CreateProfileClient();
        await other.CreateProfileAsync();

        using var response = await here.PostAsync("/api/profile/sessions/end-all");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Contains("expires=thu, 01 jan 1970", SetupContractTests.SessionCookieHeader(response), StringComparison.OrdinalIgnoreCase);
        Assert.False((await here.GetSessionAsync()).GetProperty("signedIn").GetBoolean());
        Assert.False((await elsewhere.GetSessionAsync()).GetProperty("signedIn").GetBoolean());
        Assert.True((await other.GetSessionAsync()).GetProperty("signedIn").GetBoolean());
    }

    [Theory]
    [InlineData("GET", "/api/profile/settings")]
    [InlineData("POST", "/api/profile/password")]
    [InlineData("POST", "/api/profile/recovery-codes")]
    [InlineData("POST", "/api/profile/sessions/end-all")]
    public async Task Signed_out_every_route_says_so(string method, string path)
    {
        using var client = factory.CreateProfileClient();

        using var response = await client.SendAsync(new HttpMethod(method), path, method == "GET" ? null : new { });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal("signed-out", await response.CodeAsync());
    }

    [Theory]
    [InlineData("/api/profile/password")]
    [InlineData("/api/profile/recovery-codes")]
    [InlineData("/api/profile/sessions/end-all")]
    public async Task Without_the_header_every_change_is_refused(string path)
    {
        using var client = factory.CreateProfileClient();
        await client.CreateProfileAsync();

        using var response = await client.PostAsync(path, new { password = ProfileClient.Password }, csrf: false);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("csrf", await response.CodeAsync());
    }

    private async Task<ProfileClient> SignedInAsync(string learnerId)
    {
        var client = factory.CreateProfileClient();
        using var response = await client.SignInAsync(learnerId, ProfileClient.Password);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        await client.GetSessionAsync();
        return client;
    }

    private static Task<HttpResponseMessage> ResetAsync(ProfileClient client, string learnerId, string recoveryCode) =>
        client.PostAsync("/api/recovery/code", new { learnerId, recoveryCode, newPassword = NewPassword, language = "en" });
}
