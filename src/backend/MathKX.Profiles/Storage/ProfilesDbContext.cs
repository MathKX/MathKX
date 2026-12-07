using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace MathKX.Profiles.Storage;

/// <summary>
/// The profile store (specs/007 data-model.md; ADR 0008). Identity's user tables with the user table named
/// <c>profiles</c>, plus the profile's own tables. Names are PostgreSQL snake case. Every row under a profile is
/// deleted with it by cascade (FR-036).
/// </summary>
public sealed class ProfilesDbContext(DbContextOptions<ProfilesDbContext> options)
    : IdentityUserContext<Profile, Guid>(options)
{
    public DbSet<SessionRow> Sessions => Set<SessionRow>();

    public DbSet<PendingSetupRow> PendingSetups => Set<PendingSetupRow>();

    public DbSet<RecoveryCodeRow> RecoveryCodes => Set<RecoveryCodeRow>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<Profile>().ToTable("profiles");
        builder.Entity<IdentityUserClaim<Guid>>().ToTable("profile_claims");
        builder.Entity<IdentityUserLogin<Guid>>().ToTable("profile_logins");
        builder.Entity<IdentityUserToken<Guid>>().ToTable("profile_tokens");

        builder.Entity<SessionRow>(session =>
        {
            session.ToTable("sessions");
            session.HasKey(s => s.Id);
            session.HasIndex(s => s.TokenHash).IsUnique();
            session.HasIndex(s => s.ProfileId);
            session.HasOne<Profile>().WithMany().HasForeignKey(s => s.ProfileId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<PendingSetupRow>(setup =>
        {
            setup.ToTable("pending_setups");
            setup.HasKey(s => s.Id);
            setup.HasIndex(s => s.TokenHash).IsUnique();
            setup.HasIndex(s => s.NormalizedUserName).IsUnique();
            setup.Property(s => s.NormalizedUserName).HasMaxLength(256);
        });

        builder.Entity<RecoveryCodeRow>(code =>
        {
            code.ToTable("recovery_codes");
            code.HasKey(c => new { c.ProfileId, c.Slot });
            code.HasOne<Profile>().WithMany().HasForeignKey(c => c.ProfileId).OnDelete(DeleteBehavior.Cascade);
        });

        UseSnakeCase(builder);
    }

    /// <summary>Renames every table, column, key, index, and foreign key to snake case.</summary>
    private static void UseSnakeCase(ModelBuilder builder)
    {
        foreach (var entity in builder.Model.GetEntityTypes())
        {
            entity.SetTableName(SnakeCase(entity.GetTableName()!));
            foreach (var property in entity.GetProperties())
            {
                property.SetColumnName(SnakeCase(property.GetColumnName()));
            }

            foreach (var key in entity.GetKeys())
            {
                key.SetName(SnakeCase(key.GetName()!));
            }

            foreach (var foreignKey in entity.GetForeignKeys())
            {
                foreignKey.SetConstraintName(SnakeCase(foreignKey.GetConstraintName()!));
            }

            foreach (var index in entity.GetIndexes())
            {
                index.SetDatabaseName(SnakeCase(index.GetDatabaseName()!));
            }
        }
    }

    /// <summary><c>NormalizedUserName</c> becomes <c>normalized_user_name</c>; <c>IX_sessions_TokenHash</c> becomes <c>ix_sessions_token_hash</c>.</summary>
    internal static string SnakeCase(string name)
    {
        var result = new StringBuilder(name.Length + 8);
        for (var i = 0; i < name.Length; i++)
        {
            var c = name[i];
            if (char.IsUpper(c))
            {
                var previous = i > 0 ? name[i - 1] : '_';
                var next = i + 1 < name.Length ? name[i + 1] : '_';
                var startsWord = previous != '_' && (char.IsLower(previous) || char.IsDigit(previous) || (char.IsUpper(previous) && char.IsLower(next)));
                if (startsWord)
                {
                    result.Append('_');
                }

                result.Append(char.ToLowerInvariant(c));
            }
            else
            {
                result.Append(c);
            }
        }

        return result.ToString();
    }
}
