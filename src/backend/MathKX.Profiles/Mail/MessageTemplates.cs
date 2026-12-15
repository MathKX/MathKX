using System.Globalization;
using System.Reflection;
using System.Text.RegularExpressions;

namespace MathKX.Profiles.Mail;

/// <summary>
/// Renders a <see cref="ProfileMessage"/> from its template in <c>Mail/Templates/</c> (specs/007 contracts/api.md,
/// "Messages"). A template's first line is <c>Subject: …</c>, then a blank line and the text. Placeholders such as
/// <c>{code}</c> are filled in one pass, so a value is never read as a placeholder. Times are Norwegian time.
/// </summary>
public static partial class MessageTemplates
{
    private static readonly TimeZoneInfo NorwegianTime = FindNorwegianTime();

    // The service runs without culture data (invariant globalization), so the months are named here.
    private static readonly string[] NorwegianMonths =
        ["januar", "februar", "mars", "april", "mai", "juni", "juli", "august", "september", "oktober", "november", "desember"];

    private static readonly string[] EnglishMonths =
        ["January", "February", "March", "April", "May", "June", "July", "August", "September", "October", "November", "December"];

    public static MailContent Render(ProfileMessage message) => message switch
    {
        VerificationCodeMessage m => Fill(m.Address, "verification-code", m.Language, new() { ["address"] = m.Address, ["code"] = m.Code }),
        ResetCodeMessage m => Fill(m.Address, "reset-code", m.Language, new() { ["address"] = m.Address, ["learnerId"] = m.LearnerId, ["code"] = m.Code }),
        ForgottenIdMessage m => Fill(m.Address, "forgotten-id", m.Language, new()
        {
            ["address"] = m.Address,
            ["profiles"] = string.Join('\n', m.Profiles.Select(p => $"  {p.LearnerId}   {p.Code}")),
        }),
        ResetNoticeMessage m => Fill(m.Address, "reset-notice", m.Language, new()
        {
            ["address"] = m.Address,
            ["learnerId"] = m.LearnerId,
            ["time"] = Time(m.At, m.Language),
        }),
        InactivityNoticeMessage m => Both(m),
        _ => throw new ArgumentOutOfRangeException(nameof(message), message.GetType().Name, "No template for this message."),
    };

    /// <summary>The Norwegian text, then the English, under one subject.</summary>
    private static MailContent Both(InactivityNoticeMessage message)
    {
        MailContent In(MessageLanguage language) => Fill(message.Address, "inactivity-notice", language, new()
        {
            ["address"] = message.Address,
            ["learnerId"] = message.LearnerId,
            ["date"] = Date(message.DeletionDate, language),
        });

        var nb = In(MessageLanguage.Nb);
        var en = In(MessageLanguage.En);
        return new MailContent(message.Address, $"{nb.Subject} / {en.Subject}", $"{nb.Text}\n\n---\n\n{en.Text}");
    }

    private static MailContent Fill(string to, string name, MessageLanguage language, Dictionary<string, string> values)
    {
        var template = Read($"{name}.{(language == MessageLanguage.En ? "en" : "nb")}.txt");
        var filled = Placeholder().Replace(template, match => values.TryGetValue(match.Groups[1].Value, out var value)
            ? value
            : throw new InvalidOperationException($"The template {name} has no value for {match.Value}."));

        const string subjectPrefix = "Subject: ";
        var lines = filled.ReplaceLineEndings("\n").Split('\n');
        if (!lines[0].StartsWith(subjectPrefix, StringComparison.Ordinal))
        {
            throw new InvalidOperationException($"The template {name} must start with '{subjectPrefix}'.");
        }

        return new MailContent(to, lines[0][subjectPrefix.Length..].Trim(), string.Join('\n', lines.Skip(1)).Trim());
    }

    private static string Time(DateTimeOffset at, MessageLanguage language)
    {
        var local = TimeZoneInfo.ConvertTime(at, NorwegianTime);
        var date = Date(DateOnly.FromDateTime(local.DateTime), language);
        var clock = local.ToString(language == MessageLanguage.En ? "HH:mm" : "HH.mm", CultureInfo.InvariantCulture);
        return language == MessageLanguage.En ? $"on {date} at {clock} Norwegian time" : $"{date} kl. {clock}";
    }

    /// <summary><c>14. januar 2027</c> or <c>14 January 2027</c>.</summary>
    private static string Date(DateOnly date, MessageLanguage language) => language == MessageLanguage.En
        ? $"{date.Day} {EnglishMonths[date.Month - 1]} {date.Year}"
        : $"{date.Day}. {NorwegianMonths[date.Month - 1]} {date.Year}";

    /// <summary>Europe/Oslo, by its IANA name where the system knows it (Linux, as App Service runs), else by Windows' name.</summary>
    private static TimeZoneInfo FindNorwegianTime()
    {
        const string iana = "Europe/Oslo";
        if (TimeZoneInfo.TryFindSystemTimeZoneById(iana, out var zone))
        {
            return zone;
        }

        if (TimeZoneInfo.TryFindSystemTimeZoneById("W. Europe Standard Time", out zone))
        {
            return zone;
        }

        // A system without time zone data: Central European Time, with the EU's summer time.
        var summer = TimeZoneInfo.AdjustmentRule.CreateAdjustmentRule(
            DateTime.MinValue.Date,
            DateTime.MaxValue.Date,
            TimeSpan.FromHours(1),
            TimeZoneInfo.TransitionTime.CreateFloatingDateRule(new DateTime(1, 1, 1, 2, 0, 0), 3, 5, DayOfWeek.Sunday),
            TimeZoneInfo.TransitionTime.CreateFloatingDateRule(new DateTime(1, 1, 1, 3, 0, 0), 10, 5, DayOfWeek.Sunday));
        return TimeZoneInfo.CreateCustomTimeZone(iana, TimeSpan.FromHours(1), iana, "CET", "CEST", [summer]);
    }

    private static string Read(string file)
    {
        using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream($"MathKX.Profiles.Mail.Templates.{file}")
            ?? throw new InvalidOperationException($"The message template {file} is missing.");
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    }

    [GeneratedRegex(@"\{(\w+)\}")]
    private static partial Regex Placeholder();
}
