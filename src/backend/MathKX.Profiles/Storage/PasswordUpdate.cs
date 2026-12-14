using Microsoft.EntityFrameworkCore.Query;

namespace MathKX.Profiles.Storage;

internal static class PasswordUpdate
{
    /// <summary>
    /// Every change of a password gives the profile a new security stamp too (data-model.md, <c>profiles</c>), by which
    /// a request that checked the old password finds out (<see cref="Sessions.SignInService"/>).
    /// </summary>
    public static void SetPassword(this UpdateSettersBuilder<Profile> set, string hash) => set
        .SetProperty(p => p.PasswordHash, hash)
        .SetProperty(p => p.SecurityStamp, Guid.NewGuid().ToString())
        .SetProperty(p => p.ConcurrencyStamp, Guid.NewGuid().ToString());
}
