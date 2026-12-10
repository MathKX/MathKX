using System.Net;
using MathKX.Profiles.Rules;
using MathKX.Profiles.Storage;
using Microsoft.EntityFrameworkCore;

namespace MathKX.Api.Tests;

/// <summary>
/// Requests that overlap (specs/007 FR-003, FR-007, FR-008): the throttle holds for tries that run at once, sign-ins
/// to one profile from several devices all succeed, and a browser that signs in again keeps working.
/// </summary>
public sealed class ConcurrencyTests(ProfilesApiFactory factory) : IClassFixture<ProfilesApiFactory>
{
    [Fact]
    public async Task Wrong_passwords_sent_at_once_on_one_id_check_no_more_passwords_than_the_limit()
    {
        var learnerId = await NewProfileAsync();
        var clients = Enumerable.Range(0, 30).Select(_ => factory.CreateProfileClient()).ToArray();
        foreach (var client in clients)
        {
            await client.GetSessionAsync();
        }

        var before = factory.PasswordChecks;
        var responses = await Task.WhenAll(clients.Select(client => client.SignInAsync(learnerId, "not the password")));

        Assert.True(factory.PasswordChecks - before <= FailureThrottle.IdLimit, $"{factory.PasswordChecks - before} passwords were checked.");
        Assert.All(responses, response => Assert.Contains(response.StatusCode, new[] { HttpStatusCode.Unauthorized, (HttpStatusCode)429 }));
        DisposeAll(responses, clients);
    }

    [Fact]
    public async Task Sign_ins_to_one_profile_from_many_devices_at_once_all_succeed()
    {
        var learnerId = await NewProfileAsync();
        var clients = Enumerable.Range(0, 8).Select(_ => factory.CreateProfileClient()).ToArray();
        foreach (var client in clients)
        {
            await client.GetSessionAsync();
        }

        var responses = await Task.WhenAll(clients.Select(client => client.SignInAsync(learnerId, ProfileClient.Password)));

        Assert.All(responses, response => Assert.Equal(HttpStatusCode.OK, response.StatusCode));
        DisposeAll(responses, clients);
    }

    [Fact]
    public async Task A_signed_in_browser_signs_in_again_after_a_minute()
    {
        using var client = factory.CreateProfileClient();
        var learnerId = await client.CreateProfileAsync();
        factory.Time.Advance(TimeSpan.FromMinutes(2));

        using var response = await client.SignInAsync(learnerId, ProfileClient.Password);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var session = await client.GetSessionAsync();
        Assert.True(session.GetProperty("signedIn").GetBoolean());
    }

    [Fact]
    public async Task A_pending_setup_whose_id_became_a_profile_has_expired_instead_of_failing()
    {
        using var client = factory.CreateProfileClient();
        var (learnerId, setupToken, _) = await client.PendingSetupAsync();
        Assert.True(LearnerId.TryParse(learnerId, out var id));
        await factory.ReadAsync(db =>
        {
            db.Users.Add(new Profile
            {
                Id = Guid.NewGuid(),
                UserName = id.Display,
                NormalizedUserName = id.Normalized,
                SecurityStamp = Guid.NewGuid().ToString(),
                CreatedAt = factory.Time.GetUtcNow(),
                LastSignInAt = factory.Time.GetUtcNow(),
            });
            return db.SaveChangesAsync();
        });

        using var response = await client.PostAsync("/api/setups/confirm", new { setupToken, keep = false });

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("setup-expired", await response.CodeAsync());
        Assert.Equal(1, await factory.ReadAsync(db => db.Users.CountAsync(p => p.NormalizedUserName == id.Normalized)));
    }

    private async Task<string> NewProfileAsync()
    {
        using var creator = factory.CreateProfileClient();
        return await creator.CreateProfileAsync();
    }

    private static void DisposeAll(IEnumerable<HttpResponseMessage> responses, IEnumerable<ProfileClient> clients)
    {
        foreach (var response in responses)
        {
            response.Dispose();
        }

        foreach (var client in clients)
        {
            client.Dispose();
        }
    }
}
