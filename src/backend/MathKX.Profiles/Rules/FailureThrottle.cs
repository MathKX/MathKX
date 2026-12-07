namespace MathKX.Profiles.Rules;

/// <summary>
/// Slows guessing without ever locking a profile (specs/007 FR-007, research R5). Failures are counted by normalized
/// learner ID and by network address: 5 on one ID or 20 from one address within 15 minutes refuse further tries until
/// 60 seconds after the last failure. Successes are never counted. A singleton.
/// </summary>
public sealed class FailureThrottle(TimeProvider time)
{
    public const int IdLimit = 5;

    public const int AddressLimit = 20;

    public static readonly TimeSpan Window = TimeSpan.FromMinutes(15);

    public static readonly TimeSpan Wait = TimeSpan.FromSeconds(60);

    private readonly SlidingWindow _byId = new(time, IdLimit, Window, Wait);
    private readonly SlidingWindow _byAddress = new(time, AddressLimit, Window, Wait);

    /// <param name="normalizedId">The learner ID's normalized form, or <c>null</c> when the typed ID is not one.</param>
    /// <param name="address">The client's network address as text.</param>
    public bool IsBlocked(string? normalizedId, string address) =>
        (normalizedId is not null && _byId.IsBlocked(normalizedId)) || _byAddress.IsBlocked(address);

    public void RecordFailure(string? normalizedId, string address)
    {
        if (normalizedId is not null)
        {
            _byId.Record(normalizedId);
        }

        _byAddress.Record(address);
    }
}
