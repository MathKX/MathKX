using DotNet.Testcontainers.Builders;
using MathKX.Profiles.Storage;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Time.Testing;
using Npgsql;
using Testcontainers.PostgreSql;

namespace MathKX.Api.Tests;

/// <summary>
/// The service with profiles on (specs/007 research R7): a fresh database in this assembly's shared PostgreSQL
/// container, migrated by the service's own start, and a <see cref="FakeTimeProvider"/>. Use one per test class.
/// </summary>
public sealed class ProfilesApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private string _connectionString = null!;

    public FakeTimeProvider Time { get; } = new(new DateTimeOffset(2026, 12, 1, 8, 0, 0, TimeSpan.Zero));

    public async Task InitializeAsync()
    {
        _connectionString = await ProfilesPostgres.CreateDatabaseAsync();
    }

    /// <summary>Reads rows directly, to check what the service stored.</summary>
    public async Task<T> ReadAsync<T>(Func<ProfilesDbContext, Task<T>> read)
    {
        await using var scope = Services.CreateAsyncScope();
        return await read(scope.ServiceProvider.GetRequiredService<ProfilesDbContext>());
    }

    Task IAsyncLifetime.DisposeAsync() => DisposeAsync().AsTask();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("ConnectionStrings:Profiles", _connectionString);
        builder.ConfigureTestServices(services => services.Replace(ServiceDescriptor.Singleton<TimeProvider>(Time)));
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
