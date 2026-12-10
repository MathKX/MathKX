using System.Diagnostics.Metrics;
using MathKX.Profiles.Rules;
using MathKX.Profiles.Storage;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace MathKX.Profiles.Sessions;

/// <summary>What became of a sign-in.</summary>
public abstract record SignInOutcome
{
    public sealed record SignedIn(string LearnerId, NewSession Session, bool CancelledDeletion) : SignInOutcome;

    /// <summary>A wrong ID and a wrong password alike (FR-006).</summary>
    public sealed record NoMatch : SignInOutcome;

    /// <summary>Too many failures on this ID or from this address (FR-007).</summary>
    public sealed record Throttled : SignInOutcome;
}

/// <summary>
/// A hash of a random password, made once with the service's own hashing settings. Checking a password against it
/// when the ID is unknown makes a wrong ID cost what a wrong password costs (FR-006, research R2).
/// </summary>
public sealed class DummyPasswordHash(IOptions<PasswordHasherOptions> options)
{
    private readonly Lazy<string> _hash = new(() =>
        new PasswordHasher<Profile>(options).HashPassword(new Profile(), OpaqueToken.New()));

    public string Value => _hash.Value;
}

/// <summary>
/// Sign-in with the learner ID and the password (specs/007 FR-006 to FR-009, US2). Failures are throttled by ID and by
/// address and counted, never logged with the ID (research R5, R14). A profile is never locked.
/// </summary>
public sealed class SignInService(
    ProfilesDbContext db,
    UserManager<Profile> users,
    IPasswordHasher<Profile> hasher,
    DummyPasswordHash dummy,
    FailureThrottle throttle,
    SessionStore sessions,
    TimeProvider time)
{
    /// <summary>A profile whose deletion was asked for can be signed in to, which cancels it, for this long (FR-031).</summary>
    public static readonly TimeSpan DeletionGrace = TimeSpan.FromDays(7);

    /// <summary>How long a try waits between asks while other tries fill its places, and for how long in all.</summary>
    private static readonly TimeSpan BusyPause = TimeSpan.FromMilliseconds(25);

    private static readonly TimeSpan BusyLimit = TimeSpan.FromSeconds(10);

    private static readonly Meter Meter = new("MathKX.Profiles");
    private static readonly Counter<long> FailedSignIns = Meter.CreateCounter<long>("mathkx.profiles.sign_in.failed");

    /// <param name="address">The client's network address, as a throttling key only. It is never stored.</param>
    /// <param name="currentSessionId">The session this browser already has, if any; it is replaced.</param>
    public async Task<SignInOutcome> SignInAsync(
        string? learnerId,
        string? password,
        bool keep,
        string address,
        Guid? currentSessionId,
        CancellationToken cancellationToken = default)
    {
        var normalized = LearnerId.TryParse(learnerId, out var id) ? id.Normalized : null;

        // The try holds its place before the password is checked, so overlapping tries cannot pass the limit (R5).
        // While other tries fill the places, it waits for one to end.
        var waited = TimeSpan.Zero;
        while (true)
        {
            var start = throttle.TryBegin(normalized, address);
            if (start == TryStart.Begun)
            {
                break;
            }

            if (start == TryStart.Blocked || waited >= BusyLimit)
            {
                return new SignInOutcome.Throttled();
            }

            await Task.Delay(BusyPause, cancellationToken);
            waited += BusyPause;
        }

        // Only a password found wrong counts; a try that broke off with an error does not.
        var failed = false;
        try
        {
            var outcome = await CheckAndSignInAsync(normalized, password, keep, currentSessionId, cancellationToken);
            failed = outcome is SignInOutcome.NoMatch;
            return outcome;
        }
        finally
        {
            throttle.End(normalized, address, failed);
        }
    }

    private async Task<SignInOutcome> CheckAndSignInAsync(
        string? normalized,
        string? password,
        bool keep,
        Guid? currentSessionId,
        CancellationToken cancellationToken)
    {
        var now = time.GetUtcNow();
        var profile = normalized is null ? null : await users.FindByNameAsync(normalized);
        if (profile is not null && profile.DeletionRequestedAt is { } asked && now - asked > DeletionGrace)
        {
            // Past its grace, the profile is gone to the learner, whenever the sweep deletes it (research R9).
            profile = null;
        }

        bool matches;
        if (profile is null)
        {
            hasher.VerifyHashedPassword(new Profile(), dummy.Value, password ?? string.Empty);
            matches = false;
        }
        else
        {
            // Identity rehashes here when the stored hash has fewer iterations than the service's (R2).
            matches = await users.CheckPasswordAsync(profile, password ?? string.Empty);
        }

        if (!matches)
        {
            FailedSignIns.Add(1);
            return new SignInOutcome.NoMatch();
        }

        // The profile's sign-in fields, the old session's end, and the new session commit together, so a sign-in that
        // fails part-way neither signs the browser out nor cancels a deletion. The update is one statement with a new
        // concurrency stamp, so devices signing in to one profile at once do not conflict.
        db.ChangeTracker.Clear();
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var updated = await db.Users
            .Where(p => p.Id == profile!.Id)
            .ExecuteUpdateAsync(
                set => set
                    .SetProperty(p => p.DeletionRequestedAt, (DateTimeOffset?)null)
                    .SetProperty(p => p.LastSignInAt, now)
                    .SetProperty(p => p.InactivityNoticeSentAt, (DateTimeOffset?)null)
                    .SetProperty(p => p.ConcurrencyStamp, Guid.NewGuid().ToString()),
                cancellationToken);
        if (updated == 0)
        {
            // Deleted since it was read: there is nothing to sign in to.
            return new SignInOutcome.NoMatch();
        }

        if (currentSessionId is { } current)
        {
            await sessions.DeleteAsync(current, cancellationToken);
        }

        var session = sessions.Add(profile!.Id, keep);
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return new SignInOutcome.SignedIn(profile.UserName!, session, profile.DeletionRequestedAt is not null);
    }
}
