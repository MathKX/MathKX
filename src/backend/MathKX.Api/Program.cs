// MathKX practice service: a thin, stateless host in front of the mathematics domain.
using System.Text.Json.Serialization;
using MathKX.Api;
using MathKX.Api.Auth;
using MathKX.Api.Endpoints;
using MathKX.Content;
using MathKX.Domain.Content;
using MathKX.Domain.Generators;
using MathKX.Domain.Instances;
using MathKX.Domain.Validators;
using MathKX.Profiles;
using MathKX.Profiles.Mail;
using MathKX.Profiles.Storage;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull;
});
builder.Services.AddProblemDetails();
builder.Services.AddSingleton(_ => new ContentLocation(ContentRoot.Resolve(builder.Configuration)));
builder.Services.AddSingleton<ContentCatalog>(services => ContentLoader.Load(services.GetRequiredService<ContentLocation>().Root));
builder.Services.AddSingleton(GeneratorRegistry.Default());
builder.Services.AddSingleton<InstanceResolver>();
builder.Services.AddSingleton<QuestionPools>();
builder.Services.AddSingleton(ValidatorRegistry.Default());

// Profiles (specs/007 R6) exist only when the profile database is configured. Without it, the service is the stateless
// guest service, and GET /api/session says profiles are unavailable. Email is offered only with a mailer too (R8).
var profilesConnection = builder.Configuration.GetConnectionString("Profiles");
var mailer = ProfileMailSetup.Choose(builder.Configuration, builder.Environment.IsDevelopment());
var profilesAvailable = !string.IsNullOrWhiteSpace(profilesConnection);
var emailOffered = mailer != MailerKind.None;
if (profilesAvailable)
{
    builder.Services.AddProfiles(profilesConnection!);
    builder.Services.AddProfileMail(builder.Configuration, mailer, Path.Combine(builder.Environment.ContentRootPath, ".dev-mail"));
    builder.Services.AddSingleton<SetupOfferLimit>();

    // Anti-forgery for the profile routes only; the token follows the identity that fetched it (R4). Its cookie
    // must be Secure, which antiforgery checks against the request's scheme; only the local service in Development
    // runs over plain http, so only there the cookie has no __Host- prefix and follows the request.
    var development = builder.Environment.IsDevelopment();
    builder.Services.AddAntiforgery(options =>
    {
        options.HeaderName = RequireCsrf.HeaderName;
        options.Cookie.Name = development ? "mkx-csrf" : "__Host-mkx-csrf";
        options.Cookie.Path = "/";
        options.Cookie.SecurePolicy = development ? CookieSecurePolicy.SameAsRequest : CookieSecurePolicy.Always;
        options.Cookie.SameSite = SameSiteMode.Strict;
    });
}

// App Service's front end ends TLS and forwards over http, so the scheme comes from X-Forwarded-Proto, and the client's
// address for throttling (R5) is the value the front end appends to X-Forwarded-For. Those headers are the client's
// to write wherever no such front end stands in between, so they are read only when the deployment says it is behind
// one: Proxy:TrustForwardedHeaders (Proxy__TrustForwardedHeaders in App Service's settings). App Service is reachable
// only through its front end, so the service then takes the last X-Forwarded-For value, the one the front end added.
var trustsProxy = profilesAvailable && builder.Configuration.GetValue<bool>("Proxy:TrustForwardedHeaders");
if (trustsProxy)
{
    builder.Services.Configure<ForwardedHeadersOptions>(options =>
    {
        options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
        options.ForwardLimit = 1;
        options.KnownIPNetworks.Clear();
        options.KnownProxies.Clear();
    });
}

var app = builder.Build();

// Build every question pool now (specs/005): a pool that cannot be covered stops the start, naming its definition.
app.Services.GetRequiredService<QuestionPools>();

// Migrate before the service accepts requests (R6). EF Core takes a lock, so two starting instances cannot both migrate.
if (profilesAvailable)
{
    await using var scope = app.Services.CreateAsyncScope();
    await scope.ServiceProvider.GetRequiredService<ProfilesDbContext>().Database.MigrateAsync();
}

if (trustsProxy)
{
    app.UseForwardedHeaders();
}

app.UseExceptionHandler();
app.UseStatusCodePages();

app.MapGet("/api/health", (ContentCatalog catalog) => Results.Ok(new
{
    status = "ok",
    skills = catalog.Skills.Count,
    definitions = catalog.Definitions.Count,
    lessons = catalog.Lessons.Count,
    checks = catalog.Checks.Count,
    registries = 5,
}));
app.MapContent();
app.MapInstances();
app.MapValidations();
app.MapSteps();
app.MapVisuals();
app.MapDefinitions();
app.MapChecks();
app.MapSession(profilesAvailable, emailOffered);
if (profilesAvailable)
{
    app.MapSetups();
    app.MapRecord();
    app.MapRecovery(emailOffered);
    app.MapProfileSettings(emailOffered);
}

// The built learner app, when present in wwwroot: static files plus a history-API fallback that never
// shadows /api/* (an unknown API route stays a 404 problem, not the app shell). The shell is always
// revalidated so a deploy is picked up at once; the content-hashed files under /assets/ never change.
var servesApp = Directory.Exists(Path.Combine(app.Environment.WebRootPath ?? Path.Combine(app.Environment.ContentRootPath, "wwwroot"), "assets"));
if (servesApp)
{
    app.UseDefaultFiles();
    app.UseStaticFiles(new StaticFileOptions
    {
        OnPrepareResponse = context =>
        {
            if (context.Context.Request.Path.StartsWithSegments("/assets"))
            {
                context.Context.Response.Headers.CacheControl = "public, max-age=31536000, immutable";
            }
            else if (context.File.Name == "index.html")
            {
                context.Context.Response.Headers.CacheControl = "no-cache";
            }
        },
    });
}

// Routing runs after the static files: static files step aside for any request that matched an endpoint, so
// an existing file must be served before the fallback's catch-all can claim it.
app.UseRouting();

if (servesApp)
{
    // Every other path is a learner-app route, including ones whose last segment has a dot, such as
    // /practice/numbers.addition-within-20 (the default {*path:nonfile} pattern would take it for a file).
    // A missing /assets/ file stays a 404, so a stale shell fails visibly instead of loading HTML as script.
    app.MapFallback("{*path}", context =>
    {
        if (context.Request.Path.StartsWithSegments("/api") || context.Request.Path.StartsWithSegments("/assets"))
        {
            context.Response.StatusCode = StatusCodes.Status404NotFound;
            return Task.CompletedTask;
        }

        context.Response.ContentType = "text/html; charset=utf-8";
        context.Response.Headers.CacheControl = "no-cache";
        return context.Response.SendFileAsync(Path.Combine(app.Environment.WebRootPath!, "index.html"));
    });
}

app.Run();

/// <summary>Marker for integration tests (WebApplicationFactory).</summary>
public partial class Program
{
}
