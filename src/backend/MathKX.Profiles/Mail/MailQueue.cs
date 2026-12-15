using System.Threading.Channels;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace MathKX.Profiles.Mail;

/// <summary>
/// Messages wait here to be sent after the request that caused them has answered (specs/007 FR-014, FR-015). So the time
/// of an answer does not tell whether a profile has an address, and a slow or failing mail service never holds up a
/// learner. A message still waiting when the service stops is lost; the learner asks for a new code. A singleton.
/// </summary>
public sealed class MailQueue
{
    private readonly Channel<ProfileMessage> _messages = Channel.CreateUnbounded<ProfileMessage>(new UnboundedChannelOptions { SingleReader = true });
    private int _waiting;

    public void Enqueue(ProfileMessage message)
    {
        Interlocked.Increment(ref _waiting);
        if (!_messages.Writer.TryWrite(message))
        {
            Interlocked.Decrement(ref _waiting);
        }
    }

    /// <summary>Messages enqueued and not yet handed to the mailer, or being sent now.</summary>
    public int Waiting => Volatile.Read(ref _waiting);

    internal ChannelReader<ProfileMessage> Reader => _messages.Reader;

    internal void Done() => Interlocked.Decrement(ref _waiting);
}

/// <summary>Sends what <see cref="MailQueue"/> holds, one message at a time, and logs a failure without its contents (R14).</summary>
public sealed class MailSender(MailQueue queue, IProfileMailer mailer, ILogger<MailSender> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await foreach (var message in queue.Reader.ReadAllAsync(stoppingToken))
        {
            try
            {
                await mailer.SendAsync(message, stoppingToken);
            }
            catch (Exception exception) when (exception is not OperationCanceledException || !stoppingToken.IsCancellationRequested)
            {
                logger.LogError("A message could not be sent: {Failure}.", exception.GetType().Name);
            }
            finally
            {
                queue.Done();
            }
        }
    }
}
