using MathKX.Content;
using MathKX.Domain.Content;
using MathKX.Domain.Generators;
using MathKX.Domain.Instances;
using MathKX.Domain.Validators;
using MathKX.Profiles.Rules;
using MathKX.Profiles.Storage;
using Microsoft.Extensions.DependencyInjection;

namespace MathKX.Profiles.Tests.Record;

/// <summary>The repository's own content, as the host registers it.</summary>
internal static class Content
{
    public static ContentCatalog Catalog { get; } = ContentLoader.Load(Root());

    public static InstanceResolver Resolver { get; } = new ServiceCollection()
        .AddContent()
        .BuildServiceProvider()
        .GetRequiredService<InstanceResolver>();

    public static IServiceCollection AddContent(this IServiceCollection services) => services
        .AddSingleton(Catalog)
        .AddSingleton(GeneratorRegistry.Default())
        .AddSingleton(ValidatorRegistry.Default())
        .AddSingleton<InstanceResolver>();

    private static string Root()
    {
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
        {
            var candidate = Path.Combine(dir.FullName, "content");
            if (Directory.Exists(Path.Combine(candidate, "registry")))
            {
                return candidate;
            }
        }

        throw new InvalidOperationException("The repository content/ folder was not found above the test assembly.");
    }
}

internal static class RecordTestSupport
{
    /// <summary>A profile's row alone: the record's tests need no password or session.</summary>
    public static async Task<Guid> NewProfileAsync(this ProfilesDatabase database)
    {
        var learnerId = LearnerId.New();
        var now = database.Time.GetUtcNow();
        var profile = new Profile
        {
            Id = Guid.NewGuid(),
            UserName = learnerId.Display,
            NormalizedUserName = learnerId.Normalized,
            SecurityStamp = Guid.NewGuid().ToString(),
            CreatedAt = now,
            LastSignInAt = now,
        };

        await using var scope = database.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ProfilesDbContext>();
        db.Users.Add(profile);
        await db.SaveChangesAsync();
        return profile.Id;
    }
}
