using System.Globalization;
using System.Security.Cryptography;
using MathKX.Profiles.Rules;
using Microsoft.AspNetCore.DataProtection;

namespace MathKX.Profiles.Setup;

/// <summary>
/// The offer that step 1 holds before anything is stored (specs/007 research R13): the offered learner ID, protected
/// with ASP.NET Core Data Protection and valid for an hour. The time it was made is inside the protected payload and
/// read from <see cref="TimeProvider"/>, rather than an <c>ITimeLimitedDataProtector</c>'s own clock, so the hour can
/// be tested with a fake clock.
/// </summary>
public sealed class SetupOffers(IDataProtectionProvider protection, TimeProvider time)
{
    public static readonly TimeSpan Lifetime = TimeSpan.FromHours(1);

    private readonly IDataProtector _protector = protection.CreateProtector("MathKX.Profiles.SetupOffer.v1");

    public string Protect(LearnerId id) =>
        _protector.Protect($"{id.Normalized}|{time.GetUtcNow().ToUnixTimeMilliseconds().ToString(CultureInfo.InvariantCulture)}");

    /// <summary>The offered ID, unless the offer is not one or is more than an hour old.</summary>
    public bool TryRead(string? offer, out LearnerId id)
    {
        id = default;
        if (string.IsNullOrEmpty(offer) || offer.Length > 1024)
        {
            return false;
        }

        string payload;
        try
        {
            payload = _protector.Unprotect(offer);
        }
        catch (CryptographicException)
        {
            return false;
        }

        var parts = payload.Split('|');
        if (parts.Length != 2
            || !long.TryParse(parts[1], NumberStyles.None, CultureInfo.InvariantCulture, out var madeAt)
            || !LearnerId.TryParse(parts[0], out id))
        {
            return false;
        }

        var age = time.GetUtcNow() - DateTimeOffset.FromUnixTimeMilliseconds(madeAt);
        return age >= TimeSpan.Zero && age <= Lifetime;
    }
}
