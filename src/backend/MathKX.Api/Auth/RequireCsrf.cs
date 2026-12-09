using MathKX.Api.Endpoints;
using Microsoft.AspNetCore.Antiforgery;

namespace MathKX.Api.Auth;

/// <summary>
/// Anti-forgery for every state-changing profile, session, setup, and recovery route (specs/007 FR-008, research R4).
/// The request must carry <c>X-MathKX-CSRF</c> with the token from <c>GET /api/session</c>, which belongs to the
/// identity that fetched it. Otherwise the answer is 400 <c>csrf</c>. Guest routes have no such filter. The header is
/// required even where antiforgery alone would also take the token from a form field.
/// </summary>
public sealed class RequireCsrf(IAntiforgery antiforgery) : IEndpointFilter
{
    public const string HeaderName = "X-MathKX-CSRF";

    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        if (string.IsNullOrEmpty(context.HttpContext.Request.Headers[HeaderName])
            || !await antiforgery.IsRequestValidAsync(context.HttpContext))
        {
            return Problems.BadRequest("csrf", "The request's anti-forgery token is missing or not valid. Fetch GET /api/session and try again.");
        }

        return await next(context);
    }
}

/// <summary>The client's network address, as a throttling key only (research R5). It is never stored or logged.</summary>
public static class ClientAddress
{
    public static string Of(HttpContext context) => context.Connection.RemoteIpAddress?.ToString() ?? "unknown";
}
