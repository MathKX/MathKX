using MathKX.Profiles.Record;
using MathKX.Profiles.Rules;
using MathKX.Profiles.Sessions;
using MathKX.Profiles.Storage;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace MathKX.Profiles.Setup;

/// <summary>Step 1's offer: the ID the learner will get, and the protected offer that holds it.</summary>
public sealed record SetupOffer(string Offer, string LearnerId);

/// <summary>What became of a password sent with an offer.</summary>
public abstract record AcceptOutcome
{
    /// <summary>The pending setup exists; the page holds the token and shows the codes once.</summary>
    public sealed record Accepted(string SetupToken, IReadOnlyList<string> RecoveryCodes) : AcceptOutcome;

    /// <summary>The password broke a rule (<see cref="PasswordPolicy"/>); nothing was stored.</summary>
    public sealed record Refused(string Code) : AcceptOutcome;

    /// <summary>The offer is not one or is more than an hour old.</summary>
    public sealed record Expired : AcceptOutcome;

    /// <summary>The ID was taken meanwhile. The caller offers a new one, within the hourly limit on offers.</summary>
    public sealed record IdTaken : AcceptOutcome;
}

/// <summary>What became of a confirmation.</summary>
public abstract record ConfirmOutcome
{
    /// <summary>The profile, its codes, any guest work, and the session exist, and the pending setup is gone.</summary>
    public sealed record Confirmed(string LearnerId, NewSession Session, ImportResult Import) : ConfirmOutcome;

    /// <summary>No pending setup has this token, or it is more than 24 hours old.</summary>
    public sealed record Expired : ConfirmOutcome;
}

/// <summary>
/// Setup without email (specs/007 FR-001 to FR-005, US1; DL-027). Step 1 offers an ID and stores nothing until a
/// password is accepted. The accepted password makes a pending setup that reserves the ID. Confirming step 2 creates
/// the profile, its recovery codes, the browser's guest work, and a session in one transaction, or none of them (FR-003).
/// </summary>
public class SetupService(
    ProfilesDbContext db,
    UserManager<Profile> users,
    IPasswordHasher<Profile> hasher,
    SetupOffers offers,
    SessionStore sessions,
    GuestImporter importer,
    TimeProvider time)
{
    /// <summary>A pending setup cannot be confirmed after this (FR-003, FR-032).</summary>
    public static readonly TimeSpan PendingLifetime = TimeSpan.FromHours(24);

    /// <summary>An ID that is free in both tables now; nothing is stored (R13).</summary>
    public async Task<SetupOffer> OfferAsync(CancellationToken cancellationToken = default)
    {
        while (true)
        {
            var id = LearnerId.New();
            if (!await IsTakenAsync(id, cancellationToken))
            {
                return new SetupOffer(offers.Protect(id), id.Display);
            }
        }
    }

    public async Task<AcceptOutcome> AcceptPasswordAsync(string? offer, string? password, CancellationToken cancellationToken = default)
    {
        if (!offers.TryRead(offer, out var id))
        {
            return new AcceptOutcome.Expired();
        }

        if (PasswordPolicy.Check(password) is { } broken)
        {
            return new AcceptOutcome.Refused(broken);
        }

        if (await IsTakenAsync(id, cancellationToken))
        {
            return new AcceptOutcome.IdTaken();
        }

        var codes = RecoveryCodes.NewSet();
        var token = OpaqueToken.New();
        db.PendingSetups.Add(new PendingSetupRow
        {
            Id = Guid.NewGuid(),
            TokenHash = OpaqueToken.Hash(token)!,
            NormalizedUserName = id.Normalized,
            PasswordHash = hasher.HashPassword(new Profile { UserName = id.Display }, password!),
            RecoverySalt = codes.Salt,
            RecoveryDigests = [.. codes.Digests],
            CreatedAt = time.GetUtcNow(),
        });

        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (exception.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            // Another setup reserved the same ID between the check and the insert.
            db.ChangeTracker.Clear();
            return new AcceptOutcome.IdTaken();
        }

        return new AcceptOutcome.Accepted(token, codes.Codes);
    }

    /// <param name="guest">The browser's guest work, added to the new profile (FR-028), or <c>null</c> when there is none.</param>
    public async Task<ConfirmOutcome> ConfirmAsync(
        string? setupToken,
        bool keep,
        GuestRecord? guest = null,
        CancellationToken cancellationToken = default)
    {
        var hash = OpaqueToken.Hash(setupToken);
        if (hash is null)
        {
            return new ConfirmOutcome.Expired();
        }

        var now = time.GetUtcNow();
        var pending = await db.PendingSetups.AsNoTracking().SingleOrDefaultAsync(s => s.TokenHash == hash, cancellationToken);
        if (pending is null || now - pending.CreatedAt > PendingLifetime || !LearnerId.TryParse(pending.NormalizedUserName, out var id))
        {
            return new ConfirmOutcome.Expired();
        }

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);

        // Deleting first locks the row, so a second confirmation of the same token waits, then finds nothing.
        if (await db.PendingSetups.Where(s => s.Id == pending.Id).ExecuteDeleteAsync(cancellationToken) == 0)
        {
            return new ConfirmOutcome.Expired();
        }

        var profile = new Profile
        {
            Id = Guid.NewGuid(),
            UserName = id.Display,
            PasswordHash = pending.PasswordHash,
            CreatedAt = now,
            LastSignInAt = now,
        };

        // The ID can have become a profile since it was reserved, if an offer was used twice at once. Then this
        // setup has nothing left to create: it has expired, and the learner starts again.
        IdentityResult created;
        try
        {
            created = await users.CreateAsync(profile);
        }
        catch (DbUpdateException exception) when (exception.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            db.ChangeTracker.Clear();
            return new ConfirmOutcome.Expired();
        }

        if (!created.Succeeded)
        {
            if (created.Errors.Any(error => error.Code == nameof(IdentityErrorDescriber.DuplicateUserName)))
            {
                // Commit only the pending setup's end, which nothing else needs.
                db.ChangeTracker.Clear();
                await transaction.CommitAsync(cancellationToken);
                return new ConfirmOutcome.Expired();
            }

            throw new InvalidOperationException("A confirmed setup's profile was refused: " + string.Join(", ", created.Errors.Select(e => e.Code)));
        }

        await OnProfileCreatedAsync(profile, cancellationToken);

        for (var slot = 0; slot < pending.RecoveryDigests.Length; slot++)
        {
            db.RecoveryCodes.Add(new RecoveryCodeRow
            {
                ProfileId = profile.Id,
                Slot = (short)slot,
                Salt = pending.RecoverySalt,
                Digest = pending.RecoveryDigests[slot],
            });
        }

        var session = sessions.Add(profile.Id, keep);
        await db.SaveChangesAsync(cancellationToken);

        // The setup's token makes this happen once, so its write ID is only the one its events name.
        var import = guest is null
            ? new ImportResult(0, 0)
            : await importer.AddAsync(profile.Id, Guid.NewGuid().ToString(), guest, cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return new ConfirmOutcome.Confirmed(id.Display, session, import);
    }

    /// <summary>Runs inside the confirmation's transaction, after the profile is inserted. Tests make it throw (FR-003).</summary>
    protected virtual Task OnProfileCreatedAsync(Profile profile, CancellationToken cancellationToken) => Task.CompletedTask;

    /// <summary>
    /// Whether the ID is a profile or reserved. Pending setups are read first: a confirmation turns its pending row
    /// into a profile in one transaction, so a confirmation that commits between the two reads is seen by the second.
    /// </summary>
    private async Task<bool> IsTakenAsync(LearnerId id, CancellationToken cancellationToken) =>
        await db.PendingSetups.AnyAsync(s => s.NormalizedUserName == id.Normalized, cancellationToken)
        || await db.Users.AnyAsync(p => p.NormalizedUserName == id.Normalized, cancellationToken);
}
