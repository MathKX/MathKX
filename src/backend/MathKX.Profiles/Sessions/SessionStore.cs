using MathKX.Profiles.Rules;
using MathKX.Profiles.Storage;
using Microsoft.EntityFrameworkCore;

namespace MathKX.Profiles.Sessions;

/// <summary>A new session: the token for the cookie, and its row.</summary>
public sealed record NewSession(string Token, SessionRow Row);

/// <summary>
/// Sessions held on the server (specs/007 FR-008 to FR-011, research R4). The browser holds an opaque token; the table
/// holds its SHA-256. Deleting rows signs those devices out.
/// </summary>
public sealed class SessionStore(ProfilesDbContext db, TimeProvider time)
{
    /// <summary>Adds a session to the context without saving, so it can join a larger transaction.</summary>
    public NewSession Add(Guid profileId, bool kept)
    {
        var token = OpaqueToken.New();
        var now = time.GetUtcNow();
        var row = new SessionRow
        {
            Id = Guid.NewGuid(),
            ProfileId = profileId,
            TokenHash = OpaqueToken.Hash(token)!,
            Kept = kept,
            CreatedAt = now,
            LastUsedAt = now,
        };

        db.Sessions.Add(row);
        return new NewSession(token, row);
    }

    public async Task<NewSession> CreateAsync(Guid profileId, bool kept, CancellationToken cancellationToken = default)
    {
        var session = Add(profileId, kept);
        await db.SaveChangesAsync(cancellationToken);
        return session;
    }

    /// <summary>
    /// The live session for a cookie's token, or <c>null</c>. An expired session is deleted here, whenever the
    /// hourly sweep runs (research R9). <c>last_used_at</c> is updated at most once a minute, by one statement that
    /// checks the stored value, so overlapping requests write it once and never move it back. The row is not tracked,
    /// so a later save in the same request cannot write it again.
    /// </summary>
    public async Task<SessionRow?> FindAliveAsync(string? token, CancellationToken cancellationToken = default)
    {
        var hash = OpaqueToken.Hash(token);
        if (hash is null)
        {
            return null;
        }

        var row = await db.Sessions.AsNoTracking().SingleOrDefaultAsync(s => s.TokenHash == hash, cancellationToken);
        if (row is null)
        {
            return null;
        }

        var now = time.GetUtcNow();
        if (!SessionLifetime.IsAlive(row, now))
        {
            await DeleteAsync(row.Id, cancellationToken);
            return null;
        }

        if (SessionLifetime.TouchDue(row, now))
        {
            var due = now - SessionLifetime.TouchInterval;
            await db.Sessions.Where(s => s.Id == row.Id && s.LastUsedAt <= due)
                .ExecuteUpdateAsync(set => set.SetProperty(s => s.LastUsedAt, now), cancellationToken);
            row.LastUsedAt = now;
        }

        return row;
    }

    public Task<int> DeleteAsync(Guid sessionId, CancellationToken cancellationToken = default) =>
        db.Sessions.Where(s => s.Id == sessionId).ExecuteDeleteAsync(cancellationToken);

    /// <summary>Signs out every device (FR-011): sign out everywhere, a reset, a deletion.</summary>
    public Task<int> DeleteAllAsync(Guid profileId, CancellationToken cancellationToken = default) =>
        db.Sessions.Where(s => s.ProfileId == profileId).ExecuteDeleteAsync(cancellationToken);

    /// <summary>Signs out every other device: a password change (FR-011).</summary>
    public Task<int> DeleteAllButAsync(Guid profileId, Guid keepSessionId, CancellationToken cancellationToken = default) =>
        db.Sessions.Where(s => s.ProfileId == profileId && s.Id != keepSessionId).ExecuteDeleteAsync(cancellationToken);
}
