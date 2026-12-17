using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace MathKX.Profiles.Mail;

/// <summary>Which mailer the service has.</summary>
public enum MailerKind
{
    /// <summary>None: profiles work without email, and the app offers none (specs/007 research R8).</summary>
    None,

    /// <summary>Scaleway Transactional Email, configured under <see cref="ScalewayMailOptions.Section"/>.</summary>
    Scaleway,

    /// <summary>Development without Scaleway: the outbox, writing each message to a folder.</summary>
    DevelopmentOutbox,
}

/// <summary>
/// Chooses and registers the mailer (specs/007 research R8). Without one, the service has no route that takes an address,
/// so a deployment can never take one and then send nothing to it.
/// </summary>
public static class ProfileMailSetup
{
    /// <summary>Scaleway when it is configured, and otherwise the outbox in Development and none elsewhere. <c>Mail:Enabled</c> set to false means none everywhere.</summary>
    public static MailerKind Choose(IConfiguration configuration, bool development)
    {
        if (!configuration.GetValue("Mail:Enabled", true))
        {
            return MailerKind.None;
        }

        if (ScalewayOptions(configuration).IsComplete)
        {
            return MailerKind.Scaleway;
        }

        return development ? MailerKind.DevelopmentOutbox : MailerKind.None;
    }

    /// <summary>The mailer, and the sender that empties <see cref="MailQueue"/> into it. Call after <see cref="ProfilesSetup.AddProfiles"/>.</summary>
    /// <param name="developmentFolder">Where the development outbox writes messages; used only for <see cref="MailerKind.DevelopmentOutbox"/>.</param>
    public static IServiceCollection AddProfileMail(
        this IServiceCollection services,
        IConfiguration configuration,
        MailerKind kind,
        string developmentFolder)
    {
        services.AddHostedService<MailSender>();

        switch (kind)
        {
            case MailerKind.Scaleway:
                services.AddSingleton(ScalewayOptions(configuration));
                services.AddHttpClient<IProfileMailer, ScalewayMailer>(client =>
                {
                    client.BaseAddress = ScalewayMailer.BaseAddress;
                    client.Timeout = TimeSpan.FromSeconds(20);
                });
                break;
            case MailerKind.DevelopmentOutbox:
                services.AddSingleton(provider => new OutboxMailer(provider.GetRequiredService<ILogger<OutboxMailer>>(), developmentFolder));
                services.AddSingleton<IProfileMailer>(provider => provider.GetRequiredService<OutboxMailer>());
                break;
            case MailerKind.None:
                services.AddSingleton<IProfileMailer, NoMailer>();
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(kind), kind, "Not a mailer.");
        }

        return services;
    }

    private static ScalewayMailOptions ScalewayOptions(IConfiguration configuration) =>
        configuration.GetSection(ScalewayMailOptions.Section).Get<ScalewayMailOptions>() ?? new ScalewayMailOptions();
}
