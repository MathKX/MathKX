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

    /// <summary>Too many failures on this ID or from this address, sign-ins included (R5).</summary>
    public sealed record Throttled : ResetOutcome;
}

/// <summary>A forgotten password, reset without signing in (specs/007 FR-013, FR-016, US3).</summary>
public sealed class RecoveryService(
    ProfilesDbContext db,
    IPasswordHasher<Profile> hasher,
    ThrottledTries tries,
    SessionStore sessions,
    TimeProvider time)
{
    /// <summary>The salt an unknown ID's code is hashed with, so a wrong ID costs what a wrong code costs.</summary>
    private static readonly byte[] NoSalt = new byte[16];

    /// <param name="address">The client's network address, as a throttling key only. It is never stored.</param>
    public async Task<ResetOutcome> ResetByCodeAsync(
        string? learnerId,
        string? recoveryCode,
        string? newPassword,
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
            () => CheckAndResetAsync(normalized, recoveryCode, newPassword!, cancellationToken),
            outcome => outcome is ResetOutcome.NoMatch,
            new ResetOutcome.Throttled(),
            cancellationToken);
    }

    private async Task<ResetOutcome> CheckAndResetAsync(string? normalized, string? typed, string newPassword, CancellationToken cancellationToken)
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
        return new ResetOutcome.Done();
    }
}
