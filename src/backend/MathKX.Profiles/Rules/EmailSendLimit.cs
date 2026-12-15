namespace MathKX.Profiles.Rules;

/// <summary>
/// The send limits for email codes (specs/007 research R3): 5 messages an hour to one address, and 5 an hour for one
/// profile. Counted in memory only (R5); an address is counted by a hash of it (<see cref="EmailAddress.CountingKey"/>).
/// A singleton.
/// </summary>
public sealed class EmailSendLimit(TimeProvider time)
{
    public const int PerHour = 5;

    private readonly SlidingWindow _byAddress = new(time, PerHour, TimeSpan.FromHours(1));
    private readonly SlidingWindow _byProfile = new(time, PerHour, TimeSpan.FromHours(1));
    private readonly Lock _gate = new();

    /// <summary>
    /// Takes one send for the address and, when given, the profile, in one step; <c>false</c>, and nothing counted, when
    /// either has none left this hour. A forgotten-ID message counts once against its address, however many profiles it
    /// lists, so it passes no profile.
    /// </summary>
    public bool TryTake(string address, Guid? profileId = null)
    {
        var addressKey = EmailAddress.CountingKey(address);
        var profileKey = profileId?.ToString("N");
        lock (_gate)
        {
            if (_byAddress.IsBlocked(addressKey) || (profileKey is not null && _byProfile.IsBlocked(profileKey)))
            {
                return false;
            }

            _byAddress.Record(addressKey);
            if (profileKey is not null)
            {
                _byProfile.Record(profileKey);
            }

            return true;
        }
    }
}
