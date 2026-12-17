using System.Globalization;
using System.Text.Json;
using MathKX.Api.Auth;
using MathKX.Api.Dto;
using MathKX.Domain.Content;
using MathKX.Profiles.Record;

namespace MathKX.Api.Endpoints;

/// <summary>
/// The signed-in learner's record (specs/007 contracts/api.md, "The record"; FR-021 to FR-027). Mapped only when profiles
/// are on (R6). The profile comes from the session alone; paths carry only run IDs (FR-035).
/// </summary>
public static class RecordEndpoints
{
    public const int MaxWrites = 50;

    public static IEndpointRouteBuilder MapRecord(this IEndpointRouteBuilder app)
    {
        // Signed out is told before the anti-forgery token is checked: without a session there is no token to send.
        var profile = app.MapGroup("/api/profile").UsesSession().AddEndpointFilter<RequireSession>();
        profile.MapGet("/record", Record);

        var changes = profile.MapGroup(string.Empty).AddEndpointFilter<RequireCsrf>();
        changes.MapPost("/writes", Write);
        changes.MapPost("/submissions", Submit);
        changes.MapPost("/imports", Import);
        changes.MapPut("/practice-state", SavePractice);
        changes.MapPut("/check-runs/{runId}/resume", SaveCheck);
        return app;
    }

    private static async Task<IResult> Record(HttpContext context, RecordReader reader, CancellationToken cancellationToken)
    {
        context.Response.Headers.CacheControl = "no-store"; // a shared browser keeps no copy after sign-out
        return Results.Json(await reader.ReadAsync(context.User.ProfileId()!.Value, cancellationToken));
    }

    private static async Task<IResult> Write(WritesRequestDto request, HttpContext context, RecordWriter writer, CancellationToken cancellationToken)
    {
        if (request.Writes is null || request.Writes.Count > MaxWrites)
        {
            return Problems.BadRequest("invalid-writes", $"The request needs writes: at most {MaxWrites}.");
        }

        var writes = new List<RecordWrite>(request.Writes.Count);
        foreach (var sent in request.Writes)
        {
            if (Read(As<WriteDto>(sent)) is not { } write)
            {
                return Refused(RecordRefusals.Invalid, As<WriteIdDto>(sent)?.WriteId);
            }

            writes.Add(write);
        }

        return await writer.ApplyAsync(context.User.ProfileId()!.Value, writes, cancellationToken) switch
        {
            WriteOutcome.Applied applied => Results.Ok(new WritesResponseDto(applied.WriteIds)),
            WriteOutcome.Refused refused => Refused(refused.Code, refused.WriteId),
            _ => Problems.SignedOut(),
        };
    }

    private static async Task<IResult> Submit(SubmissionRequestDto request, HttpContext context, RecordWriter writer, CancellationToken cancellationToken) =>
        await writer.SubmitAsync(context.User.ProfileId()!.Value, request.DeliveryId, request.SubmissionId, request.OriginalText, cancellationToken) switch
        {
            SubmissionOutcome.Recorded recorded => Results.Json(recorded.Response),
            SubmissionOutcome.Refused refused => Problems.Unprocessable(refused.Code, "The answer was not recorded."),
            _ => Problems.SignedOut(),
        };

    private static async Task<IResult> Import(HttpContext context, GuestImporter importer, CancellationToken cancellationToken)
    {
        var (request, refused) = await GuestWork.ReadAsync<ImportRequestDto>(context.Request, r => r.GuestRecord, cancellationToken);
        if (refused is not null)
        {
            return refused;
        }

        if (request!.Guest is not { } guest)
        {
            return GuestWork.Refused(RecordRefusals.Invalid);
        }

        return await importer.ImportAsync(context.User.ProfileId()!.Value, request.Body.WriteId, guest, cancellationToken) switch
        {
            ImportOutcome.Imported imported => Results.Ok(imported.Result),
            ImportOutcome.Refused outcome => GuestWork.Refused(outcome.Code),
            _ => Problems.SignedOut(),
        };
    }

    private static async Task<IResult> SavePractice(
        PracticeStateRequestDto request,
        HttpContext context,
        ResumeStates states,
        CancellationToken cancellationToken) =>
        request.BaseSeq is { } baseSeq
            ? Saved(await states.SavePracticeAsync(context.User.ProfileId()!.Value, baseSeq, request.State, request.UpToSeq, cancellationToken))
            : Saved(new SaveOutcome.Refused(RecordRefusals.InvalidState));

    private static async Task<IResult> SaveCheck(
        string runId,
        CheckResumeRequestDto request,
        HttpContext context,
        ResumeStates states,
        CancellationToken cancellationToken) =>
        request.BaseSeq is { } baseSeq
            ? Saved(await states.SaveCheckAsync(context.User.ProfileId()!.Value, runId, baseSeq, request.Resume, request.UpToSeq, cancellationToken))
            : Saved(new SaveOutcome.Refused(RecordRefusals.InvalidState));

    private static IResult Saved(SaveOutcome outcome) => outcome switch
    {
        SaveOutcome.Saved saved => Results.Ok(new SeqDto(saved.Seq)),
        SaveOutcome.Stale stale => Problems.Conflict(
            "stale-state",
            "Something newer was saved meanwhile.",
            new Dictionary<string, object?> { ["seq"] = stale.Seq }),
        SaveOutcome.Refused refused => Problems.Unprocessable(refused.Code, "The state was not saved."),
        _ => Problems.SignedOut(),
    };

    private static IResult Refused(string code, string? writeId) => Problems.Unprocessable(
        code,
        "Nothing in the batch was applied.",
        new Dictionary<string, object?> { ["writeId"] = writeId });

    /// <summary>One item of a batch, or <c>null</c> when a field has the wrong type, so the refusal can name its write.</summary>
    private static T? As<T>(JsonElement sent)
        where T : class
    {
        try
        {
            return sent.Deserialize<T>(JsonSerializerOptions.Web);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    /// <summary>The write in its own kind, or <c>null</c> when a field it needs is missing or malformed.</summary>
    private static RecordWrite? Read(WriteDto? sent)
    {
        if (sent?.WriteId is not { } writeId)
        {
            return null;
        }

        return sent.Kind switch
        {
            "delivery" when sent is { Id: { } id, Purpose: { } purpose, Identity.DefinitionId: { } definition } && Time(sent.StartedAt) is { } startedAt =>
                new DeliveryWrite(
                    writeId,
                    id,
                    purpose,
                    definition,
                    sent.Identity.Version,
                    sent.Identity.Seed,
                    startedAt,
                    sent.OriginLessonId,
                    sent.RepeatOf,
                    sent.RepeatReason,
                    sent.CheckRunId,
                    sent.Position),
            "event" when sent is { DeliveryId: { } delivery, Event: { Type: { } type } happened } =>
                new EventWrite(writeId, delivery, type, happened.Kind, happened.Step, happened.Request, happened.Outcome),
            "lesson-view" when sent is { LessonId: { } lesson, Language: { } language } && Time(sent.At) is { } at =>
                new LessonViewWrite(writeId, lesson, language, at),
            "check-run" when sent is { Id: { } id, CheckId: { } check, CheckVersion: { } version, SkillId: { } skill }
                && Questions(sent.Questions) is { } questions && Time(sent.StartedAt) is { } startedAt =>
                new CheckRunWrite(writeId, id, check, version, skill, questions, startedAt),
            "check-run-change" when sent.RunId is { } run && IsTimeOrMissing(sent.FinishedAt) && IsTimeOrMissing(sent.EndedAt) =>
                new CheckRunChangeWrite(writeId, run, sent.Position, sent.SwitchAt, Time(sent.FinishedAt), Time(sent.EndedAt)),
            _ => null,
        };
    }

    private static bool IsTimeOrMissing(string? text) => text is null || Time(text) is not null;

    private static DateTimeOffset? Time(string? text) =>
        DateTimeOffset.TryParse(text, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var time) ? time : null;

    private static List<CheckQuestion>? Questions(IReadOnlyList<RunQuestionDto?>? sent)
    {
        if (sent is null || sent.Any(q => q?.DefinitionId is null))
        {
            return null;
        }

        return sent.Select(q => new CheckQuestion(q!.DefinitionId!, q.Version, q.Seed)).ToList();
    }
}
