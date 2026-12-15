using MathKX.Profiles.Mail;
using MathKX.Profiles.Rules;
using MathKX.Profiles.Sessions;
using MathKX.Profiles.Storage;
using Microsoft.EntityFrameworkCore;

namespace MathKX.Profiles.Account;

/// <summary>What became of a change to the recovery address.</summary>
public abstract record EmailOutcome
{
    /// <summary>A code is on its way to the pending address.</summary>
    public sealed record Sent : EmailOutcome;

    /// <summary>The pending address is now the verified one.</summary>
    public sealed record Verified : EmailOutcome;

    /// <summary>The pending address is cancelled, or the address removed.</summary>
    public sealed record Changed : EmailOutcome;

    /// <summary>What was typed is not an address.</summary>
    public sealed record Invalid : EmailOutcome;

    /// <summary>A wrong code, with tries left.</summary>
    public sealed record NoMatch : EmailOutcome;

    /// <summary>The code is past its 15 minutes or its third wrong try, or there is none: a new one is needed.</summary>
    public sealed record CodeExpired : EmailOutcome;

    /// <summary>Too many sends this hour, or too many failures (R3, R5).</summary>
    public sealed record Throttled : EmailOutcome;

    /// <summary>The profile was deleted since the session was read.</summary>
    public sealed record Gone : EmailOutcome;
}

/// <summary>
/// A signed-in learner's recovery address (specs/007 FR-018, FR-019; DL-022). A new address waits as pending until its
/// code is typed; the verified one stays until then. Each change deletes, in its own transaction, every code sent to an
/// address the profile no longer has (R3).
/// </summary>
public sealed class EmailService(
    ProfilesDbContext db,
    EmailCodeStore codes,
    EmailSendLimit sendLimit,
    MailQueue mail,
    ThrottledTries tries,
    TimeProvider time)
{
    /// <summary>Sets the pending address and sends it a new code; the verified address is unchanged.</summary>
    public async Task<EmailOutcome> RequestAsync(Guid profileId, string? typed, MessageLanguage language, CancellationToken cancellationToken = default)
    {
        if (EmailAddress.Parse(typed) is not { } address)
        {
            return new EmailOutcome.Invalid();
        }

        if (!await db.Users.AnyAsync(p => p.Id == profileId, cancellationToken))
        {
            return new EmailOutcome.Gone();
        }

        if (!sendLimit.TryTake(address, profileId))
        {
            return new EmailOutcome.Throttled();
        }

        var now = time.GetUtcNow();
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var updated = await db.Users.Where(p => p.Id == profileId).ExecuteUpdateAsync(
            set => set.SetProperty(p => p.PendingEmail, address).SetProperty(p => p.PendingEmailSince, now),
            cancellationToken);
        if (updated == 0)
        {
            return new EmailOutcome.Gone();
        }

        var code = await codes.ReplaceAsync(profileId, EmailCode.Verify, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        mail.Enqueue(new VerificationCodeMessage(address, code, language));
        return new EmailOutcome.Sent();
    }

    /// <summary>
    /// With the right code, the pending address becomes the verified one, and any reset code sent to the old one stops
    /// working. Wrong codes are throttled as passwords are (R5).
    /// </summary>
    /// <param name="address">The client's network address, as a throttling key only. It is never stored.</param>
    public async Task<EmailOutcome> VerifyAsync(Guid profileId, string? typed, string address, CancellationToken cancellationToken = default)
    {
        var profile = await db.Users.AsNoTracking().SingleOrDefaultAsync(p => p.Id == profileId, cancellationToken);
        if (profile is null)
        {
            return new EmailOutcome.Gone();
        }

        return await tries.RunAsync<EmailOutcome>(
            profile.NormalizedUserName,
            address,
            () => CheckAndVerifyAsync(profile, typed, cancellationToken),
            outcome => outcome is EmailOutcome.NoMatch or EmailOutcome.CodeExpired,
            new EmailOutcome.Throttled(),
            cancellationToken);
    }

    /// <summary>Cancels a pending change; the verified address is unchanged.</summary>
    public async Task<EmailOutcome> CancelPendingAsync(Guid profileId, CancellationToken cancellationToken = default)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var updated = await db.Users.Where(p => p.Id == profileId).ExecuteUpdateAsync(
            set => set.SetProperty(p => p.PendingEmail, (string?)null).SetProperty(p => p.PendingEmailSince, (DateTimeOffset?)null),
            cancellationToken);
        await codes.DeleteAsync(profileId, EmailCode.Verify, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return updated == 0 ? new EmailOutcome.Gone() : new EmailOutcome.Changed();
    }

    /// <summary>Removes the verified and any pending address, and every email code of the profile.</summary>
    public async Task<EmailOutcome> RemoveAsync(Guid profileId, CancellationToken cancellationToken = default)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var updated = await db.Users.Where(p => p.Id == profileId).ExecuteUpdateAsync(
            set => set
                .SetProperty(p => p.VerifiedEmail, (string?)null)
                .SetProperty(p => p.PendingEmail, (string?)null)
                .SetProperty(p => p.PendingEmailSince, (DateTimeOffset?)null),
            cancellationToken);
        await codes.DeleteAllAsync(profileId, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return updated == 0 ? new EmailOutcome.Gone() : new EmailOutcome.Changed();
    }

    private async Task<EmailOutcome> CheckAndVerifyAsync(Profile profile, string? typed, CancellationToken cancellationToken)
    {
        var pending = EmailAddress.PendingStands(profile.PendingEmailSince, time.GetUtcNow()) ? profile.PendingEmail : null;
        var judged = await codes.JudgeAsync(profile.Id, EmailCode.Verify, typed, cancellationToken);
        if (pending is null || judged is null || judged.Check == EmailCodeCheck.Spent)
        {
            return new EmailOutcome.CodeExpired();
        }

        if (judged.Check == EmailCodeCheck.Wrong)
        {
            return new EmailOutcome.NoMatch();
        }

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);

        // Only the address the code was sent to: a change since it was read deleted this code, and then nothing changes.
        var updated = await db.Users
            .Where(p => p.Id == profile.Id && p.PendingEmail == pending)
            .ExecuteUpdateAsync(
                set => set
                    .SetProperty(p => p.VerifiedEmail, pending)
                    .SetProperty(p => p.PendingEmail, (string?)null)
                    .SetProperty(p => p.PendingEmailSince, (DateTimeOffset?)null),
                cancellationToken);
        if (updated == 0 || !await codes.UseAsync(profile.Id, EmailCode.Verify, judged.Digest, cancellationToken))
        {
            return new EmailOutcome.CodeExpired();
        }

        // A reset code went to the address that is now replaced.
        await codes.DeleteAsync(profile.Id, EmailCode.Reset, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return new EmailOutcome.Verified();
    }
}
