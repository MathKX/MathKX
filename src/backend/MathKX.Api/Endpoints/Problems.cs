using MathKX.Profiles.Rules;

namespace MathKX.Api.Endpoints;

/// <summary>Problem-details responses with the contract's error codes (specs/002 and specs/007 contracts/api.md).</summary>
public static class Problems
{
    public static IResult NotFound(string code, string detail) => Problem(StatusCodes.Status404NotFound, code, detail);

    public static IResult BadRequest(string code, string detail) => Problem(StatusCodes.Status400BadRequest, code, detail);

    public static IResult Unauthorized(string code, string detail) => Problem(StatusCodes.Status401Unauthorized, code, detail);

    public static IResult Conflict(string code, string detail, IReadOnlyDictionary<string, object?>? extra = null) =>
        Problem(StatusCodes.Status409Conflict, code, detail, extra);

    /// <summary>A well-formed request the record does not take. The same request fails again.</summary>
    public static IResult Unprocessable(string code, string detail, IReadOnlyDictionary<string, object?>? extra = null) =>
        Problem(StatusCodes.Status422UnprocessableEntity, code, detail, extra);

    public static IResult TooLarge(string code, string detail) => Problem(StatusCodes.Status413PayloadTooLarge, code, detail);

    public static IResult SignedOut() => Unauthorized("signed-out", "You are signed out. Sign in and try again.");

    /// <param name="code">The rule a new password broke (<see cref="PasswordPolicy"/>).</param>
    public static IResult PasswordRefused(string code) => BadRequest(code, code == PasswordPolicy.TooShort
        ? "The password must have at least 8 characters."
        : "That password is too common.");

    /// <summary>An email code past its 15 minutes or its third wrong try: a new one is needed (research R3).</summary>
    public static IResult CodeExpired() =>
        BadRequest("code-expired", "That code has expired. Ask for a new one.");

    public static IResult TooManyTries() =>
        Problem(StatusCodes.Status429TooManyRequests, "too-many-tries", "Too many tries. Wait a minute and try again.");

    private static IResult Problem(int status, string code, string detail, IReadOnlyDictionary<string, object?>? extra = null)
    {
        var extensions = new Dictionary<string, object?> { ["code"] = code };
        foreach (var (key, value) in extra ?? new Dictionary<string, object?>())
        {
            extensions[key] = value;
        }

        return Results.Problem(statusCode: status, title: code, detail: detail, extensions: extensions);
    }
}
