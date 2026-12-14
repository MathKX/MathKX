namespace MathKX.Profiles.Storage;

/// <summary>A visit in which a lesson's content was shown (specs/007 data-model.md, <c>lesson_views</c>; spec 004).</summary>
public sealed class LessonViewRow
{
    public Guid ProfileId { get; set; }

    /// <summary>The write ID for a view the app wrote.</summary>
    public required string Id { get; set; }

    /// <summary>The order rows were stored in; it orders views with the same time.</summary>
    public long Ordinal { get; set; }

    public required string Provenance { get; set; }

    public required string LessonId { get; set; }

    public required string Language { get; set; }

    public DateTimeOffset At { get; set; }
}
