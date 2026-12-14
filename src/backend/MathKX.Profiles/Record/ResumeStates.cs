using System.Text.Json;
using MathKX.Domain.Content;
using MathKX.Profiles.Storage;
using Microsoft.EntityFrameworkCore;

namespace MathKX.Profiles.Record;

/// <summary>
/// Saves the resume documents (specs/007 FR-024, research R11). A save names the number it was made on. It is kept only
/// while that is still the stored number, so a delayed save never replaces a newer draft.
/// </summary>
public sealed class ResumeStates(ProfilesDbContext db, ContentCatalog catalog)
{
    /// <summary>More than any question's steps.</summary>
    internal const int MaxStep = 100;

    private sealed record DeliverySize(string Id, int Events);

    public async Task<SaveOutcome> SavePracticeAsync(
        Guid profileId,
        long baseSeq,
        PracticeState? state,
        CancellationToken cancellationToken = default)
    {
        if (state is null || !IsWellFormed(state))
        {
            return new SaveOutcome.Refused(RecordRefusals.InvalidState);
        }

        db.ChangeTracker.Clear();
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        if (!await db.LockAsync(profileId, cancellationToken))
        {
            return new SaveOutcome.ProfileGone();
        }

        var row = await db.PracticeStates.FindAsync([profileId], cancellationToken);
        var stored = row?.Seq ?? 0;
        if (baseSeq != stored)
        {
            return new SaveOutcome.Stale(stored);
        }

        if (await SizesAsync(profileId, state, cancellationToken) is not { } sizes)
        {
            return new SaveOutcome.Refused(RecordRefusals.UnknownDelivery);
        }

        var before = row is null ? null : JsonSerializer.Deserialize<PracticeState>(row.State, JsonSerializerOptions.Web);
        var json = JsonSerializer.Serialize(Counted(state, before?.Session?.Last, sizes), JsonSerializerOptions.Web);
        if (row is null)
        {
            db.PracticeStates.Add(new PracticeStateRow { ProfileId = profileId, State = json, Seq = stored + 1 });
        }
        else
        {
            row.State = json;
            row.Seq = stored + 1;
        }

        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return new SaveOutcome.Saved(stored + 1);
    }

    /// <summary>Saves the screen state of the run's current question. Moving on clears it, so the app never does.</summary>
    public async Task<SaveOutcome> SaveCheckAsync(
        Guid profileId,
        string runId,
        long baseSeq,
        CheckResumeState? resume,
        CancellationToken cancellationToken = default)
    {
        if (resume is null
            || resume.Position < 1
            || !IsScreen(resume.Draft, resume.HelpStep, resume.ExplanationStep)
            || !IsOptionalId(resume.ShownSubmissionId))
        {
            return new SaveOutcome.Refused(RecordRefusals.InvalidState);
        }

        db.ChangeTracker.Clear();
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        if (!await db.LockAsync(profileId, cancellationToken))
        {
            return new SaveOutcome.ProfileGone();
        }

        var run = RecordRules.IsId(runId) ? await db.CheckRuns.FindAsync([profileId, runId], cancellationToken) : null;
        if (run is null)
        {
            return new SaveOutcome.Refused(RecordRefusals.UnknownRun);
        }

        if (run.IsOver)
        {
            return new SaveOutcome.Refused(RecordRefusals.RunOver);
        }

        // Before the number: a tab left on an earlier question must not take the stored number and save on that.
        if (resume.Position != run.Position)
        {
            return new SaveOutcome.Refused(RecordRefusals.NotCurrent);
        }

        if (baseSeq != run.ResumeSeq)
        {
            return new SaveOutcome.Stale(run.ResumeSeq);
        }

        run.Resume = JsonSerializer.Serialize(resume, JsonSerializerOptions.Web);
        run.ResumeSeq++;
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return new SaveOutcome.Saved(run.ResumeSeq);
    }

    private static bool IsOptionalId(string? id) => id is null || RecordRules.IsId(id);

    private static bool IsScreen(string? draft, int helpStep, int explanationStep) =>
        (draft is null || RecordRules.IsText(draft))
        && helpStep is >= -1 and <= MaxStep
        && explanationStep is >= -1 and <= MaxStep;

    private bool IsDefinition(string? id, int version) => id is not null && catalog.TryGetDefinition(id, version, out _);

    private bool IsWellFormed(PracticeState state) =>
        (state.SkillId is null || catalog.Skills.ContainsKey(state.SkillId))
        && (state.Ladder?.Current is not { } current || IsDefinition(current.Definition, current.Version))
        && (state.Ladder?.Pending is not { } pending
            || (IsDefinition(pending.Definition, pending.Version) && pending.Request is "easier" or "harder"))
        && IsOptionalId(state.CurrentDeliveryId)
        && IsOptionalId(state.ShownSubmissionId)
        && IsScreen(state.Draft, state.HelpStep, state.ExplanationStep)
        && (state.Resumable is not { } left
            || (RecordRules.IsId(left.DeliveryId) && IsScreen(left.Draft, left.HelpStep, left.ExplanationStep)))
        && (state.Session?.Current ?? []).All(RecordRules.IsId)
        && (state.Session?.Last?.Questions ?? []).All(IsFinishedQuestion);

    private static bool IsFinishedQuestion(FinishedQuestion? question) =>
        question is not null
        && RecordRules.IsId(question.Id)
        && question.Repeat is null or "requested" or "chance";

    /// <summary>
    /// The state with each finished question's events counted: as they were when this finish was first saved, or as they
    /// are now, when this is the first save of it.
    /// </summary>
    private static PracticeState Counted(PracticeState state, FinishedSession? before, Dictionary<string, int> sizes)
    {
        if (state.Session?.Last is not { } last)
        {
            return state;
        }

        var known = before is not null && before.FinishedAt == last.FinishedAt ? before.Questions ?? [] : [];
        var questions = (last.Questions ?? [])
            .Select(q => q! with { Events = known.FirstOrDefault(k => k!.Id == q.Id)?.Events ?? sizes[q.Id!] })
            .ToList();
        return state with { Session = state.Session with { Last = last with { Questions = questions } } };
    }

    /// <summary>How many events each delivery the state names has, or <c>null</c> when one is not this profile's, from practice.</summary>
    private async Task<Dictionary<string, int>?> SizesAsync(Guid profileId, PracticeState state, CancellationToken cancellationToken)
    {
        var named = (state.Session?.Last?.Questions ?? []).Select(q => q!.Id!)
            .Concat((state.Session?.Current ?? []).Select(id => id!))
            .Concat(new[] { state.CurrentDeliveryId, state.Resumable?.DeliveryId }.OfType<string>())
            .Distinct(StringComparer.Ordinal)
            .ToArray();
        if (named.Length == 0)
        {
            return [];
        }

        var sizes = await db.Database
            .SqlQuery<DeliverySize>($"SELECT id AS \"Id\", jsonb_array_length(events) AS \"Events\" FROM deliveries WHERE profile_id = {profileId} AND purpose = {RecordRules.Practice} AND id = ANY({named})")
            .ToDictionaryAsync(d => d.Id, d => d.Events, StringComparer.Ordinal, cancellationToken);
        return named.All(sizes.ContainsKey) ? sizes : null;
    }
}
