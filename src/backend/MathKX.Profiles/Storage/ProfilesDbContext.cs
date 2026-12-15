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

    public DbSet<EmailCodeRow> EmailCodes => Set<EmailCodeRow>();

    public DbSet<AppliedWriteRow> AppliedWrites => Set<AppliedWriteRow>();

    public DbSet<DeliveryRow> Deliveries => Set<DeliveryRow>();

    public DbSet<LessonViewRow> LessonViews => Set<LessonViewRow>();

    public DbSet<CheckRunRow> CheckRuns => Set<CheckRunRow>();

    public DbSet<PracticeStateRow> PracticeStates => Set<PracticeStateRow>();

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

        builder.Entity<EmailCodeRow>(code =>
        {
            code.ToTable("email_codes");
            code.HasKey(c => new { c.ProfileId, c.Purpose });
            code.Property(c => c.Purpose).HasMaxLength(16);
            code.HasOne<Profile>().WithMany().HasForeignKey(c => c.ProfileId).OnDelete(DeleteBehavior.Cascade);
        });

        ConfigureRecord(builder);
        UseSnakeCase(builder);
    }

    /// <summary>
    /// The profile record. IDs the app makes are opaque text of at most 64 characters (R12), unique per profile, so every
    /// key starts with the profile, and one profile can never reach another's rows by an ID.
    /// </summary>
    private static void ConfigureRecord(ModelBuilder builder)
    {
        const int idLength = 64;

        builder.Entity<AppliedWriteRow>(write =>
        {
            write.ToTable("applied_writes");
            write.HasKey(w => new { w.ProfileId, w.WriteId });
            write.Property(w => w.WriteId).HasMaxLength(idLength);
            write.Property(w => w.Result).HasColumnType("jsonb");
            write.HasOne<Profile>().WithMany().HasForeignKey(w => w.ProfileId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<CheckRunRow>(run =>
        {
            run.ToTable("check_runs");
            run.HasKey(r => new { r.ProfileId, r.Id });
            run.Property(r => r.Id).HasMaxLength(idLength);
            run.Property(r => r.Ordinal).UseIdentityAlwaysColumn();
            run.Property(r => r.Questions).HasColumnType("jsonb");
            run.Property(r => r.Resume).HasColumnType("jsonb");
            run.Property(r => r.Position).HasConversion<short>();
            run.Property(r => r.SwitchAt).HasConversion<short?>();
            run.Ignore(r => r.IsOver);
            run.Ignore(r => r.IsSupported);

            // One unfinished run per skill (spec 006 FR-003), held by the database too.
            run.HasIndex(r => new { r.ProfileId, r.SkillId }, "ix_check_runs_unfinished")
                .IsUnique()
                .HasFilter("finished_at IS NULL AND ended_at IS NULL");
            run.HasOne<Profile>().WithMany().HasForeignKey(r => r.ProfileId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<DeliveryRow>(delivery =>
        {
            delivery.ToTable("deliveries");
            delivery.HasKey(d => new { d.ProfileId, d.Id });
            delivery.Property(d => d.Id).HasMaxLength(idLength);
            delivery.Property(d => d.Ordinal).UseIdentityAlwaysColumn();
            delivery.Property(d => d.Events).HasColumnType("jsonb");
            delivery.Property(d => d.Position).HasConversion<short?>();
            delivery.HasIndex(d => new { d.DefinitionId, d.DefinitionVersion, d.Seed }); // the replay identity (FR-026)
            delivery.HasIndex(d => new { d.ProfileId, d.CheckRunId, d.Position }).IsUnique();
            delivery.HasOne<Profile>().WithMany().HasForeignKey(d => d.ProfileId).OnDelete(DeleteBehavior.Cascade);
            delivery.HasOne<CheckRunRow>().WithMany().HasForeignKey(d => new { d.ProfileId, d.CheckRunId }).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<LessonViewRow>(view =>
        {
            view.ToTable("lesson_views");
            view.HasKey(v => new { v.ProfileId, v.Id });
            view.Property(v => v.Id).HasMaxLength(idLength);
            view.Property(v => v.Ordinal).UseIdentityAlwaysColumn();
            view.HasOne<Profile>().WithMany().HasForeignKey(v => v.ProfileId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<PracticeStateRow>(state =>
        {
            state.ToTable("practice_states");
            state.HasKey(s => s.ProfileId);
            state.Property(s => s.State).HasColumnType("jsonb");
            state.HasOne<Profile>().WithOne().HasForeignKey<PracticeStateRow>(s => s.ProfileId).OnDelete(DeleteBehavior.Cascade);
        });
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
