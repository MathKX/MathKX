using MathKX.Profiles.Rules;

namespace MathKX.Profiles.Tests.Rules;

/// <summary>A recovery address as typed (specs/007 FR-018).</summary>
public sealed class EmailAddressTests
{
    [Theory]
    [InlineData("kari@example.no", "kari@example.no")]
    [InlineData("  Kari.Nordmann+mkx@Example.NO ", "Kari.Nordmann+mkx@Example.NO")]
    public void An_address_is_kept_as_typed_without_spaces_around_it(string typed, string kept) =>
        Assert.Equal(kept, EmailAddress.Parse(typed));

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("kari")]
    [InlineData("kari@")]
    [InlineData("@example.no")]
    [InlineData("kari@example")]
    [InlineData("kari@example.")]
    [InlineData("kari@.example.no")]
    [InlineData("kari nordmann@example.no")]
    [InlineData("Kari <kari@example.no>")]
    [InlineData("kari@example.no\nBcc: other@example.no")]
    public void What_is_not_a_plain_address_is_refused(string? typed) => Assert.Null(EmailAddress.Parse(typed));

    [Fact]
    public void An_address_longer_than_254_characters_is_refused() =>
        Assert.Null(EmailAddress.Parse(new string('a', 64) + "@" + new string('b', 187) + ".no"));

    [Fact]
    public void Addresses_compare_and_count_without_regard_to_case()
    {
        Assert.Equal(EmailAddress.Comparable("Kari@Example.no"), EmailAddress.Comparable("kari@example.NO"));
        Assert.Equal(EmailAddress.CountingKey("Kari@Example.no"), EmailAddress.CountingKey("kari@example.NO"));
        Assert.DoesNotContain("kari", EmailAddress.CountingKey("kari@example.no"), StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void A_pending_address_stands_for_7_days()
    {
        var since = new DateTimeOffset(2026, 12, 1, 8, 0, 0, TimeSpan.Zero);

        Assert.True(EmailAddress.PendingStands(since, since.AddDays(7).AddTicks(-1)));
        Assert.False(EmailAddress.PendingStands(since, since.AddDays(7)));
        Assert.False(EmailAddress.PendingStands(null, since));
    }
}
