using System.Data;
using System.Text.Json;
using System.Text.Json.Nodes;
using MathKX.Domain.Content;
using MathKX.Domain.Instances;
using MathKX.Domain.Validators;
using MathKX.Profiles.Storage;
using Microsoft.EntityFrameworkCore;

namespace MathKX.Profiles.Record;

/// <summary>
/// Builds a profile's record in the guest record's shape (specs/007 data-model.md, "The record as the app sees it"), so
/// every reader in the app treats a profile's work as it treats a guest's (FR-025).
/// </summary>
public sealed class RecordReader(ProfilesDbContext db, ContentCatalog catalog)
{
    public async Task<JsonObject> ReadAsync(Guid profileId, CancellationToken cancellationToken = default)
    {
        // One snapshot, so a write that lands meanwhile is seen whole or not at all.
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.RepeatableRead, cancellationToken);
        var learnerId = await db.Users.Where(p => p.Id == profileId).Select(p => p.UserName).SingleOrDefaultAsync(cancellationToken);
        var deliveries = await db.Deliveries.AsNoTracking()
            .Where(d => d.ProfileId == profileId)
            .OrderBy(d => d.StartedAt).ThenBy(d => d.Ordinal)
            .ToListAsync(cancellationToken);
        var views = await db.LessonViews.AsNoTracking()
            .Where(v => v.ProfileId == profileId)
            .OrderBy(v => v.At).ThenBy(v => v.Ordinal)
            .ToListAsync(cancellationToken);
        var runs = await db.CheckRuns.AsNoTracking()
            .Where(r => r.ProfileId == profileId)
            .OrderBy(r => r.StartedAt).ThenBy(r => r.Ordinal)
            .ToListAsync(cancellationToken);
        var practice = await db.PracticeStates.AsNoTracking().SingleOrDefaultAsync(s => s.ProfileId == profileId, cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        var ofRuns = deliveries.Where(d => d.CheckRunId is not null).ToLookup(d => d.CheckRunId!, StringComparer.Ordinal);
        var ofPractice = deliveries.Where(d => d.CheckRunId is null).ToList();

        var record = PracticeOf(practice, ofPractice);
        record["learnerId"] = learnerId; // whose it is, as another tab can have changed the session
        record["deliveries"] = ArrayOf(ofPractice.Select(DeliveryOf));
        record["lessonViews"] = ArrayOf(views.Select(ViewOf));
        record["checkRuns"] = ArrayOf(runs.Select(run => RunOf(run, ofRuns[run.Id].OrderBy(d => d.Position).ToList())));
        return record;
    }

    /// <summary>"Download my work" (FR-033): the record and when it was taken, or <c>null</c> when the profile is gone.</summary>
    public async Task<JsonObject?> ExportAsync(Guid profileId, DateTimeOffset at, CancellationToken cancellationToken = default)
    {
        var record = await ReadAsync(profileId, cancellationToken);
        if (record["learnerId"] is null)
        {
            return null;
        }

        record["exportedAt"] = RecordRules.Wire(at);
        return record;
    }

    /// <summary>The practice screen and session. A profile without any has the app's own empty start.</summary>
    private JsonObject PracticeOf(PracticeStateRow? row, List<DeliveryRow> deliveries)
    {
        var state = row is null
            ? new PracticeState(null, null, null, null, false, -1, false, -1, null, null, null)
            : JsonSerializer.Deserialize<PracticeState>(row.State, JsonSerializerOptions.Web)!;
        var current = deliveries.Find(d => d.Id == state.CurrentDeliveryId);
        return new JsonObject
        {
            ["practiceStateSeq"] = row?.Seq ?? 0,
            ["skillId"] = state.SkillId,
            ["ladder"] = new JsonObject
            {
                ["entries"] = LadderOf(state.SkillId),
                ["current"] = Node(state.Ladder?.Current),
                ["pending"] = Node(state.Ladder?.Pending),
            },
            ["currentDeliveryId"] = state.CurrentDeliveryId,
            ["draft"] = state.Draft ?? string.Empty,
            ["helpOpen"] = state.HelpOpen,
            ["helpStep"] = state.HelpStep,
            ["explanationOpen"] = state.ExplanationOpen,
            ["explanationStep"] = state.ExplanationStep,
            ["shownResult"] = ShownResult(current, state.ShownSubmissionId),
            ["resumable"] = state.Resumable is { } left ? Node(left with { Draft = left.Draft ?? string.Empty }) : null,
            ["session"] = SessionOf(state.Session),
        };
    }

    /// <summary>The skill's ladder as the app keeps it, from the content.</summary>
    private JsonArray LadderOf(string? skillId) =>
        skillId is not null && catalog.Skills.TryGetValue(skillId, out var skill)
            ? ArrayOf((skill.Ladder ?? []).Select(entry => new JsonObject
            {
                ["definition"] = entry.Definition,
                ["version"] = entry.Version,
                ["description"] = new JsonObject { ["nb"] = entry.Description.Nb, ["en"] = entry.Description.En },
            }))
            : [];

    private static JsonObject SessionOf(PracticeSessionState? session)
    {
        JsonObject? last = null;
        if (session?.Last is { } finished)
        {
            last = new JsonObject
            {
                ["finishedAt"] = RecordRules.Wire(finished.FinishedAt),
                ["questions"] = ArrayOf((finished.Questions ?? []).Select(q => new JsonObject
                {
                    ["id"] = q!.Id,
                    ["repeat"] = q.Repeat,
                    ["events"] = q.Events,
                })),
            };
        }

        return new JsonObject { ["current"] = ArrayOf((session?.Current ?? []).Select(id => JsonValue.Create(id))), ["last"] = last };
    }

    private static JsonObject DeliveryOf(DeliveryRow row)
    {
        var instance = new JsonObject { ["definitionId"] = row.DefinitionId, ["version"] = row.DefinitionVersion };
        AddOptional(instance, "seed", row.Seed);
        AddOptional(instance, "generatorVersion", row.GeneratorVersion);
        instance["validatorName"] = row.ValidatorName;
        instance["validatorVersion"] = row.ValidatorVersion;
        instance["a"] = row.A;
        instance["b"] = row.B;
        AddOptional(instance, "c", row.C);
        AddOptional(instance, "d", row.D);
        AddOptional(instance, "form", row.Form == QuestionForms.Addition ? null : row.Form);

        var delivery = new JsonObject
        {
            ["id"] = row.Id,
            ["instance"] = instance,
            ["purpose"] = row.Purpose,
            ["provenance"] = row.Provenance,
            ["startedAt"] = RecordRules.Wire(row.StartedAt),
            ["events"] = DeliveryEvents.ForApp(row.Events),
        };
        AddOptional(delivery, "originLessonId", row.OriginLessonId);
        AddOptional(delivery, "repeatOf", row.RepeatOf);
        AddOptional(delivery, "repeatReason", row.RepeatReason);
        return delivery;
    }

    private static JsonObject ViewOf(LessonViewRow row) =>
        new() { ["lessonId"] = row.LessonId, ["language"] = row.Language, ["at"] = RecordRules.Wire(row.At) };

    private static JsonObject RunOf(CheckRunRow row, List<DeliveryRow> deliveries)
    {
        var run = new JsonObject
        {
            ["id"] = row.Id,
            ["checkId"] = row.CheckId,
            ["checkVersion"] = row.CheckVersion,
            ["skillId"] = row.SkillId,
            ["questions"] = JsonNode.Parse(row.Questions),
            ["deliveries"] = ArrayOf(deliveries.Select(DeliveryOf)),
            ["position"] = row.Position,
            ["switchAt"] = row.SwitchAt,
            ["startedAt"] = RecordRules.Wire(row.StartedAt),
        };
        AddOptional(run, "finishedAt", row.FinishedAt is { } finished ? RecordRules.Wire(finished) : null);
        AddOptional(run, "endedAt", row.EndedAt is { } ended ? RecordRules.Wire(ended) : null);
        run["resume"] = ResumeOf(row, deliveries);
        run["resumeSeq"] = row.ResumeSeq;
        return run;
    }

    private static JsonObject? ResumeOf(CheckRunRow row, List<DeliveryRow> deliveries)
    {
        if (row.Resume is null)
        {
            return null;
        }

        var resume = JsonSerializer.Deserialize<CheckResumeState>(row.Resume, JsonSerializerOptions.Web)!;

        // An answer in the independent part shows no result before the summary (spec 006), so none is returned either.
        return new JsonObject
        {
            ["draft"] = resume.Draft ?? string.Empty,
            ["helpOpen"] = resume.HelpOpen,
            ["helpStep"] = resume.HelpStep,
            ["explanationOpen"] = resume.ExplanationOpen,
            ["explanationStep"] = resume.ExplanationStep,
            ["shownResult"] = row.IsSupported ? ShownResult(deliveries.Find(d => d.Position == row.Position), resume.ShownSubmissionId) : null,
        };
    }

    private static JsonObject? ShownResult(DeliveryRow? delivery, string? submissionId) =>
        delivery is null || submissionId is null ? null : DeliveryEvents.ResponseTo(delivery.Events, submissionId);

    private static JsonArray ArrayOf(IEnumerable<JsonNode?> items) => new(items.ToArray());

    private static JsonNode? Node<T>(T? value) => value is null ? null : JsonSerializer.SerializeToNode(value, JsonSerializerOptions.Web);

    /// <summary>A field the app's types mark optional is left out, not null.</summary>
    private static void AddOptional<T>(JsonObject target, string name, T? value)
    {
        if (value is not null)
        {
            target[name] = JsonValue.Create(value);
        }
    }
}
