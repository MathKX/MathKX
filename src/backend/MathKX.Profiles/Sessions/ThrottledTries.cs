using MathKX.Profiles.Rules;

namespace MathKX.Profiles.Sessions;

/// <summary>
/// Runs a try at a secret (a password or a recovery code) under the one <see cref="FailureThrottle"/>, so every way
/// of guessing at a profile shares the same limits (specs/007 FR-007, research R5).
/// </summary>
public sealed class ThrottledTries(FailureThrottle throttle)
{
    /// <summary>How long a try waits between asks while other tries fill its places, and for how long in all.</summary>
    private static readonly TimeSpan BusyPause = TimeSpan.FromMilliseconds(25);

    private static readonly TimeSpan BusyLimit = TimeSpan.FromSeconds(10);

    /// <param name="normalizedId">The learner ID's normalized form, or <c>null</c> when the typed ID is not one.</param>
    /// <param name="address">The client's network address, as a throttling key only. It is never stored.</param>
    /// <param name="attempt">Checks the secret, and acts on a right one.</param>
    /// <param name="isFailure">Whether the secret was found wrong. Only that counts, not a try that broke off with an error.</param>
    /// <param name="throttled">The answer when there have been too many failures; the secret is then not checked.</param>
    public async Task<T> RunAsync<T>(
        string? normalizedId,
        string address,
        Func<Task<T>> attempt,
        Func<T, bool> isFailure,
        T throttled,
        CancellationToken cancellationToken)
    {
        // The try holds its place before the secret is checked, so overlapping tries cannot pass the limit. While other
        // tries fill the places, it waits for one to end.
        var waited = TimeSpan.Zero;
        while (true)
        {
            var start = throttle.TryBegin(normalizedId, address);
            if (start == TryStart.Begun)
            {
                break;
            }

            if (start == TryStart.Blocked || waited >= BusyLimit)
            {
                return throttled;
            }

            await Task.Delay(BusyPause, cancellationToken);
            waited += BusyPause;
        }

        var failed = false;
        try
        {
            var outcome = await attempt();
            failed = isFailure(outcome);
            return outcome;
        }
        finally
        {
            throttle.End(normalizedId, address, failed);
        }
    }
}
