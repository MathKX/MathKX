using MathKX.Api.Auth;
using MathKX.Api.Dto;
using MathKX.Profiles.Account;
using MathKX.Profiles.Mail;
using MathKX.Profiles.Sessions;

namespace MathKX.Api.Endpoints;

/// <summary>
/// A signed-in learner's settings (specs/007 contracts/api.md, "Settings"; US5): the recovery address, the password, the
/// recovery codes, and the signed-in devices. Mapped only when profiles are on (R6). Export and deletion come with slice 7.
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
        changes.MapPost("/email", RequestEmail);
        changes.MapPost("/email/verify", VerifyEmail);
        changes.MapDelete("/email/pending", CancelPendingEmail);
        changes.MapDelete("/email", RemoveEmail);
        return app;
    }

    private static async Task<IResult> Settings(HttpContext context, AccountService account, CancellationToken cancellationToken)
    {
        context.Response.Headers.CacheControl = "no-store"; // a shared browser keeps no copy after sign-out
        return await account.ReadAsync(context.User.ProfileId()!.Value, cancellationToken) is { } settings
            ? Results.Ok(new ProfileSettingsDto(
                settings.LearnerId,
                new EmailDto(settings.VerifiedEmail, settings.PendingEmail),
                new DevicesDto(settings.LastUsed.Count, settings.LastUsed)))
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

    /// <summary>Sets the pending address and sends it a code; the verified one is unchanged until the code is typed (DL-022).</summary>
    private static async Task<IResult> RequestEmail(
        EmailRequestDto request,
        HttpContext context,
        EmailService email,
        CancellationToken cancellationToken) =>
        Answer(await email.RequestAsync(context.User.ProfileId()!.Value, request.Address, MessageLanguages.Parse(request.Language), cancellationToken));

    private static async Task<IResult> VerifyEmail(
        EmailVerifyRequestDto request,
        HttpContext context,
        EmailService email,
        CancellationToken cancellationToken) =>
        Answer(await email.VerifyAsync(context.User.ProfileId()!.Value, request.Code, ClientAddress.Of(context), cancellationToken));

    private static async Task<IResult> CancelPendingEmail(HttpContext context, EmailService email, CancellationToken cancellationToken) =>
        Answer(await email.CancelPendingAsync(context.User.ProfileId()!.Value, cancellationToken));

    private static async Task<IResult> RemoveEmail(HttpContext context, EmailService email, CancellationToken cancellationToken) =>
        Answer(await email.RemoveAsync(context.User.ProfileId()!.Value, cancellationToken));

    private static IResult Answer(EmailOutcome outcome) => outcome switch
    {
        EmailOutcome.Sent => Results.Accepted(),
        EmailOutcome.Verified => Results.Ok(),
        EmailOutcome.Changed => Results.NoContent(),
        EmailOutcome.Invalid => Problems.BadRequest("invalid-email", "That is not an email address."),
        EmailOutcome.NoMatch => Problems.BadRequest("no-match", "That code is not right."),
        EmailOutcome.CodeExpired => Problems.CodeExpired(),
        EmailOutcome.Throttled => Problems.TooManyTries(),
        _ => Problems.SignedOut(),
    };

    private static IResult Answer(AccountOutcome outcome) => outcome switch
    {
        AccountOutcome.PasswordChanged => Results.NoContent(),
        AccountOutcome.NewCodes codes => Results.Ok(new RecoveryCodesDto(codes.Codes)),
        AccountOutcome.Refused refused => Problems.PasswordRefused(refused.Code),
        AccountOutcome.Throttled => Problems.TooManyTries(),
        _ => Problems.BadRequest("no-match", "That is not the profile's password."),
    };
}
