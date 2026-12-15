namespace MathKX.Profiles.Mail;

/// <summary>The language of a message: that of the request that caused it (specs/007 contracts/api.md, "Messages").</summary>
public enum MessageLanguage
{
    Nb,
    En,
}

public static class MessageLanguages
{
    /// <summary>The app's code for a language; anything else is Norwegian Bokmål, the app's own default.</summary>
    public static MessageLanguage Parse(string? language) =>
        string.Equals(language?.Trim(), "en", StringComparison.OrdinalIgnoreCase) ? MessageLanguage.En : MessageLanguage.Nb;
}

/// <summary>
/// A message to a recovery address (specs/007 FR-020, FR-037; ADR 0013). Each carries only what the contract's
/// "Messages" table lists for it: never a link with a token, a password, or any learning data.
/// </summary>
public abstract record ProfileMessage(string Address);

/// <summary>The code that verifies a pending address. It carries no learner ID.</summary>
public sealed record VerificationCodeMessage(string Address, string Code, MessageLanguage Language) : ProfileMessage(Address);

/// <summary>A reset code asked for by learner ID (FR-014).</summary>
public sealed record ResetCodeMessage(string Address, string LearnerId, string Code, MessageLanguage Language) : ProfileMessage(Address);

/// <summary>One profile in a forgotten-ID message, with its own reset code.</summary>
public sealed record ForgottenIdEntry(string LearnerId, string Code);

/// <summary>Every active profile verified with the address, each with its own reset code (FR-015).</summary>
public sealed record ForgottenIdMessage(string Address, IReadOnlyList<ForgottenIdEntry> Profiles, MessageLanguage Language) : ProfileMessage(Address);

/// <summary>The notice after a reset, by either way (FR-037).</summary>
public sealed record ResetNoticeMessage(string Address, string LearnerId, DateTimeOffset At, MessageLanguage Language) : ProfileMessage(Address);

/// <summary>The inactivity notice, 30 days before deletion, in both languages (FR-032; sent from slice 7).</summary>
public sealed record InactivityNoticeMessage(string Address, string LearnerId, DateOnly DeletionDate) : ProfileMessage(Address);

/// <summary>A message as it is sent: plain text, with no tracking (research R8).</summary>
public sealed record MailContent(string To, string Subject, string Text);
