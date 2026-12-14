using MathKX.Api.Auth;
using MathKX.Api.Dto;
using MathKX.Profiles.Account;
using MathKX.Profiles.Sessions;

namespace MathKX.Api.Endpoints;

/// <summary>
/// A signed-in learner's settings (specs/007 contracts/api.md, "Settings"; US5): the password, the recovery codes, and the
/// signed-in devices. Mapped only when profiles are on (R6). Email comes with slice 6; export and deletion with slice 7.
/// </summary>
public static class ProfileSettingsEndpoints
{
    public static IEndpointRouteBuilder MapProfileSettings(this IEndpointRouteBuilder app)
    {
        // Signed out is told before the anti-forgery token is checked, as for the record.
        var profile = app.MapGroup("/api/profile").UsesSession().AddEndpointFilter<RequireSession>();
        profile.MapGet("/settings", Settings);

        var changes = profile.MapGroup(string.Empty).AddEndpointFilter<RequireCsrf>();
        changes.MapPost("/password", ChangePassword);
        changes.MapPost("/recovery-codes", NewCodes);
        changes.MapPost("/sessions/end-all", EndAllSessions);
        return app;
    }

    private static async Task<IResult> Settings(HttpContext context, AccountService account, CancellationToken cancellationToken)
    {
        context.Response.Headers.CacheControl = "no-store"; // a shared browser keeps no copy after sign-out
        return await account.ReadAsync(context.User.ProfileId()!.Value, cancellationToken) is { } settings
            ? Results.Ok(new ProfileSettingsDto(settings.LearnerId, new DevicesDto(settings.LastUsed.Count, settings.LastUsed)))
            : Problems.SignedOut();
    }

    private static async Task<IResult> ChangePassword(
        ChangePasswordRequestDto request,
        HttpContext context,
        AccountService account,
        CancellationToken cancellationToken) =>
        Answer(await account.ChangePasswordAsync(
            context.User.ProfileId()!.Value,
            context.User.SessionId()!.Value,
            request.CurrentPassword,
            request.NewPassword,
            ClientAddress.Of(context),
            cancellationToken));

    private static async Task<IResult> NewCodes(
        NewRecoveryCodesRequestDto request,
        HttpContext context,
        AccountService account,
        CancellationToken cancellationToken)
    {
        context.Response.Headers.CacheControl = "no-store";
        return Answer(await account.NewCodesAsync(context.User.ProfileId()!.Value, request.Password, ClientAddress.Of(context), cancellationToken));
    }

    /// <summary>"Sign out everywhere": every session ends, this one included (FR-011).</summary>
    private static async Task<IResult> EndAllSessions(HttpContext context, SessionStore sessions, CancellationToken cancellationToken)
    {
        await sessions.DeleteAllAsync(context.User.ProfileId()!.Value, cancellationToken);
        SessionCookie.Expire(context.Response);
        return Results.NoContent();
    }

    private static IResult Answer(AccountOutcome outcome) => outcome switch
    {
        AccountOutcome.PasswordChanged => Results.NoContent(),
        AccountOutcome.NewCodes codes => Results.Ok(new RecoveryCodesDto(codes.Codes)),
        AccountOutcome.Refused refused => Problems.PasswordRefused(refused.Code),
        AccountOutcome.Throttled => Problems.TooManyTries(),
        _ => Problems.BadRequest("no-match", "That is not the profile's password."),
    };
}
