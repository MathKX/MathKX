using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;

namespace MathKX.Api.Tests;

/// <summary>
/// Without <c>ConnectionStrings:Profiles</c>, the service is the guest service of today (specs/007 research R6):
/// only <c>GET /api/session</c> answers, saying profiles are unavailable. This is production until slice 9.
/// </summary>
public sealed class ProfilesOffTests(WebApplicationFactory<Program> factory) : IClassFixture<WebApplicationFactory<Program>>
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
    }

    [Theory]
    [InlineData("POST", "/api/setups")]
    [InlineData("POST", "/api/session")]
    [InlineData("DELETE", "/api/session")]
    [InlineData("GET", "/api/profile/record")]
    [InlineData("POST", "/api/recovery/code")]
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
