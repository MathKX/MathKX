namespace MathKX.Profiles.Storage;

/// <summary>
/// An email code of a profile (specs/007 data-model.md, <c>email_codes</c>; research R3). One per profile and purpose
/// (<see cref="Rules.EmailCode.Verify"/> or <see cref="Rules.EmailCode.Reset"/>). It holds no address (FR-036): a
/// <c>verify</c> code is deleted in the transaction that changes or cancels the pending address, and a <c>reset</c>
/// code in the one that removes or replaces the verified address, so a code only works while its address is the
/// profile's.
/// </summary>
public sealed class EmailCodeRow
{
    public Guid ProfileId { get; set; }

    public required string Purpose { get; set; }

    public required byte[] Salt { get; set; }

    public required byte[] Digest { get; set; }

    public DateTimeOffset ExpiresAt { get; set; }

    public short WrongTries { get; set; }
}
