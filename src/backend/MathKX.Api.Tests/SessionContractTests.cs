using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using MathKX.Profiles.Rules;
using Microsoft.EntityFrameworkCore;

namespace MathKX.Api.Tests;

/// <summary>
/// Sign-in, the session, and sign-out (specs/007 contracts/api.md, "Session" and "General rules"; US2; FR-006 to
/// FR-010, FR-027).
/// </summary>
public sealed class SessionContractTests(ProfilesApiFactory factory) : IClassFixture<ProfilesApiFactory>
{
    [Fact]
    public async Task Signed_out_the_session_says_so_and_gives_a_token()
    {
        using var client = factory.CreateProfileClient();

        var session = await client.GetSessionAsync();

        Assert.Equal("available", session.GetProperty("profiles").GetString());
        Assert.False(session.GetProperty("signedIn").GetBoolean());
        Assert.False(session.TryGetProperty("learnerId", out _));
        Assert.False(string.IsNullOrEmpty(client.Csrf));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Signing_in_sets_the_cookie_and_the_session_shows_the_learner(bool keep)
    {
        var learnerId = await NewProfileAsync();
        using var client = factory.CreateProfileClient();

        using var response = await client.SignInAsync(learnerId, ProfileClient.Password, keep);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(learnerId, body.GetProperty("learnerId").GetString());
        Assert.False(body.GetProperty("cancelledDeletion").GetBoolean());
        Assert.Equal(keep, SetupContractTests.SessionCookieHeader(response).Contains("max-age=", StringComparison.OrdinalIgnoreCase));

        var session = await client.GetSessionAsync();
        Assert.True(session.GetProperty("signedIn").GetBoolean());
        Assert.Equal(learnerId, session.GetProperty("learnerId").GetString());
        Assert.Equal(keep, session.GetProperty("kept").GetBoolean());
    }

    [Theory]
    [InlineData("lower")]
    [InlineData("spaced")]
    [InlineData("prototype")]
    public async Task An_id_in_another_accepted_form_signs_in(string form)
    {
        var learnerId = await NewProfileAsync();
        var symbols = learnerId[4..];
        var typed = form switch
        {
            "lower" => learnerId.ToLowerInvariant(),
            "spaced" => $"mkx {symbols[..4]} {symbols[4..]}",
            _ => $"MKX-{symbols[..4]}-{symbols[4..]}",
        };
        using var client = factory.CreateProfileClient();

        using var response = await client.SignInAsync(typed, ProfileClient.Password);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task A_wrong_id_and_a_wrong_password_get_the_same_answer_and_each_costs_one_password_check()
    {
        var learnerId = await NewProfileAsync();
        using var client = factory.CreateProfileClient();
        await client.GetSessionAsync();

        var checksBefore = factory.PasswordChecks;
        using var wrongId = await client.SignInAsync(LearnerId.New().Display, ProfileClient.Password);
        var checksAfterWrongId = factory.PasswordChecks;
        using var wrongPassword = await client.SignInAsync(learnerId, "riverplumtree");
        var checksAfterWrongPassword = factory.PasswordChecks;

        Assert.Equal(HttpStatusCode.Unauthorized, wrongId.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, wrongPassword.StatusCode);
        var wrongIdBody = await wrongId.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(Comparable(wrongIdBody), Comparable(await wrongPassword.Content.ReadFromJsonAsync<JsonElement>()));
        Assert.Equal("no-match", wrongIdBody.GetProperty("code").GetString());
        Assert.Equal(1, checksAfterWrongId - checksBefore);
        Assert.Equal(1, checksAfterWrongPassword - checksAfterWrongId);
    }

    [Fact]
    public async Task Signing_out_deletes_the_session_and_expires_the_cookie()
    {
        using var client = factory.CreateProfileClient();
        var learnerId = await client.CreateProfileAsync();
        var profileId = await ProfileIdAsync(learnerId);
        Assert.Equal(1, await factory.ReadAsync(db => db.Sessions.CountAsync(s => s.ProfileId == profileId)));

        using var response = await client.SignOutAsync();

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Contains("expires=thu, 01 jan 1970", SetupContractTests.SessionCookieHeader(response), StringComparison.OrdinalIgnoreCase);
        Assert.Equal(0, await factory.ReadAsync(db => db.Sessions.CountAsync(s => s.ProfileId == profileId)));
        Assert.False((await client.GetSessionAsync()).GetProperty("signedIn").GetBoolean());
    }

    [Fact]
    public async Task A_state_changing_request_without_the_header_is_refused()
    {
        var learnerId = await NewProfileAsync();
        using var client = factory.CreateProfileClient();
        await client.GetSessionAsync();

        using var signIn = await client.PostAsync("/api/session", new { learnerId, password = ProfileClient.Password, keep = false }, csrf: false);
        using var signOut = await client.SendAsync(HttpMethod.Delete, "/api/session", csrf: false);

        Assert.Equal(HttpStatusCode.BadRequest, signIn.StatusCode);
        Assert.Equal("csrf", await signIn.CodeAsync());
        Assert.Equal(HttpStatusCode.BadRequest, signOut.StatusCode);
        Assert.Equal("csrf", await signOut.CodeAsync());
    }

    [Fact]
    public async Task A_token_fetched_while_signed_out_fails_after_sign_in_and_a_fresh_one_works()
    {
        var learnerId = await NewProfileAsync();
        using var client = factory.CreateProfileClient();
        await client.GetSessionAsync();

        using var signIn = await client.SignInAsync(learnerId, ProfileClient.Password);
        Assert.Equal(HttpStatusCode.OK, signIn.StatusCode);

        using var withOldToken = await client.SignOutAsync();
        Assert.Equal(HttpStatusCode.BadRequest, withOldToken.StatusCode);
        Assert.Equal("csrf", await withOldToken.CodeAsync());

        await client.GetSessionAsync();
        using var withNewToken = await client.SignOutAsync();
        Assert.Equal(HttpStatusCode.NoContent, withNewToken.StatusCode);
    }

    [Fact]
    public async Task A_sign_in_updates_last_sign_in_and_clears_the_inactivity_notice()
    {
        var learnerId = await NewProfileAsync();
        var profileId = await ProfileIdAsync(learnerId);
        await factory.ReadAsync(db => db.Users.Where(p => p.Id == profileId)
            .ExecuteUpdateAsync(set => set.SetProperty(p => p.InactivityNoticeSentAt, factory.Time.GetUtcNow())));

        factory.Time.Advance(TimeSpan.FromDays(2));
        using var client = factory.CreateProfileClient();
        using var response = await client.SignInAsync(learnerId, ProfileClient.Password);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var profile = await factory.ReadAsync(db => db.Users.AsNoTracking().SingleAsync(p => p.Id == profileId));
        Assert.Equal(factory.Time.GetUtcNow(), profile.LastSignInAt);
        Assert.Null(profile.InactivityNoticeSentAt);
    }

    [Fact]
    public async Task Signing_in_again_on_the_same_browser_replaces_its_session()
    {
        using var client = factory.CreateProfileClient();
        var learnerId = await client.CreateProfileAsync();
        var profileId = await ProfileIdAsync(learnerId);

        using var response = await client.SignInAsync(learnerId, ProfileClient.Password);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(1, await factory.ReadAsync(db => db.Sessions.CountAsync(s => s.ProfileId == profileId)));
    }

    [Fact]
    public async Task With_profiles_on_a_guests_validation_sets_no_cookie_and_stores_nothing()
    {
        var rowsBefore = await RowCountsAsync();
        using var client = factory.CreateClient();

        using var response = await client.PostAsJsonAsync("/api/validations", new
        {
            identity = new { definitionId = "numbers.addition.within-10", version = 1, seed = "1" },
            artifact = new { kind = "integer", originalText = "7" },
        });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.False(response.Headers.Contains("Set-Cookie"));
        Assert.Equal(rowsBefore, await RowCountsAsync());
    }

    private async Task<string> NewProfileAsync()
    {
        using var creator = factory.CreateProfileClient();
        return await creator.CreateProfileAsync();
    }

    private Task<Guid> ProfileIdAsync(string learnerId)
    {
        Assert.True(LearnerId.TryParse(learnerId, out var id));
        return factory.ReadAsync(db => db.Users.Where(p => p.NormalizedUserName == id.Normalized).Select(p => p.Id).SingleAsync());
    }

    private Task<string> RowCountsAsync() => factory.ReadAsync(async db =>
        $"{await db.Users.CountAsync()} {await db.Sessions.CountAsync()} {await db.PendingSetups.CountAsync()} {await db.RecoveryCodes.CountAsync()}");

    /// <summary>The problem without its trace ID, which differs per request.</summary>
    private static string Comparable(JsonElement problem) => string.Join(
        "|",
        problem.EnumerateObject().Where(p => p.Name != "traceId").Select(p => $"{p.Name}={p.Value.GetRawText()}"));
}
