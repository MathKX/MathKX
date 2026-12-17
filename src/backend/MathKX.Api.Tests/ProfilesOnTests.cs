using System.Net;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;

namespace MathKX.Api.Tests;

/// <summary>
/// With <c>ConnectionStrings:Profiles</c>, the service migrates its database before it answers, and says profiles
/// are available (specs/007 research R6). Later slices add the routes.
/// </summary>
public sealed class ProfilesOnTests(ProfilesApiFactory factory) : IClassFixture<ProfilesApiFactory>
{
    [Fact]
    public async Task The_service_migrates_at_start_and_says_profiles_are_available()
    {
        // As App Service forwards it: plain http, with the front end's X-Forwarded-Proto.
        using var client = factory.CreateClient();
        client.DefaultRequestHeaders.Add("X-Forwarded-Proto", "https");
        using var response = await client.GetAsync("/api/session");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains(response.Headers.GetValues("Set-Cookie"), cookie => cookie.StartsWith("__Host-mkx-csrf=", StringComparison.Ordinal));
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal("available", body.RootElement.GetProperty("profiles").GetString());
        Assert.True(body.RootElement.GetProperty("emailOffered").GetBoolean());
        Assert.False(body.RootElement.GetProperty("signedIn").GetBoolean());

        Assert.Empty(await factory.ReadAsync(db => db.Database.GetPendingMigrationsAsync()));
        Assert.Equal(0, await factory.ReadAsync(db => db.Users.CountAsync()));
    }

    [Fact]
    public async Task Guest_routes_are_unchanged()
    {
        using var client = factory.CreateClient();
        using var response = await client.GetAsync("/api/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.False(response.Headers.Contains("Set-Cookie"));
    }
}
