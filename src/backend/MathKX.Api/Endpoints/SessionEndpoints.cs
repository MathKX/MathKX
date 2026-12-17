using MathKX.Api.Auth;
using MathKX.Api.Dto;
using MathKX.Profiles.Sessions;
using MathKX.Profiles.Storage;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Identity;

namespace MathKX.Api.Endpoints;

/// <summary>
/// The session (specs/007 contracts/api.md, "Session"). <c>GET /api/session</c> always answers, so the app knows
/// whether profiles exist (R6), and whether they can have an email address (R8). Without a database it is the only profile route, and every other answers 404.
/// </summary>
public static class SessionEndpoints
{
    public static IEndpointRouteBuilder MapSession(this IEndpointRouteBuilder app, bool profilesAvailable, bool emailOffered)
    {
        if (!profilesAvailable)
        {
            var unavailable = new SessionDto("unavailable", SignedIn: false);
            app.MapGet("/api/session", () => Results.Ok(unavailable));

            // Without these, routing would answer 405 here, because GET matches the path (contracts/api.md: 404).
            app.MapMethods("/api/session", [HttpMethods.Post, HttpMethods.Delete], () => Results.NotFound());
            return app;
        }

        app.MapGet("/api/session", (HttpContext context, IAntiforgery antiforgery, UserManager<Profile> users) =>
            GetSession(context, antiforgery, users, emailOffered)).UsesSession();
        var session = app.MapGroup("/api/session").UsesSession().AddEndpointFilter<RequireCsrf>();
        session.MapPost("/", SignIn);
        session.MapDelete("/", SignOut);
        return app;
    }

    /// <summary>The mode, the learner when signed in, and a fresh anti-forgery token for this identity (R4).</summary>
    private static async Task<IResult> GetSession(HttpContext context, IAntiforgery antiforgery, UserManager<Profile> users, bool emailOffered)
    {
        var tokens = antiforgery.GetAndStoreTokens(context);
        context.Response.Headers.CacheControl = "no-store";

        var profile = context.User.ProfileId() is { } id ? await users.FindByIdAsync(id.ToString()) : null;
        return profile is null
            ? Results.Ok(new SessionDto("available", SignedIn: false, Csrf: tokens.RequestToken, EmailOffered: emailOffered))
            : Results.Ok(new SessionDto("available", SignedIn: true, profile.UserName, context.User.Kept(), tokens.RequestToken, emailOffered));
    }

    private static async Task<IResult> SignIn(
        SignInRequestDto request,
        HttpContext context,
        SignInService signIn,
        TimeProvider time,
        CancellationToken cancellationToken)
    {
        var outcome = await signIn.SignInAsync(
            request.LearnerId,
            request.Password,
            request.Keep,
            ClientAddress.Of(context),
            context.User.SessionId(),
            cancellationToken);

        switch (outcome)
        {
            case SignInOutcome.SignedIn signedIn:
                SessionCookie.Set(context.Response, signedIn.Session, time);
                return Results.Ok(new SignInResponseDto(signedIn.LearnerId, signedIn.CancelledDeletion));
            case SignInOutcome.Throttled:
                return Problems.TooManyTries();
            default:
                return Problems.Unauthorized("no-match", "That ID and password don't match.");
        }
    }

    /// <summary>Ends this session on the server and expires the cookie (FR-010). Signed out already, it does the same.</summary>
    private static async Task<IResult> SignOut(HttpContext context, SessionStore sessions, CancellationToken cancellationToken)
    {
        if (context.User.SessionId() is { } id)
        {
            await sessions.DeleteAsync(id, cancellationToken);
        }

        SessionCookie.Expire(context.Response);
        return Results.NoContent();
    }
}
