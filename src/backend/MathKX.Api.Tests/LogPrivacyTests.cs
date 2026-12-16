using System.Collections.Concurrent;
using System.Diagnostics.Metrics;
using System.Net;
using System.Text;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using MathKX.Profiles.Mail;
using MathKX.Profiles.Sessions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using static MathKX.Api.Tests.GuestRecords;

namespace MathKX.Api.Tests;

/// <summary>
/// No learner ID, email address, code, password, or answer in any log line, in Production or in Development (specs/007
/// FR-035, research R14). The service logs at the levels its own settings give, and a line is everything a log store could
/// keep of it: the text, the values in it, the scopes around it, and the exception.
/// </summary>
public sealed class LogPrivacyTests
{
    private const string WrongPassword = "wrongorchardgate";
    private const string RefusedPassword = "qz7";
    private const string ChangedPassword = "orchardlantern";
    private const string ResetPassword = "harborwindmill";
    private const string LastPassword = "copperlighthouse";
    private const string AnswerText = "7351986";
    private const string UnreadableAnswer = "kanskje syv";
    private const string DraftText = "utkast femten";
    private const string ImportedAnswer = "8264097";
    private const string ImportedDraft = "gjestens utkast";

    [Theory]
    [InlineData("Production")]
    [InlineData("Development")]
    public async Task No_log_line_holds_anything_about_the_learner(string environment)
    {
        await using var factory = new LoggedFactory(environment);
        await ((IAsyncLifetime)factory).InitializeAsync();

        var secrets = await UseEverythingAsync(factory, environment == "Development");

        Assert.All(secrets, secret => Assert.False(string.IsNullOrWhiteSpace(secret)));
        var lines = factory.Lines;
        Assert.Contains(lines, line => line.Contains("INSERT INTO", StringComparison.Ordinal)); // the database's lines are among them
        Assert.Contains(lines, line => line.Contains("stopped by the test", StringComparison.Ordinal)); // and a failure's
        Assert.Contains(lines, line => line.Contains(environment == "Production" ? "HTTP request" : "development mail folder", StringComparison.Ordinal));
        foreach (var secret in secrets.Distinct())
        {
            // Not as a part of a longer run of letters and digits: six digits are found by chance in a trace ID.
            var whole = new Regex($"(?<![0-9A-Za-z]){Regex.Escape(secret)}(?![0-9A-Za-z])", RegexOptions.IgnoreCase);
            Assert.DoesNotContain(lines, line => whole.IsMatch(line));
        }
    }

    [Fact]
    public async Task Failed_sign_ins_are_counted_without_the_ID_or_the_address()
    {
        await using var factory = new ProfilesApiFactory();
        await ((IAsyncLifetime)factory).InitializeAsync();
        using var client = factory.CreateProfileClient();
        var learnerId = await client.CreateProfileAsync();
        var meters = factory.Services.GetRequiredService<IMeterFactory>();
        var counted = 0L;
        var tags = 0;
        using var listener = new MeterListener
        {
            InstrumentPublished = (instrument, own) =>
            {
                if (instrument.Name == SignInMetrics.FailedName && ReferenceEquals(instrument.Meter.Scope, meters))
                {
                    own.EnableMeasurementEvents(instrument);
                }
            },
        };
        listener.SetMeasurementEventCallback<long>((_, measurement, measured, _) =>
        {
            Interlocked.Add(ref counted, measurement);
            Interlocked.Add(ref tags, measured.Length);
        });
        listener.Start();

        (await client.SignInAsync(learnerId, WrongPassword)).Dispose();
        (await client.SignInAsync("MKX-22222222", ProfileClient.Password)).Dispose();
        (await client.SignInAsync(learnerId, ProfileClient.Password)).Dispose();

        Assert.Equal((2, 0), (counted, tags));
    }

    /// <summary>Every route that takes or gives something about a learner, also when it refuses or fails. Returns what was sent and given.</summary>
    private static async Task<List<string>> UseEverythingAsync(LoggedFactory factory, bool development)
    {
        var address = EmailSteps.NewAddress();
        List<string> secrets =
        [
            address, address.Split('@')[0], ProfileClient.Password, WrongPassword, RefusedPassword, ChangedPassword, ResetPassword,
            LastPassword, AnswerText, UnreadableAnswer, DraftText, ImportedAnswer, ImportedDraft,
        ];
        void AddId(string learnerId) => secrets.AddRange([learnerId, learnerId.Replace("-", "", StringComparison.Ordinal), learnerId[4..]]);
        void AddCodes(IEnumerable<string> codes) => secrets.AddRange(codes.SelectMany(code => new[] { code, code.Replace("-", "", StringComparison.Ordinal) }));

        using var client = factory.CreateProfileClient();

        // Setup: a refused password, a confirmation that fails part-way, and one that does not.
        var (refusedId, offer) = await client.OfferAsync();
        secrets.Add(offer);
        AddId(refusedId);
        await ExpectAsync(client.PostAsync("/api/setups/password", new { offer, password = RefusedPassword }), HttpStatusCode.BadRequest);
        var pending = await client.PendingSetupAsync();
        AddId(pending.LearnerId);
        AddCodes(pending.Codes);
        secrets.Add(pending.SetupToken);
        factory.AfterProfileCreated = () => throw new InvalidOperationException("stopped by the test");
        await ExpectAsync(client.PostAsync("/api/setups/confirm", new { setupToken = pending.SetupToken, keep = false }), HttpStatusCode.InternalServerError);
        factory.AfterProfileCreated = null;
        var (learnerId, codes) = await client.CreateProfileWithCodesAsync();
        AddId(learnerId);
        AddCodes(codes);

        // The address, with a wrong code first.
        await ExpectAsync(client.RequestEmailAsync("ikke-en-adresse"), HttpStatusCode.BadRequest);
        secrets.Add("ikke-en-adresse");
        await ExpectAsync(client.RequestEmailAsync(address), HttpStatusCode.Accepted);
        var verification = await factory.VerificationCodeAsync(address);
        secrets.Add(verification);
        await ExpectAsync(client.VerifyEmailAsync(OtherThan(verification)), HttpStatusCode.BadRequest);
        await ExpectAsync(client.VerifyEmailAsync(verification), HttpStatusCode.OK);

        // Work: a question, two answers, a draft, and a guest's work.
        await ExpectAsync(
            client.PostAsync("/api/profile/writes", new
            {
                writes = new[]
                {
                    new { writeId = "w1", kind = "delivery", id = "d1", purpose = "practice", identity = new { definitionId = Within10, version = 1, seed = "22" }, startedAt = At(0) },
                },
            }),
            HttpStatusCode.OK);
        await ExpectAsync(client.PostAsync("/api/profile/submissions", new { deliveryId = "d1", submissionId = "s1", originalText = AnswerText }), HttpStatusCode.OK);
        await ExpectAsync(client.PostAsync("/api/profile/submissions", new { deliveryId = "d1", submissionId = "s2", originalText = UnreadableAnswer }), HttpStatusCode.OK);
        await ExpectAsync(client.PostAsync("/api/profile/submissions", new { deliveryId = "no-such", submissionId = "s3", originalText = AnswerText }), HttpStatusCode.UnprocessableEntity);
        await ExpectAsync(
            client.SendAsync(HttpMethod.Put, "/api/profile/practice-state", new
            {
                baseSeq = 0,
                state = new
                {
                    skillId = Addition,
                    ladder = new { current = new { definition = Within10, version = 1 } },
                    currentDeliveryId = "d1",
                    draft = DraftText,
                    helpOpen = false,
                    helpStep = -1,
                    explanationOpen = false,
                    explanationStep = -1,
                    session = new { current = new[] { "d1" } },
                },
            }),
            HttpStatusCode.OK);
        var (question, _) = await client.QuestionAsync("g1", "23", 1);
        question["events"] = new JsonArray(Answer("gs1", ImportedAnswer, "incorrect"));
        await ExpectAsync(
            client.PostAsync("/api/profile/imports", new { writeId = "i1", guestRecord = Guest(deliveries: [question], current: "g1", draft: ImportedDraft) }),
            HttpStatusCode.OK);
        await ExpectAsync(
            client.PostAsync("/api/validations", new
            {
                identity = new { definitionId = Within10, version = 1, seed = "22" },
                artifact = new { kind = "integer", originalText = AnswerText },
                submissionId = "v1",
            }),
            HttpStatusCode.OK);

        // Settings.
        await ExpectAsync(client.PostAsync("/api/profile/password", new { currentPassword = WrongPassword, newPassword = ChangedPassword }), HttpStatusCode.BadRequest);
        await ExpectAsync(client.PostAsync("/api/profile/password", new { currentPassword = ProfileClient.Password, newPassword = ChangedPassword }), HttpStatusCode.NoContent);
        using (var made = await client.PostAsync("/api/profile/recovery-codes", new { password = ChangedPassword }))
        {
            Assert.Equal(HttpStatusCode.OK, made.StatusCode);
            codes = JsonNode.Parse(await made.Content.ReadAsStringAsync())!["recoveryCodes"]!.AsArray().Select(code => (string)code!).ToArray();
            AddCodes(codes);
        }

        foreach (var path in new[] { "/api/profile/settings", "/api/profile/record", "/api/profile/export" })
        {
            await ExpectAsync(client.Http.GetAsync(path), HttpStatusCode.OK);
        }

        // Bodies that cannot be read: with the ID and the password in them, cut off or of another type. Development
        // throws for these, and logs the exception.
        foreach (var body in new[] { $"{{\"learnerId\":\"{learnerId}\",\"password\":\"{ChangedPassword}\"", $"{{\"learnerId\":\"{learnerId}\",\"keep\":\"{ChangedPassword}\"}}" })
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, "/api/session") { Content = new StringContent(body, Encoding.UTF8, "application/json") };
            request.Headers.Add("X-MathKX-CSRF", client.Csrf);
            await ExpectAsync(client.Http.SendAsync(request), development ? HttpStatusCode.InternalServerError : HttpStatusCode.BadRequest);
        }

        // Signing out, and in again: wrong, unknown, and right.
        await ExpectAsync(client.SignOutAsync(), HttpStatusCode.NoContent);
        await client.GetSessionAsync();
        await ExpectAsync(client.SignInAsync(learnerId, WrongPassword), HttpStatusCode.Unauthorized);
        await ExpectAsync(client.SignInAsync("MKX-22222222", ChangedPassword), HttpStatusCode.Unauthorized);
        AddId("MKX-22222222");
        using (var signedIn = await client.SignInAsync(learnerId, ChangedPassword))
        {
            Assert.Equal(HttpStatusCode.OK, signedIn.StatusCode);
            var cookie = signedIn.Headers.GetValues("Set-Cookie").Select(value => value.Split(';')[0].Split('=', 2)).Single(pair => pair[0].EndsWith("mkx-session", StringComparison.Ordinal));
            secrets.Add(cookie[1]);
        }

        // Recovery: by code, by email, and a forgotten ID. The wrong tries above are out of the throttle's window.
        factory.Time.Advance(TimeSpan.FromMinutes(20));
        using var browser = factory.CreateProfileClient();
        await ExpectAsync(browser.PostAsync("/api/recovery/code", new { learnerId, recoveryCode = "ABCDE-FGHJK", newPassword = ResetPassword, language = "nb" }), HttpStatusCode.BadRequest);
        await ExpectAsync(browser.PostAsync("/api/recovery/code", new { learnerId, recoveryCode = codes[0], newPassword = ResetPassword, language = "nb" }), HttpStatusCode.NoContent);
        await ExpectAsync(browser.PostAsync("/api/recovery/email-code", new { learnerId, language = "nb" }), HttpStatusCode.Accepted);
        var reset = Assert.Single(await factory.MailToAsync<ResetCodeMessage>(address)).Code;
        secrets.Add(reset);
        await ExpectAsync(browser.PostAsync("/api/recovery/email", new { learnerId, emailCode = OtherThan(reset), newPassword = LastPassword, language = "en" }), HttpStatusCode.BadRequest);
        await ExpectAsync(browser.PostAsync("/api/recovery/email", new { learnerId, emailCode = reset, newPassword = LastPassword, language = "en" }), HttpStatusCode.NoContent);
        await ExpectAsync(browser.PostAsync("/api/recovery/forgotten-id", new { address, language = "nb" }), HttpStatusCode.Accepted);
        secrets.AddRange(Assert.Single(await factory.MailToAsync<ForgottenIdMessage>(address)).Profiles.Select(profile => profile.Code));

        // Deletion, cancelled; then 3 years without a sign-in, with the notice, and the profile's end.
        using (var again = await browser.SignInAsync(learnerId, LastPassword))
        {
            Assert.Equal(HttpStatusCode.OK, again.StatusCode);
        }

        await browser.GetSessionAsync();
        await ExpectAsync(browser.PostAsync("/api/profile/deletion", new { password = WrongPassword }), HttpStatusCode.BadRequest);
        await ExpectAsync(browser.PostAsync("/api/profile/deletion", new { password = LastPassword }), HttpStatusCode.NoContent);
        await browser.GetSessionAsync();
        await ExpectAsync(browser.SignInAsync(learnerId, LastPassword), HttpStatusCode.OK);
        factory.Time.Advance(TimeSpan.FromDays((3 * 365) - 20));
        await factory.SweepAsync();
        Assert.Single(await factory.MailToAsync<InactivityNoticeMessage>(address));
        factory.Time.Advance(TimeSpan.FromDays(31));
        await factory.SweepAsync();
        return secrets;
    }

    private static async Task ExpectAsync(Task<HttpResponseMessage> call, HttpStatusCode status)
    {
        using var response = await call;
        Assert.True(response.StatusCode == status, $"{response.RequestMessage?.RequestUri}: {(int)response.StatusCode} {await response.Content.ReadAsStringAsync()}");
    }

    private static string OtherThan(string code) => code == "135790" ? "246801" : "135790";

    /// <summary>
    /// The service with its own log levels, and every line kept. Its mail goes through the mailer it would have, with
    /// Scaleway's answers in place of Scaleway, or Development's folder in a temporary one.
    /// </summary>
    private sealed class LoggedFactory : ProfilesApiFactory
    {
        private readonly string _environment;
        private readonly LineKeeper _keeper = new();
        private readonly ILoggerFactory _outboxLogs;
        private readonly string _folder = Directory.CreateTempSubdirectory("mathkx-mail-").FullName;

        public LoggedFactory(string environment)
        {
            _environment = environment;
            _outboxLogs = LoggerFactory.Create(logs => logs.AddProvider(_keeper));
            Outbox = new OutboxMailer(_outboxLogs.CreateLogger<OutboxMailer>(), environment == "Development" ? _folder : null);
        }

        public override OutboxMailer Outbox { get; }

        public IReadOnlyList<string> Lines => [.. _keeper.Lines];

        protected override string EnvironmentName => _environment;

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            base.ConfigureWebHost(builder);
            builder.ConfigureLogging(logs => logs.AddProvider(_keeper));
            if (_environment != "Production")
            {
                return;
            }

            builder.ConfigureTestServices(services =>
            {
                services.AddHttpClient<ScalewayMailer>(client => client.BaseAddress = ScalewayMailer.BaseAddress)
                    .ConfigurePrimaryHttpMessageHandler(() => new Accepts());
                services.Replace(ServiceDescriptor.Singleton<IProfileMailer>(provider => new Both(Outbox, provider.GetRequiredService<ScalewayMailer>())));
            });
        }

        public override async ValueTask DisposeAsync()
        {
            await base.DisposeAsync();
            _outboxLogs.Dispose();
            Directory.Delete(_folder, recursive: true);
        }

        private sealed class Both(OutboxMailer outbox, ScalewayMailer scaleway) : IProfileMailer
        {
            public async Task SendAsync(ProfileMessage message, CancellationToken cancellationToken)
            {
                await outbox.SendAsync(message, cancellationToken);
                await scaleway.SendAsync(message, cancellationToken);
            }
        }

        private sealed class Accepts : HttpMessageHandler
        {
            protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
                Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK));
        }
    }

    private sealed class LineKeeper : ILoggerProvider, ISupportExternalScope
    {
        private IExternalScopeProvider _scopes = new LoggerExternalScopeProvider();

        public ConcurrentQueue<string> Lines { get; } = new();

        public ILogger CreateLogger(string categoryName) => new Logger(this, categoryName);

        public void SetScopeProvider(IExternalScopeProvider scopeProvider) => _scopes = scopeProvider;

        public void Dispose()
        {
        }

        private sealed class Logger(LineKeeper keeper, string category) : ILogger
        {
            public IDisposable? BeginScope<TState>(TState state)
                where TState : notnull => keeper._scopes.Push(state);

            public bool IsEnabled(LogLevel logLevel) => true;

            public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
            {
                var line = new StringBuilder($"{logLevel} {category}: {formatter(state, exception)}");
                AppendValues(line, state);
                keeper._scopes.ForEachScope((scope, text) => AppendValues(text.Append('\n').Append(scope), scope), line);
                keeper.Lines.Enqueue(line.Append('\n').Append(exception).ToString());
            }

            private static void AppendValues(StringBuilder line, object? state)
            {
                if (state is IEnumerable<KeyValuePair<string, object?>> values)
                {
                    foreach (var (name, value) in values)
                    {
                        line.Append('\n').Append(name).Append('=').Append(value);
                    }
                }
            }
        }
    }
}
