using System.Text.Json;
using MathKX.Profiles.Record;

namespace MathKX.Api.Endpoints;

/// <summary>A request that carries a guest record, and the record in it; <c>null</c> when it has none.</summary>
public sealed record GuestRequest<T>(T Body, GuestRecord? Guest);

/// <summary>
/// Reads a request that may carry a whole guest record (specs/007 research R12). The body is read here, not bound, so that
/// one over the cap is refused with the contract's code and never held whole.
/// </summary>
public static class GuestWork
{
    public const int MaxBytes = 2 * 1024 * 1024;

    /// <summary>Browser storage holds about 5 million characters, of at most 3 bytes each.</summary>
    private const int MaxRead = 16 * 1024 * 1024;

    /// <summary>The request, or the problem to answer with.</summary>
    public static async Task<(GuestRequest<T>? Request, IResult? Refused)> ReadAsync<T>(
        HttpRequest request,
        Func<T, JsonElement?> guestRecord,
        CancellationToken cancellationToken)
        where T : class
    {
        if (!request.HasJsonContentType())
        {
            return (null, Results.StatusCode(StatusCodes.Status415UnsupportedMediaType));
        }

        if (await BodyAsync(request, cancellationToken) is not { } bytes)
        {
            return (null, Refused(RecordRefusals.TooLarge));
        }

        T? body;
        try
        {
            body = JsonSerializer.Deserialize<T>(bytes, JsonSerializerOptions.Web);
        }
        catch (JsonException)
        {
            body = null;
        }

        if (body is null)
        {
            return (null, Problems.BadRequest("invalid-request", "The request is not the JSON this address takes."));
        }

        if (guestRecord(body) is not { } sent)
        {
            return (new GuestRequest<T>(body, null), null);
        }

        var (record, refusal) = GuestRecord.Read(sent);
        return record is null ? (null, Refused(refusal!)) : (new GuestRequest<T>(body, record), null);
    }

    public static IResult Refused(string code) => code == RecordRefusals.TooLarge
        ? Problems.TooLarge(code, "There is too much guest work to add. Nothing was added.")
        : Problems.Unprocessable(code, "The guest work was not added.");

    /// <summary>
    /// The body, or <c>null</c> when it is over the cap. The rest of such a body is read and thrown away: a browser that is
    /// answered while it still sends reports a lost connection, and the learner would not be told why. Past what a
    /// browser's storage can hold, it is answered at once.
    /// </summary>
    private static async Task<byte[]?> BodyAsync(HttpRequest request, CancellationToken cancellationToken)
    {
        using var body = new MemoryStream();
        var chunk = new byte[16 * 1024];
        var total = 0L;
        int read;
        while (total <= MaxRead && !(request.ContentLength > MaxRead) && (read = await request.Body.ReadAsync(chunk, cancellationToken)) > 0)
        {
            total += read;
            if (total <= MaxBytes)
            {
                body.Write(chunk, 0, read);
            }
        }

        return total > MaxBytes || request.ContentLength > MaxBytes ? null : body.ToArray();
    }
}
