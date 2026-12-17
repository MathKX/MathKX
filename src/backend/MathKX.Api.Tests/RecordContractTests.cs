using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;

namespace MathKX.Api.Tests;

/// <summary>The record's routes as the app uses them (specs/007 contracts/api.md, "The record"; FR-021 to FR-027).</summary>
public sealed class RecordContractTests(ProfilesApiFactory factory) : IClassFixture<ProfilesApiFactory>
{
    private const string At = "2026-12-01T09:00:00.123Z";

    private static readonly object EmptyState = new { helpOpen = false, helpStep = -1, explanationOpen = false, explanationStep = -1 };

    public static TheoryData<string, string> Routes => new()
    {
        { "GET", "/api/profile/record" },
        { "POST", "/api/profile/writes" },
        { "POST", "/api/profile/submissions" },
        { "POST", "/api/profile/imports" },
        { "PUT", "/api/profile/practice-state" },
        { "PUT", "/api/profile/check-runs/r1/resume" },
    };

    [Theory]
    [MemberData(nameof(Routes))]
    public async Task Without_a_session_every_route_answers_signed_out(string method, string path)
    {
        using var client = factory.CreateProfileClient();

        using var response = await client.SendAsync(new HttpMethod(method), path, method == "GET" ? null : new { }, csrf: false);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal("signed-out", await response.CodeAsync());
    }

    [Theory]
    [MemberData(nameof(Routes))]
    public async Task Every_change_needs_the_anti_forgery_header(string method, string path)
    {
        if (method == "GET")
        {
            return;
        }

        using var client = await SignedInAsync();

        using var response = await client.SendAsync(new HttpMethod(method), path, new { }, csrf: false);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("csrf", await response.CodeAsync());
    }

    [Fact]
    public async Task A_new_profiles_record_is_the_apps_empty_one()
    {
        using var client = factory.CreateProfileClient();
        var learnerId = await client.CreateProfileAsync();

        using var response = await client.Http.GetAsync("/api/profile/record");

        Assert.True(response.Headers.CacheControl!.NoStore);
        AssertJson(
            $$"""
            {
              "learnerId": "{{learnerId}}",
              "practiceStateSeq": 0, "skillId": null, "ladder": { "entries": [], "current": null, "pending": null },
              "currentDeliveryId": null, "draft": "", "helpOpen": false, "helpStep": -1, "explanationOpen": false, "explanationStep": -1,
              "shownResult": null, "resumable": null, "session": { "current": [], "last": null },
              "deliveries": [], "lessonViews": [], "checkRuns": []
            }
            """,
            await response.Content.ReadFromJsonAsync<JsonElement>());
    }

    [Fact]
    public async Task The_record_has_the_guest_records_shape()
    {
        using var client = await SignedInAsync();
        var check = await client.Http.GetFromJsonAsync<JsonElement>("/api/checks/numbers.addition.check-within-20/1");
        var questions = check.GetProperty("questions").EnumerateArray()
            .Select(q => new { definitionId = q.GetProperty("definition").GetString(), version = q.GetProperty("version").GetInt32(), seed = q.GetProperty("seed").GetString() })
            .ToArray();
        await WriteAsync(
            client,
            Delivery("d1"),
            new { writeId = "w2", kind = "event", deliveryId = "d1", @event = new { type = "support", kind = "help-step", step = 0, reveals = true } },
            new { writeId = "w3", kind = "lesson-view", lessonId = "number-bonds-to-ten", language = "nb", at = At },
            new { writeId = "w4", kind = "check-run", id = "r1", checkId = "numbers.addition.check-within-20", checkVersion = 1, skillId = "numbers.addition-within-20", questions, startedAt = At },
            new { writeId = "w5", kind = "delivery", id = "q1", purpose = "check", identity = questions[0], startedAt = At, checkRunId = "r1", position = 1 },
            new { writeId = "w6", kind = "check-run-change", runId = "r1", switchAt = 1 });
        using var saved = await client.SendAsync(HttpMethod.Put, "/api/profile/practice-state", new
        {
            baseSeq = 0,
            state = new
            {
                skillId = "numbers.addition-within-20",
                ladder = new { current = new { definition = "numbers.addition.within-10", version = 1 } },
                currentDeliveryId = "d1",
                draft = "4",
                helpOpen = true,
                helpStep = 0,
                explanationOpen = false,
                explanationStep = -1,
                session = new { current = new[] { "d1" } },
            },
        });
        Assert.Equal(HttpStatusCode.OK, saved.StatusCode);

        var record = await client.Http.GetFromJsonAsync<JsonElement>("/api/profile/record");
        var instance = await client.Http.GetFromJsonAsync<JsonElement>("/api/instances/numbers.addition.within-10/1/22");
        var (a, b) = (instance.GetProperty("a").GetInt32(), instance.GetProperty("b").GetInt32());

        Assert.Equal(1, record.GetProperty("practiceStateSeq").GetInt64());
        Assert.Equal("4", record.GetProperty("draft").GetString());
        Assert.NotEmpty(record.GetProperty("ladder").GetProperty("entries").EnumerateArray());
        AssertJson(
            $$$"""
            [{
              "id": "d1",
              "instance": { "definitionId": "numbers.addition.within-10", "version": 1, "seed": "22", "generatorVersion": {{{instance.GetProperty("generator").GetProperty("version")}}},
                "validatorName": "{{{instance.GetProperty("validator").GetProperty("name").GetString()}}}", "validatorVersion": {{{instance.GetProperty("validator").GetProperty("version")}}}, "a": {{{a}}}, "b": {{{b}}} },
              "purpose": "practice", "provenance": "own", "startedAt": "{{{At}}}",
              "events": [{ "type": "support", "kind": "help-step", "step": 0, "reveals": false }]
            }]
            """,
            record.GetProperty("deliveries"));
        AssertJson($$"""[{ "lessonId": "number-bonds-to-ten", "language": "nb", "at": "{{At}}" }]""", record.GetProperty("lessonViews"));

        var run = Assert.Single(record.GetProperty("checkRuns").EnumerateArray());
        Assert.Equal("q1", Assert.Single(run.GetProperty("deliveries").EnumerateArray()).GetProperty("id").GetString());
        Assert.Equal(JsonSerializer.Serialize(questions), JsonSerializer.Serialize(run.GetProperty("questions").EnumerateArray()
            .Select(q => new { definitionId = q.GetProperty("definitionId").GetString(), version = q.GetProperty("version").GetInt32(), seed = q.GetProperty("seed").GetString() })));
        Assert.Equal((1, 1, 0L), (run.GetProperty("position").GetInt32(), run.GetProperty("switchAt").GetInt32(), run.GetProperty("resumeSeq").GetInt64()));
        Assert.Equal(JsonValueKind.Null, run.GetProperty("resume").ValueKind);
        Assert.False(run.TryGetProperty("finishedAt", out _));
        Assert.False(run.TryGetProperty("endedAt", out _));
    }

    [Fact]
    public async Task An_answer_is_validated_and_recorded_as_a_guests_is_and_a_retry_stores_it_once()
    {
        using var client = await SignedInAsync();
        await WriteAsync(client, Delivery("d1"));
        var answer = new { deliveryId = "d1", submissionId = "s1", originalText = "99" };

        using var first = await client.PostAsync("/api/profile/submissions", answer);
        using var retry = await client.PostAsync("/api/profile/submissions", answer);
        using var guest = await client.Http.PostAsJsonAsync("/api/validations", new
        {
            identity = new { definitionId = "numbers.addition.within-10", version = 1, seed = "22" },
            artifact = new { kind = "integer", originalText = "99" },
            submissionId = "s1",
        });

        Assert.Equal(HttpStatusCode.OK, first.StatusCode);
        Assert.Equal(HttpStatusCode.OK, retry.StatusCode);
        var asGuest = await guest.Content.ReadAsStringAsync();
        AssertJson(asGuest, await first.Content.ReadFromJsonAsync<JsonElement>());
        AssertJson(asGuest, await retry.Content.ReadFromJsonAsync<JsonElement>());
        var record = await client.Http.GetFromJsonAsync<JsonElement>("/api/profile/record");
        var happened = Assert.Single(record.GetProperty("deliveries")[0].GetProperty("events").EnumerateArray());
        Assert.Equal(("submission", "s1", "99", 99), (
            happened.GetProperty("type").GetString(),
            happened.GetProperty("submissionId").GetString(),
            happened.GetProperty("originalText").GetString(),
            happened.GetProperty("value").GetInt32()));
    }

    [Fact]
    public async Task Another_profiles_delivery_is_refused_as_unknown()
    {
        using var owner = await SignedInAsync();
        using var other = await SignedInAsync();
        await WriteAsync(owner, Delivery("d1"));

        using var answer = await other.PostAsync("/api/profile/submissions", new { deliveryId = "d1", submissionId = "s1", originalText = "3" });
        using var write = await PostWritesAsync(other, new { writeId = "w1", kind = "event", deliveryId = "d1", @event = new { type = "ended" } });

        Assert.Equal(HttpStatusCode.UnprocessableEntity, answer.StatusCode);
        Assert.Equal("unknown-delivery", await answer.CodeAsync());
        Assert.Equal(HttpStatusCode.UnprocessableEntity, write.StatusCode);
        Assert.Equal("unknown-delivery", await write.CodeAsync());
        Assert.Empty((await other.Http.GetFromJsonAsync<JsonElement>("/api/profile/record")).GetProperty("deliveries").EnumerateArray());
    }

    [Fact]
    public async Task A_refused_write_is_named_and_nothing_in_its_batch_is_applied()
    {
        using var client = await SignedInAsync();

        object[] refused =
        [
            new { writeId = "bad", kind = "delivery", id = "d2", purpose = "practice", identity = new { definitionId = "no.such", version = 1 }, startedAt = At },
            new { writeId = "bad", kind = "delivery", id = "d2", purpose = "practice", identity = new { definitionId = "numbers.addition.within-10", version = 1, seed = "22" }, startedAt = "yesterday" },
            new { writeId = "bad", kind = "check-run-change", runId = "r1", finishedAt = "soon" },
            new { writeId = "bad", kind = "event", deliveryId = "d1", @event = new { type = "submission", submissionId = "s1", originalText = "3", status = "correct" } },
            new { writeId = "bad", kind = "no-such-kind" },
            new { writeId = "bad", kind = "check-run-change", runId = "r1", position = "two" },
            new { writeId = "bad", kind = "event", deliveryId = "d1", @event = "ended" },
        ];
        foreach (var write in refused)
        {
            using var response = await PostWritesAsync(client, Delivery("d1"), write);

            Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
            Assert.Equal("bad", (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("writeId").GetString());
        }

        Assert.Empty((await client.Http.GetFromJsonAsync<JsonElement>("/api/profile/record")).GetProperty("deliveries").EnumerateArray());
    }

    [Fact]
    public async Task A_batch_has_at_most_fifty_writes()
    {
        using var client = await SignedInAsync();
        var views = Enumerable.Range(0, 51)
            .Select(n => (object)new { writeId = $"v{n}", kind = "lesson-view", lessonId = "number-bonds-to-ten", language = "en", at = At })
            .ToArray();

        using var tooMany = await PostWritesAsync(client, views);
        using var most = await PostWritesAsync(client, views[..50]);
        using var none = await client.PostAsync("/api/profile/writes", new { });

        Assert.Equal((HttpStatusCode.BadRequest, "invalid-writes"), (tooMany.StatusCode, await tooMany.CodeAsync()));
        Assert.Equal(HttpStatusCode.BadRequest, none.StatusCode);
        Assert.Equal(50, (await most.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("applied").GetArrayLength());
    }

    [Theory]
    [InlineData("practice-state", "state")]
    [InlineData("check-runs/r1/resume", "resume")]
    public async Task A_state_saved_on_an_older_number_is_refused_with_the_stored_one(string path, string field)
    {
        using var client = await SignedInAsync();
        var check = await client.Http.GetFromJsonAsync<JsonElement>("/api/checks/numbers.addition.check-within-20/1");
        var questions = check.GetProperty("questions").EnumerateArray()
            .Select(q => new { definitionId = q.GetProperty("definition").GetString(), version = 1, seed = q.GetProperty("seed").GetString() });
        await WriteAsync(client, new { writeId = "w1", kind = "check-run", id = "r1", checkId = "numbers.addition.check-within-20", checkVersion = 1, skillId = "numbers.addition-within-20", questions, startedAt = At });
        var state = field == "state" ? EmptyState : new { position = 1, draft = "4", helpOpen = false, helpStep = -1, explanationOpen = false, explanationStep = -1 };

        using var kept = await SaveAsync(0);
        using var stale = await SaveAsync(0);
        using var next = await SaveAsync(1);
        using var without = await client.SendAsync(HttpMethod.Put, $"/api/profile/{path}", new Dictionary<string, object> { [field] = state });

        Assert.Equal((HttpStatusCode.OK, 1), (kept.StatusCode, await SeqAsync(kept)));
        Assert.Equal((HttpStatusCode.Conflict, 1), (stale.StatusCode, await SeqAsync(stale)));
        Assert.Equal((HttpStatusCode.OK, 2), (next.StatusCode, await SeqAsync(next)));
        Assert.Equal((HttpStatusCode.UnprocessableEntity, "invalid-state"), (without.StatusCode, await without.CodeAsync()));

        // A save without its state clears nothing.
        using var empty = await client.SendAsync(HttpMethod.Put, $"/api/profile/{path}", new { baseSeq = 2 });
        Assert.Equal((HttpStatusCode.UnprocessableEntity, "invalid-state"), (empty.StatusCode, await empty.CodeAsync()));
        using var unchanged = await SaveAsync(2);
        Assert.Equal(3, await SeqAsync(unchanged));

        // The last save of a page that closes names every number the stored one can be.
        using var last = await client.SendAsync(HttpMethod.Put, $"/api/profile/{path}", new Dictionary<string, object> { ["baseSeq"] = 2, ["upToSeq"] = 3, [field] = state });
        Assert.Equal((HttpStatusCode.OK, 4), (last.StatusCode, await SeqAsync(last)));

        Task<HttpResponseMessage> SaveAsync(int baseSeq) =>
            client.SendAsync(HttpMethod.Put, $"/api/profile/{path}", new Dictionary<string, object> { ["baseSeq"] = baseSeq, [field] = state });
    }

    [Fact]
    public async Task The_record_comes_back_after_signing_out_and_in_and_belongs_to_one_profile()
    {
        using var client = factory.CreateProfileClient();
        var learnerId = await client.CreateProfileAsync();
        await WriteAsync(client, Delivery("d1"));
        using (await client.SignOutAsync())
        {
        }

        using var gone = await client.Http.GetAsync("/api/profile/record");
        Assert.Equal(HttpStatusCode.Unauthorized, gone.StatusCode);

        using var elsewhere = factory.CreateProfileClient();
        using (await elsewhere.SignInAsync(learnerId, ProfileClient.Password))
        {
        }

        var record = await elsewhere.Http.GetFromJsonAsync<JsonElement>("/api/profile/record");
        Assert.Equal("d1", Assert.Single(record.GetProperty("deliveries").EnumerateArray()).GetProperty("id").GetString());
    }

    [Fact]
    public async Task A_guests_answer_is_not_stored_even_while_signed_in()
    {
        using var client = await SignedInAsync();
        var before = await factory.ReadAsync(db => db.AppliedWrites.CountAsync());

        using var response = await client.Http.PostAsJsonAsync("/api/validations", new
        {
            identity = new { definitionId = "numbers.addition.within-10", version = 1, seed = "22" },
            artifact = new { kind = "integer", originalText = "3" },
            submissionId = "guest",
        });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Empty((await client.Http.GetFromJsonAsync<JsonElement>("/api/profile/record")).GetProperty("deliveries").EnumerateArray());
        Assert.Equal(before, await factory.ReadAsync(db => db.AppliedWrites.CountAsync()));
    }

    private static object Delivery(string id) => new
    {
        writeId = "w-" + id,
        kind = "delivery",
        id,
        purpose = "practice",
        identity = new { definitionId = "numbers.addition.within-10", version = 1, seed = "22" },
        startedAt = At,
        a = 1_000, // what the app says the operands are is not read
        b = 1_000,
    };

    private static void AssertJson(string expected, JsonElement actual) =>
        Assert.True(JsonElement.DeepEquals(JsonDocument.Parse(expected).RootElement, actual), $"{actual.GetRawText()} is not {expected}");

    private static async Task<int> SeqAsync(HttpResponseMessage response) =>
        (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("seq").GetInt32();

    private static Task<HttpResponseMessage> PostWritesAsync(ProfileClient client, params object[] writes) =>
        client.PostAsync("/api/profile/writes", new { writes });

    private static async Task WriteAsync(ProfileClient client, params object[] writes)
    {
        using var response = await PostWritesAsync(client, writes);
        Assert.True(response.StatusCode == HttpStatusCode.OK, await response.Content.ReadAsStringAsync());
    }

    private async Task<ProfileClient> SignedInAsync()
    {
        var client = factory.CreateProfileClient();
        await client.CreateProfileAsync();
        return client;
    }
}
