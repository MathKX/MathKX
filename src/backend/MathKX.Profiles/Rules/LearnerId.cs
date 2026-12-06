using System.Security.Cryptography;

namespace MathKX.Profiles.Rules;

/// <summary>
/// The learner ID (specs/007 research R13, FR-001): <c>MKX-</c> and eight symbols from 31, with no 0, O, 1, I, or L.
/// Shown as <c>MKX-7K3P9QXD</c>. Typed in any case, with spaces or hyphens between the groups, so the prototype's
/// <c>MKX-7K3P-9QXD</c> is accepted too. The normalized form, <c>MKX7K3P9QXD</c>, is the one compared and stored
/// for lookups. No I/O.
/// </summary>
public readonly record struct LearnerId
{
    /// <summary>The 31 symbols an ID is drawn from.</summary>
    public const string Alphabet = "23456789ABCDEFGHJKMNPQRSTUVWXYZ";

    private const string Prefix = "MKX";
    private const int Length = 8;

    private readonly string _symbols;

    private LearnerId(string symbols)
    {
        _symbols = symbols;
    }

    /// <summary>The form lookups compare: <c>MKX7K3P9QXD</c>.</summary>
    public string Normalized => Prefix + _symbols;

    /// <summary>The form a learner is shown: <c>MKX-7K3P9QXD</c>.</summary>
    public string Display => $"{Prefix}-{_symbols}";

    /// <summary>A new ID, each symbol drawn without modulo bias.</summary>
    public static LearnerId New()
    {
        Span<char> symbols = stackalloc char[Length];
        for (var i = 0; i < Length; i++)
        {
            symbols[i] = Alphabet[RandomNumberGenerator.GetInt32(Alphabet.Length)];
        }

        return new LearnerId(new string(symbols));
    }

    /// <summary>Reads a typed ID. Spaces and hyphens are ignored, and case does not matter.</summary>
    public static bool TryParse(string? typed, out LearnerId id)
    {
        id = default;
        if (string.IsNullOrWhiteSpace(typed) || typed.Length > 32)
        {
            return false;
        }

        Span<char> compact = stackalloc char[typed.Length];
        var count = 0;
        foreach (var c in typed)
        {
            if (c == '-' || char.IsWhiteSpace(c))
            {
                continue;
            }

            compact[count++] = char.ToUpperInvariant(c);
        }

        var candidate = compact[..count];
        if (candidate.Length != Prefix.Length + Length || !candidate.StartsWith(Prefix, StringComparison.Ordinal))
        {
            return false;
        }

        var symbols = candidate[Prefix.Length..];
        foreach (var c in symbols)
        {
            if (!Alphabet.Contains(c, StringComparison.Ordinal))
            {
                return false;
            }
        }

        id = new LearnerId(new string(symbols));
        return true;
    }

    /// <inheritdoc />
    public override string ToString() => Display;
}
