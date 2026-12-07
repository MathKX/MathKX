using System.Buffers.Text;
using System.Security.Cryptography;
using System.Text;

namespace MathKX.Profiles.Rules;

/// <summary>
/// The opaque tokens the browser holds for a session or a setup (research R4): 32 random bytes as base64url. Only
/// their SHA-256 is stored. No I/O.
/// </summary>
public static class OpaqueToken
{
    private const int Bytes = 32;

    /// <summary>The longest token accepted for hashing; anything longer cannot be one.</summary>
    private const int MaxLength = 64;

    public static string New() => Base64Url.EncodeToString(RandomNumberGenerator.GetBytes(Bytes));

    /// <summary>The stored form, or <c>null</c> for text that cannot be a token.</summary>
    public static byte[]? Hash(string? token) =>
        string.IsNullOrEmpty(token) || token.Length > MaxLength ? null : SHA256.HashData(Encoding.ASCII.GetBytes(token));
}
