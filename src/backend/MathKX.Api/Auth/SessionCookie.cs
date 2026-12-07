using MathKX.Profiles.Rules;
using MathKX.Profiles.Sessions;

namespace MathKX.Api.Auth;

/// <summary>
/// The session cookie (specs/007 research R4): <c>__Host-mkx-session</c>, <c>Secure</c>, <c>HttpOnly</c>,
/// <c>SameSite=Lax</c>, <c>Path=/</c>. A kept session's cookie carries <c>Max-Age</c>; otherwise it lasts as long as
/// the browser session, and the server's idle limit is the real protection.
/// </summary>
public static class SessionCookie
{
    public const string Name = "__Host-mkx-session";

    public static void Set(HttpResponse response, NewSession session, TimeProvider time)
    {
        var options = Options();
        options.MaxAge = SessionLifetime.MaxAge(session.Row, time.GetUtcNow());
        response.Cookies.Append(Name, session.Token, options);
    }

    public static void Expire(HttpResponse response) => response.Cookies.Delete(Name, Options());

    private static CookieOptions Options() => new()
    {
        Secure = true,
        HttpOnly = true,
        SameSite = SameSiteMode.Lax,
        Path = "/",
        IsEssential = true,
    };
}
