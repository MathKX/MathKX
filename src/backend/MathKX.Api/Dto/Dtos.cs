using System.Text.Json;
using System.Text.Json.Serialization;
using MathKX.Domain.Content;
using MathKX.Domain.Generators;
using MathKX.Domain.Instances;
using MathKX.Domain.Results;
using MathKX.Domain.Validators;
using MathKX.Profiles.Record;

namespace MathKX.Api.Dto;

// Presentation shapes (specs/002 contracts/api.md). By construction none of these types has a sum or
// validation member, so private data cannot be serialized by accident; the one exception is AnswerDto (specs/006).

public sealed record NamedVersionDto(string Name, int Version)
{
    public static NamedVersionDto From(NamedVersion v) => new(v.Name, v.Version);
}

public sealed record IdentityDto(string DefinitionId, int Version, string? Seed)
{
    public static IdentityDto From(InstanceIdentity identity) => new(identity.DefinitionId, identity.Version, identity.Seed?.Format());
}

public sealed record RepresentationsDto(IReadOnlyList<string> Help, IReadOnlyList<string> Explanation);

public sealed record InstanceDto(
    IdentityDto Identity,
    string Skill,
    int A,
    int B,
    string Prompt,
    string Form,
    RepresentationsDto Representations,
    NamedVersionDto? Generator,
    NamedVersionDto Validator,
    IReadOnlyList<LessonDisclosureDto> Lessons,
    int? C = null,
    int? D = null)
{
    public static InstanceDto From(Instance instance, IReadOnlyList<LessonDisclosureDto> lessons) => new(
        IdentityDto.From(instance.Identity),
        instance.Skill,
        instance.A,
        instance.B,
        instance.Prompt,
        instance.Form,
        new RepresentationsDto(instance.Representations.Help, instance.Representations.Explanation),
        instance.Generator is null ? null : NamedVersionDto.From(instance.Generator),
        NamedVersionDto.From(instance.Validator),
        lessons,
        instance.C,
        instance.D);
}

/// <summary>A lesson that lists the instance's definition and whether it shows this instance's answer (specs/003); never the sum.</summary>
public sealed record LessonDisclosureDto(string Id, bool Discloses);

public sealed record ArtifactDto(string Kind, string OriginalText);

public sealed record IdentityRequestDto(string DefinitionId, int Version, string? Seed);

public sealed record ValidationRequestDto(IdentityRequestDto Identity, ArtifactDto Artifact, string? SubmissionId);

public sealed record ValidationResponseDto(
    string Status,
    string Code,
    IReadOnlyDictionary<string, object> Values,
    NamedVersionDto Validator,
    string? SubmissionId)
{
    public static ValidationResponseDto From(ValidationResult result, string? submissionId) =>
        new(result.Status.ToWire(), result.Code, result.Values, NamedVersionDto.From(result.Validator), submissionId);
}

public sealed record LocalizedDto(string Nb, string En);

public sealed record PracticeEntryDto(string Definition, int Version, string Skill);

/// <summary>The area a lesson is listed under (specs/105).</summary>
public sealed record LessonAreaDto(string Id, LocalizedDto Name);

public sealed record LessonSummaryDto(
    string Id,
    int Version,
    string Status,
    IReadOnlyList<string> Skills,
    LocalizedDto Titles,
    IReadOnlyList<PracticeEntryDto> Practice,
    LessonAreaDto Area);

public sealed record LessonDto(
    string Id,
    int Version,
    string Status,
    IReadOnlyList<string> Skills,
    LocalizedDto Titles,
    LocalizedDto Objectives,
    IReadOnlyList<PracticeEntryDto> Practice,
    IReadOnlyList<string> Visuals,
    LocalizedDto Translations);

public sealed record LessonContentDto(string Id, int Version, string Language, string Markdown);

public sealed record VisualStepsDto(string Type, int A, int B, IReadOnlyList<StepDto> Steps, int? C = null, int? D = null);

public sealed record TenFrameExplorerStateDto(int Filled, int Partner);

public sealed record TenFrameExplorerDto(string Type, IReadOnlyList<TenFrameExplorerStateDto> States);

/// <summary>One balance explorer state (specs/008): the unit weights left on each pan, the tilt, and whether x stands alone and balanced.</summary>
public sealed record BalanceStateDto(int Left, int Right, string Tilt, bool Solved);

/// <summary>One sharing explorer state (specs/010): weights in each group, weights not shared yet, kept, and solved.</summary>
public sealed record SharingStateDto(int Each, int Loose, bool Kept, bool Solved);

/// <summary>The sharing explorer for <c>ax = b</c> (specs/010 FR-002): every state, from nothing shared to x found.</summary>
public sealed record SharingExplorerDto(string Type, int A, int B, IReadOnlyList<SharingStateDto> States);

public sealed record BalanceExplorerDto(string Type, int A, int B, IReadOnlyList<BalanceStateDto> States);

/// <summary>One two-step explorer state (specs/011): loose weights left of the boxes, weights on the right, weights in each group, weights not shared yet, kept, and solved.</summary>
public sealed record TwoStepStateDto(int Left, int Right, int Each, int Loose, bool Kept, bool Solved);

/// <summary>The two-step explorer for <c>ax + c = b</c> (specs/011 FR-003): every state, from the authored scale to x found.</summary>
public sealed record TwoStepExplorerDto(string Type, int A, int C, int B, IReadOnlyList<TwoStepStateDto> States);

/// <summary>One both-sides explorer state (specs/012): boxes on each pan, loose weights on the left, weights on the right, weights in each group, weights not shared yet, kept, and solved.</summary>
public sealed record BothSidesStateDto(int LeftBoxes, int RightBoxes, int Left, int Right, int Each, int Loose, bool Kept, bool Solved);

/// <summary>
/// The both-sides explorer for <c>ax + c = dx + b</c> (specs/012 FR-003): every state, from the authored scale to x
/// found; the boxes that stay on the left once the boxes on the right are off, which is the number of groups; and the
/// weight of each side for the check.
/// </summary>
public sealed record BothSidesExplorerDto(string Type, int A, int C, int D, int B, int Groups, int Sides, IReadOnlyList<BothSidesStateDto> States);

/// <summary>One place on the number line (specs/015): how many steps it is from the start, and "left", "right", or "none".</summary>
public sealed record NumberLineStateDto(int Position, int Steps, string Direction);

/// <summary>The number-line explorer (specs/015 FR-003): the start, and every place from left to right.</summary>
public sealed record NumberLineExplorerDto(string Type, int Start, IReadOnlyList<NumberLineStateDto> States);

/// <summary>The fraction explorer (specs/016 FR-006): how many parts the bar starts with, and the fewest and most it can have.</summary>
public sealed record FractionExplorerDto(string Type, int Parts, int Min, int Max);

/// <summary>One state of the equal-fractions explorer: the pieces each part is cut into, and the fraction that gives.</summary>
public sealed record EqualFractionStateDto(int Pieces, int Numerator, int Denominator);

/// <summary>The equal-fractions explorer for <c>a/b</c> (specs/016 FR-006): every cut it can draw, from none.</summary>
public sealed record EqualFractionsExplorerDto(string Type, int A, int B, IReadOnlyList<EqualFractionStateDto> States);

/// <summary>The percent explorer (specs/017 FR-007): how many of the squares are coloured at the start.</summary>
public sealed record PercentExplorerDto(string Type, int Coloured, int Squares);

/// <summary>A percentage of the whole, and how much that is (specs/017 FR-007).</summary>
public sealed record PercentBarStateDto(int Percent, int Value);

/// <summary>The percent-bar explorer (specs/017 FR-007): the whole number, and every percentage of it the bar passes.</summary>
public sealed record PercentBarExplorerDto(string Type, int Whole, IReadOnlyList<PercentBarStateDto> States);

/// <summary>A rectangle on a grid, with its perimeter and its area (specs/018 FR-007).</summary>
public sealed record RectangleStateDto(int Width, int Height, int Perimeter, int Area);

/// <summary>The perimeter or area explorer (specs/018 FR-007): the rectangle it starts with, and every rectangle it can make.</summary>
public sealed record RectangleExplorerDto(string Type, int Width, int Height, IReadOnlyList<RectangleStateDto> States);

/// <summary>A square on a grid: its side and its area, the square number (specs/019 FR-007).</summary>
public sealed record SquareStateDto(int Side, int Square);

/// <summary>The square explorer (specs/019 FR-007): the side it starts with, and every square it can make.</summary>
public sealed record SquareExplorerDto(string Type, int Side, IReadOnlyList<SquareStateDto> States);

public sealed record LadderEntryDto(string Definition, int Version, LocalizedDto Description);

/// <summary>A skill with its learner-facing name and the keys (<c>id@version</c>) of its definitions (specs/004 contracts/api.md).</summary>
public sealed record SkillDto(string Id, LocalizedDto Name, IReadOnlyList<string> Prerequisites, IReadOnlyList<LadderEntryDto> Ladder, IReadOnlyList<string> Definitions);

public sealed record StepTextDto(string Code, IReadOnlyDictionary<string, object> Values);

public sealed record StepDto(
    string Kind,
    string Representation,
    int Index,
    int Count,
    bool Reveals,
    IReadOnlyDictionary<string, object> Visual,
    StepTextDto Text)
{
    public static StepDto From(MathKX.Domain.Explanations.StepModel step) =>
        new(step.Kind, step.Representation, step.Index, step.Count, step.Reveals, step.Visual, new StepTextDto(step.Text.Code, step.Text.Values));
}

/// <summary>A self-check (specs/006 contracts/api.md): question identities only, never operands or sums.</summary>
public sealed record CheckDto(string Id, int Version, string Skill, LocalizedDto Title, LocalizedDto Scope, IReadOnlyList<CheckQuestionDto> Questions)
{
    public static CheckDto From(SelfCheck check) => new(
        check.Id,
        check.Version,
        check.Skill,
        new LocalizedDto(check.Title.Nb, check.Title.En),
        new LocalizedDto(check.Scope.Nb, check.Scope.En),
        check.Questions.Select(q => new CheckQuestionDto(q.Definition, q.Version, q.Seed)).ToList());
}

public sealed record CheckQuestionDto(string Definition, int Version, string? Seed);

/// <summary>The answer to one question and the operands it belongs to; requested only by the check summary (specs/006).</summary>
/// <summary>The correct answer of a question, with its form and every number, so a summary can write a question the run
/// never reached (specs/013 FR-002).</summary>
public sealed record AnswerDto(IdentityDto Identity, int A, int B, AnswerValueDto Answer, int? C = null, int? D = null, string Form = QuestionForms.Addition);

/// <summary>A whole number, or a fraction with its denominator, which is absent for a whole number (specs/016); a decimal is its number of hundredths, over 100 (specs/061), and a mixed number is its fraction, with the whole number before it (specs/071).</summary>
public sealed record AnswerValueDto(string Kind, int Value, int? Denominator = null, int? Wholes = null);

/// <summary>A variation's pool (specs/005 contracts/pool.md): operands and seeds only, never a sum.</summary>
public sealed record PoolDto(string Definition, int Version, IReadOnlyList<PoolQuestionDto> Questions)
{
    public static PoolDto From(QuestionPool pool, int version) =>
        new(pool.Definition[..pool.Definition.LastIndexOf('@')], version, pool.Questions.Select(q => new PoolQuestionDto(q.Seed?.Format(), q.A, q.B, q.C, q.D)).ToList());
}

/// <summary>One question; <c>seed</c> is written even when null (a fixed task), unlike other optional fields.</summary>
public sealed record PoolQuestionDto(
    [property: JsonIgnore(Condition = JsonIgnoreCondition.Never)] string? Seed,
    int A,
    int B,
    int? C = null,
    int? D = null);

// Profiles (specs/007 contracts/api.md). Learner IDs, passwords, and codes travel in JSON bodies only (FR-035).

/// <summary>The answer of <c>GET /api/session</c>.</summary>
/// <param name="EmailOffered">Whether a profile can have an email address here; absent when there are no profiles.</param>
public sealed record SessionDto(string Profiles, bool SignedIn, string? LearnerId = null, bool? Kept = null, string? Csrf = null, bool? EmailOffered = null);

public sealed record SignInRequestDto(string? LearnerId, string? Password, bool Keep);

public sealed record SignInResponseDto(string LearnerId, bool CancelledDeletion);

public sealed record SetupOfferDto(string Offer, string LearnerId);

public sealed record SetupPasswordRequestDto(string? Offer, string? Password);

public sealed record SetupAcceptedDto(string SetupToken, IReadOnlyList<string> RecoveryCodes);

public sealed record SetupConfirmRequestDto(string? SetupToken, bool Keep, JsonElement? GuestRecord = null);

/// <summary>The answer of a confirmed setup, with what became of the browser's guest work (R12).</summary>
public sealed record SetupConfirmedDto(string LearnerId, ImportResult Import);

/// <param name="Language">The language of the notice a verified address gets (FR-037).</param>
public sealed record RecoveryCodeRequestDto(string? LearnerId, string? RecoveryCode, string? NewPassword, string? Language = null);

/// <summary>The answer of <c>GET /api/profile/settings</c>.</summary>
public sealed record ProfileSettingsDto(string LearnerId, EmailDto Email, DevicesDto Devices);

/// <summary>The recovery address: the verified one, and one awaiting its code. Either may be absent.</summary>
public sealed record EmailDto(string? Verified, string? Pending);

public sealed record EmailRequestDto(string? Address, string? Language = null);

public sealed record EmailVerifyRequestDto(string? Code);

public sealed record ResetCodeByEmailRequestDto(string? LearnerId, string? Language = null);

public sealed record ResetByEmailRequestDto(string? LearnerId, string? EmailCode, string? NewPassword, string? Language = null);

public sealed record ForgottenIdRequestDto(string? Address, string? Language = null);

/// <summary>The signed-in devices: how many, and when each was last used, the latest first. Nothing else about them (FR-012).</summary>
public sealed record DevicesDto(int Count, IReadOnlyList<DateTimeOffset> LastUsed);

public sealed record ChangePasswordRequestDto(string? CurrentPassword, string? NewPassword);

public sealed record NewRecoveryCodesRequestDto(string? Password);

/// <summary><c>POST /api/profile/deletion</c>'s body: the current password.</summary>
public sealed record DeletionRequestDto(string? Password);

/// <summary>A new set of recovery codes, shown once.</summary>
public sealed record RecoveryCodesDto(IReadOnlyList<string> RecoveryCodes);

// The profile record (specs/007 contracts/api.md, "The record"). The record itself is JSON from RecordReader, whose
// stored results are returned as they were validated.

/// <summary>
/// One write as sent: every kind's fields, of which only its own are read. Times are text, so one that is missing or
/// malformed refuses this write by its ID rather than the whole request. Each write is read on its own for the same reason.
/// </summary>
public sealed record WriteDto(
    string? WriteId,
    string? Kind,
    string? Id = null,
    string? Purpose = null,
    IdentityRequestDto? Identity = null,
    string? StartedAt = null,
    string? OriginLessonId = null,
    string? RepeatOf = null,
    string? RepeatReason = null,
    string? CheckRunId = null,
    int? Position = null,
    string? DeliveryId = null,
    EventDto? Event = null,
    string? LessonId = null,
    string? Language = null,
    string? At = null,
    string? CheckId = null,
    int? CheckVersion = null,
    string? SkillId = null,
    IReadOnlyList<RunQuestionDto?>? Questions = null,
    string? RunId = null,
    int? SwitchAt = null,
    string? FinishedAt = null,
    string? EndedAt = null);

/// <summary>An event other than an answer. A <c>reveals</c> the app sends is not read; the service has its own.</summary>
public sealed record EventDto(string? Type, string? Kind = null, int? Step = null, string? Request = null, string? Outcome = null);

public sealed record RunQuestionDto(string? DefinitionId, int Version, string? Seed = null);

/// <summary>A write's ID alone, to name one that cannot be read.</summary>
public sealed record WriteIdDto(string? WriteId);

public sealed record WritesRequestDto(IReadOnlyList<JsonElement>? Writes);

public sealed record WritesResponseDto(IReadOnlyList<string> Applied);

public sealed record SubmissionRequestDto(string? DeliveryId, string? SubmissionId, string? OriginalText);

public sealed record PracticeStateRequestDto(long? BaseSeq, long? UpToSeq, PracticeState? State);

public sealed record CheckResumeRequestDto(long? BaseSeq, long? UpToSeq, CheckResumeState? Resume);

public sealed record SeqDto(long Seq);

/// <summary>The browser's guest record to add to the profile, read by <see cref="MathKX.Profiles.Record.GuestRecord"/>. The answer is its <see cref="ImportResult"/>.</summary>
public sealed record ImportRequestDto(string? WriteId, JsonElement? GuestRecord);
