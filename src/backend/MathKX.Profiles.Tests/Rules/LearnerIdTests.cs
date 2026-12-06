using MathKX.Profiles.Rules;

namespace MathKX.Profiles.Tests.Rules;

/// <summary>The learner ID (specs/007 research R13, FR-001).</summary>
public sealed class LearnerIdTests
{
    private const string Alphabet = "23456789ABCDEFGHJKMNPQRSTUVWXYZ";

    [Fact]
    public void A_new_id_is_MKX_and_eight_symbols_from_the_alphabet()
    {
        var id = LearnerId.New();

        Assert.StartsWith("MKX-", id.Display, StringComparison.Ordinal);
        Assert.Equal(12, id.Display.Length);
        Assert.All(id.Display[4..], symbol => Assert.Contains(symbol, Alphabet));
    }

    [Fact]
    public void Ten_thousand_draws_use_every_symbol()
    {
        var seen = new HashSet<char>();
        for (var i = 0; i < 10_000; i++)
        {
            seen.UnionWith(LearnerId.New().Normalized[3..]);
        }

        Assert.Equal(Alphabet.ToHashSet(), seen);
    }

    [Theory]
    [InlineData("mkx-7k3p9qxd")]
    [InlineData("MKX 7K3P 9QXD")]
    [InlineData("MKX7K3P9QXD")]
    [InlineData("MKX-7K3P-9QXD")]
    [InlineData("  MKX-7K3P9QXD ")]
    public void Every_accepted_form_normalizes_to_one(string typed)
    {
        Assert.True(LearnerId.TryParse(typed, out var id));
        Assert.Equal("MKX7K3P9QXD", id.Normalized);
        Assert.Equal("MKX-7K3P9QXD", id.Display);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("MKX-7K3P9QX")]
    [InlineData("MKX-7K3P9QXDA")]
    [InlineData("MKX-7K3P9QX0")]
    [InlineData("MKX-7K3P9QXO")]
    [InlineData("MKX-7K3P9QX1")]
    [InlineData("MKX-7K3P9QXI")]
    [InlineData("MKX-7K3P9QXL")]
    [InlineData("ABC-7K3P9QXD")]
    [InlineData("7K3P9QXD")]
    [InlineData("MKX_7K3P9QXD")]
    public void Anything_else_is_refused(string? typed)
    {
        Assert.False(LearnerId.TryParse(typed, out _));
    }

    [Fact]
    public void Two_forms_of_one_id_are_equal()
    {
        Assert.True(LearnerId.TryParse("mkx 7k3p 9qxd", out var typed));
        Assert.True(LearnerId.TryParse("MKX-7K3P9QXD", out var shown));
        Assert.Equal(shown, typed);
    }
}
