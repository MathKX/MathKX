namespace MathKX.Profiles.Mail;

/// <summary>
/// The mailer of a service that sends no email (specs/007 research R8). Only a profile that got its address while there was
/// a mailer can have a message to send. Each send then fails as when the mail service is down, so the rules for a notice
/// that cannot be sent hold here too (R9).
/// </summary>
public sealed class NoMailer : IProfileMailer
{
    public Task SendAsync(ProfileMessage message, CancellationToken cancellationToken) =>
        Task.FromException(new InvalidOperationException("No mailer is configured."));
}
