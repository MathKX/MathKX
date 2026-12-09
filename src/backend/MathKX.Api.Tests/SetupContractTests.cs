using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.RegularExpressions;
using MathKX.Profiles.Rules;
using MathKX.Profiles.Storage;
using Microsoft.EntityFrameworkCore;

namespace MathKX.Api.Tests;

/// <summary>
/// Setup without email (specs/007 contracts/api.md, "Setup"; US1; FR-001 to FR-005). Step 1 stores nothing until a
/// password is accepted, and confirming creates the profile, its codes, and the session together or not at all.
/// </summary>
public sealed partial class SetupContractTests(ProfilesApiFactory factory) : IClassFixture<ProfilesApiFactory>
{
    [Fact]
    public async Task An_offer_shows_the_id_and_stores_nothing()
    {
        using var client = factory.CreateProfileClient();

        var (learnerId, offer) = await client.OfferAsync();

        Assert.Matches(LearnerIdShape(), learnerId);
        Assert.False(string.IsNullOrEmpty(offer));
        Assert.False(await IsReservedAsync(learnerId));
    }

    [Theory]
    [InlineData("plumtre", "too-short")]
    [InlineData("PASSWORD1", "too-common")]
    public async Task A_refused_password_stores_nothing_and_the_same_offer_can_try_again(string password, string code)
    {
        using var client = factory.CreateProfileClient();
        var (learnerId, offer) = await client.OfferAsync();

        using var refused = await client.PostAsync("/api/setups/password", new { offer, password });

        Assert.Equal(HttpStatusCode.BadRequest, refused.StatusCode);
        Assert.Equal(code, await refused.CodeAsync());
        Assert.False(await IsReservedAsync(learnerId));

        using var accepted = await client.PostAsync("/api/setups/password", new { offer, password = ProfileClient.Password });
        Assert.Equal(HttpStatusCode.Created, accepted.StatusCode);
        Assert.True(await IsReservedAsync(learnerId));
    }

    [Fact]
    public async Task An_accepted_password_makes_one_pending_setup_with_ten_codes()
    {
        using var client = factory.CreateProfileClient();

        var (learnerId, setupToken, codes) = await client.PendingSetupAsync();

        Assert.False(string.IsNullOrEmpty(setupToken));
        Assert.Equal(10, codes.Distinct().Count());
        Assert.All(codes, code => Assert.Matches(CodeShape(), code));
        Assert.Equal(1, await factory.ReadAsync(db => db.PendingSetups.CountAsync(s => s.NormalizedUserName == Normalized(learnerId))));
        Assert.Equal(0, await factory.ReadAsync(db => db.Users.CountAsync(p => p.NormalizedUserName == Normalized(learnerId))));
    }

    [Fact]
    public async Task An_offer_older_than_an_hour_has_expired()
    {
        using var client = factory.CreateProfileClient();
        var (learnerId, offer) = await client.OfferAsync();

        factory.Time.Advance(TimeSpan.FromMinutes(61));
        using var response = await client.PostAsync("/api/setups/password", new { offer, password = ProfileClient.Password });

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("setup-expired", await response.CodeAsync());
        Assert.False(await IsReservedAsync(learnerId));
    }

    [Fact]
    public async Task An_offer_whose_id_was_taken_meanwhile_gets_a_new_offer()
    {
        using var client = factory.CreateProfileClient();
        var (learnerId, offer) = await client.OfferAsync();
        await factory.ReadAsync(async db =>
        {
            db.PendingSetups.Add(new PendingSetupRow
            {
                Id = Guid.NewGuid(),
                TokenHash = OpaqueToken.Hash(OpaqueToken.New())!,
                NormalizedUserName = Normalized(learnerId),
                PasswordHash = "taken",
                RecoverySalt = [1],
                RecoveryDigests = [[1]],
                CreatedAt = factory.Time.GetUtcNow(),
            });
            return await db.SaveChangesAsync();
        });

        using var response = await client.PostAsync("/api/setups/password", new { offer, password = ProfileClient.Password });

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("id-taken", body.GetProperty("code").GetString());
        var newId = body.GetProperty("learnerId").GetString()!;
        Assert.Matches(LearnerIdShape(), newId);
        Assert.NotEqual(learnerId, newId);

        using var retried = await client.PostAsync("/api/setups/password", new { offer = body.GetProperty("offer").GetString(), password = ProfileClient.Password });
        Assert.Equal(HttpStatusCode.Created, retried.StatusCode);
        Assert.True(await IsReservedAsync(newId));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Confirming_creates_the_profile_its_codes_and_a_session_and_signs_in(bool keep)
    {
        using var client = factory.CreateProfileClient();
        var (learnerId, setupToken, _) = await client.PendingSetupAsync();

        using var response = await client.PostAsync("/api/setups/confirm", new { setupToken, keep });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(learnerId, body.GetProperty("learnerId").GetString());

        var cookie = SessionCookieHeader(response);
        Assert.Contains("secure", cookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("httponly", cookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("samesite=lax", cookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("path=/", cookie, StringComparison.OrdinalIgnoreCase);
        Assert.Equal(keep, cookie.Contains("max-age=", StringComparison.OrdinalIgnoreCase));

        var profile = await factory.ReadAsync(db => db.Users.SingleAsync(p => p.NormalizedUserName == Normalized(learnerId)));
        Assert.Equal(learnerId, profile.UserName);
        Assert.Null(profile.Email);
        Assert.Null(profile.VerifiedEmail);
        Assert.Equal(10, await factory.ReadAsync(db => db.RecoveryCodes.CountAsync(c => c.ProfileId == profile.Id && c.UsedAt == null)));
        var session = await factory.ReadAsync(db => db.Sessions.SingleAsync(s => s.ProfileId == profile.Id));
        Assert.Equal(keep, session.Kept);
        Assert.False(await factory.ReadAsync(db => db.PendingSetups.AnyAsync(s => s.NormalizedUserName == Normalized(learnerId))));

        var signedIn = await client.GetSessionAsync();
        Assert.True(signedIn.GetProperty("signedIn").GetBoolean());
        Assert.Equal(learnerId, signedIn.GetProperty("learnerId").GetString());
        Assert.Equal(keep, signedIn.GetProperty("kept").GetBoolean());
    }

    [Fact]
    public async Task A_setup_is_confirmed_once()
    {
        using var client = factory.CreateProfileClient();
        var (_, setupToken, _) = await client.PendingSetupAsync();

        using var first = await client.PostAsync("/api/setups/confirm", new { setupToken, keep = false });
        await client.GetSessionAsync();
        using var second = await client.PostAsync("/api/setups/confirm", new { setupToken, keep = false });

        Assert.Equal(HttpStatusCode.OK, first.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, second.StatusCode);
        Assert.Equal("setup-expired", await second.CodeAsync());
    }

    [Fact]
    public async Task A_confirmation_that_fails_part_way_leaves_nothing_behind()
    {
        using var client = factory.CreateProfileClient();
        var (learnerId, setupToken, _) = await client.PendingSetupAsync();
        var sessionsBefore = await factory.ReadAsync(db => db.Sessions.CountAsync());
        var codesBefore = await factory.ReadAsync(db => db.RecoveryCodes.CountAsync());

        factory.AfterProfileCreated = () => throw new InvalidOperationException("Failing after the profile insert, as the test asks.");
        try
        {
            using var failed = await client.PostAsync("/api/setups/confirm", new { setupToken, keep = false });
            Assert.Equal(HttpStatusCode.InternalServerError, failed.StatusCode);
        }
        finally
        {
            factory.AfterProfileCreated = null;
        }

        Assert.False(await factory.ReadAsync(db => db.Users.AnyAsync(p => p.NormalizedUserName == Normalized(learnerId))));
        Assert.Equal(codesBefore, await factory.ReadAsync(db => db.RecoveryCodes.CountAsync()));
        Assert.Equal(sessionsBefore, await factory.ReadAsync(db => db.Sessions.CountAsync()));
        Assert.True(await IsReservedAsync(learnerId));
        Assert.False((await client.GetSessionAsync()).GetProperty("signedIn").GetBoolean());

        // Nothing was half-done, so the same setup can still be confirmed.
        using var retried = await client.PostAsync("/api/setups/confirm", new { setupToken, keep = false });
        Assert.Equal(HttpStatusCode.OK, retried.StatusCode);
    }

    [Fact]
    public async Task A_setup_older_than_24_hours_cannot_be_confirmed_or_signed_in_to()
    {
        using var client = factory.CreateProfileClient();
        var (learnerId, setupToken, _) = await client.PendingSetupAsync();

        factory.Time.Advance(TimeSpan.FromHours(24) + TimeSpan.FromSeconds(1));
        using var confirm = await client.PostAsync("/api/setups/confirm", new { setupToken, keep = false });
        using var signIn = await client.SignInAsync(learnerId, ProfileClient.Password);

        Assert.Equal(HttpStatusCode.NotFound, confirm.StatusCode);
        Assert.Equal("setup-expired", await confirm.CodeAsync());
        Assert.Equal(HttpStatusCode.Unauthorized, signIn.StatusCode);
        Assert.Equal("no-match", await signIn.CodeAsync());
        Assert.False(await factory.ReadAsync(db => db.Users.AnyAsync(p => p.NormalizedUserName == Normalized(learnerId))));
    }

    [Fact]
    public async Task Every_setup_route_needs_the_anti_forgery_header()
    {
        using var client = factory.CreateProfileClient();

        using var offer = await client.PostAsync("/api/setups", csrf: false);
        using var password = await client.PostAsync("/api/setups/password", new { offer = "x", password = ProfileClient.Password }, csrf: false);
        using var confirm = await client.PostAsync("/api/setups/confirm", new { setupToken = "x", keep = false }, csrf: false);

        foreach (var response in new[] { offer, password, confirm })
        {
            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
            Assert.Equal("csrf", await response.CodeAsync());
        }
    }

    [Fact]
    public async Task Twenty_offers_an_hour_from_one_address_then_too_many_tries()
    {
        using var client = factory.CreateProfileClient();
        for (var i = 0; i < 20; i++)
        {
            await client.OfferAsync();
        }

        using var refused = await client.PostAsync("/api/setups");
        Assert.Equal((HttpStatusCode)429, refused.StatusCode);
        Assert.Equal("too-many-tries", await refused.CodeAsync());

        using var other = factory.CreateProfileClient();
        await other.OfferAsync();
    }

    [Fact]
    public async Task A_new_offer_after_id_taken_counts_against_the_hourly_limit()
    {
        using var client = factory.CreateProfileClient();
        var (_, offer) = await client.OfferAsync();
        using (var accepted = await client.PostAsync("/api/setups/password", new { offer, password = ProfileClient.Password }))
        {
            Assert.Equal(HttpStatusCode.Created, accepted.StatusCode);
        }

        // The same offer again: its ID is now taken, and the new offer is the address's second this hour.
        using (var taken = await client.PostAsync("/api/setups/password", new { offer, password = ProfileClient.Password }))
        {
            Assert.Equal(HttpStatusCode.Conflict, taken.StatusCode);
        }

        for (var i = 2; i < 20; i++)
        {
            await client.OfferAsync();
        }

        var pending = await factory.ReadAsync(db => db.PendingSetups.CountAsync());
        using var refused = await client.PostAsync("/api/setups/password", new { offer, password = ProfileClient.Password });

        Assert.Equal((HttpStatusCode)429, refused.StatusCode);
        Assert.Equal("too-many-tries", await refused.CodeAsync());
        Assert.Equal(pending, await factory.ReadAsync(db => db.PendingSetups.CountAsync()));
    }

    internal static string SessionCookieHeader(HttpResponseMessage response) =>
        Assert.Single(response.Headers.GetValues("Set-Cookie"), value => value.StartsWith("__Host-mkx-session=", StringComparison.Ordinal));

    private static string Normalized(string learnerId) => LearnerId.TryParse(learnerId, out var id) ? id.Normalized : learnerId;

    private Task<bool> IsReservedAsync(string learnerId) =>
        factory.ReadAsync(db => db.PendingSetups.AnyAsync(s => s.NormalizedUserName == Normalized(learnerId)));

    [GeneratedRegex("^MKX-[23456789ABCDEFGHJKMNPQRSTUVWXYZ]{8}$")]
    private static partial Regex LearnerIdShape();

    [GeneratedRegex("^[23456789ABCDEFGHJKMNPQRSTUVWXYZ]{5}-[23456789ABCDEFGHJKMNPQRSTUVWXYZ]{5}$")]
    private static partial Regex CodeShape();
}
