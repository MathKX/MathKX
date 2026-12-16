using System.Diagnostics.Metrics;

namespace MathKX.Profiles.Sessions;

/// <summary>
/// Counts sign-ins that matched no profile (specs/007 FR-035, research R14). The count has no tag: not the ID, and not the
/// address it came from. A singleton.
/// </summary>
public sealed class SignInMetrics
{
    public const string MeterName = "MathKX.Profiles";
    public const string FailedName = "mathkx.profiles.sign_in.failed";

    private readonly Counter<long> _failed;

    public SignInMetrics(IMeterFactory meters)
    {
        _failed = meters.Create(MeterName).CreateCounter<long>(FailedName);
    }

    public void Failed() => _failed.Add(1);
}
