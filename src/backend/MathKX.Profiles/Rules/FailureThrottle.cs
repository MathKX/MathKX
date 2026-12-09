namespace MathKX.Profiles.Rules;

/// <summary>How a try at signing in may start.</summary>
public enum TryStart
{
    /// <summary>The try holds a place; end it with <see cref="FailureThrottle.End"/>.</summary>
    Begun,

    /// <summary>Tries already in progress fill the places left: wait a moment and ask again.</summary>
    Busy,

    /// <summary>Too many failures: refused until the wait is over.</summary>
    Blocked,
}

/// <summary>
/// Slows guessing without ever locking a profile (specs/007 FR-007, research R5). Failures are counted by normalized
/// learner ID and by network address: 5 on one ID or 20 from one address within 15 minutes refuse further tries until
/// 60 seconds after the last failure. Successes are never counted. A singleton.
/// <para>
/// A try in progress holds a place from <see cref="TryBegin"/> until <see cref="End"/>, so tries that overlap cannot
/// all pass the check before any of them fails: failures and tries in progress together stay within the limit. A try
/// that finds no place left is <see cref="TryStart.Busy"/> and asks again once another ends, so a right password sent
/// at the same moment as others still signs in.
/// </para>
/// </summary>
public sealed class FailureThrottle(TimeProvider time)
{
    public const int IdLimit = 5;

    public const int AddressLimit = 20;

    public static readonly TimeSpan Window = TimeSpan.FromMinutes(15);

    public static readonly TimeSpan Wait = TimeSpan.FromSeconds(60);

    private readonly SlidingWindow _byId = new(time, IdLimit, Window, Wait);
    private readonly SlidingWindow _byAddress = new(time, AddressLimit, Window, Wait);
    private readonly Dictionary<string, int> _idsInProgress = new(StringComparer.Ordinal);
    private readonly Dictionary<string, int> _addressesInProgress = new(StringComparer.Ordinal);
    private readonly Lock _gate = new();

    /// <param name="normalizedId">The learner ID's normalized form, or <c>null</c> when the typed ID is not one.</param>
    /// <param name="address">The client's network address as text.</param>
    public bool IsBlocked(string? normalizedId, string address) =>
        (normalizedId is not null && _byId.IsBlocked(normalizedId)) || _byAddress.IsBlocked(address);

    /// <summary>Starts a try unless the ID or the address is blocked, or its places are taken by tries in progress.</summary>
    public TryStart TryBegin(string? normalizedId, string address)
    {
        lock (_gate)
        {
            if (IsBlocked(normalizedId, address))
            {
                return TryStart.Blocked;
            }

            if ((normalizedId is not null && IsFull(_byId, _idsInProgress, normalizedId, IdLimit))
                || IsFull(_byAddress, _addressesInProgress, address, AddressLimit))
            {
                return TryStart.Busy;
            }

            if (normalizedId is not null)
            {
                _idsInProgress[normalizedId] = InProgress(_idsInProgress, normalizedId) + 1;
            }

            _addressesInProgress[address] = InProgress(_addressesInProgress, address) + 1;
            return TryStart.Begun;
        }
    }

    /// <summary>Ends a try that <see cref="TryBegin"/> began; only a failure is counted.</summary>
    public void End(string? normalizedId, string address, bool failed)
    {
        lock (_gate)
        {
            if (normalizedId is not null)
            {
                Release(_idsInProgress, normalizedId);
            }

            Release(_addressesInProgress, address);
            if (failed)
            {
                RecordFailure(normalizedId, address);
            }
        }
    }

    public void RecordFailure(string? normalizedId, string address)
    {
        if (normalizedId is not null)
        {
            _byId.Record(normalizedId);
        }

        _byAddress.Record(address);
    }

    /// <summary>
    /// Whether tries in progress take the places that failures leave. With none in progress a try may start: past the
    /// wait, one try at a time, each failure blocking again.
    /// </summary>
    private static bool IsFull(SlidingWindow failures, Dictionary<string, int> inProgress, string key, int limit)
    {
        var running = InProgress(inProgress, key);
        return running > 0 && failures.Count(key) + running >= limit;
    }

    private static int InProgress(Dictionary<string, int> inProgress, string key) =>
        inProgress.TryGetValue(key, out var running) ? running : 0;

    private static void Release(Dictionary<string, int> inProgress, string key)
    {
        if (InProgress(inProgress, key) <= 1)
        {
            inProgress.Remove(key);
        }
        else
        {
            inProgress[key]--;
        }
    }
}
