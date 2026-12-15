using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using MathKX.Profiles.Mail;
using MathKX.Profiles.Storage;
using Microsoft.EntityFrameworkCore;

namespace MathKX.Api.Tests;

/// <summary>Steps the email tests share (specs/007 contracts/api.md, "Settings" and "Recovery").</summary>
public static class EmailSteps
{
    /// <summary>An address no other test uses, so the send limits of one test never reach another.</summary>
    public static string NewAddress(string name = "kari") => $"{name}.{Guid.NewGuid():N}@example.no";

    public static Task<HttpResponseMessage> RequestEmailAsync(this ProfileClient client, string address, string language = "nb") =>
        client.PostAsync("/api/profile/email", new { address, language });

    public static Task<HttpResponseMessage> VerifyEmailAsync(this ProfileClient client, string? code) =>
        client.PostAsync("/api/profile/email/verify", new { code });

    /// <summary>The code of the last verification message to the address.</summary>
    public static async Task<string> VerificationCodeAsync(this ProfilesApiFactory factory, string address) =>
        (await factory.MailToAsync<VerificationCodeMessage>(address)).Last().Code;

    /// <summary>Adds the address and types its code: it is then the profile's verified address.</summary>
    public static async Task AddVerifiedEmailAsync(this ProfilesApiFactory factory, ProfileClient client, string address)
    {
        using (var request = await client.RequestEmailAsync(address))
        {
            Assert.Equal(HttpStatusCode.Accepted, request.StatusCode);
        }

        using var verify = await client.VerifyEmailAsync(await factory.VerificationCodeAsync(address));
        Assert.Equal(HttpStatusCode.OK, verify.StatusCode);
    }

    public static async Task<JsonElement> SettingsEmailAsync(this ProfileClient client)
    {
        using var response = await client.Http.GetAsync("/api/profile/settings");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("email");
    }

    public static string? Field(this JsonElement email, string name) =>
        email.TryGetProperty(name, out var value) ? value.GetString() : null;

    public static Task<Profile> ProfileAsync(this ProfilesApiFactory factory, string learnerId) =>
        factory.ReadAsync(db => db.Users.AsNoTracking().SingleAsync(p => p.UserName == learnerId));

    public static async Task<IReadOnlyList<EmailCodeRow>> EmailCodesAsync(this ProfilesApiFactory factory, string learnerId)
    {
        var profile = await factory.ProfileAsync(learnerId);
        return await factory.ReadAsync(db => db.EmailCodes.AsNoTracking().Where(c => c.ProfileId == profile.Id).ToListAsync());
    }
}
