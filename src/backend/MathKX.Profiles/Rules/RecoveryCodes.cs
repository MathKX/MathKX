using System.Security.Cryptography;
using System.Text;

namespace MathKX.Profiles.Rules;

/// <summary>A new set of recovery codes: the codes to show once, and what is stored (research R3).</summary>
/// <param name="Codes">Ten codes, shown as <c>XXXXX-XXXXX</c>. Never stored.</param>
/// <param name="Salt">The set's one salt.</param>
/// <param name="Digests">Each code's digest, in the order of <paramref name="Codes"/>; the index is the slot.</param>
public sealed record RecoveryCodeSet(IReadOnlyList<string> Codes, byte[] Salt, IReadOnlyList<byte[]> Digests);

/// <summary>
/// Recovery codes (specs/007 FR-013, research R3): ten per set, each 10 symbols from the learner-ID alphabet. Each is
/// stored as PBKDF2-HMAC-SHA512 with the set's one salt, so checking a typed code costs one hash, compared against the
/// set's unused digests in constant time. No I/O.
/// </summary>
public static class RecoveryCodes
{
    public const int Count = 10;

    public const int Length = 10;

    /// <summary>The password hash's count (research R2).</summary>
    public const int Iterations = ProfilesSetup.PasswordIterations;

    private const int SaltBytes = 16;
    private const int DigestBytes = 64;

    /// <summary>Ten distinct codes, a fresh salt, and their digests.</summary>
    public static RecoveryCodeSet NewSet()
    {
        var normalized = new HashSet<string>(StringComparer.Ordinal);
        while (normalized.Count < Count)
        {
            normalized.Add(NewCode());
        }

        var codes = normalized.ToArray();
        var salt = RandomNumberGenerator.GetBytes(SaltBytes);
        var digests = new byte[Count][];

        // Ten slow hashes; on more than one core they run side by side.
        Parallel.For(0, Count, i => digests[i] = Digest(codes[i], salt));

        return new RecoveryCodeSet(codes.Select(Display).ToArray(), salt, digests);
    }

    /// <summary>
    /// A typed code in the form that is hashed: upper case, without spaces or hyphens. <c>null</c> when it cannot be
    /// a code, so it is refused without a hash.
    /// </summary>
    public static string? Normalize(string? typed)
    {
        if (string.IsNullOrWhiteSpace(typed) || typed.Length > 32)
        {
            return null;
        }

        var compact = new StringBuilder(Length);
        foreach (var c in typed)
        {
            if (c == '-' || char.IsWhiteSpace(c))
            {
                continue;
            }

            var upper = char.ToUpperInvariant(c);
            if (!LearnerId.Alphabet.Contains(upper, StringComparison.Ordinal))
            {
                return null;
            }

            compact.Append(upper);
        }

        return compact.Length == Length ? compact.ToString() : null;
    }

    /// <summary>A normalized code's digest with the set's salt.</summary>
    public static byte[] Digest(string normalized, byte[] salt) =>
        Rfc2898DeriveBytes.Pbkdf2(Encoding.UTF8.GetBytes(normalized), salt, Iterations, HashAlgorithmName.SHA512, DigestBytes);

    /// <summary>
    /// The slot whose unused code was typed, or <c>null</c>. One hash, then every unused digest is compared in
    /// constant time, so the time does not tell which slot matched or how close a guess was.
    /// </summary>
    public static int? Match(string? typed, byte[] salt, IEnumerable<(int Slot, byte[] Digest)> unusedDigests)
    {
        var normalized = Normalize(typed);
        if (normalized is null)
        {
            return null;
        }

        var digest = Digest(normalized, salt);
        int? match = null;
        foreach (var (slot, stored) in unusedDigests)
        {
            if (CryptographicOperations.FixedTimeEquals(digest, stored) && match is null)
            {
                match = slot;
            }
        }

        return match;
    }

    private static string NewCode()
    {
        Span<char> symbols = stackalloc char[Length];
        for (var i = 0; i < Length; i++)
        {
            symbols[i] = LearnerId.Alphabet[RandomNumberGenerator.GetInt32(LearnerId.Alphabet.Length)];
        }

        return new string(symbols);
    }

    private static string Display(string normalized) => $"{normalized[..5]}-{normalized[5..]}";
}
