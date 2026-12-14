using System.Net;
using MathKX.Profiles.Rules;
using MathKX.Profiles.Storage;
using Microsoft.EntityFrameworkCore;

namespace MathKX.Api.Tests;

/// <summary>A reset with a recovery code (specs/007 contracts/api.md, "Recovery"; US3 scenarios 1 and 6, FR-013, FR-016, SC-002).</summary>
public sealed class RecoveryCodeTests(ProfilesApiFactory factory) : IClassFixture<ProfilesApiFactory>
{
    private const string NewPassword = "orchardlantern";

    [Fact]
    public async Task An_unused_code_sets_the_password_and_ends_every_session_the_callers_included()
    {
        using var here = factory.CreateProfileClient();
        var (learnerId, codes) = await here.CreateProfileWithCodesAsync();
        using var elsewhere = factory.CreateProfileClient();
        using (var signIn = await elsewhere.SignInAsync(learnerId, ProfileClient.Password))
        {
            Assert.Equal(HttpStatusCode.OK, signIn.StatusCode);
        }

        var before = await ProfileAsync(learnerId);

        using var response = await ResetAsync(here, learnerId, codes[3]);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        var after = await ProfileAsync(learnerId);
        Assert.NotEqual(before.SecurityStamp, after.SecurityStamp);
        Assert.NotEqual(before.PasswordHash, after.PasswordHash);
        Assert.False((await here.GetSessionAsync()).GetProperty("signedIn").GetBoolean());
        Assert.False((await elsewhere.GetSessionAsync()).GetProperty("signedIn").GetBoolean());
        var used = await factory.ReadAsync(db => db.RecoveryCodes.AsNoTracking().Where(c => c.ProfileId == after.Id && c.UsedAt != null).ToListAsync());
        Assert.Equal((short)3, Assert.Single(used).Slot);

        using var withOld = await here.SignInAsync(learnerId, ProfileClient.Password);
        Assert.Equal(HttpStatusCode.Unauthorized, withOld.StatusCode);
        using var withNew = await here.SignInAsync(learnerId, NewPassword);
        Assert.Equal(HttpStatusCode.OK, withNew.StatusCode);
    }

    [Fact]
    public async Task A_code_works_in_any_form_it_is_typed_in()
    {
        var (learnerId, codes) = await NewProfileAsync();
        using var client = factory.CreateProfileClient();

        using var response = await ResetAsync(client, learnerId.ToLowerInvariant(), $" {codes[0].ToLowerInvariant().Replace("-", " ", StringComparison.Ordinal)} ");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    }

    [Theory]
    [InlineData("used code")]
    [InlineData("another profile's code")]
    [InlineData("wrong ID")]
    [InlineData("wrong code")]
    [InlineData("not a code")]
    [InlineData("no code")]
    public async Task What_does_not_match_gets_the_same_answer_and_changes_nothing(string attempt)
    {
        var (learnerId, codes) = await NewProfileAsync();
        var (_, otherCodes) = await NewProfileAsync();
        using var client = factory.CreateProfileClient();
        if (attempt == "used code")
        {
            using var first = await ResetAsync(client, learnerId, codes[0], "firstnewpassword");
            Assert.Equal(HttpStatusCode.NoContent, first.StatusCode);
        }

        var before = await ProfileAsync(learnerId);
        var (id, code) = attempt switch
        {
            "used code" => (learnerId, codes[0]),
            "another profile's code" => (learnerId, otherCodes[0]),
            "wrong ID" => (LearnerId.New().Display, codes[0]),
            "wrong code" => (learnerId, "22222-22222"),
            "not a code" => (learnerId, "hello"),
            _ => (learnerId, (string?)null),
        };

        using var response = await ResetAsync(client, id, code);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("no-match", await response.CodeAsync());
        var after = await ProfileAsync(learnerId);
        Assert.Equal((before.PasswordHash, before.SecurityStamp), (after.PasswordHash, after.SecurityStamp));
        Assert.Equal(attempt == "used code" ? 9 : 10, await UnusedAsync(after.Id));
    }

    [Theory]
    [InlineData("short", "too-short")]
    [InlineData("PASSWORD1", "too-common")]
    public async Task A_refused_password_does_not_use_up_the_code(string password, string code)
    {
        var (learnerId, codes) = await NewProfileAsync();
        using var client = factory.CreateProfileClient();

        using var refused = await ResetAsync(client, learnerId, codes[0], password);
        using var accepted = await ResetAsync(client, learnerId, codes[0]);

        Assert.Equal(HttpStatusCode.BadRequest, refused.StatusCode);
        Assert.Equal(code, await refused.CodeAsync());
        Assert.Equal(HttpStatusCode.NoContent, accepted.StatusCode);
    }

    [Fact]
    public async Task Wrong_codes_are_slowed_from_any_address_together_with_sign_ins_and_the_right_one_works_after_the_wait()
    {
        var (learnerId, codes) = await NewProfileAsync();
        using var client = factory.CreateProfileClient();
        using (var signIn = await client.SignInAsync(learnerId, "not the password"))
        {
            Assert.Equal(HttpStatusCode.Unauthorized, signIn.StatusCode);
        }

        for (var i = 1; i < FailureThrottle.IdLimit; i++)
        {
            using var wrong = await ResetAsync(client, learnerId, "22222-22222", address: ProfileClient.NewAddress());
            Assert.Equal(HttpStatusCode.BadRequest, wrong.StatusCode);
        }

        using var blocked = await ResetAsync(client, learnerId, codes[0], address: ProfileClient.NewAddress());
        Assert.Equal((HttpStatusCode)429, blocked.StatusCode);
        Assert.Equal("too-many-tries", await blocked.CodeAsync());

        factory.Time.Advance(FailureThrottle.Wait);
        using var after = await ResetAsync(client, learnerId, codes[0]);
        Assert.Equal(HttpStatusCode.NoContent, after.StatusCode);
    }

    [Fact]
    public async Task One_code_sent_twice_at_once_resets_once()
    {
        var (learnerId, codes) = await NewProfileAsync();
        var clients = Enumerable.Range(0, 4).Select(_ => factory.CreateProfileClient()).ToArray();
        foreach (var client in clients)
        {
            await client.GetSessionAsync();
        }

        var responses = await Task.WhenAll(clients.Select((client, i) => ResetAsync(client, learnerId, codes[0], $"orchardlantern{i}")));

        var winner = Assert.Single(Enumerable.Range(0, 4), i => responses[i].StatusCode == HttpStatusCode.NoContent);
        using var signIn = await clients[0].SignInAsync(learnerId, $"orchardlantern{winner}");
        Assert.Equal(HttpStatusCode.OK, signIn.StatusCode);
        Assert.Equal(9, await UnusedAsync((await ProfileAsync(learnerId)).Id));
        foreach (var disposable in responses.Concat<IDisposable>(clients))
        {
            disposable.Dispose();
        }
    }

    /// <summary>Whoever knows the old password must not get a session that the reset does not see (FR-016).</summary>
    [Fact]
    public async Task A_sign_in_with_the_old_password_that_overlaps_a_reset_gets_no_session()
    {
        var (learnerId, codes) = await NewProfileAsync();
        using var owner = factory.CreateProfileClient();
        await owner.GetSessionAsync();
        using var other = factory.CreateProfileClient();
        await other.GetSessionAsync();
        HttpStatusCode? reset = null;
        factory.AfterNextPasswordCheck = () => reset = Task.Run(async () =>
        {
            using var response = await ResetAsync(owner, learnerId, codes[0]);
            return response.StatusCode;
        }).GetAwaiter().GetResult();

        using var signIn = await other.SignInAsync(learnerId, ProfileClient.Password);

        Assert.Equal(HttpStatusCode.NoContent, reset);
        Assert.Equal(HttpStatusCode.Unauthorized, signIn.StatusCode);
        var profile = await ProfileAsync(learnerId);
        Assert.Equal(0, await factory.ReadAsync(db => db.Sessions.CountAsync(s => s.ProfileId == profile.Id)));
    }

    [Fact]
    public async Task A_profile_whose_deletion_was_asked_for_is_hidden()
    {
        var (learnerId, codes) = await NewProfileAsync();
        var profile = await ProfileAsync(learnerId);
        await factory.ReadAsync(db => db.Users.Where(p => p.Id == profile.Id)
            .ExecuteUpdateAsync(set => set.SetProperty(p => p.DeletionRequestedAt, factory.Time.GetUtcNow())));
        using var client = factory.CreateProfileClient();

        using var response = await ResetAsync(client, learnerId, codes[0]);

        Assert.Equal("no-match", await response.CodeAsync());
    }

    [Fact]
    public async Task Without_the_header_it_is_refused()
    {
        using var client = factory.CreateProfileClient();

        using var response = await client.PostAsync("/api/recovery/code", new { }, csrf: false);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("csrf", await response.CodeAsync());
    }

    private static Task<HttpResponseMessage> ResetAsync(ProfileClient client, string learnerId, string? recoveryCode, string newPassword = NewPassword, string? address = null) =>
        client.PostAsync("/api/recovery/code", new { learnerId, recoveryCode, newPassword, language = "nb" }, address: address);

    private async Task<(string LearnerId, string[] Codes)> NewProfileAsync()
    {
        using var creator = factory.CreateProfileClient();
        return await creator.CreateProfileWithCodesAsync();
    }

    private Task<Profile> ProfileAsync(string learnerId)
    {
        Assert.True(LearnerId.TryParse(learnerId, out var id));
        return factory.ReadAsync(db => db.Users.AsNoTracking().SingleAsync(p => p.NormalizedUserName == id.Normalized));
    }

    private Task<int> UnusedAsync(Guid profileId) => factory.ReadAsync(db => db.RecoveryCodes.CountAsync(c => c.ProfileId == profileId && c.UsedAt == null));
}
