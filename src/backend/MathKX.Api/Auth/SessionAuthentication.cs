using System.Security.Claims;
using MathKX.Profiles.Sessions;

namespace MathKX.Api.Auth;

/// <summary>
/// Reads the signed-in session from its cookie (specs/007 research R4), on the endpoints marked
/// <see cref="SessionAuthenticationExtensions.UsesSession{TBuilder}"/> only, so guest routes and the app shell never
/// touch the session store. The cookie's token is hashed and looked up; an expired session is ended and its cookie
/// expired. The principal carries the internal profile and session IDs only, never the learner ID (design §1).
/// <para>
/// An endpoint filter rather than an authentication scheme: a registered scheme makes ASP.NET Core run authentication
/// on every request.
/// </para>
/// </summary>
public sealed class SessionAuthentication(SessionStore sessions) : IEndpointFilter
{
    public const string AuthenticationType = "mathkx-session";

    /// <summary>The session row's ID.</summary>
    public const string SessionClaim = "mathkx:session";

    /// <summary>"true" when the session is kept.</summary>
    public const string KeptClaim = "mathkx:kept";

    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        var http = context.HttpContext;
        if (http.Request.Cookies.TryGetValue(SessionCookie.Name, out var token))
        {
            var session = await sessions.FindAliveAsync(token, http.RequestAborted);
            if (session is null)
            {
                SessionCookie.Expire(http.Response);
            }
            else
            {
                http.User = new ClaimsPrincipal(new ClaimsIdentity(
                    [
                        new Claim(ClaimTypes.NameIdentifier, session.ProfileId.ToString()),
                        new Claim(SessionClaim, session.Id.ToString()),
                        new Claim(KeptClaim, session.Kept ? "true" : "false"),
                    ],
                    AuthenticationType));
            }
        }

        return await next(context);
    }
}

public static class SessionAuthenticationExtensions
{
    /// <summary>Reads the session for these endpoints. Add it before <see cref="RequireCsrf"/>, whose token is bound to the identity.</summary>
    public static TBuilder UsesSession<TBuilder>(this TBuilder builder)
        where TBuilder : IEndpointConventionBuilder => builder.AddEndpointFilter<TBuilder, SessionAuthentication>();
}

/// <summary>Reading the signed-in session from the principal.</summary>
public static class SessionPrincipal
{
    public static Guid? ProfileId(this ClaimsPrincipal user) =>
        user.Identity?.IsAuthenticated == true && Guid.TryParse(user.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : null;

    public static Guid? SessionId(this ClaimsPrincipal user) =>
        user.Identity?.IsAuthenticated == true && Guid.TryParse(user.FindFirstValue(SessionAuthentication.SessionClaim), out var id) ? id : null;

    public static bool Kept(this ClaimsPrincipal user) => user.FindFirstValue(SessionAuthentication.KeptClaim) == "true";
}
