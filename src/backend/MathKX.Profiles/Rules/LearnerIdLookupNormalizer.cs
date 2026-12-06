using System.Diagnostics.CodeAnalysis;
using Microsoft.AspNetCore.Identity;

namespace MathKX.Profiles.Rules;

/// <summary>
/// Identity's lookup normalizer for profiles (specs/007 research R13). A learner ID in any accepted form becomes
/// its normalized form, so creation and every lookup agree: <c>mkx 7k3p 9qxd</c> finds <c>MKX-7K3P9QXD</c>.
/// Identity's default only upper-cases. Anything that is not an ID, such as an email, is upper-cased as before.
/// </summary>
public sealed class LearnerIdLookupNormalizer : ILookupNormalizer
{
    [return: NotNullIfNotNull(nameof(name))]
    public string? NormalizeName(string? name)
    {
        if (name is null)
        {
            return null;
        }

        return LearnerId.TryParse(name, out var id) ? id.Normalized : name.Normalize().ToUpperInvariant();
    }

    [return: NotNullIfNotNull(nameof(email))]
    public string? NormalizeEmail(string? email) => email?.Normalize().ToUpperInvariant();
}
