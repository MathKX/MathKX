namespace MathKX.Profiles.Mail;

/// <summary>
/// Sends a message to a recovery address (specs/007 research R8). <see cref="ScalewayMailer"/> in production;
/// <see cref="OutboxMailer"/> in development, CI, and tests; <see cref="NoMailer"/> where there is no email. Message contents never go through logging (R14).
/// </summary>
public interface IProfileMailer
{
    Task SendAsync(ProfileMessage message, CancellationToken cancellationToken);
}
