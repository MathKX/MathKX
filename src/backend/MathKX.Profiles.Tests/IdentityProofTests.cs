using System.Buffers.Binary;
using MathKX.Profiles.Rules;
using MathKX.Profiles.Storage;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace MathKX.Profiles.Tests;

/// <summary>
/// ADR 0012's condition (specs/007 research R1): sign-in with the learner ID and no email works on ASP.NET Core
/// Identity, against real PostgreSQL. If this fails, work stops and a new ADR replaces the framework.
/// </summary>
[Trait("Category", "IdentityProof")]
public sealed class IdentityProofTests(ProfilesDatabase database) : IClassFixture<ProfilesDatabase>
{
    // Lower case only, no digit, capital, or symbol: FR-002 allows it, and it is not on the common-password list.
    private const string Password = "plumtreeriver";

    [Fact]
    public async Task A_profile_with_a_learner_id_and_no_email_is_created_and_found_by_the_id_in_another_form()
    {
        Assert.True(LearnerId.TryParse("MKX-7K3P9QXD", out var learnerId));
        var created = await CreateAsync(learnerId);

        await using var scope = database.Services.CreateAsyncScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<Profile>>();
        var found = await users.FindByNameAsync("mkx 7k3p 9qxd");

        Assert.NotNull(found);
        Assert.Equal(created.Id, found.Id);
        Assert.Equal("MKX-7K3P9QXD", found.UserName);
        Assert.Equal("MKX7K3P9QXD", found.NormalizedUserName);
        Assert.Equal(found, await users.FindByNameAsync("MKX-7K3P-9QXD"));
    }

    [Fact]
    public async Task Its_password_is_checked_and_hashed_with_PBKDF2_SHA512_at_220000_iterations()
    {
        var profile = await CreateAsync(LearnerId.New());

        await using var scope = database.Services.CreateAsyncScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<Profile>>();
        var stored = await users.FindByIdAsync(profile.Id.ToString());

        Assert.NotNull(stored);
        Assert.True(await users.CheckPasswordAsync(stored, Password));
        Assert.False(await users.CheckPasswordAsync(stored, "plumtreerivers"));

        // Identity's V3 format: a 0x01 marker, then the PRF (2 is HMAC-SHA512) and the iteration count, big-endian.
        var hash = Convert.FromBase64String(stored.PasswordHash!);
        Assert.Equal(0x01, hash[0]);
        Assert.Equal(2u, BinaryPrimitives.ReadUInt32BigEndian(hash.AsSpan(1, 4)));
        // The literal, not ProfilesSetup.PasswordIterations: lowering the constant must fail this proof (specs/007 R2).
        Assert.Equal(220_000u, BinaryPrimitives.ReadUInt32BigEndian(hash.AsSpan(5, 4)));
    }

    [Fact]
    public async Task Its_security_stamp_is_updated()
    {
        var profile = await CreateAsync(LearnerId.New());
        var before = profile.SecurityStamp;

        await using (var scope = database.Services.CreateAsyncScope())
        {
            var users = scope.ServiceProvider.GetRequiredService<UserManager<Profile>>();
            var stored = await users.FindByIdAsync(profile.Id.ToString());
            Assert.True((await users.UpdateSecurityStampAsync(stored!)).Succeeded);
        }

        await using var reread = database.Services.CreateAsyncScope();
        var row = await reread.ServiceProvider.GetRequiredService<ProfilesDbContext>().Users.AsNoTracking().SingleAsync(p => p.Id == profile.Id);
        Assert.False(string.IsNullOrEmpty(row.SecurityStamp));
        Assert.NotEqual(before, row.SecurityStamp);
    }

    [Fact]
    public async Task No_email_column_is_written()
    {
        var profile = await CreateAsync(LearnerId.New());

        await using var scope = database.Services.CreateAsyncScope();
        var row = await scope.ServiceProvider.GetRequiredService<ProfilesDbContext>().Users.AsNoTracking().SingleAsync(p => p.Id == profile.Id);

        Assert.Null(row.Email);
        Assert.Null(row.NormalizedEmail);
        Assert.False(row.EmailConfirmed);
        Assert.Null(row.VerifiedEmail);
        Assert.Null(row.PendingEmail);
        Assert.Null(row.PhoneNumber);
        Assert.False(row.LockoutEnabled);
    }

    [Fact]
    public async Task A_password_shorter_than_eight_is_refused_and_nothing_is_stored()
    {
        var learnerId = LearnerId.New();

        await using var scope = database.Services.CreateAsyncScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<Profile>>();
        var result = await users.CreateAsync(NewProfile(learnerId), "plumtre");

        // The password policy replaces Identity's validator, with the contract's code (FR-002).
        Assert.Equal([PasswordPolicy.TooShort], result.Errors.Select(error => error.Code));
        Assert.Null(await users.FindByNameAsync(learnerId.Display));
    }

    [Fact]
    public async Task A_second_profile_with_the_same_id_is_refused()
    {
        var learnerId = LearnerId.New();
        await CreateAsync(learnerId);

        await using var scope = database.Services.CreateAsyncScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<Profile>>();
        var result = await users.CreateAsync(NewProfile(learnerId), Password);

        Assert.Contains(result.Errors, error => error.Code == nameof(IdentityErrorDescriber.DuplicateUserName));
    }

    private Profile NewProfile(LearnerId learnerId)
    {
        var now = database.Time.GetUtcNow();
        return new Profile { UserName = learnerId.Display, CreatedAt = now, LastSignInAt = now };
    }

    private async Task<Profile> CreateAsync(LearnerId learnerId)
    {
        await using var scope = database.Services.CreateAsyncScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<Profile>>();
        var profile = NewProfile(learnerId);

        var result = await users.CreateAsync(profile, Password);

        Assert.True(result.Succeeded, string.Join("; ", result.Errors.Select(error => error.Code)));
        return profile;
    }
}
