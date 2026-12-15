using System.Net.Http.Json;
using System.Text.Json.Serialization;

namespace MathKX.Profiles.Mail;

/// <summary>
/// The Scaleway Transactional Email settings, under <c>Mail:Scaleway</c> (specs/007 research R8). The secret key is kept
/// in Key Vault in production (R15).
/// </summary>
public sealed class ScalewayMailOptions
{
    public const string Section = "Mail:Scaleway";

    public string? SecretKey { get; set; }

    public string? ProjectId { get; set; }

    /// <summary>Paris, where the service processes its data (ADR 0013).</summary>
    public string Region { get; set; } = "fr-par";

    /// <summary>The sender: an address on a domain checked in Scaleway.</summary>
    public string? FromAddress { get; set; }

    public string FromName { get; set; } = "MathKX";

    /// <summary>Whether every setting a send needs is there.</summary>
    public bool IsComplete =>
        !string.IsNullOrWhiteSpace(SecretKey) && !string.IsNullOrWhiteSpace(ProjectId) && !string.IsNullOrWhiteSpace(FromAddress)
        && !string.IsNullOrWhiteSpace(Region);
}

/// <summary>
/// Sends through Scaleway Transactional Email's HTTP API in its Paris region (specs/007 research R8), with
/// <see cref="HttpClient"/> and no extra package. Plain text, no tracking. A failed send throws
/// <see cref="HttpRequestException"/> with the status only, never the message.
/// </summary>
public sealed class ScalewayMailer(HttpClient http, ScalewayMailOptions options) : IProfileMailer
{
    public static readonly Uri BaseAddress = new("https://api.scaleway.com/");

    public async Task SendAsync(ProfileMessage message, CancellationToken cancellationToken)
    {
        var content = MessageTemplates.Render(message);
        using var request = new HttpRequestMessage(
            HttpMethod.Post,
            $"transactional-email/v1alpha1/regions/{Uri.EscapeDataString(options.Region)}/emails")
        {
            Content = JsonContent.Create(new CreateEmail(
                new Sender(options.FromAddress!, options.FromName),
                [new Recipient(content.To)],
                content.Subject,
                content.Text,
                options.ProjectId!)),
        };
        request.Headers.Add("X-Auth-Token", options.SecretKey);

        using var response = await http.SendAsync(request, cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            throw new HttpRequestException($"The mail service answered {(int)response.StatusCode}.", null, response.StatusCode);
        }
    }

    private sealed record CreateEmail(
        [property: JsonPropertyName("from")] Sender From,
        [property: JsonPropertyName("to")] IReadOnlyList<Recipient> To,
        [property: JsonPropertyName("subject")] string Subject,
        [property: JsonPropertyName("text")] string Text,
        [property: JsonPropertyName("project_id")] string ProjectId);

    private sealed record Sender(
        [property: JsonPropertyName("email")] string Email,
        [property: JsonPropertyName("name")] string Name);

    private sealed record Recipient([property: JsonPropertyName("email")] string Email);
}
