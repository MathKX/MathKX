using System.Globalization;
using MathKX.Domain.Content;
using MathKX.Domain.Instances;
using MathKX.Domain.Random;
using MathKX.Profiles.Storage;
using Microsoft.EntityFrameworkCore;

namespace MathKX.Profiles.Record;

/// <summary>What the record accepts from the app, and how it writes values back.</summary>
internal static class RecordRules
{
    /// <summary>IDs the app makes are opaque text (R12).</summary>
    public const int MaxIdLength = 64;

    /// <summary>Longer than any answer, so only an accidental paste is refused.</summary>
    public const int MaxTextLength = 1_000;

    public const string Own = "own";

    /// <summary>Done as a guest, and added to the profile afterwards (FR-029).</summary>
    public const string GuestImport = "guest-import";

    public const string Practice = "practice";

    public const string Check = "check";

    public static bool IsId(string? id) => id is { Length: > 0 and <= MaxIdLength } && !id.Any(char.IsControl);

    /// <summary>Typed text as PostgreSQL can hold it: it has no NUL character.</summary>
    public static bool IsText(string? text) => text is { Length: <= MaxTextLength } && !text.Contains('\0', StringComparison.Ordinal);

    /// <summary>A time as the app makes it: UTC, to the millisecond. PostgreSQL's type needs an offset of zero.</summary>
    public static DateTimeOffset Stored(DateTimeOffset time) =>
        new(time.UtcTicks - (time.UtcTicks % TimeSpan.TicksPerMillisecond), TimeSpan.Zero);

    /// <summary>A time sent as text, as it is stored, or <c>null</c> when it is missing or malformed.</summary>
    public static DateTimeOffset? Time(string? text) =>
        DateTimeOffset.TryParse(text, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var time) ? Stored(time) : null;

    /// <summary>JavaScript's <c>toISOString()</c>, which the app compares as text.</summary>
    public static string Wire(DateTimeOffset time) =>
        time.UtcDateTime.ToString("yyyy-MM-dd'T'HH:mm:ss.fff'Z'", CultureInfo.InvariantCulture);

    /// <summary>A delivery's row, without events, with the operands and versions the service resolved.</summary>
    public static DeliveryRow Delivery(Guid profileId, string id, string purpose, string provenance, Instance instance, DateTimeOffset startedAt) => new()
    {
        ProfileId = profileId,
        Id = id,
        Purpose = purpose,
        Provenance = provenance,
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
        StartedAt = startedAt,
        Events = DeliveryEvents.None,
    };

    /// <summary>The question an identity names, or <c>null</c>.</summary>
    public static Instance? Resolve(this InstanceResolver resolver, string definitionId, int version, string? seed)
    {
        Seed? parsed = null;
        if (seed is not null)
        {
            if (!Seed.TryParse(seed, out var value))
            {
                return null;
            }

            parsed = value;
        }

        try
        {
            return resolver.Resolve(new InstanceIdentity(definitionId, version, parsed));
        }
        catch (UnknownDefinitionException)
        {
            return null;
        }
        catch (MissingSeedException)
        {
            return null;
        }
    }

    /// <summary>
    /// The question that was delivered, or <c>null</c> when its identity now resolves to another one. An answer or a step is
    /// never recorded against a question the learner did not see.
    /// </summary>
    public static Instance? Resolve(this InstanceResolver resolver, DeliveryRow delivery) =>
        resolver.Resolve(delivery.DefinitionId, delivery.DefinitionVersion, delivery.Seed) is { } instance
        && (instance.Form, instance.A, instance.B, instance.C, instance.D) == (delivery.Form, delivery.A, delivery.B, delivery.C, delivery.D)
            ? instance
            : null;

    /// <summary>
    /// Takes the profile's row for the rest of the transaction, so changes to one record run one after the other: a retry
    /// that overlaps its first try waits and then finds it applied, and two tabs cannot both start a run or append over
    /// each other. Reads, and sessions being added, do not wait. <c>false</c> when the profile no longer exists.
    /// </summary>
    public static async Task<bool> LockAsync(this ProfilesDbContext db, Guid profileId, CancellationToken cancellationToken)
    {
        var rows = await db.Database
            .SqlQuery<Guid>($"SELECT id AS \"Value\" FROM profiles WHERE id = {profileId} FOR NO KEY UPDATE")
            .ToListAsync(cancellationToken);
        return rows.Count == 1;
    }

    /// <summary>Whether a run's question is the one an instance was resolved from.</summary>
    public static bool IsQuestion(this CheckQuestion question, Instance instance) =>
        question.Definition == instance.Identity.DefinitionId
        && question.Version == instance.Identity.Version
        && question.Seed == instance.Identity.Seed?.Format();
}
