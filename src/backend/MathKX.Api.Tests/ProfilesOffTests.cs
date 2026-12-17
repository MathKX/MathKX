using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace MathKX.Api.Tests;

/// <summary>
/// Without <c>ConnectionStrings:Profiles</c>, the service is the guest service of today (specs/007 research R6):
/// only <c>GET /api/session</c> answers, saying profiles are unavailable. This is production until slice 9. The
/// tests run with and without a built learner app, because the app's fallback also answers unknown routes.
/// </summary>
public abstract class ProfilesOffTests(GuestApiFactory factory)
{
    [Fact]
    public async Task The_session_says_profiles_are_unavailable_and_nobody_is_signed_in()
    {
        using var client = factory.CreateClient();
        using var response = await client.GetAsync("/api/session");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.False(response.Headers.Contains("Set-Cookie"));
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal("unavailable", body.RootElement.GetProperty("profiles").GetString());
        Assert.False(body.RootElement.GetProperty("signedIn").GetBoolean());
        Assert.False(body.RootElement.TryGetProperty("learnerId", out _));
        Assert.False(body.RootElement.TryGetProperty("emailOffered", out _));
    }

    [Theory]
    [InlineData("POST", "/api/setups")]
    [InlineData("POST", "/api/session")]
    [InlineData("DELETE", "/api/session")]
    [InlineData("GET", "/api/profile/record")]
    [InlineData("POST", "/api/profile/writes")]
    [InlineData("POST", "/api/profile/submissions")]
    [InlineData("PUT", "/api/profile/practice-state")]
    [InlineData("PUT", "/api/profile/check-runs/r1/resume")]
    [InlineData("POST", "/api/recovery/code")]
    [InlineData("POST", "/api/recovery/email-code")]
    [InlineData("POST", "/api/recovery/email")]
    [InlineData("POST", "/api/recovery/forgotten-id")]
    [InlineData("POST", "/api/profile/email")]
    [InlineData("POST", "/api/profile/email/verify")]
    [InlineData("DELETE", "/api/profile/email/pending")]
    [InlineData("DELETE", "/api/profile/email")]
    [InlineData("GET", "/api/profile/settings")]
    [InlineData("POST", "/api/profile/password")]
    [InlineData("POST", "/api/profile/recovery-codes")]
    [InlineData("POST", "/api/profile/sessions/end-all")]
    public async Task Every_other_profile_route_answers_404(string method, string path)
    {
        using var client = factory.CreateClient();
        using var request = new HttpRequestMessage(new HttpMethod(method), path)
        {
            Content = method == "GET" ? null : JsonContent.Create(new { }),
        };

        using var response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}

/// <summary>The service alone, as CI's backend job runs it: no built learner app.</summary>
public sealed class ProfilesOffWithoutAppTests(NoAppFactory factory) : ProfilesOffTests(factory), IClassFixture<NoAppFactory>;

/// <summary>The service with a built learner app, as it is deployed.</summary>
public sealed class ProfilesOffWithAppTests(BuiltAppFactory factory) : ProfilesOffTests(factory), IClassFixture<BuiltAppFactory>;

/// <summary>An empty web root, so the app-serving branch of the host is off even after a local build of the app.</summary>
public sealed class NoAppFactory : GuestApiFactory
{
    private readonly string _webRoot = Directory.CreateTempSubdirectory("mathkx-noapp-").FullName;

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        // Not Development: there, static web assets would also serve the project's own wwwroot.
        base.ConfigureWebHost(builder);
        builder.UseEnvironment("Production");
        builder.UseWebRoot(_webRoot);
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        try
        {
            Directory.Delete(_webRoot, recursive: true);
        }
        catch (IOException)
        {
            // Windows may hold the folder briefly; a leftover temp folder is harmless.
        }
    }
}
