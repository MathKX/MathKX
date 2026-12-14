using MathKX.Api.Endpoints;

namespace MathKX.Api.Auth;

/// <summary>Answers 401 <c>signed-out</c> without a live session (specs/007 contracts/api.md). Add it after <c>UsesSession</c>.</summary>
public sealed class RequireSession : IEndpointFilter
{
    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next) =>
        context.HttpContext.User.ProfileId() is null ? Problems.SignedOut() : await next(context);
}
