using System.Globalization;

namespace MathKX.Profiles.Rules;

/// <summary>
/// The password rule (specs/007 FR-002, research R13): at least eight characters of any kind, no composition rules,
/// and not on the repository's list of common passwords, compared case-insensitively. No outside service is called.
/// No I/O beyond reading the embedded list once.
/// </summary>
public static class PasswordPolicy
{
    public const int MinimumLength = 8;

    public const string TooShort = "too-short";

    public const string TooCommon = "too-common";

    private const string ListResource = "MathKX.Profiles.common-passwords.txt";

    private static readonly Lazy<HashSet<string>> Common = new(LoadList);

    /// <summary>The broken rule as its code, or <c>null</c> when the password is accepted.</summary>
    public static string? Check(string? password)
    {
        // Characters as a reader counts them, so an accented letter or an emoji is one.
        if (password is null || new StringInfo(password).LengthInTextElements < MinimumLength)
        {
            return TooShort;
        }

        return IsCommon(password) ? TooCommon : null;
    }

    /// <summary>Whether the password is on the list, in any case.</summary>
    public static bool IsCommon(string password) => Common.Value.Contains(password);

    private static HashSet<string> LoadList()
    {
        using var stream = typeof(PasswordPolicy).Assembly.GetManifestResourceStream(ListResource)
            ?? throw new InvalidOperationException($"The embedded resource {ListResource} is missing.");
        using var reader = new StreamReader(stream);

        var list = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        while (reader.ReadLine() is { } line)
        {
            if (line.Length > 0 && !line.StartsWith('#'))
            {
                list.Add(line);
            }
        }

        return list;
    }
}
