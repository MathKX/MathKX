using System.Globalization;
using Microsoft.Extensions.Logging;

namespace MathKX.Profiles.Mail;

/// <summary>A message the outbox kept, and how it reads.</summary>
public sealed record OutboxEntry(ProfileMessage Message, MailContent Content);

/// <summary>
/// Keeps messages in memory instead of sending them (specs/007 research R8), for development, CI, and tests, where tests
/// read the codes from it. In Development only, it also writes each message as a file to a folder git ignores
/// (<c>.dev-mail/</c> in the API project), so a contributor can read a code, and logs only that it did: no address,
/// ID, or code. A singleton.
/// </summary>
public sealed class OutboxMailer(ILogger<OutboxMailer> logger, string? folder = null) : IProfileMailer
{
    /// <summary>The most messages kept; older ones are dropped.</summary>
    public const int Capacity = 500;

    private readonly Lock _gate = new();
    private readonly List<OutboxEntry> _entries = [];
    private int _written;

    public IReadOnlyList<OutboxEntry> Entries
    {
        get
        {
            lock (_gate)
            {
                return [.. _entries];
            }
        }
    }

    public async Task SendAsync(ProfileMessage message, CancellationToken cancellationToken)
    {
        var content = MessageTemplates.Render(message);
        lock (_gate)
        {
            if (_entries.Count >= Capacity)
            {
                _entries.RemoveAt(0);
            }

            _entries.Add(new OutboxEntry(message, content));
        }

        if (folder is null)
        {
            return;
        }

        Directory.CreateDirectory(folder);
        var number = Interlocked.Increment(ref _written);
        var name = $"{DateTimeOffset.UtcNow.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture)}-{number:D4}.txt";
        await File.WriteAllTextAsync(
            Path.Combine(folder, name),
            $"To: {content.To}\nSubject: {content.Subject}\n\n{content.Text}\n",
            cancellationToken);
        logger.LogInformation("A message was written to the development mail folder.");
    }

    /// <summary>Forgets every message kept.</summary>
    public void Clear()
    {
        lock (_gate)
        {
            _entries.Clear();
        }
    }
}
