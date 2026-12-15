using System.Security.Cryptography;
using System.Text;

namespace MathKX.Profiles.Rules;

/// <summary>A new email code: the code to send, never stored, and what is stored.</summary>
/// <param name="Code">Six digits.</param>
public sealed record NewEmailCode(string Code, byte[] Salt, byte[] Digest, DateTimeOffset ExpiresAt);

/// <summary>A stored email code, as the rule needs it.</summary>
public sealed record StoredEmailCode(byte[] Salt, byte[] Digest, DateTimeOffset ExpiresAt, int WrongTries);

/// <summary>What a typed code does to a stored one.</summary>
public enum EmailCodeCheck
{
    /// <summary>The right code in time. The code is used up.</summary>
    Match,

    /// <summary>A wrong code, with tries left. The stored code counts one more wrong try.</summary>
    Wrong,

    /// <summary>
    /// Past its 15 minutes, or this was the third wrong try. The code is deleted, and a new one is needed
    /// (<c>code-expired</c>).
    /// </summary>
    Spent,
}

/// <summary>
/// Email codes (specs/007 FR-014, FR-019, research R3): six digits from a cryptographic source, valid for 15 minutes, and
/// deleted at the third wrong try. One code per profile and purpose; a new one replaces the old. Stored as SHA-256 of a
/// salt and the code: the expiry and the tries are the protection, and a slow hash adds nothing for a six-digit space.
/// No I/O.
/// </summary>
public static class EmailCode
{
    public const int Length = 6;

    public const int MaxWrongTries = 3;

    public static readonly TimeSpan Lifetime = TimeSpan.FromMinutes(15);

    /// <summary>The purpose of a code that verifies a pending address (DL-022).</summary>
    public const string Verify = "verify";

    /// <summary>The purpose of a code that resets the password (FR-014, FR-015).</summary>
    public const string Reset = "reset";

    private const int SaltBytes = 16;

    public static NewEmailCode New(DateTimeOffset now)
    {
        Span<char> digits = stackalloc char[Length];
        for (var i = 0; i < Length; i++)
        {
            digits[i] = (char)('0' + RandomNumberGenerator.GetInt32(10));
        }

        var code = new string(digits);
        var salt = RandomNumberGenerator.GetBytes(SaltBytes);
        return new NewEmailCode(code, salt, Digest(code, salt), now + Lifetime);
    }

    /// <summary>A typed code without spaces or hyphens, or <c>null</c> when it cannot be one.</summary>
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

            if (c is < '0' or > '9')
            {
                return null;
            }

            compact.Append(c);
        }

        return compact.Length == Length ? compact.ToString() : null;
    }

    public static byte[] Digest(string normalized, byte[] salt)
    {
        var code = Encoding.UTF8.GetBytes(normalized);
        var input = new byte[salt.Length + code.Length];
        salt.CopyTo(input, 0);
        code.CopyTo(input, salt.Length);
        return SHA256.HashData(input);
    }

    /// <summary>Judges a typed code against a stored one at <paramref name="now"/>. An expired code is spent, whatever was typed.</summary>
    public static EmailCodeCheck Check(StoredEmailCode stored, string? typed, DateTimeOffset now)
    {
        if (now >= stored.ExpiresAt || stored.WrongTries >= MaxWrongTries)
        {
            return EmailCodeCheck.Spent;
        }

        var normalized = Normalize(typed);
        if (normalized is not null && CryptographicOperations.FixedTimeEquals(Digest(normalized, stored.Salt), stored.Digest))
        {
            return EmailCodeCheck.Match;
        }

        return stored.WrongTries + 1 >= MaxWrongTries ? EmailCodeCheck.Spent : EmailCodeCheck.Wrong;
    }
}
