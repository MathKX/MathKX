using System.Net;
using MathKX.Profiles.Rules;
using Microsoft.EntityFrameworkCore;

namespace MathKX.Api.Tests;

/// <summary>
/// SC-002 for the ID, the password, and the session (specs/007): every case is refused, in every run.
/// </summary>
public sealed class RejectionTests(ProfilesApiFactory factory) : IClassFixture<ProfilesApiFactory>
{
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public async Task A_learner_id_alone_is_refused(string? password)
    {
        var learnerId = await NewProfileAsync();
        using var client = factory.CreateProfileClient();

        using var response = await client.SignInAsync(learnerId, password);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal("no-match", await response.CodeAsync());
        Assert.False((await client.GetSessionAsync()).GetProperty("signedIn").GetBoolean());
    }

    [Fact]
    public async Task A_wrong_password_is_refused()
    {
        var learnerId = await NewProfileAsync();
        using var client = factory.CreateProfileClient();

        using var response = await client.SignInAsync(learnerId, ProfileClient.Password + "x");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.False((await client.GetSessionAsync()).GetProperty("signedIn").GetBoolean());
    }

    [Fact]
    public async Task A_pending_setups_id_is_refused()
    {
        using var setup = factory.CreateProfileClient();
        var (learnerId, _, _) = await setup.PendingSetupAsync();
        using var client = factory.CreateProfileClient();

        using var response = await client.SignInAsync(learnerId, ProfileClient.Password);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal("no-match", await response.CodeAsync());
    }

    [Fact]
    public async Task A_deleted_sessions_cookie_is_refused()
    {
        using var client = factory.CreateProfileClient();
        await client.CreateProfileAsync();
        var token = await SessionTokenAsync(client);

        using var signOut = await client.SignOutAsync();
        Assert.Equal(HttpStatusCode.NoContent, signOut.StatusCode);

        Assert.False(await IsSignedInWithAsync(token));
    }

    [Fact]
    public async Task A_cookie_past_its_idle_limit_is_refused_and_its_session_ended()
    {
        using var client = factory.CreateProfileClient();
        var learnerId = await client.CreateProfileAsync(keep: false);
        var token = await SessionTokenAsync(client);
        Assert.True(await IsSignedInWithAsync(token));

        factory.Time.Advance(TimeSpan.FromMinutes(31));

        Assert.False(await IsSignedInWithAsync(token));
        Assert.True(LearnerId.TryParse(learnerId, out var id));
        Assert.Equal(0, await factory.ReadAsync(db => db.Sessions.CountAsync(s => db.Users.Any(p => p.Id == s.ProfileId && p.NormalizedUserName == id.Normalized))));
    }

    [Fact]
    public async Task A_made_up_cookie_is_refused()
    {
        Assert.False(await IsSignedInWithAsync(OpaqueToken.New()));
    }

    [Fact]
    public async Task A_token_in_a_form_field_without_the_header_is_refused()
    {
        using var client = factory.CreateProfileClient();
        await client.GetSessionAsync();

        using var form = new FormUrlEncodedContent(new Dictionary<string, string> { ["__RequestVerificationToken"] = client.Csrf! });
        using var response = await client.Http.PostAsync("/api/setups", form);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("csrf", await response.CodeAsync());
    }

    [Fact]
    public async Task A_guest_route_ignores_a_stale_session_cookie()
    {
        using var client = factory.CreateClient(new Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost"),
            HandleCookies = false,
        });
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/health");
        request.Headers.Add("Cookie", $"__Host-mkx-session={OpaqueToken.New()}");

        using var response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.False(response.Headers.Contains("Set-Cookie"));
    }

    private async Task<string> NewProfileAsync()
    {
        using var creator = factory.CreateProfileClient();
        return await creator.CreateProfileAsync();
    }

    /// <summary>The session token the client's cookie holds, read from the cookie jar the way a browser would send it.</summary>
    private static async Task<string> SessionTokenAsync(ProfileClient client)
    {
        using var response = await client.Http.GetAsync("/api/session");
        var cookie = response.RequestMessage!.Headers.GetValues("Cookie").Single();
        return cookie.Split(';', StringSplitOptions.TrimEntries)
            .Single(part => part.StartsWith("__Host-mkx-session=", StringComparison.Ordinal))["__Host-mkx-session=".Length..];
    }

    /// <summary>A browser that holds only this session cookie: is it signed in?</summary>
    private async Task<bool> IsSignedInWithAsync(string token)
    {
        using var client = factory.CreateClient(new Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost"),
            HandleCookies = false,
        });
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/session");
        request.Headers.Add("Cookie", $"__Host-mkx-session={token}");

        using var response = await client.SendAsync(request);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var body = System.Text.Json.JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        return body.RootElement.GetProperty("signedIn").GetBoolean();
    }
}
