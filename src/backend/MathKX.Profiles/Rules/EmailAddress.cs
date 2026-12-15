using System.Net.Mail;
using System.Security.Cryptography;
using System.Text;

namespace MathKX.Profiles.Rules;

/// <summary>
/// A recovery address as typed (specs/007 FR-018): a plain address, without a display name, of at most 254 characters,
/// whose domain has a dot. It is kept as typed, trimmed, and compared without regard to case. No I/O.
/// </summary>
public static class EmailAddress
{
    public const int MaxLength = 254;

    /// <summary>A pending address is discarded this long after it was set (FR-019).</summary>
    public static readonly TimeSpan PendingLifetime = TimeSpan.FromDays(7);

    /// <summary>Whether a pending address set at <paramref name="since"/> still stands at <paramref name="now"/>.</summary>
    public static bool PendingStands(DateTimeOffset? since, DateTimeOffset now) => since is { } set && now < set + PendingLifetime;

    /// <summary>The address to store and send to, or <c>null</c> when it is not one.</summary>
    public static string? Parse(string? typed)
    {
        var address = typed?.Trim();
        if (string.IsNullOrEmpty(address) || address.Length > MaxLength || address.Any(c => char.IsWhiteSpace(c) || char.IsControl(c)))
        {
            return null;
        }

        var at = address.LastIndexOf('@');
        if (at <= 0 || at == address.Length - 1 || !address[(at + 1)..].Contains('.', StringComparison.Ordinal)
            || address[(at + 1)..].StartsWith('.') || address.EndsWith('.'))
        {
            return null;
        }

        return MailAddress.TryCreate(address, out var parsed) && parsed.Address == address && parsed.DisplayName.Length == 0
            ? address
            : null;
    }

    /// <summary>The form two addresses are compared in.</summary>
    public static string Comparable(string address) => address.Trim().ToLowerInvariant();

    /// <summary>
    /// A key for counting sends to an address in memory (research R3, R5). A hash, so no address is held in the counts.
    /// </summary>
    public static string CountingKey(string address) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(Comparable(address))));
}
