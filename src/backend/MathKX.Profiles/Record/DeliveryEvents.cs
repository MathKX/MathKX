using System.Text.Json;
using System.Text.Json.Nodes;
using MathKX.Domain.Content;
using MathKX.Profiles.Storage;

namespace MathKX.Profiles.Record;

/// <summary>A delivery's events as stored: the guest record's <c>Event</c> shape, with two fields of the service's own.</summary>
internal static class DeliveryEvents
{
    public const string None = "[]";

    /// <summary>The write that recorded the event.</summary>
    public const string WriteId = "writeId";

    /// <summary>The full validation response, on a submission or input guidance (ADR 0008).</summary>
    public const string Response = "response";

    public static string Append(string events, JsonObject happened)
    {
        var list = JsonNode.Parse(events)!.AsArray();
        list.Add(happened);
        return list.ToJsonString();
    }

    public static string Append(string events, JsonArray later)
    {
        var list = JsonNode.Parse(events)!.AsArray();
        foreach (var happened in later)
        {
            list.Add(happened!.DeepClone());
        }

        return list.ToJsonString();
    }

    /// <summary>Whether a check's question is answered: a submission, or skipped (spec 006 data-model.md "Answered").</summary>
    public static bool HasAnswer(string events) =>
        JsonNode.Parse(events)!.AsArray().Any(e => (string?)e!["type"] is "submission" or "skipped");

    /// <summary>Whether practice's question is still in progress: neither solved nor skipped.</summary>
    public static bool IsOpen(string events) =>
        !JsonNode.Parse(events)!.AsArray().Any(e => (string?)e!["type"] == "skipped" || (string?)e["status"] == "correct");

    /// <summary>How many events there are, or how many before the first answer.</summary>
    public static int Count(string events, bool untilAnswered)
    {
        var list = JsonNode.Parse(events)!.AsArray();
        return untilAnswered ? list.TakeWhile(e => (string?)e!["type"] is not ("submission" or "skipped")).Count() : list.Count;
    }

    /// <summary>
    /// What <paramref name="sent"/> has after everything in <paramref name="stored"/>: empty when there is nothing new, and
    /// <c>null</c> when each has something the other does not.
    /// </summary>
    public static JsonArray? Later(string stored, string sent)
    {
        var (before, now) = (ForApp(stored), ForApp(sent));
        var same = before.Zip(now).TakeWhile(pair => JsonNode.DeepEquals(pair.First, pair.Second)).Count();
        if (same < before.Count && same < now.Count)
        {
            return null;
        }

        return new JsonArray(JsonNode.Parse(sent)!.AsArray().Skip(same).Select(e => e!.DeepClone()).ToArray());
    }

    /// <summary>The stored response to a submission or input guidance, or <c>null</c>.</summary>
    public static JsonObject? ResponseTo(string events, string submissionId) =>
        JsonNode.Parse(events)!.AsArray()
            .Select(e => e!.AsObject())
            .FirstOrDefault(e => (string?)e["submissionId"] == submissionId)?[Response]?.DeepClone().AsObject();

    /// <summary>The events as the app knows them, without the service's own fields.</summary>
    public static JsonArray ForApp(string events)
    {
        var list = JsonNode.Parse(events)!.AsArray();
        foreach (var happened in list)
        {
            happened!.AsObject().Remove(WriteId);
            happened.AsObject().Remove(Response);
        }

        return list;
    }
}

/// <summary>A run's copy of its check's questions, in the guest record's shape: identities, never operands.</summary>
internal static class RunQuestions
{
    private sealed record Stored(string DefinitionId, int Version, string? Seed);

    public static string Write(IReadOnlyList<CheckQuestion> questions)
    {
        var list = new JsonArray();
        foreach (var question in questions)
        {
            var item = new JsonObject { ["definitionId"] = question.Definition, ["version"] = question.Version };
            if (question.Seed is not null)
            {
                item["seed"] = question.Seed;
            }

            list.Add(item);
        }

        return list.ToJsonString();
    }

    public static IReadOnlyList<CheckQuestion> Read(string questions) =>
        JsonSerializer.Deserialize<List<Stored>>(questions, JsonSerializerOptions.Web)!
            .Select(q => new CheckQuestion(q.DefinitionId, q.Version, q.Seed))
            .ToList();

    /// <summary>To the next question, or to the finish after the last one. What was on screen belonged to the question left.</summary>
    public static void MoveOn(CheckRunRow run, DateTimeOffset now)
    {
        run.Resume = null;
        if (run.Position < Read(run.Questions).Count)
        {
            run.Position++;
        }
        else
        {
            run.FinishedAt = now;
        }
    }
}
