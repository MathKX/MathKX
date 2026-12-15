using MathKX.Profiles.Mail;
using MathKX.Profiles.Retention;
using MathKX.Profiles.Rules;
using MathKX.Profiles.Setup;
using MathKX.Profiles.Storage;
using MathKX.Profiles.Tests.Record;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

namespace MathKX.Profiles.Tests.Retention;

/// <summary>The sweep against PostgreSQL (specs/007 FR-032, FR-036; research R9). Each test has a database of its own.</summary>
public sealed class RetentionSweeperTests : IAsyncLifetime
{
    private static readonly TimeSpan Tick = TimeSpan.FromSeconds(1);

    private readonly ProfilesDatabase _database = new();
    private readonly TestMailer _mailer = new();

    private DateTimeOffset Now => _database.Time.GetUtcNow();

    public Task InitializeAsync() => _database.InitializeAsync();

    public Task DisposeAsync() => _database.DisposeAsync();

    [Fact]
    public async Task One_sweep_deletes_exactly_what_is_due()
    {
        var active = await ProfileAsync();
        var inGrace = await ProfileAsync(p => p.DeletionRequestedAt = Now.AddDays(-7) + Tick);
        var pastGrace = await ProfileAsync(p => p.DeletionRequestedAt = Now.AddDays(-7));
        var almostInactive = await ProfileAsync(p => p.LastSignInAt = Now.AddYears(-3) + Tick);
        var inactive = await ProfileAsync(p => p.LastSignInAt = Now.AddYears(-3));
        var pending = await ProfileAsync(p => (p.PendingEmail, p.PendingEmailSince) = ("new@example.no", Now.AddDays(-7) + Tick));
        var discarded = await ProfileAsync(p => (p.VerifiedEmail, p.PendingEmail, p.PendingEmailSince) = ("old@example.no", "new@example.no", Now.AddDays(-7)));
        await AddAsync(
            Setup("KEPT", Now - SetupService.PendingLifetime),
            Setup("DUE", Now - SetupService.PendingLifetime - Tick),
            Session(active, kept: false, used: Now - SessionLifetime.IdleLimit),
            Session(active, kept: false, used: Now - SessionLifetime.IdleLimit - Tick),
            Session(active, kept: true, used: Now.AddDays(-30)),
            Session(active, kept: true, used: Now.AddDays(-30) - Tick),
            Code(active, EmailCode.Reset, Now),
            Code(active, EmailCode.Verify, Now.AddDays(-1)));

        await SweepAsync();

        Assert.Equal(
            new[] { active, inGrace, almostInactive, pending, discarded }.Order(),
            (await ReadAsync(db => db.Users.Select(p => p.Id).ToListAsync())).Order());
        Assert.Equal("KEPT", Assert.Single(await ReadAsync(db => db.PendingSetups.ToListAsync())).NormalizedUserName);
        Assert.Equal(
            [Now.AddDays(-30), Now - SessionLifetime.IdleLimit],
            (await ReadAsync(db => db.Sessions.ToListAsync())).Select(s => s.LastUsedAt).Order());
        Assert.Equal(EmailCode.Reset, Assert.Single(await ReadAsync(db => db.EmailCodes.ToListAsync())).Purpose);
        Assert.Equal("new@example.no", (await ProfileOfAsync(pending)).PendingEmail);
        var kept = await ProfileOfAsync(discarded);
        Assert.Equal(("old@example.no", null, null), (kept.VerifiedEmail, kept.PendingEmail, kept.PendingEmailSince));
        Assert.Empty(_mailer.Sent);
        Assert.DoesNotContain(pastGrace, await ReadAsync(db => db.Users.Select(p => p.Id).ToListAsync()));
        Assert.DoesNotContain(inactive, await ReadAsync(db => db.Users.Select(p => p.Id).ToListAsync()));
    }

    [Fact]
    public async Task Deleting_a_profile_removes_every_row_under_it_in_one_statement_and_nothing_of_another()
    {
        var leaving = await ProfileAsync();
        var staying = await ProfileAsync();
        await AddEverythingAsync(leaving);
        await AddEverythingAsync(staying);
        var before = await RowsAsync();
        Assert.All(before, table => Assert.True(table.Value == 2, $"{table.Key} has {table.Value} rows: every table under a profile needs one here."));

        Assert.Equal(1, await ReadAsync(db => db.Users.Where(p => p.Id == leaving).ExecuteDeleteAsync()));

        Assert.All(await RowsAsync(), table => Assert.True(table.Value == 1, $"{table.Key} has {table.Value} rows."));
        Assert.Equal(staying, Assert.Single(await ReadAsync(db => db.Deliveries.ToListAsync())).ProfileId);
    }

    [Fact]
    public async Task The_inactivity_notice_is_sent_once_in_time_and_the_profile_deleted_on_the_day_it_says()
    {
        var id = await ProfileAsync(p => p.VerifiedEmail = "kari@example.no");
        var profile = await ProfileOfAsync(id);
        var end = profile.LastSignInAt.AddYears(3);

        _database.Time.SetUtcNow(end.AddDays(-30) - Tick);
        await SweepAsync();
        Assert.Empty(_mailer.Sent);

        _database.Time.SetUtcNow(end.AddDays(-30));
        await SweepAsync();
        await SweepAsync();
        var notice = Assert.IsType<InactivityNoticeMessage>(Assert.Single(_mailer.Sent));
        Assert.Equal(("kari@example.no", profile.UserName, DateOnly.FromDateTime(end.UtcDateTime)), (notice.Address, notice.LearnerId, notice.DeletionDate));

        _database.Time.SetUtcNow(end - Tick);
        await SweepAsync();
        Assert.NotNull(await ProfileOfAsync(id));

        _database.Time.SetUtcNow(end);
        await SweepAsync();
        Assert.Empty(await ReadAsync(db => db.Users.ToListAsync()));
        Assert.Single(_mailer.Sent);
    }

    [Fact]
    public async Task A_notice_that_could_not_be_sent_is_tried_again_and_stops_neither_the_others_nor_the_rest_of_the_sweep()
    {
        var failing = await ProfileAsync(p => (p.VerifiedEmail, p.LastSignInAt) = ("down@example.no", Now.AddYears(-3).AddDays(5)));
        var working = await ProfileAsync(p => (p.VerifiedEmail, p.LastSignInAt) = ("up@example.no", Now.AddYears(-3).AddDays(10)));
        await AddAsync(Setup("DUE", Now.AddDays(-2)));
        _mailer.FailsFor = "down@example.no";

        await SweepAsync();

        Assert.Equal("up@example.no", Assert.Single(_mailer.Sent).Address);
        Assert.Null((await ProfileOfAsync(failing)).InactivityNoticeSentAt);
        Assert.Equal(Now, (await ProfileOfAsync(working)).InactivityNoticeSentAt);
        Assert.Empty(await ReadAsync(db => db.PendingSetups.ToListAsync()));

        _database.Time.Advance(TimeSpan.FromDays(6)); // past the 3 years: not deleted without its notice
        _mailer.FailsFor = null;
        await SweepAsync();

        var late = Assert.IsType<InactivityNoticeMessage>(_mailer.Sent.Last());
        Assert.Equal(("down@example.no", DateOnly.FromDateTime(Now.AddDays(30).UtcDateTime)), (late.Address, late.DeletionDate));
        Assert.NotNull(await ProfileOfAsync(failing));
    }

    [Fact]
    public async Task Two_instances_that_sweep_at_once_send_one_notice()
    {
        await ProfileAsync(p => (p.VerifiedEmail, p.LastSignInAt) = ("kari@example.no", Now.AddYears(-3).AddDays(1)));
        _mailer.Delay = TimeSpan.FromMilliseconds(300);

        await Task.WhenAll(SweepAsync(), SweepAsync(), SweepAsync());

        Assert.Single(_mailer.Sent);
    }

    [Fact]
    public async Task The_service_sweeps_when_it_starts_and_every_hour_and_goes_on_after_a_failure()
    {
        await AddAsync(Setup("FIRST", Now.AddDays(-2)));
        var scopes = new FailingOnceScopes(_database.Services.GetRequiredService<IServiceScopeFactory>(), Sweep);
        using var sweeper = new RetentionSweeper(scopes, NullLogger<RetentionSweeper>.Instance, _database.Time);
        await sweeper.StartAsync(CancellationToken.None);
        await UntilAsync(() => scopes.Asked == 1);
        Assert.Single(await ReadAsync(db => db.PendingSetups.ToListAsync())); // the first sweep failed

        await UntilAsync(() => NextHour() && scopes.Asked >= 2);
        await UntilAsync(async () => await ReadAsync(db => db.PendingSetups.CountAsync()) == 0);

        Assert.False(sweeper.ExecuteTask!.IsCompleted);
        await sweeper.StopAsync(CancellationToken.None);

        bool NextHour()
        {
            _database.Time.Advance(RetentionSweeper.Interval);
            return true;
        }
    }

    private async Task SweepAsync()
    {
        await using var scope = _database.Services.CreateAsyncScope();
        await Sweep(scope.ServiceProvider).RunAsync();
    }

    private RetentionSweep Sweep(IServiceProvider services) =>
        new(services.GetRequiredService<ProfilesDbContext>(), _mailer, NullLogger<RetentionSweep>.Instance, _database.Time);

    private async Task<T> ReadAsync<T>(Func<ProfilesDbContext, Task<T>> read)
    {
        await using var scope = _database.Services.CreateAsyncScope();
        return await read(scope.ServiceProvider.GetRequiredService<ProfilesDbContext>());
    }

    private Task<Profile> ProfileOfAsync(Guid id) => ReadAsync(db => db.Users.AsNoTracking().SingleAsync(p => p.Id == id));

    private async Task<Guid> ProfileAsync(Action<Profile>? change = null)
    {
        var id = await _database.NewProfileAsync();
        if (change is not null)
        {
            await ReadAsync(async db =>
            {
                change(await db.Users.SingleAsync(p => p.Id == id));
                return await db.SaveChangesAsync();
            });
        }

        return id;
    }

    private Task<int> AddAsync(params object[] rows) => ReadAsync(db =>
    {
        db.AddRange(rows);
        return db.SaveChangesAsync();
    });

    /// <summary>A row in every table under a profile.</summary>
    private Task<int> AddEverythingAsync(Guid id) => AddAsync(
        Session(id, kept: true, used: Now),
        Code(id, EmailCode.Reset, Now),
        new RecoveryCodeRow { ProfileId = id, Slot = 0, Salt = [1], Digest = [2] },
        new AppliedWriteRow { ProfileId = id, WriteId = "w", Kind = "delivery", AppliedAt = Now },
        new CheckRunRow { ProfileId = id, Id = "r", Provenance = "own", CheckId = "c", CheckVersion = 1, SkillId = "s", Questions = "[]", Position = 1, StartedAt = Now },
        new DeliveryRow
        {
            ProfileId = id, Id = "d", Purpose = "check", Provenance = "own", CheckRunId = "r", Position = 1, DefinitionId = "q", DefinitionVersion = 1,
            ValidatorName = "v", ValidatorVersion = 1, Form = "addition", StartedAt = Now, Events = "[]",
        },
        new LessonViewRow { ProfileId = id, Id = "l", Provenance = "own", LessonId = "n", Language = "nb", At = Now },
        new PracticeStateRow { ProfileId = id, State = "{}", Seq = 1 },
        new IdentityUserClaim<Guid> { UserId = id, ClaimType = "t", ClaimValue = "v" },
        new IdentityUserLogin<Guid> { UserId = id, LoginProvider = "p", ProviderKey = id.ToString() },
        new IdentityUserToken<Guid> { UserId = id, LoginProvider = "p", Name = "n", Value = "v" });

    /// <summary>The rows in every table of the model but the pending setups, which belong to no profile.</summary>
    private Task<Dictionary<string, int>> RowsAsync() => ReadAsync(async db =>
    {
        var rows = new Dictionary<string, int>();
        foreach (var table in db.Model.GetEntityTypes().Select(type => type.GetTableName()!).Where(name => name != "pending_setups"))
        {
#pragma warning disable EF1002 // the names come from the model
            rows[table] = await db.Database.SqlQueryRaw<int>($"SELECT count(*)::int AS \"Value\" FROM \"{table}\"").SingleAsync();
#pragma warning restore EF1002
        }

        return rows;
    });

    private static PendingSetupRow Setup(string name, DateTimeOffset at) => new()
    {
        Id = Guid.NewGuid(), TokenHash = Guid.NewGuid().ToByteArray(), NormalizedUserName = name, PasswordHash = "x", RecoverySalt = [], RecoveryDigests = [], CreatedAt = at,
    };

    private static SessionRow Session(Guid profile, bool kept, DateTimeOffset used) =>
        new() { Id = Guid.NewGuid(), ProfileId = profile, TokenHash = Guid.NewGuid().ToByteArray(), Kept = kept, CreatedAt = used, LastUsedAt = used };

    private static EmailCodeRow Code(Guid profile, string purpose, DateTimeOffset expires) =>
        new() { ProfileId = profile, Purpose = purpose, Salt = [1], Digest = [2], ExpiresAt = expires };

    private static Task UntilAsync(Func<bool> condition) => UntilAsync(() => Task.FromResult(condition()));

    private static async Task UntilAsync(Func<Task<bool>> condition)
    {
        for (var waited = 0; !await condition(); waited += 20)
        {
            Assert.True(waited < 10_000, "It did not happen.");
            await Task.Delay(20);
        }
    }

    private sealed class TestMailer : IProfileMailer
    {
        private readonly List<ProfileMessage> _sent = [];

        public string? FailsFor { get; set; }

        public TimeSpan Delay { get; set; }

        public IReadOnlyList<ProfileMessage> Sent
        {
            get
            {
                lock (_sent)
                {
                    return [.. _sent];
                }
            }
        }

        public async Task SendAsync(ProfileMessage message, CancellationToken cancellationToken)
        {
            await Task.Delay(Delay, cancellationToken);
            if (message.Address == FailsFor)
            {
                throw new HttpRequestException("The mail service answered 503.");
            }

            lock (_sent)
            {
                _sent.Add(message);
            }
        }
    }

    /// <summary>Scopes whose sweep has the test's mailer; the first one asked for fails, as when the database is away.</summary>
    private sealed class FailingOnceScopes(IServiceScopeFactory inner, Func<IServiceProvider, RetentionSweep> sweep) : IServiceScopeFactory
    {
        private int _asked;

        public int Asked => Volatile.Read(ref _asked);

        public IServiceScope CreateScope() =>
            Interlocked.Increment(ref _asked) == 1 ? throw new InvalidOperationException("No database.") : new Scope(inner.CreateScope(), sweep);

        private sealed class Scope(IServiceScope scope, Func<IServiceProvider, RetentionSweep> sweep) : IServiceScope, IServiceProvider
        {
            public IServiceProvider ServiceProvider => this;

            public object? GetService(Type type) => type == typeof(RetentionSweep) ? sweep(scope.ServiceProvider) : scope.ServiceProvider.GetService(type);

            public void Dispose() => scope.Dispose();
        }
    }
}
