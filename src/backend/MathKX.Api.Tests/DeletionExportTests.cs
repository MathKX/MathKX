using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Nodes;
using MathKX.Profiles.Mail;
using Microsoft.EntityFrameworkCore;
using static MathKX.Api.Tests.GuestRecords;

namespace MathKX.Api.Tests;

/// <summary>
/// "Delete my profile" and "Download my work" (specs/007 contracts/api.md, "Settings"; FR-031, FR-033; US5 scenarios 6 and
/// 7). The hourly sweep runs only where a test says so (R9).
/// </summary>
public sealed class DeletionExportTests(ProfilesApiFactory factory) : IClassFixture<ProfilesApiFactory>
{
    private const string NewPassword = "orchardlantern";
    private static readonly TimeSpan Grace = TimeSpan.FromDays(7);
    private static readonly TimeSpan Tick = TimeSpan.FromSeconds(1);

    [Theory]
    [InlineData("not the password")]
    [InlineData(null)]
    public async Task Deletion_needs_the_password(string? password)
    {
        using var client = factory.CreateProfileClient();
        var learnerId = await client.CreateProfileAsync();

        using var response = await client.PostAsync("/api/profile/deletion", new { password });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("no-match", await response.CodeAsync());
        Assert.Null((await factory.ProfileAsync(learnerId)).DeletionRequestedAt);
        Assert.True((await client.GetSessionAsync()).GetProperty("signedIn").GetBoolean());
    }

    [Fact]
    public async Task Deletion_needs_a_session_and_the_anti_forgery_token_and_the_download_a_session()
    {
        using var client = factory.CreateProfileClient();
        using var signedOut = await client.PostAsync("/api/profile/deletion", new { password = ProfileClient.Password });
        using var export = await client.Http.GetAsync("/api/profile/export");
        Assert.Equal(HttpStatusCode.Unauthorized, signedOut.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, export.StatusCode);

        var learnerId = await client.CreateProfileAsync();
        using var withoutToken = await client.PostAsync("/api/profile/deletion", new { password = ProfileClient.Password }, csrf: false);
        Assert.Equal("csrf", await withoutToken.CodeAsync());
        Assert.Null((await factory.ProfileAsync(learnerId)).DeletionRequestedAt);
    }

    [Fact]
    public async Task Deletion_ends_every_session_and_hides_the_profile()
    {
        using var here = factory.CreateProfileClient();
        var learnerId = await here.CreateProfileAsync();
        using var elsewhere = factory.CreateProfileClient();
        (await elsewhere.SignInAsync(learnerId, ProfileClient.Password, keep: true)).Dispose();

        using (var response = await DeleteAsync(here))
        {
            Assert.Contains(response.Headers.GetValues("Set-Cookie"), cookie => cookie.StartsWith("__Host-mkx-session=;", StringComparison.Ordinal));
        }

        foreach (var client in new[] { here, elsewhere })
        {
            Assert.False((await client.GetSessionAsync()).GetProperty("signedIn").GetBoolean());
            foreach (var path in new[] { "/api/profile/record", "/api/profile/settings", "/api/profile/export" })
            {
                using var hidden = await client.Http.GetAsync(path);
                Assert.Equal(HttpStatusCode.Unauthorized, hidden.StatusCode);
            }
        }
    }

    [Fact]
    public async Task A_sign_in_within_7_days_cancels_the_deletion_says_so_once_and_finds_the_work()
    {
        using var client = factory.CreateProfileClient();
        var learnerId = await client.CreateProfileAsync();
        await ImportAsync(client, "d1");
        (await DeleteAsync(client)).Dispose();

        factory.Time.Advance(Grace - Tick);
        await factory.SweepAsync();

        using (var wrong = await client.SignInAsync(learnerId, "not the password"))
        {
            Assert.Equal(HttpStatusCode.Unauthorized, wrong.StatusCode);
        }

        Assert.NotNull((await factory.ProfileAsync(learnerId)).DeletionRequestedAt);
        Assert.True(await CancelledAsync(client, learnerId, ProfileClient.Password));
        Assert.Null((await factory.ProfileAsync(learnerId)).DeletionRequestedAt);
        Assert.Equal("d1", (string?)Assert.Single((await RecordAsync(client))["deliveries"]!.AsArray())!["id"]);
        Assert.False(await CancelledAsync(client, learnerId, ProfileClient.Password));

        factory.Time.Advance(Grace);
        await factory.SweepAsync();
        Assert.NotNull(await factory.ProfileAsync(learnerId));
    }

    [Fact]
    public async Task After_7_days_every_way_in_is_closed_before_any_sweep_and_the_sweep_deletes_the_rows()
    {
        using var client = factory.CreateProfileClient();
        var (learnerId, codes) = await client.CreateProfileWithCodesAsync();
        var address = EmailSteps.NewAddress();
        await factory.AddVerifiedEmailAsync(client, address);
        await ImportAsync(client, "d1");
        var id = (await factory.ProfileAsync(learnerId)).Id;
        (await DeleteAsync(client)).Dispose();
        var sent = (await factory.MailAsync()).Count;

        factory.Time.Advance(Grace);

        using (var signIn = await client.SignInAsync(learnerId, ProfileClient.Password))
        {
            Assert.Equal(HttpStatusCode.Unauthorized, signIn.StatusCode);
            Assert.Equal("no-match", await signIn.CodeAsync());
        }

        using (var reset = await ResetByCodeAsync(client, learnerId, codes[0]))
        {
            Assert.Equal("no-match", await reset.CodeAsync());
        }

        (await client.PostAsync("/api/recovery/email-code", new { learnerId })).Dispose();
        (await client.PostAsync("/api/recovery/forgotten-id", new { address })).Dispose();
        Assert.Equal(sent, (await factory.MailAsync()).Count);
        Assert.NotNull((await factory.ProfileAsync(learnerId)).DeletionRequestedAt); // not cancelled, and still there

        await factory.SweepAsync();

        Assert.False(await factory.ReadAsync(db => db.Users.AnyAsync(p => p.Id == id)));
        Assert.False(await factory.ReadAsync(db => db.Deliveries.AnyAsync(d => d.ProfileId == id)));
        Assert.False(await factory.ReadAsync(db => db.RecoveryCodes.AnyAsync(c => c.ProfileId == id)));
        using var after = await client.SignInAsync(learnerId, ProfileClient.Password);
        Assert.Equal("no-match", await after.CodeAsync());
    }

    [Fact]
    public async Task A_learner_whose_password_someone_else_changed_can_still_stop_the_deletion()
    {
        using var other = factory.CreateProfileClient(); // knows the password
        var (learnerId, codes) = await other.CreateProfileWithCodesAsync();
        using (var changed = await other.PostAsync("/api/profile/password", new { currentPassword = ProfileClient.Password, newPassword = "someoneelses" }))
        {
            Assert.Equal(HttpStatusCode.NoContent, changed.StatusCode);
        }

        (await DeleteAsync(other, "someoneelses")).Dispose();
        factory.Time.Advance(TimeSpan.FromDays(6));
        using var learner = factory.CreateProfileClient();

        using (var reset = await ResetByCodeAsync(learner, learnerId, codes[0]))
        {
            Assert.Equal(HttpStatusCode.NoContent, reset.StatusCode);
        }

        // The reset alone cancels nothing: the sign-in does, and tells the learner.
        Assert.NotNull((await factory.ProfileAsync(learnerId)).DeletionRequestedAt);
        Assert.True(await CancelledAsync(learner, learnerId, NewPassword));
        using var withTheirs = await other.SignInAsync(learnerId, "someoneelses");
        Assert.Equal(HttpStatusCode.Unauthorized, withTheirs.StatusCode);
    }

    [Fact]
    public async Task In_the_grace_both_ways_by_email_work_too()
    {
        using var client = factory.CreateProfileClient();
        var learnerId = await client.CreateProfileAsync();
        var address = EmailSteps.NewAddress();
        await factory.AddVerifiedEmailAsync(client, address);
        (await DeleteAsync(client)).Dispose();

        (await client.PostAsync("/api/recovery/email-code", new { learnerId })).Dispose();
        Assert.Equal(learnerId, Assert.Single(await factory.MailToAsync<ResetCodeMessage>(address)).LearnerId);
        (await client.PostAsync("/api/recovery/forgotten-id", new { address })).Dispose();
        var entry = Assert.Single(Assert.Single(await factory.MailToAsync<ForgottenIdMessage>(address)).Profiles);
        Assert.Equal(learnerId, entry.LearnerId);

        using (var reset = await client.PostAsync("/api/recovery/email", new { learnerId, emailCode = entry.Code, newPassword = NewPassword }))
        {
            Assert.Equal(HttpStatusCode.NoContent, reset.StatusCode);
        }

        Assert.True(await CancelledAsync(client, learnerId, NewPassword));
    }

    [Fact]
    public async Task A_sign_in_that_a_deletion_overtakes_cancels_it_and_says_so()
    {
        using var here = factory.CreateProfileClient();
        var learnerId = await here.CreateProfileAsync();
        using var elsewhere = factory.CreateProfileClient();
        await elsewhere.GetSessionAsync();
        HttpStatusCode? deleted = null;
        factory.AfterNextPasswordCheck = () => deleted = Task.Run(async () =>
        {
            using var response = await here.PostAsync("/api/profile/deletion", new { password = ProfileClient.Password });
            return response.StatusCode;
        }).GetAwaiter().GetResult();

        var cancelled = await CancelledAsync(elsewhere, learnerId, ProfileClient.Password);

        Assert.Equal(HttpStatusCode.NoContent, deleted);
        Assert.True(cancelled);
        Assert.Null((await factory.ProfileAsync(learnerId)).DeletionRequestedAt);
    }

    [Fact]
    public async Task The_download_is_the_record_with_the_learner_ID_and_the_time_and_nothing_of_another_profile()
    {
        using var other = factory.CreateProfileClient();
        var otherId = await other.CreateProfileAsync();
        await ImportAsync(other, "another-learners-question");
        using var client = factory.CreateProfileClient();
        var learnerId = await client.CreateProfileAsync();
        var address = EmailSteps.NewAddress();
        await factory.AddVerifiedEmailAsync(client, address);
        await ImportAsync(client, "d1");

        using var response = await client.Http.GetAsync("/api/profile/export");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("application/json", response.Content.Headers.ContentType?.MediaType);
        Assert.True(response.Headers.CacheControl?.NoStore);
        var disposition = response.Content.Headers.ContentDisposition!;
        Assert.Equal("attachment", disposition.DispositionType);
        Assert.Equal($"mathkx-{factory.Time.GetUtcNow():yyyy-MM-dd}.json", disposition.FileName?.Trim('"'));

        var text = await response.Content.ReadAsStringAsync();
        Assert.DoesNotContain("another-learners-question", text, StringComparison.Ordinal);
        Assert.DoesNotContain(otherId, text, StringComparison.Ordinal);
        Assert.DoesNotContain(address, text, StringComparison.Ordinal);
        var export = JsonNode.Parse(text)!.AsObject();
        Assert.Equal(learnerId, (string?)export["learnerId"]);
        Assert.Equal(factory.Time.GetUtcNow(), DateTimeOffset.Parse((string)export["exportedAt"]!, System.Globalization.CultureInfo.InvariantCulture));
        export.Remove("exportedAt");
        Assert.True(JsonNode.DeepEquals(await RecordAsync(client), export));
    }

    private static async Task<HttpResponseMessage> DeleteAsync(ProfileClient client, string password = ProfileClient.Password)
    {
        var response = await client.PostAsync("/api/profile/deletion", new { password });
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        await client.GetSessionAsync(); // the token follows the session, as the app fetches it
        return response;
    }

    private static Task<HttpResponseMessage> ResetByCodeAsync(ProfileClient client, string learnerId, string recoveryCode) =>
        client.PostAsync("/api/recovery/code", new { learnerId, recoveryCode, newPassword = NewPassword, language = "nb" });

    /// <summary>Signs in, and whether the answer says that a deletion was cancelled.</summary>
    private static async Task<bool> CancelledAsync(ProfileClient client, string learnerId, string password)
    {
        await client.GetSessionAsync();
        using var response = await client.SignInAsync(learnerId, password);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        await client.GetSessionAsync();
        return (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("cancelledDeletion").GetBoolean();
    }

    private static async Task<JsonObject> RecordAsync(ProfileClient client) => (await client.Http.GetFromJsonAsync<JsonObject>("/api/profile/record"))!;

    private static async Task ImportAsync(ProfileClient client, string deliveryId)
    {
        var (question, sum) = await client.QuestionAsync(deliveryId, "22", 0);
        question["events"] = new JsonArray(Answer("s1", $"{sum}", "correct"));
        using var response = await client.PostAsync("/api/profile/imports", new { writeId = Guid.NewGuid().ToString(), guestRecord = Guest(deliveries: [question]) });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }
}
