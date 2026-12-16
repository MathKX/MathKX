using MathKX.Profiles.Rules;
using MathKX.Profiles.Sessions;
using MathKX.Profiles.Storage;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace MathKX.Profiles.Account;

/// <summary>
/// What settings shows. <see cref="LastUsed"/> has one time for each signed-in device, the latest first (FR-012). The
/// pending address is left out once it is 7 days old (FR-019).
/// </summary>
public sealed record AccountSettings(string LearnerId, string? VerifiedEmail, string? PendingEmail, IReadOnlyList<DateTimeOffset> LastUsed);

/// <summary>What became of a change that asks for the current password.</summary>
public abstract record AccountOutcome
{
    public sealed record PasswordChanged : AccountOutcome;

    /// <summary>The new set, to show once; every earlier code has stopped working.</summary>
    public sealed record NewCodes(IReadOnlyList<string> Codes) : AccountOutcome;

    /// <summary>The profile is in its deletion grace, and every session of it has ended (FR-031).</summary>
    public sealed record DeletionRequested : AccountOutcome;

    /// <summary>The new password broke a rule (<see cref="PasswordPolicy"/>); the current one was not looked at.</summary>
    public sealed record Refused(string Code) : AccountOutcome;

    /// <summary>The current password is wrong.</summary>
    public sealed record NoMatch : AccountOutcome;

    /// <summary>Too many failures on this profile or from this address, sign-ins included (R5).</summary>
    public sealed record Throttled : AccountOutcome;
}

/// <summary>
/// A signed-in learner's password, recovery codes, devices, and deletion (specs/007 FR-011 to FR-013, FR-031, US5). Someone who finds the
/// page open does not know the password, so a change asks for it, and guesses at it are throttled as sign-ins are.
/// </summary>
public sealed class AccountService(
    ProfilesDbContext db,
    IPasswordHasher<Profile> hasher,
    ThrottledTries tries,
    SessionStore sessions,
    TimeProvider time)
{
    public async Task<AccountSettings?> ReadAsync(Guid profileId, CancellationToken cancellationToken = default)
    {
        var profile = await db.Users
            .Where(p => p.Id == profileId)
            .Select(p => new { p.UserName, p.VerifiedEmail, p.PendingEmail, p.PendingEmailSince })
            .SingleOrDefaultAsync(cancellationToken);
        if (profile?.UserName is null)
        {
            return null;
        }

        // An expired session can still have its row, until the device asks or the sweep runs (R9). It is not signed in.
        var now = time.GetUtcNow();
        var rows = await db.Sessions.AsNoTracking().Where(s => s.ProfileId == profileId).ToListAsync(cancellationToken);
        return new AccountSettings(
            profile.UserName,
            profile.VerifiedEmail,
            EmailAddress.PendingStands(profile.PendingEmailSince, now) ? profile.PendingEmail : null,
            [.. rows.Where(row => SessionLifetime.IsAlive(row, now)).Select(row => row.LastUsedAt).OrderDescending()]);
    }

    /// <summary>Changes the password, ends every other session, and keeps this one (FR-011).</summary>
    /// <param name="address">The client's network address, as a throttling key only. It is never stored.</param>
    public async Task<AccountOutcome> ChangePasswordAsync(
        Guid profileId,
        Guid sessionId,
        string? currentPassword,
        string? newPassword,
        string address,
        CancellationToken cancellationToken = default)
    {
        if (PasswordPolicy.Check(newPassword) is { } broken)
        {
            return new AccountOutcome.Refused(broken);
        }

        return await WithPasswordAsync(profileId, currentPassword, address, async profile =>
        {
            var hash = hasher.HashPassword(profile, newPassword!);
            await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
            if (await Unchanged(profile).ExecuteUpdateAsync(set => set.SetPassword(hash), cancellationToken) == 0)
            {
                return new AccountOutcome.NoMatch();
            }

            await sessions.DeleteAllButAsync(profileId, sessionId, cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return new AccountOutcome.PasswordChanged();
        }, cancellationToken);
    }

    /// <summary>Replaces the recovery codes, used ones included, with ten new ones (FR-013).</summary>
    /// <param name="address">The client's network address, as a throttling key only. It is never stored.</param>
    public Task<AccountOutcome> NewCodesAsync(Guid profileId, string? password, string address, CancellationToken cancellationToken = default) =>
        WithPasswordAsync(profileId, password, address, async profile =>
        {
            var codes = RecoveryCodes.NewSet();
            await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);

            // Holding the profile's row, two new sets made at once follow each other, and the later one stands alone.
            if (await Unchanged(profile).ExecuteUpdateAsync(set => set.SetProperty(p => p.ConcurrencyStamp, Guid.NewGuid().ToString()), cancellationToken) == 0)
            {
                return new AccountOutcome.NoMatch();
            }

            await db.RecoveryCodes.Where(c => c.ProfileId == profileId).ExecuteDeleteAsync(cancellationToken);
            db.RecoveryCodes.AddRange(codes.Digests.Select((digest, slot) => new RecoveryCodeRow
            {
                ProfileId = profileId,
                Slot = (short)slot,
                Salt = codes.Salt,
                Digest = digest,
            }));
            await db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return new AccountOutcome.NewCodes(codes.Codes);
        }, cancellationToken);

    /// <summary>
    /// Starts the deletion grace and signs out every device, this one included (FR-031). A sign-in within 7 days cancels it.
    /// </summary>
    /// <param name="address">The client's network address, as a throttling key only. It is never stored.</param>
    public Task<AccountOutcome> RequestDeletionAsync(Guid profileId, string? password, string address, CancellationToken cancellationToken = default) =>
        WithPasswordAsync(profileId, password, address, async profile =>
        {
            var now = time.GetUtcNow();
            await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);

            // The new security stamp makes a sign-in that is under way look again: it then finds the deletion, and tells the
            // learner that it cancelled it.
            var updated = await Unchanged(profile).ExecuteUpdateAsync(
                set => set
                    .SetProperty(p => p.DeletionRequestedAt, now)
                    .SetProperty(p => p.SecurityStamp, Guid.NewGuid().ToString())
                    .SetProperty(p => p.ConcurrencyStamp, Guid.NewGuid().ToString()),
                cancellationToken);
            if (updated == 0)
            {
                return new AccountOutcome.NoMatch();
            }

            await sessions.DeleteAllAsync(profileId, cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return new AccountOutcome.DeletionRequested();
        }, cancellationToken);

    /// <summary>The profile, unless its password was changed after <paramref name="read"/> was read.</summary>
    private IQueryable<Profile> Unchanged(Profile read) => db.Users.Where(p => p.Id == read.Id && p.SecurityStamp == read.SecurityStamp);

    private async Task<AccountOutcome> WithPasswordAsync(
        Guid profileId,
        string? password,
        string address,
        Func<Profile, Task<AccountOutcome>> change,
        CancellationToken cancellationToken)
    {
        var profile = await db.Users.AsNoTracking().SingleOrDefaultAsync(p => p.Id == profileId, cancellationToken);
        if (profile?.PasswordHash is null)
        {
            return new AccountOutcome.NoMatch(); // deleted since the session was read
        }

        return await tries.RunAsync<AccountOutcome>(
            profile.NormalizedUserName,
            address,
            async () => hasher.VerifyHashedPassword(profile, profile.PasswordHash, password ?? string.Empty) == PasswordVerificationResult.Failed
                ? new AccountOutcome.NoMatch()
                : await change(profile),
            outcome => outcome is AccountOutcome.NoMatch,
            new AccountOutcome.Throttled(),
            cancellationToken);
    }
}
