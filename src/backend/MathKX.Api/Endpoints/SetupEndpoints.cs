using MathKX.Api.Auth;
using MathKX.Api.Dto;
using MathKX.Profiles.Rules;
using MathKX.Profiles.Sessions;
using MathKX.Profiles.Setup;

namespace MathKX.Api.Endpoints;

/// <summary>
/// Setup (specs/007 contracts/api.md, "Setup"; FR-001 to FR-005). Mapped only when profiles are on (R6). Every route
/// is state-changing and needs the anti-forgery header.
/// </summary>
public static class SetupEndpoints
{
    public static IEndpointRouteBuilder MapSetups(this IEndpointRouteBuilder app)
    {
        var setups = app.MapGroup("/api/setups").AddEndpointFilter<RequireCsrf>();
        setups.MapPost("/", Offer);
        setups.MapPost("/password", AcceptPassword);
        setups.MapPost("/confirm", Confirm);
        return app;
    }

    /// <summary>Step 1: the ID the learner will get. Nothing is stored (R13).</summary>
    private static async Task<IResult> Offer(HttpContext context, SetupService setups, SetupOfferLimit limit, CancellationToken cancellationToken)
    {
        var address = ClientAddress.Of(context);
        if (limit.Window.IsBlocked(address))
        {
            return Problems.TooManyTries();
        }

        limit.Window.Record(address);
        var offer = await setups.OfferAsync(cancellationToken);
        return Results.Ok(new SetupOfferDto(offer.Offer, offer.LearnerId));
    }

    private static async Task<IResult> AcceptPassword(SetupPasswordRequestDto request, SetupService setups, CancellationToken cancellationToken)
    {
        var outcome = await setups.AcceptPasswordAsync(request.Offer, request.Password, cancellationToken);
        return outcome switch
        {
            AcceptOutcome.Accepted accepted => Results.Json(
                new SetupAcceptedDto(accepted.SetupToken, accepted.RecoveryCodes),
                statusCode: StatusCodes.Status201Created),
            AcceptOutcome.Refused refused => Problems.BadRequest(refused.Code, refused.Code == PasswordPolicy.TooShort
                ? "The password must have at least 8 characters."
                : "That password is too common."),
            AcceptOutcome.IdTaken taken => Problems.Conflict(
                "id-taken",
                "That ID was taken meanwhile. Here is a new one.",
                new Dictionary<string, object?> { ["offer"] = taken.NewOffer.Offer, ["learnerId"] = taken.NewOffer.LearnerId }),
            _ => Problems.NotFound("setup-expired", "This setup has expired. Start again."),
        };
    }

    /// <summary>Step 2: creates the profile, its codes, and the session together, and signs in (FR-003).</summary>
    private static async Task<IResult> Confirm(
        SetupConfirmRequestDto request,
        HttpContext context,
        SetupService setups,
        SessionStore sessions,
        TimeProvider time,
        CancellationToken cancellationToken)
    {
        var outcome = await setups.ConfirmAsync(request.SetupToken, request.Keep, cancellationToken);
        if (outcome is not ConfirmOutcome.Confirmed confirmed)
        {
            return Problems.NotFound("setup-expired", "This setup has expired. Start again.");
        }

        // A browser that was signed in to another profile now holds the new one only.
        if (context.User.SessionId() is { } previous)
        {
            await sessions.DeleteAsync(previous, cancellationToken);
        }

        SessionCookie.Set(context.Response, confirmed.Session, time);
        return Results.Ok(new SetupConfirmedDto(confirmed.LearnerId));
    }
}

/// <summary>At most 20 setup offers an hour from one network address (contracts/api.md). A singleton.</summary>
public sealed class SetupOfferLimit(TimeProvider time)
{
    public const int Limit = 20;

    public SlidingWindow Window { get; } = new(time, Limit, TimeSpan.FromHours(1));
}
