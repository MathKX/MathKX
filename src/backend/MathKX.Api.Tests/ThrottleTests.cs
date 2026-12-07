using System.Net;
using Microsoft.EntityFrameworkCore;
using MathKX.Profiles.Rules;

namespace MathKX.Api.Tests;

/// <summary>
/// SC-006 and FR-007 (specs/007): a guessing loop of 100 tries is slowed whether it spreads over addresses or over IDs,
/// the profile is never locked, and no network address is stored.
/// </summary>
public sealed class ThrottleTests(ProfilesApiFactory factory) : IClassFixture<ProfilesApiFactory>
{
    private readonly List<string> _addressesUsed = [];

    [Fact]
    public async Task A_hundred_tries_on_one_id_from_many_addresses_are_slowed_and_the_right_password_works_after_the_wait()
    {
        var learnerId = await NewProfileAsync();
        using var client = factory.CreateProfileClient();
        await client.GetSessionAsync();

        var answers = new List<HttpStatusCode>();
        for (var i = 0; i < 100; i++)
        {
            using var response = await client.SignInAsync(learnerId, $"wrong-guess-{i}", address: Use(ProfileClient.NewAddress()));
            answers.Add(response.StatusCode);
            if (response.StatusCode == (HttpStatusCode)429)
            {
                Assert.Equal("too-many-tries", await response.CodeAsync());
            }
        }

        Assert.All(answers.Take(FailureThrottle.IdLimit), status => Assert.Equal(HttpStatusCode.Unauthorized, status));
        Assert.All(answers.Skip(FailureThrottle.IdLimit), status => Assert.Equal((HttpStatusCode)429, status));

        using (var tooSoon = await client.SignInAsync(learnerId, ProfileClient.Password, address: Use(ProfileClient.NewAddress())))
        {
            Assert.Equal((HttpStatusCode)429, tooSoon.StatusCode);
        }

        factory.Time.Advance(FailureThrottle.Wait);
        using var signIn = await client.SignInAsync(learnerId, ProfileClient.Password, address: Use(ProfileClient.NewAddress()));
        Assert.Equal(HttpStatusCode.OK, signIn.StatusCode);

        await AssertNoAddressStoredAsync();
    }

    [Fact]
    public async Task A_hundred_tries_from_one_address_on_many_ids_are_slowed_and_the_right_password_works_after_the_wait()
    {
        var learnerId = await NewProfileAsync();
        using var client = factory.CreateProfileClient(Use(ProfileClient.NewAddress()));
        await client.GetSessionAsync();

        var answers = new List<HttpStatusCode>();
        for (var i = 0; i < 100; i++)
        {
            using var response = await client.SignInAsync(LearnerId.New().Display, ProfileClient.Password);
            answers.Add(response.StatusCode);
        }

        Assert.All(answers.Take(FailureThrottle.AddressLimit), status => Assert.Equal(HttpStatusCode.Unauthorized, status));
        Assert.All(answers.Skip(FailureThrottle.AddressLimit), status => Assert.Equal((HttpStatusCode)429, status));

        factory.Time.Advance(FailureThrottle.Wait);
        using var signIn = await client.SignInAsync(learnerId, ProfileClient.Password);
        Assert.Equal(HttpStatusCode.OK, signIn.StatusCode);

        await AssertNoAddressStoredAsync();
    }

    private async Task<string> NewProfileAsync()
    {
        using var creator = factory.CreateProfileClient(Use(ProfileClient.NewAddress()));
        return await creator.CreateProfileAsync();
    }

    private string Use(string address)
    {
        _addressesUsed.Add(address);
        return address;
    }

    /// <summary>Every row of every table, as text, holds none of the addresses used (ADR 0012, research R5).</summary>
    private async Task AssertNoAddressStoredAsync()
    {
        var rows = await factory.ReadAsync(async db =>
        {
            var tables = await db.Database
                .SqlQueryRaw<string>("SELECT table_name AS \"Value\" FROM information_schema.tables WHERE table_schema = 'public' AND table_type = 'BASE TABLE'")
                .ToListAsync();
            var all = new List<string>();
            foreach (var table in tables)
            {
#pragma warning disable EF1002 // The table names come from the catalogue, not from input.
                all.AddRange(await db.Database.SqlQueryRaw<string>($"SELECT row_to_json(t)::text AS \"Value\" FROM \"{table}\" t").ToListAsync());
#pragma warning restore EF1002
            }

            return all;
        });

        Assert.NotEmpty(rows);
        Assert.All(_addressesUsed, address => Assert.DoesNotContain(rows, row => row.Contains(address, StringComparison.Ordinal)));
    }
}
