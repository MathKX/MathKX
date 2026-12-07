using MathKX.Profiles.Rules;
using MathKX.Profiles.Storage;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;

namespace MathKX.Profiles.Tests.Rules;

/// <summary>
/// The password rule (specs/007 FR-002): at least 8 characters, no composition rules, and not on the list of common
/// passwords in any case. Identity applies the same rule with the same codes (research R1).
/// </summary>
public sealed class PasswordPolicyTests(ProfilesDatabase database) : IClassFixture<ProfilesDatabase>
{
    [Theory]
    [InlineData("")]
    [InlineData("seven77")]
    [InlineData("ålesund")]
    public void Fewer_than_8_characters_is_too_short(string password) =>
        Assert.Equal(PasswordPolicy.TooShort, PasswordPolicy.Check(password));

    [Fact]
    public void No_password_is_too_short() => Assert.Equal(PasswordPolicy.TooShort, PasswordPolicy.Check(null));

    [Theory]
    [InlineData("abcdefgh")]
    [InlineData("ABCDEFGH")]
    [InlineData("password1")]
    [InlineData("PASSWORD1")]
    [InlineData("PassWord1")]
    public void A_listed_password_in_any_case_is_too_common(string password) =>
        Assert.Equal(PasswordPolicy.TooCommon, PasswordPolicy.Check(password));

    [Theory]
    [InlineData("plumtreeriver")]
    [InlineData("a quiet fox at dawn!")]
    [InlineData("ålesundø")]
    public void A_long_enough_password_that_is_not_listed_passes(string password)
    {
        Assert.True(password.Length >= 8);
        Assert.False(PasswordPolicy.IsCommon(password));
        Assert.Null(PasswordPolicy.Check(password));
    }

    [Fact]
    public void The_list_keeps_only_passwords_of_8_or_more_characters() =>
        Assert.False(PasswordPolicy.IsCommon("123456"));

    [Theory]
    [InlineData("abcdefgh", PasswordPolicy.TooCommon)]
    [InlineData("short", PasswordPolicy.TooShort)]
    public async Task Identity_refuses_a_broken_password_with_the_same_code(string password, string code)
    {
        await using var scope = database.Services.CreateAsyncScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<Profile>>();
        var profile = new Profile { UserName = LearnerId.New().Display };

        var result = await users.CreateAsync(profile, password);

        Assert.False(result.Succeeded);
        Assert.Equal([code], result.Errors.Select(e => e.Code));
        Assert.Null(await users.FindByNameAsync(profile.UserName));
    }
}
