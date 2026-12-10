namespace MathKX.Profiles.Storage;

/// <summary>
/// One recovery code of a profile (specs/007 data-model.md, <c>recovery_codes</c>; research R3). A new set replaces
/// all ten rows in one transaction. A used code keeps its row with <see cref="UsedAt"/> set and never matches again.
/// </summary>
public sealed class RecoveryCodeRow
{
    public Guid ProfileId { get; set; }

    /// <summary>0 to 9.</summary>
    public short Slot { get; set; }

    /// <summary>Shared by the set.</summary>
    public required byte[] Salt { get; set; }

    public required byte[] Digest { get; set; }

    public DateTimeOffset? UsedAt { get; set; }
}
