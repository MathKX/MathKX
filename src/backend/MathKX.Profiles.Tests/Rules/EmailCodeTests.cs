using MathKX.Profiles.Rules;

namespace MathKX.Profiles.Tests.Rules;

/// <summary>Email codes (specs/007 research R3, FR-014): six digits, 15 minutes, three wrong tries.</summary>
public sealed class EmailCodeTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 1, 8, 0, 0, TimeSpan.Zero);

    [Fact]
    public void A_code_is_six_digits_and_expires_after_15_minutes()
    {
        var code = EmailCode.New(Now);

        Assert.Matches("^[0-9]{6}$", code.Code);
        Assert.Equal(Now.AddMinutes(15), code.ExpiresAt);
        Assert.Equal(EmailCode.Digest(code.Code, code.Salt), code.Digest);
    }

    [Fact]
    public void Codes_come_from_a_random_source_with_a_salt_each()
    {
        var codes = Enumerable.Range(0, 400).Select(_ => EmailCode.New(Now)).ToList();

        // Every digit turns up in every place; a counter or a clock would not do that in 400 codes.
        for (var place = 0; place < EmailCode.Length; place++)
        {
            Assert.Equal(10, codes.Select(c => c.Code[place]).Distinct().Count());
        }

        Assert.Equal(codes.Count, codes.Select(c => Convert.ToHexString(c.Salt)).Distinct().Count());
    }

    [Fact]
    public void The_right_code_matches_until_its_15_minutes_are_over()
    {
        var code = EmailCode.New(Now);
        var stored = Stored(code);

        Assert.Equal(EmailCodeCheck.Match, EmailCode.Check(stored, code.Code, Now));
        Assert.Equal(EmailCodeCheck.Match, EmailCode.Check(stored, code.Code, Now.AddMinutes(15).AddTicks(-1)));
        Assert.Equal(EmailCodeCheck.Spent, EmailCode.Check(stored, code.Code, Now.AddMinutes(15)));
    }

    [Fact]
    public void A_code_may_be_typed_with_spaces_or_a_hyphen()
    {
        var code = EmailCode.New(Now);

        Assert.Equal(EmailCodeCheck.Match, EmailCode.Check(Stored(code), $" {code.Code[..3]} {code.Code[3..]} ", Now));
        Assert.Equal(EmailCodeCheck.Match, EmailCode.Check(Stored(code), $"{code.Code[..3]}-{code.Code[3..]}", Now));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("12345")]
    [InlineData("1234567")]
    [InlineData("12345a")]
    public void What_cannot_be_a_code_is_a_wrong_try(string? typed)
    {
        Assert.Null(EmailCode.Normalize(typed));
        Assert.Equal(EmailCodeCheck.Wrong, EmailCode.Check(Stored(EmailCode.New(Now)), typed, Now));
    }

    [Fact]
    public void The_third_wrong_try_spends_the_code()
    {
        var code = EmailCode.New(Now);
        var wrong = code.Code == "000000" ? "111111" : "000000";

        Assert.Equal(EmailCodeCheck.Wrong, EmailCode.Check(Stored(code, wrongTries: 0), wrong, Now));
        Assert.Equal(EmailCodeCheck.Wrong, EmailCode.Check(Stored(code, wrongTries: 1), wrong, Now));
        Assert.Equal(EmailCodeCheck.Spent, EmailCode.Check(Stored(code, wrongTries: 2), wrong, Now));
    }

    [Fact]
    public void After_three_wrong_tries_even_the_right_code_is_spent()
    {
        var code = EmailCode.New(Now);

        Assert.Equal(EmailCodeCheck.Match, EmailCode.Check(Stored(code, wrongTries: 2), code.Code, Now));
        Assert.Equal(EmailCodeCheck.Spent, EmailCode.Check(Stored(code, wrongTries: 3), code.Code, Now));
    }

    [Fact]
    public void A_code_matches_only_its_own_digest()
    {
        var first = EmailCode.New(Now);
        var second = EmailCode.New(Now);
        if (first.Code == second.Code)
        {
            return; // one in a million
        }

        Assert.NotEqual(EmailCodeCheck.Match, EmailCode.Check(Stored(first), second.Code, Now));
    }

    private static StoredEmailCode Stored(NewEmailCode code, int wrongTries = 0) => new(code.Salt, code.Digest, code.ExpiresAt, wrongTries);
}
