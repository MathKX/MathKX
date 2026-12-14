using MathKX.Api.Auth;
using MathKX.Api.Dto;
using MathKX.Profiles.Recovery;

namespace MathKX.Api.Endpoints;

/// <summary>
/// A forgotten password (specs/007 contracts/api.md, "Recovery"; FR-013 to FR-017). Mapped only when profiles are on
/// (R6). The email ways come with slice 6.
/// </summary>
public static class RecoveryEndpoints
{
    public static IEndpointRouteBuilder MapRecovery(this IEndpointRouteBuilder app)
    {
        var recovery = app.MapGroup("/api/recovery").UsesSession().AddEndpointFilter<RequireCsrf>();
        recovery.MapPost("/code", ResetByCode);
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
            ClientAddress.Of(context),
            cancellationToken);

        return outcome switch
        {
            ResetOutcome.Done => Results.NoContent(),
            ResetOutcome.Refused refused => Problems.PasswordRefused(refused.Code),
            ResetOutcome.Throttled => Problems.TooManyTries(),
            _ => Problems.BadRequest("no-match", "That ID and code don't match, or the code has been used."),
        };
    }
}
