using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.DependencyInjection;

namespace MathKX.Profiles.Storage;

/// <summary>
/// For <c>dotnet ef migrations add</c> only. It builds the context through <see cref="ProfilesSetup.AddProfiles"/>,
/// so the model it compares is the model the service runs. No database is contacted.
/// </summary>
public sealed class DesignTimeProfilesDbContextFactory : IDesignTimeDbContextFactory<ProfilesDbContext>
{
    public ProfilesDbContext CreateDbContext(string[] args)
    {
        var services = new ServiceCollection()
            .AddProfiles("Host=localhost;Database=mathkx_design_time")
            .BuildServiceProvider();

        return services.CreateScope().ServiceProvider.GetRequiredService<ProfilesDbContext>();
    }
}
