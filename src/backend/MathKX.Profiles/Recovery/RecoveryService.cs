using MathKX.Profiles.Mail;
using MathKX.Profiles.Rules;
using MathKX.Profiles.Sessions;
using MathKX.Profiles.Storage;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace MathKX.Profiles.Recovery;

/// <summary>What became of a reset.</summary>
public abstract record ResetOutcome
{
    /// <summary>The new password is in force, and every session of the profile has ended (FR-016).</summary>
    public sealed record Done : ResetOutcome;

    /// <summary>The new password broke a rule (<see cref="PasswordPolicy"/>); the code was not looked at.</summary>
    public sealed record Refused(string Code) : ResetOutcome;

    /// <summary>A wrong ID, a wrong or used code, and another profile's code alike.</summary>
    public sealed record NoMatch : ResetOutcome;

    /// <summary>The email code is past its 15 minutes or its third wrong try: a new one is needed.</summary>
    public sealed record CodeExpired : ResetOutcome;

    /// <summary>Too many failures on this ID or from this address, sign-ins included (R5).</summary>
    public sealed record Throttled : ResetOutcome;
}

/// <summary>
/// A forgotten password, reset without signing in, by recovery code or email code, and a forgotten ID found by email
/// (specs/007 FR-013 to FR-016, US3). After every reset, the profile's verified address gets a notice (FR-037).
/// </summary>
public sealed class RecoveryService(
    ProfilesDbContext db,
    IPasswordHasher<Profile> hasher,
    ThrottledTries tries,
    SessionStore sessions,
    EmailCodeStore codes,
    EmailSendLimit sendLimit,
    MailQueue mail,
    TimeProvider time)
{
    /// <summary>The salt an unknown ID's code is hashed with, so a wrong ID costs what a wrong code costs.</summary>
    private static readonly byte[] NoSalt = new byte[16];

    /// <param name="address">The client's network address, as a throttling key only. It is never stored.</param>
    public async Task<ResetOutcome> ResetByCodeAsync(
        string? learnerId,
        string? recoveryCode,
        string? newPassword,
        MessageLanguage language,
        string address,
        CancellationToken cancellationToken = default)
    {
        // First, because it says nothing about the ID or the code, and a refused password must not cost the learner a try.
        if (PasswordPolicy.Check(newPassword) is { } broken)
        {
            return new ResetOutcome.Refused(broken);
        }

        var normalized = LearnerId.TryParse(learnerId, out var id) ? id.Normalized : null;
        return await tries.RunAsync<ResetOutcome>(
            normalized,
            address,
            () => CheckAndResetAsync(normalized, recoveryCode, newPassword!, language, cancellationToken),
            outcome => outcome is ResetOutcome.NoMatch,
            new ResetOutcome.Throttled(),
            cancellationToken);
    }

    private async Task<ResetOutcome> CheckAndResetAsync(
        string? normalized,
        string? typed,
        string newPassword,
        MessageLanguage language,
        CancellationToken cancellationToken)
    {
        // A profile whose deletion was asked for is hidden from everything but sign-in (data-model.md, "States").
        var profile = normalized is null
            ? null
            : await db.Users.AsNoTracking().SingleOrDefaultAsync(p => p.NormalizedUserName == normalized && p.DeletionRequestedAt == null, cancellationToken);
        var unused = profile is null
            ? []
            : await db.RecoveryCodes.AsNoTracking().Where(c => c.ProfileId == profile.Id && c.UsedAt == null).ToListAsync(cancellationToken);

        var slot = RecoveryCodes.Match(typed, unused.Count > 0 ? unused[0].Salt : NoSalt, unused.Select(c => ((int)c.Slot, c.Digest)));
        if (profile is null || slot is null)
        {
            return new ResetOutcome.NoMatch();
        }

        var code = unused.Single(c => c.Slot == slot);
        var hash = hasher.HashPassword(profile, newPassword);

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);

        // The profile's row first: a sign-in or another change of the password now waits for this one, and then finds a
        // new security stamp. So no session made with the old password outlives the reset.
        var updated = await db.Users
            .Where(p => p.Id == profile.Id && p.DeletionRequestedAt == null)
            .ExecuteUpdateAsync(set => set.SetPassword(hash), cancellationToken);

        // Used by another request, or replaced by a new set, since it was read: then nothing changes.
        var taken = await db.RecoveryCodes
            .Where(c => c.ProfileId == profile.Id && c.Slot == code.Slot && c.Digest == code.Digest && c.UsedAt == null)
            .ExecuteUpdateAsync(set => set.SetProperty(c => c.UsedAt, time.GetUtcNow()), cancellationToken);
        if (updated == 0 || taken == 0)
        {
            return new ResetOutcome.NoMatch();
        }

        await sessions.DeleteAllAsync(profile.Id, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        SendNotice(profile, language);
        return new ResetOutcome.Done();
    }

    /// <summary>
    /// Sends a reset code to the profile's verified address, if it has one (FR-014). The caller answers the same whatever
    /// happens here, and the message leaves after the answer (<see cref="MailQueue"/>), so nothing tells whether it did.
    /// </summary>
    public async Task SendResetCodeAsync(string? learnerId, MessageLanguage language, CancellationToken cancellationToken = default)
    {
        if (!LearnerId.TryParse(learnerId, out var id))
        {
            return;
        }

        var profile = await db.Users.AsNoTracking()
            .SingleOrDefaultAsync(p => p.NormalizedUserName == id.Normalized && p.DeletionRequestedAt == null, cancellationToken);
        if (profile is not { VerifiedEmail: { } address, UserName: { } shown } || !sendLimit.TryTake(address, profile.Id))
        {
            return;
        }

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        if (!await HoldAsync(profile.Id, address, cancellationToken))
        {
            return;
        }

        var code = await codes.ReplaceAsync(profile.Id, EmailCode.Reset, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        mail.Enqueue(new ResetCodeMessage(address, shown, code, language));
    }

    /// <summary>A reset with a code sent by email. The new password is checked first, as for a recovery code.</summary>
    /// <param name="address">The client's network address, as a throttling key only. It is never stored.</param>
    public async Task<ResetOutcome> ResetByEmailAsync(
        string? learnerId,
        string? emailCode,
        string? newPassword,
        MessageLanguage language,
        string address,
        CancellationToken cancellationToken = default)
    {
        if (PasswordPolicy.Check(newPassword) is { } broken)
        {
            return new ResetOutcome.Refused(broken);
        }

        var normalized = LearnerId.TryParse(learnerId, out var id) ? id.Normalized : null;
        return await tries.RunAsync<ResetOutcome>(
            normalized,
            address,
            () => CheckEmailCodeAndResetAsync(normalized, emailCode, newPassword!, language, cancellationToken),
            outcome => outcome is ResetOutcome.NoMatch or ResetOutcome.CodeExpired,
            new ResetOutcome.Throttled(),
            cancellationToken);
    }

    /// <summary>
    /// Sends one message to the address, listing every active profile verified with it, each with its own fresh reset code
    /// (FR-015). The caller answers the same whether or not any profile matched.
    /// </summary>
    public async Task SendForgottenIdsAsync(string? typedAddress, MessageLanguage language, CancellationToken cancellationToken = default)
    {
        if (EmailAddress.Parse(typedAddress) is not { } typed)
        {
            return;
        }

        var comparable = EmailAddress.Comparable(typed);
        var profiles = await db.Users.AsNoTracking()
            .Where(p => p.DeletionRequestedAt == null && p.VerifiedEmail != null && p.VerifiedEmail.ToLower() == comparable)
            .OrderBy(p => p.CreatedAt)
            .ToListAsync(cancellationToken);

        // Sent to the address as each profile has it: a mail system may tell apart what differs only in case.
        foreach (var group in profiles.GroupBy(p => p.VerifiedEmail!, StringComparer.Ordinal))
        {
            if (!sendLimit.TryTake(group.Key))
            {
                continue;
            }

            var entries = new List<ForgottenIdEntry>();
            await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
            foreach (var profile in group)
            {
                if (await HoldAsync(profile.Id, group.Key, cancellationToken))
                {
                    entries.Add(new ForgottenIdEntry(profile.UserName!, await codes.ReplaceAsync(profile.Id, EmailCode.Reset, cancellationToken)));
                }
            }

            await transaction.CommitAsync(cancellationToken);
            if (entries.Count > 0)
            {
                mail.Enqueue(new ForgottenIdMessage(group.Key, entries, language));
            }
        }
    }

    private async Task<ResetOutcome> CheckEmailCodeAndResetAsync(
        string? normalized,
        string? typed,
        string newPassword,
        MessageLanguage language,
        CancellationToken cancellationToken)
    {
        var profile = normalized is null
            ? null
            : await db.Users.AsNoTracking().SingleOrDefaultAsync(p => p.NormalizedUserName == normalized && p.DeletionRequestedAt == null, cancellationToken);
        var judged = profile is null ? null : await codes.JudgeAsync(profile.Id, EmailCode.Reset, typed, cancellationToken);
        if (profile is null || judged is null || judged.Check == EmailCodeCheck.Wrong)
        {
            return new ResetOutcome.NoMatch();
        }

        if (judged.Check == EmailCodeCheck.Spent)
        {
            return new ResetOutcome.CodeExpired();
        }

        var hash = hasher.HashPassword(profile, newPassword);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);

        // As for a recovery code: the profile's row first, then the code, which a change of the address since it was read
        // has deleted.
        var updated = await db.Users
            .Where(p => p.Id == profile.Id && p.DeletionRequestedAt == null)
            .ExecuteUpdateAsync(set => set.SetPassword(hash), cancellationToken);
        if (updated == 0 || !await codes.UseAsync(profile.Id, EmailCode.Reset, judged.Digest, cancellationToken))
        {
            return new ResetOutcome.NoMatch();
        }

        await sessions.DeleteAllAsync(profile.Id, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        SendNotice(profile, language);
        return new ResetOutcome.Done();
    }

    /// <summary>
    /// Holds the profile's row for this transaction, if it is active and still has this verified address, so codes sent
    /// now follow any change of the address rather than outlive it.
    /// </summary>
    private async Task<bool> HoldAsync(Guid profileId, string verifiedAddress, CancellationToken cancellationToken) =>
        await db.Users
            .Where(p => p.Id == profileId && p.DeletionRequestedAt == null && p.VerifiedEmail == verifiedAddress)
            .ExecuteUpdateAsync(set => set.SetProperty(p => p.ConcurrencyStamp, Guid.NewGuid().ToString()), cancellationToken) > 0;

    /// <summary>The notice after a reset, to the verified address the profile had when it was read (FR-037).</summary>
    private void SendNotice(Profile profile, MessageLanguage language)
    {
        if (profile is { VerifiedEmail: { } address, UserName: { } shown })
        {
            mail.Enqueue(new ResetNoticeMessage(address, shown, time.GetUtcNow(), language));
        }
    }
}
