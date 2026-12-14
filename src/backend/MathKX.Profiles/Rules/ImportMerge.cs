namespace MathKX.Profiles.Rules;

/// <summary>A check run that is neither finished nor ended. <paramref name="IsGuests"/>: it comes with the import.</summary>
public sealed record UnfinishedRun(string Id, string SkillId, DateTimeOffset StartedAt, bool IsGuests);

/// <summary>Practice's question in progress: on screen or left to come back to, and neither solved nor skipped.</summary>
public sealed record OpenQuestion(string DeliveryId, DateTimeOffset DeliveredAt);

/// <summary>Whether the guest's question is the one to continue, and which question that closes, if any.</summary>
public sealed record QuestionMerge(bool ContinuesGuests, string? Closed);

/// <summary>
/// What becomes of work in progress when guest work is added to a profile that has some too (specs/007 FR-030, research
/// R12). Pure: it decides, and <c>GuestImporter</c> stores. Work that does not overlap is not its concern: it is all kept.
/// </summary>
public static class ImportMerge
{
    /// <summary>
    /// The runs to end, and when. Of a skill's unfinished runs, only the one started last stays open. Each other one ends
    /// when the next was started, as if they had been started in one place (spec 006 FR-003). Started at the same moment,
    /// the profile's own stays.
    /// </summary>
    public static IReadOnlyDictionary<string, DateTimeOffset> RunsToEnd(IEnumerable<UnfinishedRun> runs)
    {
        ArgumentNullException.ThrowIfNull(runs);
        var ended = new Dictionary<string, DateTimeOffset>(StringComparer.Ordinal);
        foreach (var ofSkill in runs.GroupBy(r => r.SkillId, StringComparer.Ordinal))
        {
            var inOrder = ofSkill.OrderBy(r => r.StartedAt).ThenByDescending(r => r.IsGuests).ToList();
            foreach (var (run, next) in inOrder.Zip(inOrder.Skip(1)))
            {
                ended[run.Id] = next.StartedAt;
            }
        }

        return ended;
    }

    /// <summary>The question delivered later stays open, and the other is closed. Delivered at the same moment, the profile's own stays.</summary>
    public static QuestionMerge Question(OpenQuestion? profiles, OpenQuestion? guests) => (profiles, guests) switch
    {
        (_, null) => new QuestionMerge(false, null),
        (null, _) => new QuestionMerge(true, null),
        _ when guests.DeliveredAt > profiles.DeliveredAt => new QuestionMerge(true, profiles.DeliveryId),
        _ => new QuestionMerge(false, guests.DeliveryId),
    };
}
