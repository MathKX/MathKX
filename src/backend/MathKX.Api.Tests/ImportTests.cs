using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.EntityFrameworkCore;
using static MathKX.Api.Tests.GuestRecords;

namespace MathKX.Api.Tests;

/// <summary>Guest work added to a profile (specs/007 US4, FR-028 to FR-030, SC-004, research R12; contracts/api.md).</summary>
public sealed class ImportTests(ProfilesApiFactory factory) : IClassFixture<ProfilesApiFactory>
{
    private const string Lesson = "number-bonds-to-ten";

    [Fact]
    public async Task A_forged_result_is_replaced_by_the_services_own()
    {
        using var client = await SignedInAsync();
        var (question, sum) = await client.QuestionAsync("d1", "22", 0);
        question["events"] = new JsonArray(
            Answer("s1", $"{sum + 1}", "correct"),
            Answer("s2", "seven", "correct"),
            Answer("s3", $"{sum}", "incorrect"),
            new JsonObject { ["type"] = "input-guidance", ["submissionId"] = "s4", ["originalText"] = $"{sum}", ["code"] = "made-up" });

        Assert.Equal((1, 0), await ImportAsync(client, Guest(deliveries: [question])));

        var delivery = Assert.Single(Items(await RecordAsync(client), "deliveries"));
        var events = delivery["events"]!.AsArray();
        Assert.Equal(["incorrect", null, "correct", "correct"], events.Select(e => (string?)e!["status"]));
        Assert.Equal(["submission", "input-guidance", "submission", "submission"], events.Select(e => (string?)e!["type"]));
        Assert.Equal([$"{sum + 1}", "seven", $"{sum}", $"{sum}"], events.Select(e => (string?)e!["originalText"]));
        Assert.DoesNotContain("made-up", delivery.ToJsonString(), StringComparison.Ordinal);
        Assert.Equal("guest-import", (string?)delivery["provenance"]);
    }

    [Fact]
    public async Task A_number_with_a_minus_sign_keeps_the_guidance_it_got_at_the_time()
    {
        using var client = await SignedInAsync();
        var (question, sum) = await client.QuestionAsync("d1", "22", 0);
        JsonObject Guided(string id, string text) => new() { ["type"] = "input-guidance", ["submissionId"] = id, ["originalText"] = text, ["code"] = "invalid.notAnInteger" };
        question["events"] = new JsonArray(Guided("s1", "−2"), Guided("s2", "–2"), Answer("s3", "−2", "incorrect"), Answer("s4", $"{sum}", "correct"));

        Assert.Equal((1, 0), await ImportAsync(client, Guest(deliveries: [question])));

        var events = Assert.Single(Items(await RecordAsync(client), "deliveries"))["events"]!.AsArray();
        Assert.Equal(["input-guidance", "input-guidance", "submission", "submission"], events.Select(e => (string?)e!["type"]));
        Assert.Equal(["invalid.notAnInteger", "invalid.notAnInteger"], events.Take(2).Select(e => (string?)e!["code"]));
        Assert.Equal([null, null, "incorrect", "correct"], events.Select(e => (string?)e!["status"]));
    }

    [Fact]
    public async Task A_number_with_spaces_between_its_thousands_keeps_the_guidance_it_got_at_the_time() // PR 169 review
    {
        using var client = await SignedInAsync();
        var (question, _) = await client.QuestionAsync("d1", "22", 0);
        question["events"] = new JsonArray(
            new JsonObject { ["type"] = "input-guidance", ["submissionId"] = "s1", ["originalText"] = "4 500", ["code"] = "invalid.notAnInteger" },
            Answer("s2", "4 500", "incorrect"));

        Assert.Equal((1, 0), await ImportAsync(client, Guest(deliveries: [question])));

        var events = Assert.Single(Items(await RecordAsync(client), "deliveries"))["events"]!.AsArray();
        Assert.Equal(["input-guidance", "submission"], events.Select(e => (string?)e!["type"]));
        Assert.Equal([null, "incorrect"], events.Select(e => (string?)e!["status"]));
    }

    [Fact]
    public async Task Whether_a_step_reveals_the_answer_is_the_services_own()
    {
        using var client = await SignedInAsync();
        var (question, _) = await client.QuestionAsync("d1", "22", 0);
        var first = await client.Http.GetFromJsonAsync<JsonElement>($"/api/instances/{Within10}/1/22/steps/explanation/0");
        var last = first.GetProperty("count").GetInt32() - 1;
        question["events"] = new JsonArray(Step(0, reveals: true), Step(last, reveals: false), Step(last + 1, reveals: false), Step(-1, reveals: false));

        await ImportAsync(client, Guest(deliveries: [question]));

        var events = Assert.Single(Items(await RecordAsync(client), "deliveries"))["events"]!.AsArray();
        Assert.Equal([(0, false), (last, true)], events.Select(e => ((int)e!["step"]!, (bool)e["reveals"]!)));
    }

    [Fact]
    public async Task What_cannot_be_placed_is_left_out_and_counted()
    {
        using var client = await SignedInAsync();
        var (good, _) = await client.QuestionAsync("good", "22", 0);
        var (unknown, _) = await client.QuestionAsync("unknown", "22", 1);
        unknown["instance"]!["definitionId"] = "numbers.addition.no-such";
        var (seedless, _) = await client.QuestionAsync("seedless", "22", 2);
        seedless["instance"]!.AsObject().Remove("seed");
        var (other, _) = await client.QuestionAsync("other", "22", 3);
        other["instance"]!["a"] = 99; // not the question its identity gives now
        var (partial, _) = await client.QuestionAsync("partial", "22", 3);
        partial["instance"]!.AsObject().Remove("a");
        partial["instance"]!["b"] = 99;
        var (timeless, _) = await client.QuestionAsync("timeless", "22", 4);
        timeless["startedAt"] = "yesterday";
        var (twin, _) = await client.QuestionAsync("good", "23", 5);
        var run = await client.RunAsync("r1", 6, answers: 1);
        run["questions"]!.AsArray().RemoveAt(0);
        var guest = Guest(
            deliveries: [good, unknown, seedless, other, partial, timeless, twin, 7, null],
            views: [View(Lesson, 0), View("no-such-lesson", 0), new JsonObject { ["lessonId"] = 3 }],
            runs: [run, "nonsense"]);

        Assert.Equal((2, 12), await ImportAsync(client, guest));

        var record = await RecordAsync(client);
        Assert.Equal("good", (string?)Assert.Single(Items(record, "deliveries"))["id"]);
        Assert.Single(Items(record, "lessonViews"));
        Assert.Empty(Items(record, "checkRuns"));
    }

    [Fact]
    public async Task An_event_that_cannot_be_placed_is_dropped_and_the_order_is_kept()
    {
        using var client = await SignedInAsync();
        var (question, sum) = await client.QuestionAsync("d1", "22", 0);
        question["events"] = new JsonArray(
            new JsonObject { ["type"] = "support", ["kind"] = "visual-help-opened" },
            new JsonObject { ["type"] = "support", ["kind"] = "telepathy" },
            new JsonObject { ["type"] = "won" },
            new JsonObject { ["type"] = 4 },
            "nonsense",
            Answer("s0", "4\0", "correct"),
            Answer("s1", $"{sum + 1}", "incorrect"),
            Answer("s1", $"{sum}", "correct"),
            new JsonObject { ["type"] = "challenge-request", ["request"] = "harder", ["outcome"] = "requested" },
            new JsonObject { ["type"] = "ended" });

        Assert.Equal((1, 0), await ImportAsync(client, Guest(deliveries: [question])));

        var events = Assert.Single(Items(await RecordAsync(client), "deliveries"))["events"]!.AsArray();
        Assert.Equal(["support", "submission", "challenge-request", "ended"], events.Select(e => (string?)e!["type"]));
        Assert.Equal("incorrect", (string?)events[1]!["status"]);
    }

    [Fact]
    public async Task Every_row_is_marked_as_guest_work_and_each_lesson_view_gets_its_own()
    {
        using var client = await SignedInAsync();
        var (question, _) = await client.QuestionAsync("d1", "22", 0);
        var run = await client.RunAsync("r1", 1, answers: 2);

        Assert.Equal((5, 0), await ImportAsync(client, Guest([question], [View(Lesson, 3), View(Lesson, 2), View(Lesson, 2, "en")], [run])));

        var profile = await ProfileIdAsync(client);
        Assert.Equal(["guest-import"], await factory.ReadAsync(db => db.Deliveries.Where(d => d.ProfileId == profile).Select(d => d.Provenance).Distinct().ToListAsync()));
        Assert.Equal(["guest-import"], await factory.ReadAsync(db => db.CheckRuns.Where(r => r.ProfileId == profile).Select(r => r.Provenance).Distinct().ToListAsync()));
        Assert.Equal(["guest-import"], await factory.ReadAsync(db => db.LessonViews.Where(v => v.ProfileId == profile).Select(v => v.Provenance).Distinct().ToListAsync()));

        // By time, and two with the same time as the guest record had them.
        var views = Items(await RecordAsync(client), "lessonViews");
        Assert.Equal([(At(2), "nb"), (At(2), "en"), (At(3), "nb")], views.Select(v => ((string)v["at"]!, (string)v["language"]!)));
    }

    [Fact]
    public async Task A_retry_returns_the_stored_answer_and_adds_nothing()
    {
        using var client = await SignedInAsync();
        var (question, _) = await client.QuestionAsync("d1", "22", 0);
        var guest = Guest(deliveries: [question, 7], views: [View(Lesson, 0)]);
        Assert.Equal((2, 1), await ImportAsync(client, guest, "w1"));
        var before = await RecordAsync(client);

        Assert.Equal((2, 1), await ImportAsync(client, guest, "w1"));
        Assert.Equal((2, 1), await ImportAsync(client, Guest(), "w1"));

        Assert.Equal(before.ToJsonString(), (await RecordAsync(client)).ToJsonString());
    }

    /// <summary>The answer was lost and the page closed, so the app no longer has the write ID.</summary>
    [Fact]
    public async Task The_same_guest_record_sent_again_with_another_write_ID_adds_nothing()
    {
        using var client = await SignedInAsync();
        var (question, _) = await client.QuestionAsync("d1", "22", 0);
        var guest = Guest([question], [View(Lesson, 0)], [await client.RunAsync("r1", 1, answers: 2)], current: "d1", draft: "4");
        Assert.Equal((3, 0), await ImportAsync(client, guest));
        var before = await RecordAsync(client);

        Assert.Equal((0, 0), await ImportAsync(client, guest));

        Assert.Equal(before.ToJsonString(), (await RecordAsync(client)).ToJsonString());
    }

    /// <summary>The answer to the first import was lost, and the learner went on as a guest before adding the work again.</summary>
    [Fact]
    public async Task What_the_guest_has_done_since_an_earlier_import_is_added_to_it()
    {
        using var client = await SignedInAsync();
        var (question, sum) = await client.QuestionAsync("d1", "22", 0);
        question["events"] = new JsonArray(Answer("s1", $"{sum + 1}", "incorrect"), Step(0, reveals: false));
        var run = await client.RunAsync("r1", 1, answers: 1);
        Assert.Equal((2, 0), await ImportAsync(client, Guest([question], runs: [run], current: "d1", draft: "4")));

        question["events"]!.AsArray().Add((JsonNode)Answer("s2", $"{sum}", "incorrect"));
        var guest = Guest([question], runs: [await client.RunAsync("r1", 1, answers: 3)], current: "d1");
        guest["result"] = new JsonObject { ["submissionId"] = "s2" };
        Assert.Equal((2, 0), await ImportAsync(client, guest));
        var record = await RecordAsync(client);

        Assert.Equal(["submission", "support", "submission"], Events(record, "d1").Select(e => (string?)e!["type"]));
        Assert.Equal("correct", (string?)Events(record, "d1")[2]!["status"]);
        Assert.Equal(("d1", "correct"), ((string?)record["currentDeliveryId"], (string?)record["shownResult"]!["status"]));
        Assert.Equal(["d1"], record["session"]!["current"]!.AsArray().Select(id => (string?)id));
        var imported = Assert.Single(Items(record, "checkRuns"));
        Assert.Equal((4, 4), ((int)imported["position"]!, imported["deliveries"]!.AsArray().Count));
        Assert.Equal([1, 1, 1, 0], imported["deliveries"]!.AsArray().Select(d => d!["events"]!.AsArray().Count));

        Assert.Equal((0, 0), await ImportAsync(client, guest));
        Assert.Equal(record.ToJsonString(), (await RecordAsync(client)).ToJsonString());
    }

    [Fact]
    public async Task A_session_finished_since_an_earlier_import_has_the_questions_of_both()
    {
        using var client = await SignedInAsync();
        var (first, sum) = await client.QuestionAsync("d1", "22", 0);
        first["events"] = new JsonArray(Answer("s1", $"{sum}", "correct"));
        await ImportAsync(client, Guest([first], current: "d1"));
        var (second, _) = await client.QuestionAsync("d2", "23", 1);
        second["events"] = new JsonArray(Answer("s2", "1", "incorrect"));
        var guest = Guest([first, second]);
        guest["session"] = new JsonObject
        {
            ["current"] = new JsonArray(),
            ["last"] = new JsonObject { ["finishedAt"] = At(2), ["questions"] = new JsonArray(new JsonObject { ["id"] = "d1" }, new JsonObject { ["id"] = "d2" }) },
        };

        Assert.Equal((1, 0), await ImportAsync(client, guest));

        var session = (await RecordAsync(client))["session"]!;
        Assert.Empty(session["current"]!.AsArray());
        Assert.Equal(["d1", "d2"], session["last"]!["questions"]!.AsArray().Select(q => (string?)q!["id"]));
    }

    /// <summary>Both the profile and the guest went on from the first import, so the learner is told that one was not added.</summary>
    [Fact]
    public async Task Work_that_the_profile_has_gone_on_with_in_its_own_way_is_left_out_and_counted()
    {
        using var client = await SignedInAsync();
        var (question, sum) = await client.QuestionAsync("d1", "22", 0);
        Assert.Equal((2, 0), await ImportAsync(client, Guest([question], runs: [await client.RunAsync("r1", 1, answers: 1)], current: "d1")));
        await SubmitAsync(client, "d1", "own-answer");
        await SubmitAsync(client, "r1-2", "own-check-answer");
        var before = await RecordAsync(client);

        question["events"] = new JsonArray(Answer("s1", $"{sum}", "correct"));
        Assert.Equal((0, 2), await ImportAsync(client, Guest([question], runs: [await client.RunAsync("r1", 1, answers: 2)], current: "d1")));

        Assert.Equal(before.ToJsonString(), (await RecordAsync(client)).ToJsonString());

        // And what the guest record had from the start is still there, behind the profile's own answers.
        question["events"] = new JsonArray();
        Assert.Equal((0, 0), await ImportAsync(client, Guest([question], runs: [await client.RunAsync("r1", 1, answers: 1)], current: "d1")));
    }

    [Fact]
    public async Task A_check_the_import_ended_takes_nothing_more()
    {
        using var client = await SignedInAsync();
        var questions = await client.CheckQuestionsAsync();
        await WriteAsync(client, new { writeId = "w1", kind = "check-run", id = "own", checkId = Check, checkVersion = 1, skillId = Addition, questions, startedAt = At(20) });
        Assert.Equal((1, 0), await ImportAsync(client, Guest(runs: [await client.RunAsync("r1", 1, answers: 1)])));

        Assert.Equal((0, 1), await ImportAsync(client, Guest(runs: [await client.RunAsync("r1", 1, answers: 2)])));

        var run = Items(await RecordAsync(client), "checkRuns").Single(r => (string?)r["id"] == "r1");
        Assert.Equal((2, At(20)), ((int)run["position"]!, (string?)run["endedAt"]));
    }

    [Fact]
    public async Task Two_tabs_adding_the_same_guest_record_at_once_add_it_once()
    {
        using var client = await SignedInAsync();
        var (question, _) = await client.QuestionAsync("d1", "22", 0);
        var guest = Guest([question], [View(Lesson, 0)], [await client.RunAsync("r1", 1, answers: 2)]);
        await client.GetSessionAsync();

        var results = await Task.WhenAll(Enumerable.Range(0, 4).Select(_ => ImportAsync(client, guest)));

        Assert.Equal([(0, 0), (0, 0), (0, 0), (3, 0)], results.Order());
        var record = await RecordAsync(client);
        Assert.Equal((1, 1, 1), (Items(record, "deliveries").Count, Items(record, "lessonViews").Count, Items(record, "checkRuns").Count));
    }

    [Fact]
    public async Task An_import_with_a_write_ID_used_for_something_else_is_refused()
    {
        using var client = await SignedInAsync();
        await WriteAsync(client, new { writeId = "w1", kind = "lesson-view", lessonId = Lesson, language = "nb", at = At(0) });

        using var response = await PostAsync(client, Guest(), "w1");

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
        Assert.Equal("id-used", await response.CodeAsync());
    }

    [Theory]
    [InlineData("deliveries", 5_001)]
    [InlineData("lessonViews", 5_001)]
    [InlineData("checkRuns", 501)]
    public async Task A_record_with_too_many_items_is_refused_whole(string list, int count)
    {
        using var client = await SignedInAsync();
        var guest = Guest(views: [View(Lesson, 0)]);
        guest[list] = Empties(count);

        using var response = await PostAsync(client, guest);

        Assert.Equal(HttpStatusCode.RequestEntityTooLarge, response.StatusCode);
        Assert.Equal("import-too-large", await response.CodeAsync());
        Assert.Empty(Items(await RecordAsync(client), "lessonViews"));
    }

    [Fact]
    public async Task A_checks_questions_count_towards_the_cap()
    {
        using var client = await SignedInAsync();

        using var response = await PostAsync(client, Guest(runs: [new JsonObject { ["deliveries"] = Empties(5_001) }]));

        Assert.Equal("import-too-large", await response.CodeAsync());
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task A_body_over_2_MiB_is_refused(bool withLength)
    {
        using var client = await SignedInAsync();
        var body = JsonSerializer.SerializeToUtf8Bytes(new { writeId = "w1", guestRecord = Guest(views: [View(Lesson, 0)]), padding = new string('x', 2 * 1024 * 1024) });

        using var response = await PostBodyAsync(client, withLength ? new ByteArrayContent(body) : new StreamContent(new Unmeasured(body)));

        Assert.Equal(HttpStatusCode.RequestEntityTooLarge, response.StatusCode);
        Assert.Equal("import-too-large", await response.CodeAsync());
        Assert.Empty(Items(await RecordAsync(client), "lessonViews"));
    }

    [Theory]
    [InlineData("""{ "writeId": "w1" }""", HttpStatusCode.UnprocessableEntity, "invalid-write")]
    [InlineData("""{ "writeId": "w1", "guestRecord": [] }""", HttpStatusCode.UnprocessableEntity, "invalid-write")]
    [InlineData("""{ "writeId": "w1", "guestRecord": { "deliveries": {} } }""", HttpStatusCode.UnprocessableEntity, "invalid-write")]
    [InlineData("""{ "writeId": "w1", "guestRecord": {} }""", HttpStatusCode.UnprocessableEntity, "invalid-write")]
    [InlineData("""{ "writeId": "w1", "guestRecord": { "deliveries": null } }""", HttpStatusCode.UnprocessableEntity, "invalid-write")]
    [InlineData("""{ "guestRecord": { "deliveries": [] } }""", HttpStatusCode.UnprocessableEntity, "invalid-write")]
    [InlineData("""{ "writeId": """, HttpStatusCode.BadRequest, "invalid-request")]
    [InlineData("null", HttpStatusCode.BadRequest, "invalid-request")]
    public async Task A_malformed_request_is_refused(string body, HttpStatusCode status, string code)
    {
        using var client = await SignedInAsync();

        using var response = await PostBodyAsync(client, new StringContent(body, Encoding.UTF8));

        Assert.Equal(status, response.StatusCode);
        Assert.Equal(code, await response.CodeAsync());
    }

    /// <summary>Half of a surrogate pair is text in JavaScript, and neither .NET nor PostgreSQL can hold it.</summary>
    [Fact]
    public async Task Text_that_is_not_Unicode_leaves_out_its_own_item_only()
    {
        using var client = await SignedInAsync();
        var (question, sum) = await client.QuestionAsync("d1", "22", 0);
        question["events"] = new JsonArray(Answer("s1", "HALF", "incorrect"), Answer("s2", $"{sum}", "correct"));
        var guest = Guest([question], [View("HALF", 0)], current: "d1", draft: "HALF");
        var body = new JsonObject { ["writeId"] = "w1", ["guestRecord"] = guest }.ToJsonString().Replace("HALF", "\\ud83d", StringComparison.Ordinal);

        using var response = await PostBodyAsync(client, new StringContent(body, Encoding.UTF8));

        Assert.Equal((1, 1), await ResultAsync(response));
        var delivery = Assert.Single(Items(await RecordAsync(client), "deliveries"));
        Assert.Equal("s2", (string?)Assert.Single(delivery["events"]!.AsArray())!["submissionId"]);
    }

    [Fact]
    public async Task IDs_that_are_not_UUIDs_are_kept_with_what_refers_to_them()
    {
        using var client = await SignedInAsync();
        const string First = "1764579600000-a3f9c1";
        const string Second = "1764579660000-0b7e22";
        var (first, sum) = await client.QuestionAsync(First, "22", 0);
        first["events"] = new JsonArray(Answer("1764579601000-5d", $"{sum}", "correct"));
        var (second, _) = await client.QuestionAsync(Second, "22", 1);
        second["repeatOf"] = First;
        second["repeatReason"] = "requested";
        var guest = Guest(deliveries: [first, second], current: Second, draft: "1");
        guest["session"] = new JsonObject
        {
            ["current"] = new JsonArray(Second, "no-such"),
            ["last"] = new JsonObject
            {
                ["finishedAt"] = At(1),
                ["questions"] = new JsonArray(
                    new JsonObject { ["id"] = First, ["outcome"] = "correctWithHelp", ["repeat"] = null },
                    new JsonObject { ["id"] = "no-such" }),
            },
        };

        await ImportAsync(client, guest);

        var record = await RecordAsync(client);
        var deliveries = Items(record, "deliveries");
        Assert.Equal([First, Second], deliveries.Select(d => (string)d["id"]!));
        Assert.Equal((First, "requested"), ((string?)deliveries[1]["repeatOf"], (string?)deliveries[1]["repeatReason"]));
        Assert.Equal(Second, (string?)record["currentDeliveryId"]);
        AssertJson(
            $$"""{ "current": ["{{Second}}"], "last": { "finishedAt": "{{At(1)}}", "questions": [{ "id": "{{First}}", "repeat": null, "events": 1 }] } }""",
            record["session"]);
    }

    /// <summary>"Finish practice" before any answer: the summary says that nothing was practised, not that nothing was finished.</summary>
    [Fact]
    public async Task A_session_finished_with_no_questions_is_still_the_last_one()
    {
        using var client = await SignedInAsync();
        var (question, _) = await client.QuestionAsync("d1", "22", 0);
        var guest = Guest(deliveries: [question]);
        guest["session"] = new JsonObject { ["current"] = new JsonArray(), ["last"] = new JsonObject { ["finishedAt"] = At(3), ["questions"] = new JsonArray() } };

        await ImportAsync(client, guest);

        AssertJson($$"""{ "current": [], "last": { "finishedAt": "{{At(3)}}", "questions": [] } }""", (await RecordAsync(client))["session"]);
    }

    /// <summary>Spec 005: a finished session's summary does not change when its question is come back to and answered.</summary>
    [Fact]
    public async Task A_finished_sessions_question_answered_after_the_finish_is_counted_as_it_was_then()
    {
        using var client = await SignedInAsync();
        var (question, sum) = await client.QuestionAsync("d1", "22", 0);
        question["events"] = new JsonArray(new JsonObject { ["type"] = "ended" }, Answer("s1", $"{sum}", "correct"));
        var guest = Guest(deliveries: [question], current: "d1");
        guest["session"]!["last"] = new JsonObject
        {
            ["finishedAt"] = At(1),
            ["questions"] = new JsonArray(new JsonObject { ["id"] = "d1", ["outcome"] = "unfinished", ["repeat"] = null }),
        };

        await ImportAsync(client, guest);

        Assert.Equal(1, (int?)(await RecordAsync(client))["session"]!["last"]!["questions"]![0]!["events"]);
    }

    [Fact]
    public async Task A_new_profiles_screen_is_the_guests_with_its_result_judged_again()
    {
        using var client = await SignedInAsync();
        var (question, sum) = await client.QuestionAsync("d1", "22", 0);
        question["events"] = new JsonArray(Answer("s1", $"{sum + 1}", "correct"));
        var guest = Guest(deliveries: [question], current: "d1", draft: "12");
        guest["helpOpen"] = true;
        guest["helpStep"] = 0;
        guest["result"] = new JsonObject { ["status"] = "correct", ["code"] = "made-up", ["submissionId"] = "s1" };

        await ImportAsync(client, guest);

        var record = await RecordAsync(client);
        Assert.Equal(("d1", "12", true, 0), ((string?)record["currentDeliveryId"], (string?)record["draft"], (bool)record["helpOpen"]!, (int)record["helpStep"]!));
        Assert.Equal((Addition, Within10), ((string?)record["skillId"], (string?)record["ladder"]!["current"]!["definition"]));
        Assert.Equal("incorrect", (string?)record["shownResult"]!["status"]);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Of_two_questions_in_progress_the_one_delivered_later_goes_on(bool guestsIsLater)
    {
        using var client = await SignedInAsync();
        await PracticeInProfileAsync(client, guestsIsLater ? 0 : 20);
        var (question, _) = await client.QuestionAsync("guests", "23", 10);
        question["events"] = new JsonArray(new JsonObject { ["type"] = "ended" });
        var guest = Guest(deliveries: [question], current: "guests", draft: "guest draft");
        guest["resumable"] = Screen("guest draft", deliveryId: "guests");

        Assert.Equal((1, 0), await ImportAsync(client, guest));

        var record = await RecordAsync(client);
        var (kept, closed) = guestsIsLater ? ("guests", "own") : ("own", "guests");
        Assert.Equal((kept, guestsIsLater ? "guest draft" : "own draft"), ((string?)record["currentDeliveryId"], (string?)record["draft"]));
        Assert.Equal("skipped", (string?)Events(record, closed).Last()!["type"]); // as the next question closes one
        Assert.DoesNotContain(Events(record, kept), e => (string?)e!["type"] == "skipped");
        Assert.Equal(["own", "guests"], record["session"]!["current"]!.AsArray().Select(id => (string?)id));
        Assert.Equal(2, (int)record["practiceStateSeq"]!); // a save that another device has under way is now an older one
    }

    [Fact]
    public async Task A_question_in_progress_stays_open_when_the_guests_was_solved()
    {
        using var client = await SignedInAsync();
        await PracticeInProfileAsync(client, 0);
        var (question, sum) = await client.QuestionAsync("guests", "23", 10);
        question["events"] = new JsonArray(Answer("s1", $"{sum}", "correct"));

        await ImportAsync(client, Guest(deliveries: [question], current: "guests"));

        var record = await RecordAsync(client);
        Assert.Equal(("own", "own draft"), ((string?)record["currentDeliveryId"], (string?)record["draft"]));
        Assert.Empty(Events(record, "own"));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Of_two_unfinished_checks_of_a_skill_the_one_started_later_goes_on(bool guestsIsLater)
    {
        using var client = await SignedInAsync();
        var questions = await client.CheckQuestionsAsync();
        var startedAt = At(guestsIsLater ? 0 : 20);
        await WriteAsync(
            client,
            new { writeId = "w1", kind = "check-run", id = "own", checkId = Check, checkVersion = 1, skillId = Addition, questions, startedAt },
            new { writeId = "w2", kind = "delivery", id = "own-1", purpose = "check", identity = questions[0], startedAt, checkRunId = "own", position = 1 });
        using var saved = await client.SendAsync(
            HttpMethod.Put,
            "/api/profile/check-runs/own/resume",
            new { baseSeq = 0, resume = new { position = 1, draft = "own draft", helpOpen = false, helpStep = -1, explanationOpen = false, explanationStep = -1 } });
        Assert.Equal(HttpStatusCode.OK, saved.StatusCode);
        var run = await client.RunAsync("guests", 10, answers: 2);
        run["resume"] = Screen("guest draft");

        Assert.Equal((1, 0), await ImportAsync(client, Guest(runs: [run])));

        var runs = Items(await RecordAsync(client), "checkRuns").ToDictionary(r => (string)r["id"]!);
        var (open, ended) = guestsIsLater ? (runs["guests"], runs["own"]) : (runs["own"], runs["guests"]);
        Assert.Equal(guestsIsLater ? "guest draft" : "own draft", (string?)open["resume"]!["draft"]);
        Assert.False(open.ContainsKey("endedAt"));
        Assert.Equal((string?)open["startedAt"], (string?)ended["endedAt"]); // as spec 006 FR-003 ends a check
        Assert.Null(ended["resume"]);
        Assert.Equal((3, 3), ((int)runs["guests"]["position"]!, runs["guests"]["deliveries"]!.AsArray().Count)); // its answers are kept
    }

    [Fact]
    public async Task A_checks_answers_are_judged_again_and_the_run_goes_on_after_an_answer()
    {
        using var client = await SignedInAsync();
        var run = await client.RunAsync("r1", 0, answers: 2);
        run["deliveries"]![0]!["events"]![0]!["originalText"] = "99";
        run["deliveries"]![2]!["events"] = new JsonArray(Answer("s-late", "1", "correct")); // answered, and never moved on

        Assert.Equal((1, 0), await ImportAsync(client, Guest(runs: [run])));

        var imported = Assert.Single(Items(await RecordAsync(client), "checkRuns"));
        Assert.Equal("incorrect", (string?)imported["deliveries"]![0]!["events"]![0]!["status"]);
        Assert.Equal(4, (int)imported["position"]!);
    }

    [Fact]
    public async Task A_run_the_app_could_not_have_made_is_left_out_with_its_questions()
    {
        using var client = await SignedInAsync();
        var skipped = await client.RunAsync("skipped-ahead", 0, answers: 2);
        skipped["position"] = 6;
        var swapped = await client.RunAsync("swapped", 1, answers: 2);
        var first = swapped["deliveries"]![0]!;
        swapped["deliveries"]!.AsArray().RemoveAt(0);
        swapped["deliveries"]!.AsArray().Insert(1, first);
        var early = await client.RunAsync("finished-early", 2, answers: 2);
        early["finishedAt"] = At(3);
        var version = await client.RunAsync("other-version", 3, answers: 2);
        version["checkVersion"] = 99;
        var ahead = await client.RunAsync("switched-ahead", 4, answers: 2);
        ahead["switchAt"] = 5;

        var unread = await client.RunAsync("left-without-an-answer", 5, answers: 2);
        unread["deliveries"]![1]!["events"]![0]!["originalText"] = "seven"; // the service reads no number in it
        var unanswered = await client.RunAsync("finished-without-an-answer", 6, answers: 3);
        unanswered["finishedAt"] = At(7);

        Assert.Equal((0, 7), await ImportAsync(client, Guest(runs: [skipped, swapped, early, version, ahead, unread, unanswered])));

        var profile = await ProfileIdAsync(client);
        Assert.Equal(0, await factory.ReadAsync(db => db.Deliveries.CountAsync(d => d.ProfileId == profile)));
    }

    [Fact]
    public async Task Only_the_signed_in_profile_gets_the_work()
    {
        using var client = await SignedInAsync();
        using var other = await SignedInAsync();
        var (question, _) = await client.QuestionAsync("d1", "22", 0);

        await ImportAsync(client, Guest(deliveries: [question]), "w1");

        Assert.Empty(Items(await RecordAsync(other), "deliveries"));
        Assert.Equal((1, 0), await ImportAsync(other, Guest(deliveries: [question]), "w1")); // IDs belong to a profile
    }

    [Fact]
    public async Task A_new_profile_gets_the_guest_work_when_setup_is_confirmed()
    {
        using var client = factory.CreateProfileClient();
        var (_, setupToken, _) = await client.PendingSetupAsync();
        var (question, _) = await client.QuestionAsync("d1", "22", 0);

        using var response = await client.PostAsync(
            "/api/setups/confirm",
            new { setupToken, keep = false, guestRecord = Guest(deliveries: [question, 7], current: "d1", draft: "4") });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        AssertJson("""{ "added": 1, "leftOut": 1 }""", (await response.Content.ReadFromJsonAsync<JsonObject>())!["import"]);
        var record = await RecordAsync(client);
        Assert.Equal("guest-import", (string?)Assert.Single(Items(record, "deliveries"))["provenance"]);
        Assert.Equal("4", (string?)record["draft"]);
    }

    [Fact]
    public async Task A_setup_without_guest_work_adds_nothing()
    {
        using var client = factory.CreateProfileClient();
        var (_, setupToken, _) = await client.PendingSetupAsync();

        using var response = await client.PostAsync("/api/setups/confirm", new { setupToken, keep = false });

        AssertJson("""{ "added": 0, "leftOut": 0 }""", (await response.Content.ReadFromJsonAsync<JsonObject>())!["import"]);
    }

    /// <summary>FR-003: all together or not at all. The pending setup is as it was, so it can be confirmed without the work.</summary>
    [Fact]
    public async Task At_setup_a_refused_import_leaves_no_profile()
    {
        using var client = factory.CreateProfileClient();
        var (_, setupToken, _) = await client.PendingSetupAsync();
        var guest = Guest();
        guest["checkRuns"] = Empties(501);
        var profiles = await factory.ReadAsync(db => db.Users.CountAsync());

        using var refused = await client.PostAsync("/api/setups/confirm", new { setupToken, keep = false, guestRecord = guest });

        Assert.Equal(HttpStatusCode.RequestEntityTooLarge, refused.StatusCode);
        Assert.Equal("import-too-large", await refused.CodeAsync());
        Assert.False(refused.Headers.Contains("Set-Cookie"));
        Assert.Equal(profiles, await factory.ReadAsync(db => db.Users.CountAsync()));
        using var confirmed = await client.PostAsync("/api/setups/confirm", new { setupToken, keep = false });
        Assert.Equal(HttpStatusCode.OK, confirmed.StatusCode);
    }

    /// <summary>The largest record the caps allow is added within the time a request has.</summary>
    [Fact]
    public async Task The_largest_record_is_added()
    {
        using var client = await SignedInAsync();
        var (template, sum) = await client.QuestionAsync("d", "22", 0);
        template["events"] = new JsonArray(Answer("s1", $"{sum}", "correct"));
        template["startedAt"] = "2026-12-01T09:00:00.000Z";
        var start = new DateTimeOffset(2026, 12, 1, 9, 0, 0, TimeSpan.Zero);
        var deliveries = Enumerable.Range(0, 4_000).Select(n =>
        {
            var delivery = template.DeepClone();
            delivery["id"] = $"d{n}";
            delivery["startedAt"] = start.AddSeconds(n).ToString("O");
            return (JsonNode?)delivery;
        }).ToArray();

        Assert.Equal((4_000, 0), await ImportAsync(client, Guest(deliveries)));

        Assert.Equal(Enumerable.Range(0, 4_000).Select(n => $"d{n}"), Items(await RecordAsync(client), "deliveries").Select(d => (string)d["id"]!));
    }

    private static JsonArray Empties(int count) => new(Enumerable.Range(0, count).Select(_ => (JsonNode?)new JsonObject()).ToArray());

    private static JsonObject Screen(string draft, string? deliveryId = null)
    {
        var screen = new JsonObject { ["draft"] = draft, ["helpOpen"] = false, ["helpStep"] = -1, ["explanationOpen"] = false, ["explanationStep"] = -1 };
        if (deliveryId is not null)
        {
            screen["deliveryId"] = deliveryId;
        }

        return screen;
    }

    /// <summary>The question "own" in progress in the profile, with a draft.</summary>
    private static async Task PracticeInProfileAsync(ProfileClient client, int minute)
    {
        await WriteAsync(
            client,
            new { writeId = "own-1", kind = "delivery", id = "own", purpose = "practice", identity = new { definitionId = Within10, version = 1, seed = "22" }, startedAt = At(minute) });
        using var saved = await client.SendAsync(HttpMethod.Put, "/api/profile/practice-state", new
        {
            baseSeq = 0,
            state = new
            {
                skillId = Addition,
                currentDeliveryId = "own",
                draft = "own draft",
                helpOpen = false,
                helpStep = -1,
                explanationOpen = false,
                explanationStep = -1,
                session = new { current = new[] { "own" } },
            },
        });
        Assert.Equal(HttpStatusCode.OK, saved.StatusCode);
    }

    private static async Task SubmitAsync(ProfileClient client, string deliveryId, string submissionId)
    {
        using var response = await client.PostAsync("/api/profile/submissions", new { deliveryId, submissionId, originalText = "1" });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    private static async Task WriteAsync(ProfileClient client, params object[] writes)
    {
        using var response = await client.PostAsync("/api/profile/writes", new { writes });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    private static Task<HttpResponseMessage> PostAsync(ProfileClient client, JsonObject guest, string? writeId = null) =>
        client.PostAsync("/api/profile/imports", new { writeId = writeId ?? Guid.NewGuid().ToString(), guestRecord = guest });

    private static async Task<HttpResponseMessage> PostBodyAsync(ProfileClient client, HttpContent body)
    {
        body.Headers.ContentType = new("application/json");
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/profile/imports") { Content = body };
        request.Headers.Add("X-MathKX-CSRF", client.Csrf);
        return await client.Http.SendAsync(request);
    }

    private static async Task<(int Added, int LeftOut)> ImportAsync(ProfileClient client, JsonObject guest, string? writeId = null)
    {
        using var response = await PostAsync(client, guest, writeId);
        return await ResultAsync(response);
    }

    private static async Task<(int Added, int LeftOut)> ResultAsync(HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var result = await response.Content.ReadFromJsonAsync<JsonElement>();
        return (result.GetProperty("added").GetInt32(), result.GetProperty("leftOut").GetInt32());
    }

    private static async Task<JsonObject> RecordAsync(ProfileClient client) => (await client.Http.GetFromJsonAsync<JsonObject>("/api/profile/record"))!;

    private static List<JsonObject> Items(JsonObject record, string list) => record[list]!.AsArray().Select(item => item!.AsObject()).ToList();

    private static JsonArray Events(JsonObject record, string delivery) =>
        Items(record, "deliveries").Single(d => (string?)d["id"] == delivery)["events"]!.AsArray();

    private static void AssertJson(string expected, JsonNode? actual) => Assert.Equal(JsonNode.Parse(expected)!.ToJsonString(), actual?.ToJsonString());

    private async Task<Guid> ProfileIdAsync(ProfileClient client)
    {
        var learnerId = (await client.GetSessionAsync()).GetProperty("learnerId").GetString();
        return await factory.ReadAsync(db => db.Users.Where(u => u.UserName == learnerId).Select(u => u.Id).SingleAsync());
    }

    private async Task<ProfileClient> SignedInAsync()
    {
        var client = factory.CreateProfileClient();
        await client.CreateProfileAsync();
        return client;
    }

    /// <summary>A body whose length is not known beforehand, so it is sent in chunks.</summary>
    private sealed class Unmeasured(byte[] body) : MemoryStream(body)
    {
        public override bool CanSeek => false;
    }
}
