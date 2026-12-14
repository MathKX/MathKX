using DotNet.Testcontainers.Builders;
using MathKX.Profiles.Storage;
using MathKX.Profiles.Tests.Record;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using Npgsql;
using Testcontainers.PostgreSql;

namespace MathKX.Profiles.Tests;

/// <summary>
/// One PostgreSQL 17 container for the whole test assembly (specs/007 research R7), started on first use. xUnit 2.9
/// has no assembly fixtures, so a static <see cref="Lazy{T}"/> holds it; Testcontainers' Ryuk removes it after the run.
/// </summary>
public static class PostgresFixture
{
    private const string NeedsDocker = "These tests need Docker for PostgreSQL (ADR 0008). See CONTRIBUTING.md.";

    private static readonly Lazy<Task<PostgreSqlContainer>> Container = new(StartAsync);

    /// <summary>A new, empty database in the shared container, and its connection string.</summary>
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

/// <summary>
/// A migrated database of its own for one test class, so classes run in parallel (R7), with the profile services
/// and a <see cref="FakeTimeProvider"/> registered.
/// </summary>
public sealed class ProfilesDatabase : IAsyncLifetime
{
    public FakeTimeProvider Time { get; } = new(new DateTimeOffset(2026, 12, 1, 8, 0, 0, TimeSpan.Zero));

    public ServiceProvider Services { get; private set; } = null!;

    public async Task InitializeAsync()
    {
        var connectionString = await PostgresFixture.CreateDatabaseAsync();
        Services = new ServiceCollection()
            .AddSingleton<TimeProvider>(Time)
            .AddContent()
            .AddProfiles(connectionString)
            .BuildServiceProvider();

        await using var scope = Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<ProfilesDbContext>().Database.MigrateAsync();
    }

    public async Task DisposeAsync()
    {
        if (Services is not null)
        {
            await Services.DisposeAsync();
        }
    }
}
