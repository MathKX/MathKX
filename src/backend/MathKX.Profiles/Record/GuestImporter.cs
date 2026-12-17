using System.Text.Json;
using System.Text.Json.Nodes;
using MathKX.Domain.Content;
using MathKX.Domain.Instances;
using MathKX.Domain.Validators;
using MathKX.Profiles.Rules;
using MathKX.Profiles.Storage;
using Microsoft.EntityFrameworkCore;

namespace MathKX.Profiles.Record;

/// <summary>How many practice questions, self-checks, and lesson views were added, and how many could not be.</summary>
public sealed record ImportResult(int Added, int LeftOut);

public abstract record ImportOutcome
{
    public sealed record Imported(ImportResult Result) : ImportOutcome;

    public sealed record Refused(string Code) : ImportOutcome;

    /// <summary>The profile was deleted while the request was on its way.</summary>
    public sealed record ProfileGone : ImportOutcome;
}

/// <summary>
/// Adds a browser's guest work to a profile (specs/007 FR-028 to FR-030, research R12). The guest record is untrusted: each
/// question is resolved again from its identity, each answer is judged again from its text, and which steps reveal an
/// answer is worked out again. So a forged record can change which questions the learner says they answered, never how
/// they went. What cannot be placed is left out and counted.
/// </summary>
public sealed class GuestImporter(
    ProfilesDbContext db,
    ContentCatalog catalog,
    InstanceResolver resolver,
    ValidatorRegistry validators,
    TimeProvider time)
{
    private const string Kind = "import";

    /// <summary>The whole import in one transaction, once: a retry with the same write ID returns the stored answer.</summary>
    public async Task<ImportOutcome> ImportAsync(Guid profileId, string? writeId, GuestRecord record, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(record);
        if (!RecordRules.IsId(writeId))
        {
            return new ImportOutcome.Refused(RecordRefusals.Invalid);
        }

        db.ChangeTracker.Clear();
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        if (!await db.LockAsync(profileId, cancellationToken))
        {
            return new ImportOutcome.ProfileGone();
        }

        if (await db.AppliedWrites.AsNoTracking().SingleOrDefaultAsync(w => w.ProfileId == profileId && w.WriteId == writeId, cancellationToken) is { } applied)
        {
            return applied is { Kind: Kind, Result: { } stored }
                ? new ImportOutcome.Imported(JsonSerializer.Deserialize<ImportResult>(stored, JsonSerializerOptions.Web)!)
                : new ImportOutcome.Refused(RecordRefusals.IdUsed);
        }

        var result = await AddAsync(profileId, writeId!, record, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return new ImportOutcome.Imported(result);
    }

    /// <summary>The import inside the caller's transaction, which holds the profile's row: setup's confirmation, or <see cref="ImportAsync"/>.</summary>
    internal async Task<ImportResult> AddAsync(Guid profileId, string writeId, GuestRecord record, CancellationToken cancellationToken)
    {
        var import = new Import(profileId, writeId, RecordRules.Stored(time.GetUtcNow()));
        var questions = record.Deliveries.Select(GuestRecord.As<GuestDelivery>).ToList();
        var runs = record.CheckRuns.Select(GuestRecord.As<GuestRun>).ToList();
        await FindKnownAsync(import, questions, runs, record.LessonViews.Select(GuestRecord.As<GuestLessonView>).ToList(), cancellationToken);

        var deliveries = questions.Select(d => PracticeQuestion(import, d)).OfType<DeliveryRow>().ToList();
        var checks = runs.Select(r => Check(import, r)).OfType<Placed>().ToList();
        var views = record.LessonViews.Select(v => LessonView(import, GuestRecord.As<GuestLessonView>(v))).OfType<LessonViewRow>().ToList();

        await EndOlderRunsAsync(profileId, checks.Select(c => c.Run).ToList(), cancellationToken);
        await MergePracticeAsync(import, record.Practice, deliveries, cancellationToken);

        await InsertAsync(checks.Select(c => c.Run), r => r.StartedAt, cancellationToken);
        await InsertAsync(deliveries.Concat(checks.SelectMany(c => c.Questions)).Concat(import.Reached), d => d.StartedAt, cancellationToken);
        await InsertAsync(views, v => v.At, cancellationToken);

        var result = new ImportResult(deliveries.Count + checks.Count + views.Count + import.Extended.Count + import.ExtendedRuns, import.LeftOut);
        db.AppliedWrites.Add(new AppliedWriteRow
        {
            ProfileId = profileId,
            WriteId = writeId,
            Kind = Kind,
            AppliedAt = time.GetUtcNow(),
            Result = JsonSerializer.Serialize(result, JsonSerializerOptions.Web),
        });
        await db.SaveChangesAsync(cancellationToken);
        return result;
    }

    /// <summary>One import under way: what the profile already has of it, and what has been left out.</summary>
    private sealed class Import(Guid profileId, string writeId, DateTimeOffset now)
    {
        public Guid ProfileId { get; } = profileId;

        public string WriteId { get; } = writeId;

        public DateTimeOffset Now { get; } = now;

        /// <summary>The profile's deliveries that the guest record names, or that belong to a run it names.</summary>
        public Dictionary<string, DeliveryRow> Deliveries { get; } = new(StringComparer.Ordinal);

        /// <summary>The profile's runs that the guest record names.</summary>
        public Dictionary<string, CheckRunRow> Runs { get; } = new(StringComparer.Ordinal);

        /// <summary>The delivery and run IDs this import has used.</summary>
        public HashSet<string> Used { get; } = new(StringComparer.Ordinal);

        public HashSet<string> UsedRuns { get; } = new(StringComparer.Ordinal);

        public HashSet<(string Lesson, string Language, DateTimeOffset At)> Views { get; } = [];

        /// <summary>Practice questions from an earlier import that were gone on with since.</summary>
        public List<DeliveryRow> Extended { get; } = [];

        /// <summary>The same for check runs, and the questions they have reached since.</summary>
        public int ExtendedRuns { get; set; }

        public List<DeliveryRow> Reached { get; } = [];

        public int LeftOut { get; set; }
    }

    private sealed record Placed(CheckRunRow Run, IReadOnlyList<DeliveryRow> Questions);

    /// <summary>
    /// What the profile has already. The answer to an import can be lost and the page closed, so the same guest record can
    /// come again with another write ID, and by then the learner may have gone on as a guest. What an earlier import
    /// brought is neither added again nor counted as left out, and what was done since is added to it.
    /// </summary>
    private async Task FindKnownAsync(Import import, List<GuestDelivery?> questions, List<GuestRun?> runs, IReadOnlyList<GuestLessonView?> views, CancellationToken cancellationToken)
    {
        var ids = questions.Concat(runs.SelectMany(r => r?.Deliveries ?? [])).Select(d => d?.Id).Where(RecordRules.IsId).Distinct().ToArray();
        var runIds = runs.Select(r => r?.Id).Where(RecordRules.IsId).Distinct().ToArray();
        var known = await db.Deliveries
            .Where(d => d.ProfileId == import.ProfileId && (ids.Contains(d.Id) || runIds.Contains(d.CheckRunId)))
            .ToListAsync(cancellationToken);
        known.ForEach(d => import.Deliveries[d.Id] = d);

        var knownRuns = await db.CheckRuns.Where(r => r.ProfileId == import.ProfileId && runIds.Contains(r.Id)).ToListAsync(cancellationToken);
        knownRuns.ForEach(r => import.Runs[r.Id] = r);

        var times = views.Select(v => RecordRules.Time(v?.At)).OfType<DateTimeOffset>().Distinct().ToArray();
        if (times.Length > 0)
        {
            var knownViews = await db.LessonViews
                .Where(v => v.ProfileId == import.ProfileId && v.Provenance == RecordRules.GuestImport && times.Contains(v.At))
                .Select(v => new { v.LessonId, v.Language, v.At }).ToListAsync(cancellationToken);
            knownViews.ForEach(v => import.Views.Add((v.LessonId, v.Language, v.At)));
        }
    }

    /// <summary>The question as a new row, or <c>null</c> when there is none to add.</summary>
    private DeliveryRow? PracticeQuestion(Import import, GuestDelivery? sent)
    {
        if (Question(import, sent, RecordRules.Practice) is not { } row || !import.Used.Add(row.Id))
        {
            import.LeftOut++;
            return null;
        }

        if (!import.Deliveries.TryGetValue(row.Id, out var before))
        {
            return row;
        }

        if (!IsSameImported(before, row) || DeliveryEvents.Later(before.Events, row.Events) is not { } later)
        {
            import.LeftOut++; // another question, or one the profile has gone on with in its own way
        }
        else if (later.Count > 0)
        {
            before.Events = DeliveryEvents.Append(before.Events, later);
            import.Extended.Add(before);
        }

        return null;
    }

    private static bool IsSameImported(DeliveryRow before, DeliveryRow sent) =>
        before.Provenance == RecordRules.GuestImport
        && (before.Purpose, before.CheckRunId, before.Position, before.DefinitionId, before.DefinitionVersion, before.Seed)
            == (sent.Purpose, sent.CheckRunId, sent.Position, sent.DefinitionId, sent.DefinitionVersion, sent.Seed);

    /// <summary>The question with its events, or <c>null</c> when it cannot be placed.</summary>
    private DeliveryRow? Question(Import import, GuestDelivery? sent, string purpose)
    {
        if (sent is not { Id: { } id, Instance: { DefinitionId: { } definition } shown }
            || !RecordRules.IsId(id)
            || RecordRules.Time(sent.StartedAt) is not { } startedAt
            || resolver.Resolve(definition, shown.Version, shown.Seed) is not { } instance
            || !IsWhatWasShown(shown, instance))
        {
            return null;
        }

        var row = RecordRules.Delivery(import.ProfileId, id, purpose, RecordRules.GuestImport, instance, startedAt);
        row.OriginLessonId = sent.OriginLessonId is { } lesson && catalog.Lessons.ContainsKey(lesson) ? lesson : null;
        if (RecordRules.IsId(sent.RepeatOf) && sent.RepeatReason is "requested" or "exhausted")
        {
            row.RepeatOf = sent.RepeatOf;
            row.RepeatReason = sent.RepeatReason;
        }

        row.Events = EventsOf(import, instance, sent.Events ?? []).ToJsonString();
        return row;
    }

    /// <summary>An answer is never judged against a question the learner did not see, should its identity now give another.</summary>
    private static bool IsWhatWasShown(GuestQuestion shown, Instance instance) =>
        (shown.Form ?? QuestionForms.Addition, shown.A, shown.B, shown.C, shown.D) == (instance.Form, instance.A, instance.B, instance.C, instance.D);

    /// <summary>The events in their order, each the service's own version. One that says nothing it can place is dropped.</summary>
    private JsonArray EventsOf(Import import, Instance instance, IReadOnlyList<JsonElement> sent)
    {
        var events = new JsonArray();
        var answered = new HashSet<string>(StringComparer.Ordinal);
        foreach (var item in sent)
        {
            if (GuestRecord.As<GuestEvent>(item) is not { Type: { } type } happened)
            {
                continue;
            }

            if (type is not ("submission" or "input-guidance"))
            {
                var write = new EventWrite(import.WriteId, string.Empty, type, happened.Kind, happened.Step, happened.Request, happened.Outcome);
                if (StoredEvents.Read(write, () => instance).Event is { } placed)
                {
                    events.Add(placed);
                }
            }
            else if (RecordRules.IsId(happened.SubmissionId)
                && happened.OriginalText is { } text
                && !text.Contains('\0', StringComparison.Ordinal)
                && answered.Add(happened.SubmissionId!))
            {
                events.Add(StoredEvents.Judge(validators, instance, happened.SubmissionId!, text, import.WriteId, hadGuidance: type == "input-guidance").Event);
            }
        }

        return events;
    }

    /// <summary>The run as new rows, or <c>null</c> when there is none to add.</summary>
    private Placed? Check(Import import, GuestRun? sent)
    {
        if (Run(import, sent) is not { } placed
            || import.UsedRuns.Contains(placed.Run.Id)
            || placed.Questions.Any(q => import.Used.Contains(q.Id)))
        {
            import.LeftOut++;
            return null;
        }

        import.UsedRuns.Add(placed.Run.Id);
        import.Used.UnionWith(placed.Questions.Select(q => q.Id));
        if (import.Runs.TryGetValue(placed.Run.Id, out var before))
        {
            GoOn(import, before, placed);
            return null;
        }

        if (placed.Questions.Any(q => import.Deliveries.ContainsKey(q.Id)))
        {
            import.LeftOut++;
            return null;
        }

        return placed;
    }

    /// <summary>
    /// A run that is in the profile already takes what the guest has done in it since. When the profile has gone on with it
    /// too, or it is over, nothing more fits, and it counts as left out.
    /// </summary>
    private static void GoOn(Import import, CheckRunRow run, Placed sent)
    {
        var known = import.Deliveries.Values.Where(d => d.CheckRunId == run.Id).OrderBy(d => d.Position).ToList();
        var pairs = known.Zip(sent.Questions, (before, now) => (Before: before, Now: now, Later: DeliveryEvents.Later(before.Events, now.Events))).ToList();
        var hasMore = sent.Questions.Count > known.Count
            || sent.Run.Position > run.Position
            || (sent.Run.IsOver && !run.IsOver)
            || (sent.Run.SwitchAt is not null && run.SwitchAt is null)
            || pairs.Exists(p => p.Later is not { Count: 0 });
        if (run.Provenance == RecordRules.GuestImport && !hasMore)
        {
            return;
        }

        if (run.Provenance != RecordRules.GuestImport
            || run.IsOver
            || known.Count > sent.Questions.Count
            || run.Position > sent.Run.Position
            || (run.SwitchAt is not null && run.SwitchAt != sent.Run.SwitchAt)
            || pairs.Exists(p => !IsSameImported(p.Before, p.Now)
                || p.Later is null
                || DeliveryEvents.Count(p.Before.Events, untilAnswered: false) > DeliveryEvents.Count(p.Now.Events, untilAnswered: false)))
        {
            import.LeftOut++;
            return;
        }

        foreach (var (before, _, later) in pairs.Where(p => p.Later!.Count > 0))
        {
            before.Events = DeliveryEvents.Append(before.Events, later!);
        }

        (run.Position, run.SwitchAt, run.FinishedAt, run.EndedAt, run.Resume) =
            (sent.Run.Position, sent.Run.SwitchAt, sent.Run.FinishedAt, sent.Run.EndedAt, sent.Run.Resume);
        run.ResumeSeq++;
        import.Reached.AddRange(sent.Questions.Skip(known.Count));
        import.ExtendedRuns++;
    }

    /// <summary>The run with the questions it reached, or <c>null</c> when it is not a run of a check as it was authored.</summary>
    private Placed? Run(Import import, GuestRun? sent)
    {
        if (sent is not { CheckId: { } checkId, Questions: { } asked }
            || !RecordRules.IsId(sent.Id)
            || RecordRules.Time(sent.StartedAt) is not { } startedAt
            || !catalog.TryGetCheck(checkId, sent.CheckVersion, out var check)
            || check.Skill != sent.SkillId
            || !check.Questions.SequenceEqual(asked.Select(q => new CheckQuestion(q?.DefinitionId ?? string.Empty, q?.Version ?? 0, q?.Seed))))
        {
            return null;
        }

        var reached = sent.Deliveries ?? [];
        var finishedAt = RecordRules.Time(sent.FinishedAt);
        if (sent.Position < 1
            || sent.Position > check.Questions.Count
            || (reached.Count != sent.Position && reached.Count != sent.Position - 1)
            || sent.SwitchAt < 1
            || sent.SwitchAt > sent.Position
            || (finishedAt is not null && reached.Count != check.Questions.Count))
        {
            return null;
        }

        var questions = new List<DeliveryRow>(reached.Count);
        foreach (var (question, index) in reached.Select((question, index) => (question, index)))
        {
            if (Question(import, question, RecordRules.Check) is not { } row
                || check.Questions[index] != new CheckQuestion(row.DefinitionId, row.DefinitionVersion, row.Seed)
                || questions.Exists(q => q.Id == row.Id))
            {
                return null;
            }

            row.CheckRunId = sent.Id;
            row.Position = index + 1;
            questions.Add(row);
        }

        // A question is left only when it is answered or skipped, and the answers are judged again here.
        if (questions.Take(finishedAt is null ? sent.Position - 1 : questions.Count).Any(q => !DeliveryEvents.HasAnswer(q.Events)))
        {
            return null;
        }

        var run = new CheckRunRow
        {
            ProfileId = import.ProfileId,
            Id = sent.Id!,
            Provenance = RecordRules.GuestImport,
            CheckId = check.Id,
            CheckVersion = check.Version,
            SkillId = check.Skill,
            Questions = RunQuestions.Write(check.Questions),
            Position = sent.Position,
            SwitchAt = sent.SwitchAt,
            StartedAt = startedAt,
            FinishedAt = finishedAt,
            EndedAt = finishedAt is null ? RecordRules.Time(sent.EndedAt) : null,
        };
        if (!run.IsOver)
        {
            Continue(run, questions.Find(q => q.Position == run.Position), sent.Resume, import.Now);
        }

        return new Placed(run, questions);
    }

    /// <summary>
    /// Where an unfinished run goes on. An answer in the independent part moves it on, as it does when it is given (spec
    /// 006 FR-005), so no question there can be answered twice.
    /// </summary>
    private static void Continue(CheckRunRow run, DeliveryRow? current, GuestScreen? screen, DateTimeOffset now)
    {
        if (!run.IsSupported && current is not null && DeliveryEvents.HasAnswer(current.Events))
        {
            RunQuestions.MoveOn(run, now);
            return;
        }

        run.Resume = screen is null ? null : JsonSerializer.Serialize(
            new CheckResumeState(
                run.Position,
                DraftOf(screen.Draft),
                screen.HelpOpen,
                StepOf(screen.HelpStep),
                screen.ExplanationOpen,
                StepOf(screen.ExplanationStep),
                IdOf(screen.Result?.SubmissionId)),
            JsonSerializerOptions.Web);
    }

    private LessonViewRow? LessonView(Import import, GuestLessonView? sent)
    {
        if (sent is not { LessonId: { } lesson, Language: "nb" or "en" }
            || RecordRules.Time(sent.At) is not { } at
            || !catalog.Lessons.ContainsKey(lesson))
        {
            import.LeftOut++;
            return null;
        }

        return import.Views.Contains((lesson, sent.Language!, at)) ? null : new LessonViewRow
        {
            ProfileId = import.ProfileId,
            Id = Guid.NewGuid().ToString(), // one import has one write ID, so each view gets an ID of its own (R12)
            Provenance = RecordRules.GuestImport,
            LessonId = lesson,
            Language = sent.Language!,
            At = at,
        };
    }

    /// <summary>One unfinished run per skill: <see cref="ImportMerge"/> says which ones end, the profile's and the import's alike.</summary>
    private async Task EndOlderRunsAsync(Guid profileId, List<CheckRunRow> imported, CancellationToken cancellationToken)
    {
        await db.SaveChangesAsync(cancellationToken); // a run that was gone on with may be over now
        var unfinished = await db.CheckRuns.Where(r => r.ProfileId == profileId && r.FinishedAt == null && r.EndedAt == null).ToListAsync(cancellationToken);
        var ended = ImportMerge.RunsToEnd(
            unfinished.Select(r => new UnfinishedRun(r.Id, r.SkillId, r.StartedAt, IsGuests: false))
                .Concat(imported.Where(r => !r.IsOver).Select(r => new UnfinishedRun(r.Id, r.SkillId, r.StartedAt, IsGuests: true))));
        foreach (var run in unfinished.Concat(imported).Where(r => ended.ContainsKey(r.Id)))
        {
            run.EndedAt = ended[run.Id];
            run.Resume = null;
        }

        // Before the new rows go in, so the index that allows one unfinished run per skill never sees two.
        await db.SaveChangesAsync(cancellationToken);
    }

    /// <summary>
    /// Practice's question in progress and session. The screen is the one whose question goes on (FR-030), and the profile's
    /// when neither has one. The sessions become one, so the next finish counts the questions of both. What an earlier
    /// import brought, and is as it was, has its place in the profile's state already.
    /// </summary>
    private async Task MergePracticeAsync(Import import, GuestPractice? sent, List<DeliveryRow> added, CancellationToken cancellationToken)
    {
        var changed = added.Concat(import.Extended).ToDictionary(d => d.Id, StringComparer.Ordinal);
        if (sent is null || changed.Count == 0)
        {
            return;
        }

        var placed = import.Deliveries.Values
            .Where(d => d.Provenance == RecordRules.GuestImport && d.Purpose == RecordRules.Practice)
            .Concat(added)
            .ToDictionary(d => d.Id, StringComparer.Ordinal);

        var row = await db.PracticeStates.FindAsync([import.ProfileId], cancellationToken);
        var own = row is null ? null : JsonSerializer.Deserialize<PracticeState>(row.State, JsonSerializerOptions.Web);
        var guests = StateOf(sent, changed, placed);

        var ownId = own?.CurrentDeliveryId ?? own?.Resumable?.DeliveryId;
        var ownQuestion = ownId is null ? null : await db.Deliveries.FindAsync([import.ProfileId, ownId], cancellationToken);
        var guestId = guests.CurrentDeliveryId ?? guests.Resumable?.DeliveryId;
        var guestQuestion = guestId is null ? null : changed[guestId];
        var merge = guestQuestion is not null && guestQuestion.Id == ownId
            ? new QuestionMerge(ContinuesGuests: true, Closed: null) // the same question, gone on with
            : ImportMerge.Question(OpenOf(ownQuestion), OpenOf(guestQuestion));
        if (new[] { ownQuestion, guestQuestion }.OfType<DeliveryRow>().FirstOrDefault(d => d.Id == merge.Closed) is { } closed
            && !DeliveryEvents.HasAnswer(closed.Events))
        {
            // As the next question closes an unanswered one (specs 002 and 003).
            closed.Events = DeliveryEvents.Append(closed.Events, new JsonObject { ["type"] = "skipped", [DeliveryEvents.WriteId] = import.WriteId });
        }

        var screen = own is null || merge.ContinuesGuests ? guests : own;
        var finished = (guests.Session?.Last?.Questions ?? []).Select(q => q!.Id).Except(sent.Session?.Current ?? []).ToHashSet();
        var state = screen with
        {
            Session = new PracticeSessionState(
                (own?.Session?.Current ?? []).Where(id => !finished.Contains(id)).Concat(guests.Session?.Current ?? []).Distinct().ToList(),
                new[] { own?.Session?.Last, guests.Session?.Last }.OfType<FinishedSession>().MaxBy(last => last.FinishedAt)),
        };
        var json = JsonSerializer.Serialize(state, JsonSerializerOptions.Web);
        if (row is null)
        {
            db.PracticeStates.Add(new PracticeStateRow { ProfileId = import.ProfileId, State = json, Seq = 1 });
        }
        else
        {
            row.State = json;
            row.Seq++; // a save another device has under way was made on the screen before the import
        }
    }

    private static OpenQuestion? OpenOf(DeliveryRow? delivery) =>
        delivery is not null && DeliveryEvents.IsOpen(delivery.Events) ? new OpenQuestion(delivery.Id, delivery.StartedAt) : null;

    /// <summary>
    /// The guest's practice state as the profile keeps one. What the app never makes, or names a question that was not
    /// added, is left out. <paramref name="added"/> has the questions this import changed, and <paramref name="placed"/>
    /// also the ones an earlier import brought, which a finished session can name.
    /// </summary>
    private PracticeState StateOf(GuestPractice sent, Dictionary<string, DeliveryRow> added, Dictionary<string, DeliveryRow> placed)
    {
        var current = sent.CurrentDeliveryId is { } id && added.ContainsKey(id) ? id : null;
        var left = sent.Resumable is { DeliveryId: { } leftId } resumable && added.ContainsKey(leftId) ? resumable : null;
        var position = sent.Ladder?.Current;
        var pending = sent.Ladder?.Pending;
        var session = (sent.Session?.Current ?? []).OfType<string>().Where(placed.ContainsKey).Distinct().ToList();
        return new PracticeState(
            sent.SkillId is { } skill && catalog.Skills.ContainsKey(skill) ? skill : null,
            new PracticeLadder(
                position is not null && IsDefinition(position.Definition, position.Version) ? position : null,
                pending is { Request: "easier" or "harder" } && IsDefinition(pending.Definition, pending.Version) ? pending : null),
            current,
            current is null ? string.Empty : DraftOf(sent.Draft),
            current is not null && sent.HelpOpen,
            current is null ? -1 : StepOf(sent.HelpStep),
            current is not null && sent.ExplanationOpen,
            current is null ? -1 : StepOf(sent.ExplanationStep),
            current is null ? null : IdOf(sent.Result?.SubmissionId),
            left is null ? null : new ResumableQuestion(left.DeliveryId, DraftOf(left.Draft), left.HelpOpen, StepOf(left.HelpStep), left.ExplanationOpen, StepOf(left.ExplanationStep)),
            new PracticeSessionState(session.Where(added.ContainsKey).ToList(), FinishOf(sent.Session?.Last, session, placed)));
    }

    /// <summary>
    /// The last finished session, with each question's events counted as they were at the finish. A question that is also in
    /// the session after it was unanswered then, and was come back to: its first answer is from after the finish.
    /// </summary>
    private static FinishedSession? FinishOf(GuestFinish? sent, List<string> sinceThen, Dictionary<string, DeliveryRow> added)
    {
        if (RecordRules.Time(sent?.FinishedAt) is not { } finishedAt)
        {
            return null;
        }

        var questions = (sent!.Questions ?? [])
            .OfType<GuestFinishedQuestion>()
            .Where(q => q.Id is not null && added.ContainsKey(q.Id))
            .DistinctBy(q => q.Id)
            .Select(q => new FinishedQuestion(
                q.Id,
                q.Repeat is "requested" or "chance" ? q.Repeat : null,
                DeliveryEvents.Count(added[q.Id!].Events, untilAnswered: sinceThen.Contains(q.Id!))))
            .ToList();
        // A session can be finished with no questions in it, which is not the same as one whose questions were all left out.
        return questions.Count == 0 && sent.Questions is { Count: > 0 } ? null : new FinishedSession(finishedAt, questions);
    }

    private bool IsDefinition(string? id, int version) => id is not null && catalog.TryGetDefinition(id, version, out _);

    private static string DraftOf(string? draft) => RecordRules.IsText(draft) ? draft! : string.Empty;

    private static int StepOf(int step) => step is >= -1 and <= ResumeStates.MaxStep ? step : -1;

    private static string? IdOf(string? id) => RecordRules.IsId(id) ? id : null;

    /// <summary>
    /// Adds the rows. Rows with the same time are ordered by when they were stored, so one such row waits for the one
    /// before it: the order of the rows in one save is the database provider's.
    /// </summary>
    private async Task InsertAsync<T>(IEnumerable<T> rows, Func<T, DateTimeOffset> at, CancellationToken cancellationToken)
        where T : class
    {
        var times = new HashSet<DateTimeOffset>();
        foreach (var row in rows)
        {
            if (!times.Add(at(row)))
            {
                await db.SaveChangesAsync(cancellationToken);
                times = [at(row)];
            }

            db.Add(row);
        }

        await db.SaveChangesAsync(cancellationToken);
    }
}
