namespace MathKX.Api.Endpoints;

/// <summary>
/// The session (specs/007 contracts/api.md). <c>GET /api/session</c> always answers, so the app knows whether
/// profiles exist (R6). Without a database it is the only profile route, and every other answers 404. Signing in,
/// the anti-forgery token, and the signed-in fields come in later slices.
/// </summary>
public static class SessionEndpoints
{
    public static IEndpointRouteBuilder MapSession(this IEndpointRouteBuilder app, bool profilesAvailable)
    {
        var answer = new SessionDto(profilesAvailable ? "available" : "unavailable", SignedIn: false);
        app.MapGet("/api/session", () => Results.Ok(answer));
        if (!profilesAvailable)
        {
            // Without these, routing would answer 405 here, because GET matches the path (contracts/api.md: 404).
            app.MapMethods("/api/session", [HttpMethods.Post, HttpMethods.Delete], () => Results.NotFound());
        }

        return app;
    }
}

/// <summary>The answer of <c>GET /api/session</c>.</summary>
public sealed record SessionDto(string Profiles, bool SignedIn);
