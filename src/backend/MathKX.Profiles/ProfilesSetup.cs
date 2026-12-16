using MathKX.Profiles.Account;
using MathKX.Profiles.Mail;
using MathKX.Profiles.Record;
using MathKX.Profiles.Recovery;
using MathKX.Profiles.Retention;
using MathKX.Profiles.Rules;
using MathKX.Profiles.Sessions;
using MathKX.Profiles.Setup;
using MathKX.Profiles.Storage;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace MathKX.Profiles;

/// <summary>Registers the profile store and Identity's core (specs/007 research R1, R2, R6).</summary>
public static class ProfilesSetup
{
    /// <summary>PBKDF2-HMAC-SHA512 iterations: OWASP's current figure (R2).</summary>
    public const int PasswordIterations = 220_000;

    public static IServiceCollection AddProfiles(this IServiceCollection services, string connectionString)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(connectionString);

        services.TryAddSingleton(TimeProvider.System);
        services.AddDbContext<ProfilesDbContext>(options => options.UseNpgsql(connectionString));

        services
            .AddIdentityCore<Profile>(options =>
            {
                // The learner ID is the user name, and there is no email (ADR 0012).
                options.User.RequireUniqueEmail = false;
                options.User.AllowedUserNameCharacters = LearnerId.Alphabet + "-";

                // Throttling, never lockout (FR-007, R5).
                options.Lockout.AllowedForNewUsers = false;

                // Length and the common-password list only, no composition rules (FR-002).
                options.Password.RequireDigit = false;
                options.Password.RequireLowercase = false;
                options.Password.RequireUppercase = false;
                options.Password.RequireNonAlphanumeric = false;
                options.Password.RequiredLength = 8;
                options.Password.RequiredUniqueChars = 1;
            })
            .AddEntityFrameworkStores<ProfilesDbContext>();

        services.Configure<PasswordHasherOptions>(options => options.IterationCount = PasswordIterations);
        services.Replace(ServiceDescriptor.Scoped<ILookupNormalizer, LearnerIdLookupNormalizer>());

        // The one password rule, with its own codes, in place of Identity's validator (FR-002).
        services.Replace(ServiceDescriptor.Scoped<IPasswordValidator<Profile>, PasswordPolicyValidator>());

        services.AddDataProtection();
        services.AddSingleton<FailureThrottle>();
        services.AddSingleton<ThrottledTries>();
        services.AddSingleton<DummyPasswordHash>();
        services.AddSingleton<SetupOffers>();
        services.AddSingleton<EmailSendLimit>();
        services.AddSingleton<MailQueue>(); // sent by the mailer that AddProfileMail registers
        services.AddScoped<EmailCodeStore>();
        services.AddScoped<SessionStore>();
        services.AddMetrics();
        services.AddSingleton<SignInMetrics>();
        services.AddScoped<SignInService>();
        services.AddScoped<SetupService>();
        services.AddScoped<RecoveryService>();
        services.AddScoped<AccountService>();
        services.AddScoped<EmailService>();
        services.AddScoped<RetentionSweep>(); // its notices need the mailer that AddProfileMail registers
        services.AddHostedService<RetentionSweeper>();

        // These also need the host's content catalog, resolver, and validators.
        services.AddScoped<RecordWriter>();
        services.AddScoped<ResumeStates>();
        services.AddScoped<RecordReader>();
        services.AddScoped<GuestImporter>();

        return services;
    }
}
