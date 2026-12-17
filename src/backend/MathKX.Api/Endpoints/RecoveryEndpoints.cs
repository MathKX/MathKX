using MathKX.Api.Auth;
using MathKX.Api.Dto;
using MathKX.Profiles.Mail;
using MathKX.Profiles.Recovery;

namespace MathKX.Api.Endpoints;

/// <summary>
/// A forgotten password or ID (specs/007 contracts/api.md, "Recovery"; FR-013 to FR-017). Mapped only when profiles are
/// on (R6). The routes that send a message answer 202 whatever happened, so they never tell whether a profile or an
/// address exists (FR-014, FR-015). Without a mailer (R8), only a recovery code can reset a password.
/// </summary>
public static class RecoveryEndpoints
{
    public static IEndpointRouteBuilder MapRecovery(this IEndpointRouteBuilder app, bool emailOffered)
    {
        var recovery = app.MapGroup("/api/recovery").UsesSession().AddEndpointFilter<RequireCsrf>();
        recovery.MapPost("/code", ResetByCode);
        if (emailOffered)
        {
            recovery.MapPost("/email-code", SendResetCode);
            recovery.MapPost("/email", ResetByEmail);
            recovery.MapPost("/forgotten-id", SendForgottenIds);
        }

        return app;
    }

    private static async Task<IResult> ResetByCode(
        RecoveryCodeRequestDto request,
        HttpContext context,
        RecoveryService recovery,
        CancellationToken cancellationToken)
    {
        var outcome = await recovery.ResetByCodeAsync(
            request.LearnerId,
            request.RecoveryCode,
            request.NewPassword,
            MessageLanguages.Parse(request.Language),
            ClientAddress.Of(context),
            cancellationToken);

        return Answer(outcome);
    }

    private static async Task<IResult> SendResetCode(ResetCodeByEmailRequestDto request, RecoveryService recovery, CancellationToken cancellationToken)
    {
        await recovery.SendResetCodeAsync(request.LearnerId, MessageLanguages.Parse(request.Language), cancellationToken);
        return Results.Accepted();
    }

    private static async Task<IResult> ResetByEmail(
        ResetByEmailRequestDto request,
        HttpContext context,
        RecoveryService recovery,
        CancellationToken cancellationToken) =>
        Answer(await recovery.ResetByEmailAsync(
            request.LearnerId,
            request.EmailCode,
            request.NewPassword,
            MessageLanguages.Parse(request.Language),
            ClientAddress.Of(context),
            cancellationToken));

    private static async Task<IResult> SendForgottenIds(ForgottenIdRequestDto request, RecoveryService recovery, CancellationToken cancellationToken)
    {
        await recovery.SendForgottenIdsAsync(request.Address, MessageLanguages.Parse(request.Language), cancellationToken);
        return Results.Accepted();
    }

    private static IResult Answer(ResetOutcome outcome) => outcome switch
    {
        ResetOutcome.Done => Results.NoContent(),
        ResetOutcome.Refused refused => Problems.PasswordRefused(refused.Code),
        ResetOutcome.Throttled => Problems.TooManyTries(),
        ResetOutcome.CodeExpired => Problems.CodeExpired(),
        _ => Problems.BadRequest("no-match", "That ID and code don't match, or the code has been used."),
    };
}
