using System.Text.Json;
using System.Text.Json.Nodes;
using MathKX.Domain.Content;
using MathKX.Domain.Explanations;
using MathKX.Domain.Instances;
using MathKX.Domain.Results;
using MathKX.Domain.Validators;
using MathKX.Profiles.Storage;
using Microsoft.EntityFrameworkCore;

namespace MathKX.Profiles.Record;

/// <summary>
/// Applies changes to a profile's record (specs/007 FR-021 to FR-023, research R10 to R12). Every change and its write ID
/// commit together, so a retried write is applied once. The questions, the results, and which steps reveal an answer are
/// the service's own, from <c>MathKX.Domain</c>; what the app says about them is not stored.
/// </summary>
public sealed class RecordWriter(
    ProfilesDbContext db,
    ContentCatalog catalog,
    InstanceResolver resolver,
    ValidatorRegistry validators,
    TimeProvider time)
{
    private static readonly HashSet<string> SupportKinds = new(StringComparer.Ordinal)
    {
        "visual-help-opened", "counting", "counting-complete", "explanation-open", "lesson-opened", "lesson-reveal", "answer-reveal",
    };

    private static readonly HashSet<string> ChallengeRequests = new(StringComparer.Ordinal) { "easier", "harder", "another", "same" };

    private static readonly HashSet<string> ChallengeOutcomes = new(StringComparer.Ordinal) { "requested", "applied", "cleared", "unavailable" };

    /// <summary>Applies the writes in order, in one transaction. One that is refused means none is applied.</summary>
    public async Task<WriteOutcome> ApplyAsync(Guid profileId, IReadOnlyList<RecordWrite> writes, CancellationToken cancellationToken = default)
    {
        db.ChangeTracker.Clear();
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        if (!await db.LockAsync(profileId, cancellationToken))
        {
            return new WriteOutcome.ProfileGone();
        }

        foreach (var write in writes)
        {
            if (!RecordRules.IsId(write.WriteId))
            {
                return new WriteOutcome.Refused(RecordRefusals.Invalid, write.WriteId);
            }

            if (await IsAppliedAsync(profileId, write.WriteId, cancellationToken))
            {
                continue; // applied earlier: a success again, and nothing changes (FR-022)
            }

            var refusal = write switch
            {
                DeliveryWrite delivery => await AddDeliveryAsync(profileId, delivery, cancellationToken),
                EventWrite happened => await AddEventAsync(profileId, happened, cancellationToken),
                LessonViewWrite view => AddLessonView(profileId, view),
                CheckRunWrite run => await AddRunAsync(profileId, run, cancellationToken),
                CheckRunChangeWrite change => await ChangeRunAsync(profileId, change, cancellationToken),
                _ => throw new ArgumentException($"'{write.Kind}' is not a kind of write.", nameof(writes)),
            };
            if (refusal is not null)
            {
                return new WriteOutcome.Refused(refusal, write.WriteId);
            }

            AddApplied(profileId, write.WriteId, write.Kind);
            await db.SaveChangesAsync(cancellationToken);
        }

        await transaction.CommitAsync(cancellationToken);
        return new WriteOutcome.Applied(writes.Select(w => w.WriteId).ToList());
    }

    /// <summary>
    /// Validates an answer to a delivered question and records it, in one transaction (FR-023). Its write ID is the
    /// submission ID, and a retry returns the stored result. An answer in a check's independent part is the question's only
    /// one (spec 006 FR-005), so the run moves on with it.
    /// </summary>
    public async Task<SubmissionOutcome> SubmitAsync(
        Guid profileId,
        string? deliveryId,
        string? submissionId,
        string? originalText,
        CancellationToken cancellationToken = default)
    {
        if (!RecordRules.IsId(deliveryId) || !RecordRules.IsId(submissionId) || !RecordRules.IsText(originalText))
        {
            return new SubmissionOutcome.Refused(RecordRefusals.Invalid);
        }

        db.ChangeTracker.Clear();
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        if (!await db.LockAsync(profileId, cancellationToken))
        {
            return new SubmissionOutcome.ProfileGone();
        }

        var delivery = await db.Deliveries.FindAsync([profileId, deliveryId], cancellationToken);
        if (delivery is null)
        {
            return new SubmissionOutcome.Refused(RecordRefusals.UnknownDelivery);
        }

        if (await IsAppliedAsync(profileId, submissionId!, cancellationToken))
        {
            return DeliveryEvents.ResponseTo(delivery.Events, submissionId!) is { } stored
                ? new SubmissionOutcome.Recorded(stored)
                : new SubmissionOutcome.Refused(RecordRefusals.IdUsed);
        }

        var run = await RunOfAsync(delivery, cancellationToken);
        if (ClosedBy(run, delivery) is { } closed)
        {
            return new SubmissionOutcome.Refused(closed);
        }

        if (resolver.Resolve(delivery) is not { } instance)
        {
            return new SubmissionOutcome.Refused(RecordRefusals.Unresolvable);
        }

        var artifact = ResponseArtifact.ReadInteger(originalText!);
        var result = validators.Get(instance.Validator).Validate(instance, artifact);
        var response = ResponseOf(result, submissionId!);
        delivery.Events = DeliveryEvents.Append(delivery.Events, AnswerEvent(result, artifact, submissionId!, response));
        if (run is { IsSupported: false } && result.Status != ValidationStatus.InvalidResponse)
        {
            MoveOn(run);
        }

        AddApplied(profileId, submissionId!, "submission");
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return new SubmissionOutcome.Recorded(response);
    }

    /// <summary>The same JSON as <c>POST /api/validations</c> answers.</summary>
    private static JsonObject ResponseOf(ValidationResult result, string submissionId) => new()
    {
        ["status"] = result.Status.ToWire(),
        ["code"] = result.Code,
        ["values"] = JsonSerializer.SerializeToNode(result.Values, JsonSerializerOptions.Web),
        ["validator"] = new JsonObject { ["name"] = result.Validator.Name, ["version"] = result.Validator.Version },
        ["submissionId"] = submissionId,
    };

    private static JsonObject AnswerEvent(ValidationResult result, ResponseArtifact artifact, string submissionId, JsonObject response)
    {
        var guidance = result.Status == ValidationStatus.InvalidResponse;
        var answer = new JsonObject
        {
            ["type"] = guidance ? "input-guidance" : "submission",
            ["submissionId"] = submissionId,
            ["originalText"] = artifact.OriginalText,
        };
        if (!guidance)
        {
            answer["value"] = artifact.Value;
            answer["status"] = result.Status.ToWire();
        }

        answer["code"] = result.Code;
        answer[DeliveryEvents.WriteId] = submissionId;
        answer[DeliveryEvents.Response] = response.DeepClone();
        return answer;
    }

    private Task<bool> IsAppliedAsync(Guid profileId, string writeId, CancellationToken cancellationToken) =>
        db.AppliedWrites.AnyAsync(w => w.ProfileId == profileId && w.WriteId == writeId, cancellationToken);

    private void AddApplied(Guid profileId, string writeId, string kind) =>
        db.AppliedWrites.Add(new AppliedWriteRow { ProfileId = profileId, WriteId = writeId, Kind = kind, AppliedAt = time.GetUtcNow() });

    private async Task<string?> AddDeliveryAsync(Guid profileId, DeliveryWrite write, CancellationToken cancellationToken)
    {
        var repeats = write.RepeatOf is not null || write.RepeatReason is not null;
        if (!RecordRules.IsId(write.Id)
            || (repeats && (!RecordRules.IsId(write.RepeatOf) || write.RepeatReason is not ("requested" or "exhausted"))))
        {
            return RecordRefusals.Invalid;
        }

        if (await db.Deliveries.FindAsync([profileId, write.Id], cancellationToken) is not null)
        {
            return RecordRefusals.IdUsed;
        }

        if (resolver.Resolve(write.DefinitionId, write.Version, write.Seed) is not { } instance)
        {
            return RecordRefusals.Unresolvable;
        }

        if (write.Purpose == RecordRules.Check)
        {
            if (await PlaceInRunAsync(profileId, write, instance, cancellationToken) is { } refusal)
            {
                return refusal;
            }
        }
        else if (write.Purpose != RecordRules.Practice || write.CheckRunId is not null || write.Position is not null)
        {
            return RecordRefusals.Invalid;
        }

        db.Deliveries.Add(new DeliveryRow
        {
            ProfileId = profileId,
            Id = write.Id,
            Purpose = write.Purpose,
            Provenance = RecordRules.Own,
            CheckRunId = write.CheckRunId,
            Position = write.Position,
            DefinitionId = instance.Identity.DefinitionId,
            DefinitionVersion = instance.Identity.Version,
            Seed = instance.Identity.Seed?.Format(),
            GeneratorVersion = instance.Generator?.Version,
            ValidatorName = instance.Validator.Name,
            ValidatorVersion = instance.Validator.Version,
            Form = instance.Form,
            A = instance.A,
            B = instance.B,
            C = instance.C,
            D = instance.D,
            StartedAt = RecordRules.Stored(write.StartedAt),
            // Where practice was started from is navigation context, so an unknown lesson is left out, not refused.
            OriginLessonId = write.OriginLessonId is { } lesson && catalog.Lessons.ContainsKey(lesson) ? lesson : null,
            RepeatOf = write.RepeatOf,
            RepeatReason = write.RepeatReason,
            Events = DeliveryEvents.None,
        });
        return null;
    }

    /// <summary>A check's questions are reached one by one, so a new delivery is the run's question on screen, and its first.</summary>
    private async Task<string?> PlaceInRunAsync(Guid profileId, DeliveryWrite write, Instance instance, CancellationToken cancellationToken)
    {
        if (!RecordRules.IsId(write.CheckRunId))
        {
            return RecordRefusals.Invalid;
        }

        var run = await db.CheckRuns.FindAsync([profileId, write.CheckRunId], cancellationToken);
        if (run is null)
        {
            return RecordRefusals.UnknownRun;
        }

        if (run.IsOver)
        {
            return RecordRefusals.RunOver;
        }

        var reached = await db.Deliveries.CountAsync(d => d.ProfileId == profileId && d.CheckRunId == run.Id, cancellationToken);
        var fits = write.Position == run.Position
            && reached == run.Position - 1
            && RunQuestions.Read(run.Questions)[run.Position - 1].IsQuestion(instance);
        return fits ? null : RecordRefusals.Invalid;
    }

    private async Task<CheckRunRow?> RunOfAsync(DeliveryRow delivery, CancellationToken cancellationToken) =>
        delivery.CheckRunId is { } runId ? await db.CheckRuns.FindAsync([delivery.ProfileId, runId], cancellationToken) : null;

    /// <summary>Why a check's question takes nothing more: its run is over, or has moved on, perhaps in another tab.</summary>
    private static string? ClosedBy(CheckRunRow? run, DeliveryRow delivery) => run switch
    {
        null => null,
        { IsOver: true } => RecordRefusals.RunOver,
        _ => delivery.Position == run.Position ? null : RecordRefusals.NotCurrent,
    };

    private async Task<bool> IsAnsweredAsync(CheckRunRow run, CancellationToken cancellationToken) =>
        await db.Deliveries.SingleOrDefaultAsync(
            d => d.ProfileId == run.ProfileId && d.CheckRunId == run.Id && d.Position == run.Position,
            cancellationToken) is { } current
        && DeliveryEvents.HasAnswer(current.Events);

    /// <summary>To the next question, or to the finish after the last one. What was on screen belonged to the question left.</summary>
    private void MoveOn(CheckRunRow run)
    {
        run.Resume = null;
        if (run.Position < RunQuestions.Read(run.Questions).Count)
        {
            run.Position++;
        }
        else
        {
            run.FinishedAt = RecordRules.Stored(time.GetUtcNow());
        }
    }

    private async Task<string?> AddEventAsync(Guid profileId, EventWrite write, CancellationToken cancellationToken)
    {
        if (!RecordRules.IsId(write.DeliveryId))
        {
            return RecordRefusals.Invalid;
        }

        var delivery = await db.Deliveries.FindAsync([profileId, write.DeliveryId], cancellationToken);
        if (delivery is null)
        {
            return RecordRefusals.UnknownDelivery;
        }

        var run = await RunOfAsync(delivery, cancellationToken);
        if (ClosedBy(run, delivery) is { } closed)
        {
            return closed;
        }

        var happened = new JsonObject { ["type"] = write.Type };
        switch (write.Type)
        {
            case "support" when write.SupportKind is "help-step" or "explanation-step":
                if (resolver.Resolve(delivery) is not { } instance)
                {
                    return RecordRefusals.Unresolvable;
                }

                var kind = write.SupportKind == "help-step" ? StepKind.Help : StepKind.Explanation;
                if (Reveals(instance, kind, write.Step) is not { } reveals)
                {
                    return RecordRefusals.UnknownStep;
                }

                happened["kind"] = write.SupportKind;
                happened["step"] = write.Step;
                happened["reveals"] = reveals; // the service's own (R12)
                break;
            case "support" when write.SupportKind is not null && SupportKinds.Contains(write.SupportKind):
                happened["kind"] = write.SupportKind;
                break;
            case "challenge-request" when write.Request is not null && ChallengeRequests.Contains(write.Request)
                && write.Outcome is not null && ChallengeOutcomes.Contains(write.Outcome):
                happened["request"] = write.Request;
                happened["outcome"] = write.Outcome;
                break;
            case "skipped" or "ended":
                break;
            default:
                return RecordRefusals.Invalid; // an answer among them: those are validated by SubmitAsync
        }

        happened[DeliveryEvents.WriteId] = write.WriteId;
        delivery.Events = DeliveryEvents.Append(delivery.Events, happened);
        if (run is not null && write.Type == "skipped")
        {
            MoveOn(run); // skipping a check's question is leaving it, in either part
        }

        return null;
    }

    /// <summary>Whether a step of the question shows the answer, or <c>null</c> when it has no such step.</summary>
    private static bool? Reveals(Instance instance, StepKind kind, int? step)
    {
        if (StepModels.RepresentationFor(instance, kind) is not { } representation)
        {
            return null;
        }

        var steps = StepModels.For(instance, representation, kind);
        return step is { } index && index >= 0 && index < steps.Count ? steps[index].Reveals : null;
    }

    private string? AddLessonView(Guid profileId, LessonViewWrite write)
    {
        if (write.Language is not ("nb" or "en"))
        {
            return RecordRefusals.Invalid;
        }

        if (!catalog.Lessons.ContainsKey(write.LessonId))
        {
            return RecordRefusals.UnknownLesson;
        }

        db.LessonViews.Add(new LessonViewRow
        {
            ProfileId = profileId,
            Id = write.WriteId,
            Provenance = RecordRules.Own,
            LessonId = write.LessonId,
            Language = write.Language,
            At = RecordRules.Stored(write.At),
        });
        return null;
    }

    private async Task<string?> AddRunAsync(Guid profileId, CheckRunWrite write, CancellationToken cancellationToken)
    {
        if (!RecordRules.IsId(write.Id))
        {
            return RecordRefusals.Invalid;
        }

        if (await db.CheckRuns.FindAsync([profileId, write.Id], cancellationToken) is not null)
        {
            return RecordRefusals.IdUsed;
        }

        // The authored check decides the skill and the questions. An app that saw others is refused, not corrected.
        if (!catalog.TryGetCheck(write.CheckId, write.CheckVersion, out var check)
            || check.Skill != write.SkillId
            || !check.Questions.SequenceEqual(write.Questions))
        {
            return RecordRefusals.UnknownCheck;
        }

        var startedAt = RecordRules.Stored(write.StartedAt);
        var unfinished = await db.CheckRuns
            .Where(r => r.ProfileId == profileId && r.SkillId == check.Skill && r.FinishedAt == null && r.EndedAt == null)
            .ToListAsync(cancellationToken);
        foreach (var run in unfinished)
        {
            run.EndedAt = startedAt;
            run.Resume = null;
        }

        // Before the new row goes in, so the index that allows one unfinished run per skill never sees two.
        await db.SaveChangesAsync(cancellationToken);
        db.CheckRuns.Add(new CheckRunRow
        {
            ProfileId = profileId,
            Id = write.Id,
            Provenance = RecordRules.Own,
            CheckId = check.Id,
            CheckVersion = check.Version,
            SkillId = check.Skill,
            Questions = RunQuestions.Write(check.Questions),
            Position = 1,
            StartedAt = startedAt,
        });
        return null;
    }

    private async Task<string?> ChangeRunAsync(Guid profileId, CheckRunChangeWrite write, CancellationToken cancellationToken)
    {
        if (!RecordRules.IsId(write.RunId)
            || write is { Position: null, SwitchAt: null, FinishedAt: null, EndedAt: null } or { FinishedAt: not null, EndedAt: not null })
        {
            return RecordRefusals.Invalid;
        }

        var run = await db.CheckRuns.FindAsync([profileId, write.RunId], cancellationToken);
        if (run is null)
        {
            return RecordRefusals.UnknownRun;
        }

        if (run.IsOver)
        {
            return RecordRefusals.RunOver;
        }

        var questions = RunQuestions.Read(run.Questions).Count;
        if (write.Position is { } position)
        {
            if (position < 1 || position > questions)
            {
                return RecordRefusals.Invalid;
            }

            if (position > run.Position) // otherwise another tab is as far or further on, and a run never goes back
            {
                if (position != run.Position + 1 || !await IsAnsweredAsync(run, cancellationToken))
                {
                    return RecordRefusals.Invalid;
                }

                MoveOn(run);
            }
        }

        if (write.SwitchAt is { } switchAt && run.SwitchAt is null)
        {
            // One way, and only from the question on screen (spec 006 FR-008). Once set, it stays.
            if (switchAt != run.Position)
            {
                return RecordRefusals.Invalid;
            }

            run.SwitchAt = switchAt;
        }

        if (write.FinishedAt is { } finishedAt)
        {
            if (run.Position != questions || !await IsAnsweredAsync(run, cancellationToken))
            {
                return RecordRefusals.Invalid;
            }

            run.FinishedAt = RecordRules.Stored(finishedAt);
            run.Resume = null;
        }

        if (write.EndedAt is { } endedAt)
        {
            run.EndedAt = RecordRules.Stored(endedAt);
            run.Resume = null;
        }

        return null;
    }
}
