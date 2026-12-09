using System.Net;
using MathKX.Profiles.Rules;

namespace MathKX.Api.Tests;

/// <summary>
/// A service that does not trust a proxy (specs/007 R5): <c>X-Forwarded-For</c> is the client's to write, so it is
/// ignored, and the throttle keys on the connection's own address. Behind App Service, the setting
/// <c>Proxy:TrustForwardedHeaders</c> turns it on; <see cref="ThrottleTests"/> covers that case.
/// </summary>
public sealed class ForwardedHeadersTests(DirectlyReachableApiFactory factory) : IClassFixture<DirectlyReachableApiFactory>
{
    [Fact]
    public async Task Without_a_trusted_proxy_a_made_up_forwarded_address_does_not_escape_the_address_limit()
    {
        using var client = factory.CreateProfileClient();
        await client.GetSessionAsync();

        for (var i = 0; i < FailureThrottle.AddressLimit; i++)
        {
            using var failed = await client.SignInAsync($"MKX-2222{i:D4}", "not the password", address: ProfileClient.NewAddress());
            Assert.Equal(HttpStatusCode.Unauthorized, failed.StatusCode);
        }

        using var refused = await client.SignInAsync("MKX-33333333", "not the password", address: ProfileClient.NewAddress());
        Assert.Equal((HttpStatusCode)429, refused.StatusCode);
        Assert.Equal("too-many-tries", await refused.CodeAsync());
    }
}

/// <summary>The service with profiles on and no trusted proxy, as when it is reached directly.</summary>
public sealed class DirectlyReachableApiFactory : ProfilesApiFactory
{
    protected override bool TrustsProxy => false;
}
