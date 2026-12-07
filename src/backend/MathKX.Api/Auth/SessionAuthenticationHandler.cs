using System.Security.Claims;
using System.Text.Encodings.Web;
using MathKX.Profiles.Sessions;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;

namespace MathKX.Api.Auth;

/// <summary>
/// Authenticates a request by its session cookie (specs/007 research R4). The cookie's token is hashed and looked up;
/// an expired session is ended and its cookie expired. The principal carries the internal profile and session IDs
/// only, never the learner ID (design §1).
/// </summary>
public sealed class SessionAuthenticationHandler(
    IOptionsMonitor<AuthenticationSchemeOptions> options,
    ILoggerFactory logger,
    UrlEncoder encoder,
    SessionStore sessions)
    : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
    public const string SchemeName = "mathkx-session";

    /// <summary>The session row's ID.</summary>
    public const string SessionClaim = "mathkx:session";

    /// <summary>"true" when the session is kept.</summary>
    public const string KeptClaim = "mathkx:kept";

    protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (!Request.Cookies.TryGetValue(SessionCookie.Name, out var token))
        {
            return AuthenticateResult.NoResult();
        }

        var session = await sessions.FindAliveAsync(token, Context.RequestAborted);
        if (session is null)
        {
            SessionCookie.Expire(Response);
            return AuthenticateResult.NoResult();
        }

        var identity = new ClaimsIdentity(
            [
                new Claim(ClaimTypes.NameIdentifier, session.ProfileId.ToString()),
                new Claim(SessionClaim, session.Id.ToString()),
                new Claim(KeptClaim, session.Kept ? "true" : "false"),
            ],
            SchemeName);
        return AuthenticateResult.Success(new AuthenticationTicket(new ClaimsPrincipal(identity), SchemeName));
    }
}

/// <summary>Reading the signed-in session from the principal.</summary>
public static class SessionPrincipal
{
    public static Guid? ProfileId(this ClaimsPrincipal user) =>
        user.Identity?.IsAuthenticated == true && Guid.TryParse(user.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : null;

    public static Guid? SessionId(this ClaimsPrincipal user) =>
        user.Identity?.IsAuthenticated == true && Guid.TryParse(user.FindFirstValue(SessionAuthenticationHandler.SessionClaim), out var id) ? id : null;

    public static bool Kept(this ClaimsPrincipal user) => user.FindFirstValue(SessionAuthenticationHandler.KeptClaim) == "true";
}
