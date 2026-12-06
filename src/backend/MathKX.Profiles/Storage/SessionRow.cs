namespace MathKX.Profiles.Storage;

/// <summary>
/// A signed-in device (specs/007 data-model.md, <c>sessions</c>; research R4). Only the SHA-256 of the cookie's
/// token is stored. No user agent, address, or device name (FR-012).
/// </summary>
public sealed class SessionRow
{
    public Guid Id { get; set; }

    public Guid ProfileId { get; set; }

    /// <summary>SHA-256 of the session token; unique.</summary>
    public required byte[] TokenHash { get; set; }

    /// <summary>"Keep me signed in on this device".</summary>
    public bool Kept { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset LastUsedAt { get; set; }
}
