using System.Net;
using System.Text.Json;
using MathKX.Profiles.Mail;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace MathKX.Profiles.Tests.Mail;

/// <summary>
/// The messages (specs/007 contracts/api.md, "Messages"; FR-020, FR-037; ADR 0013) and the mailers (research R8). Each
/// message carries only what the contract's table lists for it.
/// </summary>
public sealed class MailTests
{
    private const string Address = "kari@example.no";
    private const string Id = "MKX-7K3P9QXD";

    public static TheoryData<ProfileMessage> Messages() =>
    [
        new VerificationCodeMessage(Address, "123456", MessageLanguage.Nb),
        new VerificationCodeMessage(Address, "123456", MessageLanguage.En),
        new ResetCodeMessage(Address, Id, "123456", MessageLanguage.Nb),
        new ResetCodeMessage(Address, Id, "123456", MessageLanguage.En),
        new ForgottenIdMessage(Address, [new(Id, "123456"), new("MKX-ABCDEFGH", "654321")], MessageLanguage.Nb),
        new ForgottenIdMessage(Address, [new(Id, "123456")], MessageLanguage.En),
        new ResetNoticeMessage(Address, Id, new DateTimeOffset(2026, 12, 15, 9, 37, 0, TimeSpan.Zero), MessageLanguage.Nb),
        new ResetNoticeMessage(Address, Id, new DateTimeOffset(2026, 7, 15, 9, 37, 0, TimeSpan.Zero), MessageLanguage.En),
        new InactivityNoticeMessage(Address, Id, new DateOnly(2027, 1, 14)),
    ];

    [Theory]
    [MemberData(nameof(Messages))]
    public void Every_message_renders_with_a_subject_and_no_link(ProfileMessage message)
    {
        var mail = MessageTemplates.Render(message);

        Assert.Equal(Address, mail.To);
        Assert.True(mail.Subject.Length >= 6); // Scaleway's least
        Assert.Contains(Address, mail.Text, StringComparison.Ordinal);
        Assert.DoesNotContain("{", mail.Text + mail.Subject, StringComparison.Ordinal);
        Assert.DoesNotContain("http", mail.Text, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("www.", mail.Text, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void A_verification_code_carries_the_code_and_no_learner_id()
    {
        var mail = MessageTemplates.Render(new VerificationCodeMessage(Address, "123456", MessageLanguage.Nb));

        Assert.Contains("123456", mail.Text, StringComparison.Ordinal);
        Assert.DoesNotContain("MKX-", mail.Text, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(MessageLanguage.Nb, "Hei!")]
    [InlineData(MessageLanguage.En, "Hello,")]
    public void A_message_is_in_the_language_asked_for(MessageLanguage language, string greeting)
    {
        var mail = MessageTemplates.Render(new ResetCodeMessage(Address, Id, "123456", language));

        Assert.StartsWith(greeting, mail.Text, StringComparison.Ordinal);
        Assert.Contains(Id, mail.Text, StringComparison.Ordinal);
        Assert.Contains("123456", mail.Text, StringComparison.Ordinal);
    }

    [Fact]
    public void A_forgotten_id_message_lists_each_profile_with_its_own_code()
    {
        var mail = MessageTemplates.Render(new ForgottenIdMessage(Address, [new(Id, "123456"), new("MKX-ABCDEFGH", "654321")], MessageLanguage.En));

        Assert.Contains($"{Id}   123456", mail.Text, StringComparison.Ordinal);
        Assert.Contains("MKX-ABCDEFGH   654321", mail.Text, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(MessageLanguage.Nb, "15. desember 2026 kl. 10.37")] // winter: UTC+1
    [InlineData(MessageLanguage.En, "on 15 December 2026 at 10:37 Norwegian time")]
    public void The_notice_gives_the_time_in_Norwegian_time(MessageLanguage language, string time)
    {
        var mail = MessageTemplates.Render(new ResetNoticeMessage(Address, Id, new DateTimeOffset(2026, 12, 15, 9, 37, 0, TimeSpan.Zero), language));

        Assert.Contains(time, mail.Text, StringComparison.Ordinal);
        Assert.Contains(Id, mail.Text, StringComparison.Ordinal);
    }

    [Fact]
    public void The_inactivity_notice_is_in_both_languages()
    {
        var mail = MessageTemplates.Render(new InactivityNoticeMessage(Address, Id, new DateOnly(2027, 1, 14)));

        Assert.Contains("14. januar 2027", mail.Text, StringComparison.Ordinal);
        Assert.Contains("14 January 2027", mail.Text, StringComparison.Ordinal);
        Assert.Contains(" / ", mail.Subject, StringComparison.Ordinal);
    }

    [Fact]
    public void A_value_is_never_read_as_a_placeholder()
    {
        var mail = MessageTemplates.Render(new VerificationCodeMessage("{code}@example.no", "123456", MessageLanguage.En));

        Assert.Contains("{code}@example.no", mail.Text, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Scaleway_gets_plain_text_from_the_paris_region_with_the_key_in_a_header()
    {
        var handler = new RecordingHandler(HttpStatusCode.OK);
        var mailer = new ScalewayMailer(
            new HttpClient(handler) { BaseAddress = ScalewayMailer.BaseAddress },
            new ScalewayMailOptions { SecretKey = "secret", ProjectId = "project", FromAddress = "noreply@mathkx.no" });

        await mailer.SendAsync(new VerificationCodeMessage(Address, "123456", MessageLanguage.Nb), CancellationToken.None);

        Assert.Equal(HttpMethod.Post, handler.Method);
        Assert.Equal("https://api.scaleway.com/transactional-email/v1alpha1/regions/fr-par/emails", handler.Uri?.ToString());
        Assert.Equal("secret", handler.Token);
        using var body = JsonDocument.Parse(handler.Body!);
        var root = body.RootElement;
        Assert.Equal(["from", "to", "subject", "text", "project_id"], root.EnumerateObject().Select(p => p.Name));
        Assert.Equal("noreply@mathkx.no", root.GetProperty("from").GetProperty("email").GetString());
        Assert.Equal("MathKX", root.GetProperty("from").GetProperty("name").GetString());
        Assert.Equal(Address, Assert.Single(root.GetProperty("to").EnumerateArray()).GetProperty("email").GetString());
        Assert.Contains("123456", root.GetProperty("text").GetString(), StringComparison.Ordinal);
        Assert.Equal("project", root.GetProperty("project_id").GetString());
    }

    [Fact]
    public async Task A_failed_send_throws_with_the_status_and_not_the_message()
    {
        var mailer = new ScalewayMailer(
            new HttpClient(new RecordingHandler(HttpStatusCode.Unauthorized)) { BaseAddress = ScalewayMailer.BaseAddress },
            new ScalewayMailOptions { SecretKey = "secret", ProjectId = "project", FromAddress = "noreply@mathkx.no" });

        var failure = await Assert.ThrowsAsync<HttpRequestException>(() =>
            mailer.SendAsync(new VerificationCodeMessage(Address, "123456", MessageLanguage.Nb), CancellationToken.None));

        Assert.Equal(HttpStatusCode.Unauthorized, failure.StatusCode);
        Assert.DoesNotContain("123456", failure.Message, StringComparison.Ordinal);
        Assert.DoesNotContain(Address, failure.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task The_development_outbox_writes_a_file_and_logs_no_address_id_or_code()
    {
        var folder = Path.Combine(Path.GetTempPath(), "mathkx-dev-mail-" + Guid.NewGuid().ToString("N"));
        var logger = new RecordingLogger();
        try
        {
            var outbox = new OutboxMailer(logger, folder);
            await outbox.SendAsync(new ResetCodeMessage(Address, Id, "123456", MessageLanguage.Nb), CancellationToken.None);

            var file = Assert.Single(Directory.GetFiles(folder));
            Assert.Contains("123456", await File.ReadAllTextAsync(file), StringComparison.Ordinal);
            var logged = Assert.Single(logger.Lines);
            Assert.DoesNotContain(Address, logged, StringComparison.Ordinal);
            Assert.DoesNotContain(Id, logged, StringComparison.Ordinal);
            Assert.DoesNotContain("123456", logged, StringComparison.Ordinal);
            Assert.Single(outbox.Entries);
        }
        finally
        {
            if (Directory.Exists(folder))
            {
                Directory.Delete(folder, recursive: true);
            }
        }
    }

    [Fact]
    public async Task The_outbox_without_a_folder_writes_nothing()
    {
        var outbox = new OutboxMailer(NullLogger<OutboxMailer>.Instance);

        await outbox.SendAsync(new VerificationCodeMessage(Address, "123456", MessageLanguage.En), CancellationToken.None);

        Assert.Equal("123456", Assert.IsType<VerificationCodeMessage>(Assert.Single(outbox.Entries).Message).Code);
    }

    /// <summary>Half a configuration is none: an address would be taken, and then nothing sent to it.</summary>
    [Theory]
    [InlineData(false, "key", "project", "noreply@mathkx.example", null, MailerKind.Scaleway)]
    [InlineData(false, null, null, null, null, MailerKind.None)]
    [InlineData(false, "key", "", "", null, MailerKind.None)]
    [InlineData(true, null, null, null, null, MailerKind.DevelopmentOutbox)]
    [InlineData(true, null, null, null, "false", MailerKind.None)]
    [InlineData(false, "key", "project", "noreply@mathkx.example", "false", MailerKind.None)]
    public void The_mailer_follows_the_configuration(bool development, string? key, string? project, string? from, string? enabled, MailerKind expected)
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Mail:Scaleway:SecretKey"] = key,
                ["Mail:Scaleway:ProjectId"] = project,
                ["Mail:Scaleway:FromAddress"] = from,
                ["Mail:Enabled"] = enabled,
            })
            .Build();

        Assert.Equal(expected, ProfileMailSetup.Choose(configuration, development));
    }

    private sealed class RecordingHandler(HttpStatusCode status) : HttpMessageHandler
    {
        public HttpMethod? Method { get; private set; }

        public Uri? Uri { get; private set; }

        public string? Token { get; private set; }

        public string? Body { get; private set; }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Method = request.Method;
            Uri = request.RequestUri;
            Token = request.Headers.GetValues("X-Auth-Token").Single();
            Body = await request.Content!.ReadAsStringAsync(cancellationToken);
            return new HttpResponseMessage(status);
        }
    }

    private sealed class RecordingLogger : ILogger<OutboxMailer>
    {
        public List<string> Lines { get; } = [];

        public IDisposable? BeginScope<TState>(TState state)
            where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter) =>
            Lines.Add(formatter(state, exception));
    }
}
