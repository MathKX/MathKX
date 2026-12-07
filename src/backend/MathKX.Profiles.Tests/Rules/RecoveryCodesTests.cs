using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using MathKX.Profiles.Rules;

namespace MathKX.Profiles.Tests.Rules;

/// <summary>
/// Recovery codes (specs/007 FR-013, research R3): ten distinct codes per set from the learner-ID alphabet, one salt
/// per set, PBKDF2-HMAC-SHA512 at 220,000 iterations, and a match only among the set's unused codes.
/// </summary>
public sealed partial class RecoveryCodesTests
{
    private static readonly RecoveryCodeSet Set = RecoveryCodes.NewSet();

    [Fact]
    public void A_set_has_ten_distinct_codes_shaped_XXXXX_XXXXX_from_the_learner_id_alphabet()
    {
        Assert.Equal(10, Set.Codes.Count);
        Assert.Equal(10, Set.Codes.Distinct().Count());
        Assert.All(Set.Codes, code => Assert.Matches(CodeShape(), code));
        Assert.Equal(10, Set.Digests.Count);
        Assert.Equal(16, Set.Salt.Length);
    }

    [Fact]
    public void Each_digest_is_PBKDF2_SHA512_at_220000_iterations_with_the_sets_salt()
    {
        Assert.Equal(220_000, RecoveryCodes.Iterations);
        for (var slot = 0; slot < Set.Codes.Count; slot++)
        {
            var normalized = Set.Codes[slot].Replace("-", string.Empty, StringComparison.Ordinal);
            var expected = Rfc2898DeriveBytes.Pbkdf2(Encoding.UTF8.GetBytes(normalized), Set.Salt, 220_000, HashAlgorithmName.SHA512, 64);
            Assert.Equal(expected, Set.Digests[slot]);
        }
    }

    [Theory]
    [InlineData("abcde-fghjk", "ABCDEFGHJK")]
    [InlineData("ABCDE FGHJK", "ABCDEFGHJK")]
    [InlineData(" abcdefghjk ", "ABCDEFGHJK")]
    [InlineData("AB-CDE-FG HJK", "ABCDEFGHJK")]
    public void Input_is_normalized_for_case_spaces_and_hyphens(string typed, string normalized) =>
        Assert.Equal(normalized, RecoveryCodes.Normalize(typed));

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("ABCDE-FGHJ")]
    [InlineData("ABCDE-FGHJKM")]
    [InlineData("ABCDE-FGH0K")]
    [InlineData("ABCDE-FGHIK")]
    public void Text_that_cannot_be_a_code_is_refused_without_a_hash(string? typed) => Assert.Null(RecoveryCodes.Normalize(typed));

    [Fact]
    public void A_code_matches_its_slot_in_any_typed_form()
    {
        var unused = Unused(Set);

        Assert.Equal(3, RecoveryCodes.Match(Set.Codes[3], Set.Salt, unused));
        Assert.Equal(7, RecoveryCodes.Match(Set.Codes[7].ToLowerInvariant().Replace("-", " ", StringComparison.Ordinal), Set.Salt, unused));
    }

    [Fact]
    public void A_used_slot_never_matches()
    {
        var unusedButFour = Unused(Set).Where(entry => entry.Slot != 4).ToList();

        Assert.Null(RecoveryCodes.Match(Set.Codes[4], Set.Salt, unusedButFour));
        Assert.Equal(5, RecoveryCodes.Match(Set.Codes[5], Set.Salt, unusedButFour));
    }

    [Fact]
    public void A_code_from_another_set_never_matches()
    {
        var other = RecoveryCodes.NewSet();

        Assert.All(other.Codes, code => Assert.Null(RecoveryCodes.Match(code, Set.Salt, Unused(Set))));
    }

    private static List<(int Slot, byte[] Digest)> Unused(RecoveryCodeSet set) =>
        set.Digests.Select((digest, slot) => (slot, digest)).ToList();

    [GeneratedRegex("^[23456789ABCDEFGHJKMNPQRSTUVWXYZ]{5}-[23456789ABCDEFGHJKMNPQRSTUVWXYZ]{5}$")]
    private static partial Regex CodeShape();
}
