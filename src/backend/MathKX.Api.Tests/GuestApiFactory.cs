using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace MathKX.Api.Tests;

/// <summary>
/// The guest service: profiles are off whatever user secrets or <c>ConnectionStrings__Profiles</c> in the environment
/// say, so a guest test never reaches, or migrates, a contributor's own database (specs/007 R6). Only
/// <see cref="ProfilesApiFactory"/> connects to PostgreSQL.
/// </summary>
public class GuestApiFactory : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("ConnectionStrings:Profiles", string.Empty);
    }
}
