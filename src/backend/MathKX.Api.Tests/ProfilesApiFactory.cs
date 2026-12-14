using DotNet.Testcontainers.Builders;
using MathKX.Profiles.Record;
using MathKX.Profiles.Sessions;
using MathKX.Profiles.Setup;
using MathKX.Profiles.Storage;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using Npgsql;
using Testcontainers.PostgreSql;

namespace MathKX.Api.Tests;

/// <summary>
/// The service with profiles on (specs/007 research R7): a fresh database in this assembly's shared PostgreSQL
/// container, migrated by the service's own start, and a <see cref="FakeTimeProvider"/>. Use one per test class.
/// It also counts password checks (FR-006) and can make a setup's confirmation fail part-way (FR-003).
/// </summary>
public class ProfilesApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private string _connectionString = null!;
    private int _passwordChecks;

    public FakeTimeProvider Time { get; } = new(new DateTimeOffset(2026, 12, 1, 8, 0, 0, TimeSpan.Zero));

    /// <summary>How many times a password was checked against a hash, a dummy one included.</summary>
    public int PasswordChecks => Volatile.Read(ref _passwordChecks);

    /// <summary>Runs inside a setup's confirmation, after the profile is inserted.</summary>
    public Action? AfterProfileCreated { get; set; }

    /// <summary>Runs once, right after the next password was checked and before anything is done with the answer.</summary>
    public Action? AfterNextPasswordCheck { get; set; }

    public async Task InitializeAsync()
    {
        _connectionString = await ProfilesPostgres.CreateDatabaseAsync();
    }

    /// <summary>A client of its own, with its own cookies, network address, and anti-forgery token.</summary>
    public ProfileClient CreateProfileClient(string? address = null) => new(this, address);

    /// <summary>Reads rows directly, to check what the service stored.</summary>
    public async Task<T> ReadAsync<T>(Func<ProfilesDbContext, Task<T>> read)
    {
        await using var scope = Services.CreateAsyncScope();
        return await read(scope.ServiceProvider.GetRequiredService<ProfilesDbContext>());
    }

    Task IAsyncLifetime.DisposeAsync() => DisposeAsync().AsTask();

    /// <summary>Whether the service trusts <c>X-Forwarded-For</c> and <c>X-Forwarded-Proto</c>, as behind App Service.</summary>
    protected virtual bool TrustsProxy => true;

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        // As deployed: Production's cookie and anti-forgery settings, and no user secrets.
        builder.UseEnvironment("Production");
        builder.UseSetting("ConnectionStrings:Profiles", _connectionString);
        builder.UseSetting("Proxy:TrustForwardedHeaders", TrustsProxy ? "true" : "false");
        builder.ConfigureTestServices(services =>
        {
            services.Replace(ServiceDescriptor.Singleton<TimeProvider>(Time));
            services.Replace(ServiceDescriptor.Scoped<IPasswordHasher<Profile>>(provider =>
                new CountingPasswordHasher(new PasswordHasher<Profile>(provider.GetRequiredService<IOptions<PasswordHasherOptions>>()), this)));
            services.Replace(ServiceDescriptor.Scoped<SetupService>(provider => ActivatorUtilities.CreateInstance<HookedSetupService>(provider, this)));
        });
    }

    private sealed class CountingPasswordHasher(IPasswordHasher<Profile> inner, ProfilesApiFactory factory) : IPasswordHasher<Profile>
    {
        public string HashPassword(Profile user, string password) => inner.HashPassword(user, password);

        public PasswordVerificationResult VerifyHashedPassword(Profile user, string hashedPassword, string providedPassword)
        {
            Interlocked.Increment(ref factory._passwordChecks);
            var result = inner.VerifyHashedPassword(user, hashedPassword, providedPassword);
            var after = factory.AfterNextPasswordCheck;
            factory.AfterNextPasswordCheck = null;
            after?.Invoke();
            return result;
        }
    }

    private sealed class HookedSetupService(
        ProfilesApiFactory factory,
        ProfilesDbContext db,
        UserManager<Profile> users,
        IPasswordHasher<Profile> hasher,
        SetupOffers offers,
        SessionStore sessions,
        GuestImporter importer,
        TimeProvider time)
        : SetupService(db, users, hasher, offers, sessions, importer, time)
    {
        protected override Task OnProfileCreatedAsync(Profile profile, CancellationToken cancellationToken)
        {
            factory.AfterProfileCreated?.Invoke();
            return Task.CompletedTask;
        }
    }
}

/// <summary>
/// One PostgreSQL 17 container for this test assembly, started on first use through a static <see cref="Lazy{T}"/>
/// (xUnit 2.9 has no assembly fixtures). The same pattern as MathKX.Profiles.Tests' <c>PostgresFixture</c>.
/// </summary>
internal static class ProfilesPostgres
{
    private const string NeedsDocker = "These tests need Docker for PostgreSQL (ADR 0008). See CONTRIBUTING.md.";

    private static readonly Lazy<Task<PostgreSqlContainer>> Container = new(StartAsync);

    public static async Task<string> CreateDatabaseAsync()
    {
        var container = await Container.Value;
        var name = "test_" + Guid.NewGuid().ToString("N");

        await using (var connection = new NpgsqlConnection(container.GetConnectionString()))
        {
            await connection.OpenAsync();
            await using var command = new NpgsqlCommand($"CREATE DATABASE \"{name}\"", connection);
            await command.ExecuteNonQueryAsync();
        }

        return new NpgsqlConnectionStringBuilder(container.GetConnectionString()) { Database = name }.ConnectionString;
    }

    private static async Task<PostgreSqlContainer> StartAsync()
    {
        PostgreSqlContainer container;
        try
        {
            container = new PostgreSqlBuilder("postgres:17").Build();
        }
        catch (DockerUnavailableException exception)
        {
            throw new InvalidOperationException(NeedsDocker, exception);
        }

        await container.StartAsync();
        return container;
    }
}
