using MathKX.Api.Auth;
using MathKX.Api.Dto;
using MathKX.Profiles.Rules;
using MathKX.Profiles.Sessions;
using MathKX.Profiles.Setup;

namespace MathKX.Api.Endpoints;

/// <summary>
/// Setup (specs/007 contracts/api.md, "Setup"; FR-001 to FR-005). Mapped only when profiles are on (R6). Every route
/// is state-changing and needs the anti-forgery header. Every offer, the new one after <c>id-taken</c> included, counts
/// against the hourly limit on offers from one address.
/// </summary>
public static class SetupEndpoints
{
    public static IEndpointRouteBuilder MapSetups(this IEndpointRouteBuilder app)
    {
        var setups = app.MapGroup("/api/setups").UsesSession().AddEndpointFilter<RequireCsrf>();
        setups.MapPost("/", Offer);
        setups.MapPost("/password", AcceptPassword);
        setups.MapPost("/confirm", Confirm);
        return app;
    }

    /// <summary>Step 1: the ID the learner will get. Nothing is stored (R13).</summary>
    private static async Task<IResult> Offer(HttpContext context, SetupService setups, SetupOfferLimit limit, CancellationToken cancellationToken)
    {
        if (!limit.TryTake(ClientAddress.Of(context)))
        {
            return Problems.TooManyTries();
        }

        var offer = await setups.OfferAsync(cancellationToken);
        return Results.Ok(new SetupOfferDto(offer.Offer, offer.LearnerId));
    }

    private static async Task<IResult> AcceptPassword(
        SetupPasswordRequestDto request,
        HttpContext context,
        SetupService setups,
        SetupOfferLimit limit,
        CancellationToken cancellationToken)
    {
        var outcome = await setups.AcceptPasswordAsync(request.Offer, request.Password, cancellationToken);
        if (outcome is AcceptOutcome.IdTaken)
        {
            // The new offer is an offer like step 1's, so it counts against the same limit.
            if (!limit.TryTake(ClientAddress.Of(context)))
            {
                return Problems.TooManyTries();
            }

            var offer = await setups.OfferAsync(cancellationToken);
            return Problems.Conflict(
                "id-taken",
                "That ID was taken meanwhile. Here is a new one.",
                new Dictionary<string, object?> { ["offer"] = offer.Offer, ["learnerId"] = offer.LearnerId });
        }

        return outcome switch
        {
            AcceptOutcome.Accepted accepted => Results.Json(
                new SetupAcceptedDto(accepted.SetupToken, accepted.RecoveryCodes),
                statusCode: StatusCodes.Status201Created),
            AcceptOutcome.Refused refused => Problems.BadRequest(refused.Code, refused.Code == PasswordPolicy.TooShort
                ? "The password must have at least 8 characters."
                : "That password is too common."),
            _ => Problems.NotFound("setup-expired", "This setup has expired. Start again."),
        };
    }

    /// <summary>Step 2: creates the profile, its codes, any guest work, and the session together, and signs in (FR-003, FR-028).</summary>
    private static async Task<IResult> Confirm(
        HttpContext context,
        SetupService setups,
        SessionStore sessions,
        TimeProvider time,
        CancellationToken cancellationToken)
    {
        var (request, refused) = await GuestWork.ReadAsync<SetupConfirmRequestDto>(context.Request, r => r.GuestRecord, cancellationToken);
        if (refused is not null)
        {
            return refused; // the pending setup is as it was, so the learner can confirm it without the guest work
        }

        var outcome = await setups.ConfirmAsync(request!.Body.SetupToken, request.Body.Keep, request.Guest, cancellationToken);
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
        return Results.Ok(new SetupConfirmedDto(confirmed.LearnerId, confirmed.Import));
    }
}

/// <summary>At most 20 setup offers an hour from one network address (contracts/api.md). A singleton.</summary>
public sealed class SetupOfferLimit(TimeProvider time)
{
    public const int Limit = 20;

    private readonly SlidingWindow _window = new(time, Limit, TimeSpan.FromHours(1));

    /// <summary>Takes one of the address's offers this hour, in one step; <c>false</c> when none is left.</summary>
    public bool TryTake(string address) => _window.TryRecord(address);
}
