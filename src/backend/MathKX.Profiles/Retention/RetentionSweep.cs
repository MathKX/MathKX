using MathKX.Profiles.Mail;
using MathKX.Profiles.Rules;
using MathKX.Profiles.Storage;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace MathKX.Profiles.Retention;

/// <summary>
/// One sweep: deletes what <see cref="RetentionRules"/> says is due, and sends the inactivity notices (specs/007 FR-032, research
/// R9). Each deletion is one statement that asks again for what makes a row due, so a sign-in at the same moment either
/// comes first and keeps the profile, or finds it gone. Two instances can sweep at once.
/// </summary>
public sealed class RetentionSweep(ProfilesDbContext db, IProfileMailer mailer, ILogger<RetentionSweep> logger, TimeProvider time)
{
    public async Task RunAsync(CancellationToken cancellationToken = default)
    {
        var now = time.GetUtcNow();

        // The notices first, so that a profile whose notice can be sent now is not deleted without one.
        await StepAsync("inactivity notices", () => SendNoticesAsync(now, cancellationToken), cancellationToken);

        // Everything under a profile goes with its row, by cascade (FR-036).
        await StepAsync("deleted profiles", () => db.Users.Where(RetentionRules.DeletionDue(now)).ExecuteDeleteAsync(cancellationToken), cancellationToken);
        await StepAsync("inactive profiles", () => db.Users.Where(RetentionRules.InactiveDue(now)).ExecuteDeleteAsync(cancellationToken), cancellationToken);
        await StepAsync("pending setups", () => db.PendingSetups.Where(RetentionRules.SetupDue(now)).ExecuteDeleteAsync(cancellationToken), cancellationToken);
        await StepAsync("sessions", () => db.Sessions.Where(RetentionRules.SessionDue(now)).ExecuteDeleteAsync(cancellationToken), cancellationToken);
        await StepAsync("email codes", () => db.EmailCodes.Where(RetentionRules.EmailCodeDue(now)).ExecuteDeleteAsync(cancellationToken), cancellationToken);
        await StepAsync(
            "pending addresses",
            () => db.Users.Where(RetentionRules.PendingEmailDue(now)).ExecuteUpdateAsync(
                set => set.SetProperty(p => p.PendingEmail, (string?)null).SetProperty(p => p.PendingEmailSince, (DateTimeOffset?)null),
                cancellationToken),
            cancellationToken);
    }

    /// <summary>One step's failure leaves the others their turn; the next sweep tries it again. Only counts are logged (R14).</summary>
    private async Task StepAsync(string what, Func<Task<int>> step, CancellationToken cancellationToken)
    {
        try
        {
            if (await step() is > 0 and var count)
            {
                logger.LogInformation("Retention: {Count} {What}.", count, what);
            }
        }
        catch (Exception exception) when (!cancellationToken.IsCancellationRequested)
        {
            logger.LogError("Retention: {What} failed: {Failure}.", what, exception.GetType().Name);
        }
    }

    /// <summary>
    /// Sent here and not through <see cref="MailQueue"/>, whose messages are lost when the service stops: a notice counts as
    /// sent only once the mail service has taken it. Marking it holds the profile's row until then, so no other instance
    /// sends it too, and a sign-in before it means that none is sent.
    /// </summary>
    private async Task<int> SendNoticesAsync(DateTimeOffset now, CancellationToken cancellationToken)
    {
        var due = await db.Users.AsNoTracking()
            .Where(RetentionRules.NoticeDue(now))
            .OrderBy(p => p.LastSignInAt)
            .Select(p => new { p.Id, p.UserName, p.VerifiedEmail, p.LastSignInAt })
            .ToListAsync(cancellationToken);

        var sent = 0;
        foreach (var profile in due)
        {
            try
            {
                await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
                var marked = await db.Users
                    .Where(RetentionRules.NoticeDue(now))
                    .Where(p => p.Id == profile.Id && p.VerifiedEmail == profile.VerifiedEmail)
                    .ExecuteUpdateAsync(set => set.SetProperty(p => p.InactivityNoticeSentAt, now), cancellationToken);
                if (marked == 0)
                {
                    continue;
                }

                var deletion = DateOnly.FromDateTime(RetentionRules.InactiveDeletion(profile.LastSignInAt, now).UtcDateTime);
                await mailer.SendAsync(new InactivityNoticeMessage(profile.VerifiedEmail!, profile.UserName!, deletion), cancellationToken);
                await transaction.CommitAsync(cancellationToken);
                sent++;
            }
            catch (Exception exception) when (!cancellationToken.IsCancellationRequested)
            {
                logger.LogError("An inactivity notice could not be sent: {Failure}.", exception.GetType().Name);
            }
        }

        return sent;
    }
}
