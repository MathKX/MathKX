using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace MathKX.Api.Tests;

/// <summary>A question's identity as a guest record and a check run name it.</summary>
internal sealed record GuestIdentity(string DefinitionId, int Version, string Seed);

/// <summary>Guest records as the app keeps them (<c>PersistedState</c> in <c>store.tsx</c>), to send as imports.</summary>
internal static class GuestRecords
{
    public const string Addition = "numbers.addition-within-20";
    public const string Within10 = "numbers.addition.within-10";
    public const string Check = "numbers.addition.check-within-20";

    public static string At(int minute) => $"2026-12-01T09:{minute:00}:00.123Z";

    public static JsonObject Guest(
        JsonNode?[]? deliveries = null,
        JsonNode?[]? views = null,
        JsonNode?[]? runs = null,
        string? current = null,
        string draft = "") => new()
    {
        ["skillId"] = Addition,
        ["ladder"] = new JsonObject { ["current"] = new JsonObject { ["definition"] = Within10, ["version"] = 1 }, ["pending"] = null },
        ["deliveries"] = ListOf(deliveries),
        ["currentDeliveryId"] = current,
        ["draft"] = draft,
        ["helpOpen"] = false,
        ["helpStep"] = -1,
        ["explanationOpen"] = false,
        ["explanationStep"] = -1,
        ["result"] = null,
        ["resumable"] = null,
        ["lessonViews"] = ListOf(views),
        ["session"] = new JsonObject { ["current"] = current is null ? new JsonArray() : new JsonArray(current), ["last"] = null },
        ["checkRuns"] = ListOf(runs),
    };

    /// <summary>A delivered practice question without events, and its sum. What it says of versions and provenance is made up.</summary>
    public static async Task<(JsonObject Delivery, int Sum)> QuestionAsync(this ProfileClient client, string id, string seed, int minute, string definition = Within10)
    {
        var instance = await client.Http.GetFromJsonAsync<JsonObject>($"/api/instances/{definition}/1/{seed}");
        var (a, b) = ((int)instance!["a"]!, (int)instance["b"]!);
        var delivery = new JsonObject
        {
            ["id"] = id,
            ["instance"] = new JsonObject
            {
                ["definitionId"] = definition,
                ["version"] = 1,
                ["seed"] = seed,
                ["generatorVersion"] = 99,
                ["validatorName"] = "made-up",
                ["validatorVersion"] = 99,
                ["a"] = a,
                ["b"] = b,
            },
            ["purpose"] = "practice",
            ["provenance"] = "own",
            ["startedAt"] = At(minute),
            ["events"] = new JsonArray(),
        };
        return (delivery, a + b);
    }

    public static JsonObject Answer(string id, string text, string status) =>
        new() { ["type"] = "submission", ["submissionId"] = id, ["originalText"] = text, ["value"] = 1, ["status"] = status, ["code"] = "made-up" };

    public static JsonObject Step(int step, bool reveals) =>
        new() { ["type"] = "support", ["kind"] = "explanation-step", ["step"] = step, ["reveals"] = reveals };

    public static JsonObject View(string lesson, int minute, string language = "nb") =>
        new() { ["lessonId"] = lesson, ["language"] = language, ["at"] = At(minute) };

    public static async Task<GuestIdentity[]> CheckQuestionsAsync(this ProfileClient client)
    {
        var check = await client.Http.GetFromJsonAsync<JsonElement>($"/api/checks/{Check}/1");
        return check.GetProperty("questions").EnumerateArray()
            .Select(q => new GuestIdentity(q.GetProperty("definition").GetString()!, q.GetProperty("version").GetInt32(), q.GetProperty("seed").GetString()!))
            .ToArray();
    }

    /// <summary>An unfinished run in its independent part: so many questions answered right, and the next one on screen.</summary>
    public static async Task<JsonObject> RunAsync(this ProfileClient client, string id, int minute, int answers)
    {
        var questions = await client.CheckQuestionsAsync();
        var reached = new JsonArray();
        for (var i = 0; i <= answers; i++)
        {
            var (delivery, sum) = await client.QuestionAsync($"{id}-{i + 1}", questions[i].Seed, minute, questions[i].DefinitionId);
            delivery["purpose"] = "check";
            delivery["events"] = i < answers ? new JsonArray(Answer($"{id}-s{i + 1}", $"{sum}", "correct")) : new JsonArray();
            reached.Add((JsonNode)delivery);
        }

        return new JsonObject
        {
            ["id"] = id,
            ["checkId"] = Check,
            ["checkVersion"] = 1,
            ["skillId"] = Addition,
            ["questions"] = JsonSerializer.SerializeToNode(questions, JsonSerializerOptions.Web),
            ["deliveries"] = reached,
            ["position"] = answers + 1,
            ["switchAt"] = null,
            ["startedAt"] = At(minute),
            ["resume"] = null,
        };
    }

    private static JsonArray ListOf(JsonNode?[]? items) => new((items ?? []).Select(item => item?.DeepClone()).ToArray());
}
