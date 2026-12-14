using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;

namespace MathKX.Api.Tests;

/// <summary>
/// A browser of its own against <see cref="ProfilesApiFactory"/>: HTTPS, so the <c>__Host-</c> cookies are kept and
/// sent; its own network address through <c>X-Forwarded-For</c>; and the anti-forgery token from the last
/// <c>GET /api/session</c>, sent on every state-changing request as the app sends it (specs/007 research R4).
/// </summary>
public sealed class ProfileClient : IDisposable
{
    public const string Password = "plumtreeriver";

    private static int _addresses;

    public ProfileClient(ProfilesApiFactory factory, string? address = null)
    {
        Address = address ?? NewAddress();
        Http = factory.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost"), HandleCookies = true });
        Http.DefaultRequestHeaders.Add("X-Forwarded-For", Address);
    }

    public HttpClient Http { get; }

    public string Address { get; }

    /// <summary>The token from the last <c>GET /api/session</c>.</summary>
    public string? Csrf { get; set; }

    /// <summary>A documentation address (RFC 5737) not used by any other client in this run.</summary>
    public static string NewAddress()
    {
        var n = Interlocked.Increment(ref _addresses);
        return $"198.51.{100 + (n / 250)}.{(n % 250) + 1}";
    }

    /// <summary><c>GET /api/session</c>; keeps its token for the next requests.</summary>
    public async Task<JsonElement> GetSessionAsync()
    {
        using var response = await Http.GetAsync("/api/session");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Csrf = body.GetProperty("csrf").GetString();
        return body;
    }

    /// <summary>A request with the anti-forgery header, unless <paramref name="csrf"/> is false.</summary>
    public async Task<HttpResponseMessage> SendAsync(HttpMethod method, string path, object? body = null, bool csrf = true, string? address = null)
    {
        if (csrf && Csrf is null)
        {
            await GetSessionAsync();
        }

        using var request = new HttpRequestMessage(method, path) { Content = body is null ? null : JsonContent.Create(body) };
        if (csrf)
        {
            request.Headers.Add("X-MathKX-CSRF", Csrf);
        }

        if (address is not null)
        {
            request.Headers.Remove("X-Forwarded-For");
            request.Headers.Add("X-Forwarded-For", address);
        }

        return await Http.SendAsync(request);
    }

    public Task<HttpResponseMessage> PostAsync(string path, object? body = null, bool csrf = true, string? address = null) =>
        SendAsync(HttpMethod.Post, path, body, csrf, address);

    /// <summary>Step 1: the offered ID and the offer.</summary>
    public async Task<(string LearnerId, string Offer)> OfferAsync()
    {
        using var response = await PostAsync("/api/setups");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        return (body.GetProperty("learnerId").GetString()!, body.GetProperty("offer").GetString()!);
    }

    /// <summary>Step 1 with an accepted password: the pending setup's token, ID, and codes.</summary>
    public async Task<(string LearnerId, string SetupToken, string[] Codes)> PendingSetupAsync(string password = Password)
    {
        var (learnerId, offer) = await OfferAsync();
        using var response = await PostAsync("/api/setups/password", new { offer, password });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        var codes = body.GetProperty("recoveryCodes").EnumerateArray().Select(code => code.GetString()!).ToArray();
        return (learnerId, body.GetProperty("setupToken").GetString()!, codes);
    }

    /// <summary>A whole setup without email; leaves this client signed in, with a fresh token, as the app does.</summary>
    public async Task<string> CreateProfileAsync(string password = Password, bool keep = false) =>
        (await CreateProfileWithCodesAsync(password, keep)).LearnerId;

    /// <summary>As <see cref="CreateProfileAsync"/>, with the recovery codes setup showed.</summary>
    public async Task<(string LearnerId, string[] Codes)> CreateProfileWithCodesAsync(string password = Password, bool keep = false)
    {
        var (learnerId, setupToken, codes) = await PendingSetupAsync(password);
        using var response = await PostAsync("/api/setups/confirm", new { setupToken, keep });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        await GetSessionAsync();
        return (learnerId, codes);
    }

    public Task<HttpResponseMessage> SignInAsync(string? learnerId, string? password, bool keep = false, string? address = null) =>
        PostAsync("/api/session", new { learnerId, password, keep }, address: address);

    public Task<HttpResponseMessage> SignOutAsync() => SendAsync(HttpMethod.Delete, "/api/session");

    public void Dispose() => Http.Dispose();
}

/// <summary>Reading the contract's problem details.</summary>
public static class ProblemReading
{
    public static async Task<string?> CodeAsync(this HttpResponseMessage response)
    {
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        return body.TryGetProperty("code", out var code) ? code.GetString() : null;
    }
}
