using MathKX.Profiles.Storage;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace MathKX.Profiles.Tests.Storage;

/// <summary>The migrations match the model the service runs, so the start-up migration never fails on drift (R6).</summary>
public sealed class MigrationsTests
{
    [Fact]
    public void The_model_has_no_changes_without_a_migration()
    {
        using var services = new ServiceCollection().AddProfiles("Host=localhost;Database=unused").BuildServiceProvider();
        using var scope = services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ProfilesDbContext>();

        Assert.False(context.Database.HasPendingModelChanges());
    }
}
