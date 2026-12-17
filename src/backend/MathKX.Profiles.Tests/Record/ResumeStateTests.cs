using System.Text.Json;
using System.Text.Json.Nodes;
using MathKX.Profiles.Record;
using MathKX.Profiles.Storage;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace MathKX.Profiles.Tests.Record;

/// <summary>
/// The resume documents (specs/007 FR-024, research R11): a save made before a newer one never replaces it, no result is
/// taken from the app, and the record returns a shown result as the service stored it.
/// </summary>
public sealed class ResumeStateTests(ProfilesDatabase database) : IClassFixture<ProfilesDatabase>
{
    private static readonly DateTimeOffset Start = new(2026, 12, 1, 9, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task A_save_on_the_stored_number_is_kept_and_any_other_is_refused_with_it()
    {
        var profile = await database.NewProfileAsync();

        Assert.Equal(new SaveOutcome.Saved(1), await SaveAsync(profile, 0, State("first")));
        Assert.Equal(new SaveOutcome.Saved(2), await SaveAsync(profile, 1, State("second")));
        Assert.Equal(new SaveOutcome.Stale(2), await SaveAsync(profile, 1, State("late")));
        Assert.Equal(new SaveOutcome.Stale(2), await SaveAsync(profile, 0, State("later")));
        Assert.Equal(new SaveOutcome.Stale(2), await SaveAsync(profile, 3, State("ahead")));

        var record = await RecordAsync(profile);
        Assert.Equal("second", (string?)record["draft"]);
        Assert.Equal(2, (long?)record["practiceStateSeq"]);
    }

    /// <summary>
    /// A page that closes while a save is on its way sends its last draft too, without knowing which arrives first. The
    /// draft is kept either way, and never over a number beyond what the page knew of.
    /// </summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task The_last_save_of_a_page_is_kept_whether_or_not_the_one_before_it_has_arrived(bool earlierFirst)
    {
        var profile = await ProfileWithRunAsync();
        await SaveAsync(profile, 0, State("first"));
        await SaveRunAsync(profile, 0, Resume(1, "first"));

        if (earlierFirst)
        {
            Assert.Equal(new SaveOutcome.Saved(2), await SaveAsync(profile, 1, State("earlier")));
            Assert.Equal(new SaveOutcome.Saved(2), await SaveRunAsync(profile, 1, Resume(1, "earlier")));
        }

        var last = new SaveOutcome.Saved(earlierFirst ? 3 : 2);
        Assert.Equal(last, await SaveAsync(profile, 1, State("last"), upToSeq: 2));
        Assert.Equal(last, await SaveRunAsync(profile, 1, Resume(1, "last"), upToSeq: 2));

        var stale = new SaveOutcome.Stale(last.Seq);
        Assert.Equal(stale, await SaveAsync(profile, 1, State("earlier")));
        Assert.Equal(stale, await SaveRunAsync(profile, 1, Resume(1, "earlier")));
        Assert.Equal(stale, await SaveAsync(profile, 0, State("older"), upToSeq: 1));
        Assert.Equal(stale, await SaveAsync(profile, last.Seq + 1, State("ahead"), upToSeq: last.Seq + 2));
        Assert.Equal(stale, await SaveAsync(profile, last.Seq, State("backwards"), upToSeq: last.Seq - 1));

        var record = await RecordAsync(profile);
        Assert.Equal("last", (string?)record["draft"]);
        Assert.Equal("last", (string?)record["checkRuns"]![0]!["resume"]!["draft"]);
    }

    /// <summary>The page sent the question and then its draft, each on a request of its own, and the draft came first.</summary>
    [Fact]
    public async Task The_last_save_of_a_page_waits_for_the_question_it_is_about()
    {
        var profile = await ProfileWithRunAsync();

        var draft = SaveAsync(profile, 0, State("12") with { CurrentDeliveryId = "d1" }, upToSeq: 0);
        var checkDraft = SaveRunAsync(profile, 0, Resume(2, "7"), upToSeq: 0);
        await Task.Delay(120);
        Assert.False(draft.IsCompleted);
        Assert.False(checkDraft.IsCompleted);
        await ApplyAsync(
            profile,
            new DeliveryWrite("late-1", "d1", "practice", "numbers.addition.within-10", 1, "22", Start),
            new EventWrite("late-2", "q1", "skipped"));

        Assert.Equal(new SaveOutcome.Saved(1), await draft);
        Assert.Equal(new SaveOutcome.Saved(1), await checkDraft);
        var record = await RecordAsync(profile);
        Assert.Equal("12", (string?)record["draft"]);
        Assert.Equal("7", (string?)record["checkRuns"]![0]!["resume"]!["draft"]);

        // What has been passed cannot come, and what never comes is refused in the end.
        var passed = SaveRunAsync(profile, 1, Resume(1, "4"), upToSeq: 1);
        Assert.Equal(passed, await Task.WhenAny(passed, Task.Delay(TimeSpan.FromSeconds(2))));
        Assert.Equal(new SaveOutcome.Refused("not-current"), await passed);
        Assert.Equal(new SaveOutcome.Refused("unknown-delivery"), await SaveAsync(profile, 1, State("") with { CurrentDeliveryId = "d9" }, upToSeq: 1));
    }

    [Fact]
    public async Task Of_saves_made_at_once_on_the_same_number_one_is_kept()
    {
        var profile = await database.NewProfileAsync();

        var outcomes = await Task.WhenAll(Enumerable.Range(0, 8).Select(n => SaveAsync(profile, 0, State($"tab {n}"))));

        Assert.Single(outcomes, new SaveOutcome.Saved(1));
        Assert.Equal(7, outcomes.Count(o => o == new SaveOutcome.Stale(1)));
    }

    [Fact]
    public async Task An_outcome_or_a_result_in_the_state_is_dropped()
    {
        var profile = await ProfileWithDeliveryAsync();
        var sent = JsonSerializer.Deserialize<PracticeState>(
            """
            {
              "skillId": "numbers.addition-within-20",
              "currentDeliveryId": "d1",
              "draft": "4",
              "helpStep": -1,
              "explanationStep": -1,
              "result": { "status": "correct", "code": "made-up" },
              "shownResult": { "status": "correct", "code": "made-up" },
              "outcome": "made-up",
              "session": {
                "current": ["d1"],
                "last": { "finishedAt": "2026-12-01T09:05:00.000Z", "questions": [{ "id": "d1", "outcome": "made-up", "repeat": null, "events": 0 }] }
              }
            }
            """,
            JsonSerializerOptions.Web);

        Assert.Equal(new SaveOutcome.Saved(1), await SaveAsync(profile, 0, sent));

        var stored = await ReadAsync(db => db.PracticeStates.Where(s => s.ProfileId == profile).Select(s => s.State).SingleAsync());
        Assert.DoesNotContain("made-up", stored, StringComparison.Ordinal);
        var record = await RecordAsync(profile);
        Assert.DoesNotContain("made-up", record.ToJsonString(), StringComparison.Ordinal);
        Assert.Null(record["shownResult"]);
        AssertSame("""{"finishedAt":"2026-12-01T09:05:00.000Z","questions":[{"id":"d1","repeat":null,"events":0}]}""", record["session"]!["last"]);
    }

    /// <summary>
    /// A finished session is frozen at its finish (spec 005), by the events the service has: another device may have
    /// recorded some that the finishing one never saw.
    /// </summary>
    [Fact]
    public async Task A_finished_questions_events_are_counted_by_the_service_when_the_finish_is_first_saved()
    {
        var profile = await ProfileWithDeliveryAsync();
        await ApplyAsync(profile, Help("other-device-1"), Help("other-device-2"), new EventWrite("w2", "d1", "ended"));

        Assert.Equal(new SaveOutcome.Saved(1), await SaveAsync(profile, 0, Finished("d1", events: 1)));
        Assert.Equal(3, await EventsAsync(profile));

        // Answered later: the same finish, saved again, still counts what there was then.
        await SubmitAsync(profile, "d1", "s1", "10");
        Assert.Equal(new SaveOutcome.Saved(2), await SaveAsync(profile, 1, Finished("d1", events: 4) with { Draft = "10" }));
        Assert.Equal(3, await EventsAsync(profile));

        // Another finish counts anew.
        Assert.Equal(new SaveOutcome.Saved(3), await SaveAsync(profile, 2, Finished("d1", events: 0, Start.AddMinutes(1))));
        Assert.Equal(4, await EventsAsync(profile));
    }

    [Fact]
    public async Task A_delivery_the_state_names_must_be_the_profiles_own()
    {
        var profile = await database.NewProfileAsync();
        await ProfileWithDeliveryAsync(); // another profile's d1
        var refused = new SaveOutcome.Refused("unknown-delivery");

        Assert.Equal(refused, await SaveAsync(profile, 0, State("") with { CurrentDeliveryId = "d1" }));
        Assert.Equal(refused, await SaveAsync(profile, 0, State("") with { Session = new PracticeSessionState(["d1"], null) }));
        Assert.Equal(refused, await SaveAsync(profile, 0, State("") with { Resumable = new ResumableQuestion("d1", "", false, -1, false, -1) }));
        Assert.Equal(refused, await SaveAsync(profile, 0, Finished("d1", 0)));
    }

    [Fact]
    public async Task A_value_the_app_never_makes_is_refused()
    {
        var profile = await database.NewProfileAsync();
        var refused = new SaveOutcome.Refused("invalid-state");

        Assert.Equal(refused, await SaveAsync(profile, 0, null));
        Assert.Equal(refused, await SaveAsync(profile, 0, State("") with { SkillId = "no.such.skill" }));
        Assert.Equal(refused, await SaveAsync(profile, 0, State("") with { HelpStep = -2 }));
        Assert.Equal(refused, await SaveAsync(profile, 0, State("a\0b")));
        Assert.Equal(refused, await SaveAsync(profile, 0, State(new string('1', 1_001))));
        Assert.Equal(refused, await SaveAsync(profile, 0, State("") with { Ladder = new PracticeLadder(new LadderPosition("no.such", 1), null) }));
        Assert.IsType<SaveOutcome.ProfileGone>(await SaveAsync(Guid.NewGuid(), 0, State("")));
    }

    [Theory]
    [InlineData("99", "submission")]
    [InlineData("three", "input-guidance")]
    public async Task The_record_returns_the_shown_result_as_it_was_stored(string answer, string type)
    {
        var profile = await ProfileWithDeliveryAsync();
        var recorded = Assert.IsType<SubmissionOutcome.Recorded>(await SubmitAsync(profile, "d1", "s1", answer));
        await SaveAsync(profile, 0, State(answer) with { CurrentDeliveryId = "d1", ShownSubmissionId = "s1" });

        var record = await RecordAsync(profile);

        AssertSame(recorded.Response.ToJsonString(), record["shownResult"]);
        Assert.NotNull(record["shownResult"]!["values"]);
        var happened = record["deliveries"]![0]!["events"]![0]!.AsObject();
        Assert.Equal(type, (string?)happened["type"]);
        Assert.False(happened.ContainsKey("response"));
        Assert.False(happened.ContainsKey("writeId"));
    }

    [Fact]
    public async Task A_shown_result_the_service_never_stored_is_not_returned()
    {
        var profile = await ProfileWithDeliveryAsync();
        await SaveAsync(profile, 0, State("4") with { CurrentDeliveryId = "d1", ShownSubmissionId = "never-sent" });

        Assert.Null((await RecordAsync(profile))["shownResult"]);
    }

    // A check run's resume state

    [Fact]
    public async Task A_runs_resume_is_kept_by_its_number_and_belongs_to_its_question()
    {
        var profile = await ProfileWithRunAsync();

        Assert.Equal(new SaveOutcome.Saved(1), await SaveRunAsync(profile, 0, Resume(1, "4")));
        Assert.Equal(new SaveOutcome.Stale(1), await SaveRunAsync(profile, 0, Resume(1, "late")));
        var run = (await RecordAsync(profile))["checkRuns"]![0]!;
        Assert.Equal(("4", 1L), ((string?)run["resume"]!["draft"], (long?)run["resumeSeq"]));

        // The learner moved on: the state saved for question 1 is not question 2's.
        await ApplyAsync(profile, new EventWrite("skip", "q1", "skipped"));
        Assert.Null((await RecordAsync(profile))["checkRuns"]![0]!["resume"]);

        // A tab left on question 1 cannot replace question 2's draft, whatever number it has.
        Assert.Equal(new SaveOutcome.Saved(2), await SaveRunAsync(profile, 1, Resume(2, "7")));
        Assert.Equal(new SaveOutcome.Refused("not-current"), await SaveRunAsync(profile, 1, Resume(1, "4")));
        Assert.Equal(new SaveOutcome.Refused("not-current"), await SaveRunAsync(profile, 2, Resume(1, "4")));
        Assert.Equal(new SaveOutcome.Refused("invalid-state"), await SaveRunAsync(profile, 2, null));
        Assert.Equal(new SaveOutcome.Refused("invalid-state"), await SaveRunAsync(profile, 2, Resume(0, "")));
        Assert.Equal("7", (string?)(await RecordAsync(profile))["checkRuns"]![0]!["resume"]!["draft"]);
        Assert.Equal(new SaveOutcome.Refused("unknown-run"), await SaveRunAsync(profile, 0, Resume(1, ""), "r9"));

        await ApplyAsync(profile, new CheckRunChangeWrite("end", "r1", EndedAt: Start));
        Assert.Equal(new SaveOutcome.Refused("run-over"), await SaveRunAsync(profile, 2, Resume(2, "")));
    }

    [Fact]
    public async Task A_runs_shown_result_is_returned_in_the_supported_part_only()
    {
        var profile = await ProfileWithRunAsync();
        var recorded = Assert.IsType<SubmissionOutcome.Recorded>(await SubmitAsync(profile, "q1", "s1", "three"));
        await SaveRunAsync(profile, 0, Resume(1, "three") with { ShownSubmissionId = "s1" });

        Assert.Null((await RecordAsync(profile))["checkRuns"]![0]!["resume"]!["shownResult"]);

        await ApplyAsync(profile, new CheckRunChangeWrite("switch", "r1", SwitchAt: 1));
        AssertSame(recorded.Response.ToJsonString(), (await RecordAsync(profile))["checkRuns"]![0]!["resume"]!["shownResult"]);
    }

    // Helpers

    private static PracticeState State(string draft) =>
        new("numbers.addition-within-20", null, null, draft, false, -1, false, -1, null, null, null);

    private static PracticeState Finished(string deliveryId, int events, DateTimeOffset? at = null) =>
        State("") with { Session = new PracticeSessionState([], new FinishedSession(at ?? Start, [new FinishedQuestion(deliveryId, null, events)])) };

    private static EventWrite Help(string writeId) => new(writeId, "d1", "support", "visual-help-opened");

    private async Task<int?> EventsAsync(Guid profile) =>
        (int?)(await RecordAsync(profile))["session"]!["last"]!["questions"]![0]!["events"];

    private static CheckResumeState Resume(int position, string draft) => new(position, draft, false, -1, false, -1, null);

    private static void AssertSame(string expected, JsonNode? actual) =>
        Assert.True(JsonNode.DeepEquals(JsonNode.Parse(expected), actual), $"{actual?.ToJsonString()} is not {expected}");

    private async Task<Guid> ProfileWithDeliveryAsync()
    {
        var profile = await database.NewProfileAsync();
        await ApplyAsync(profile, new DeliveryWrite("w1", "d1", "practice", "numbers.addition.within-10", 1, "22", Start));
        return profile;
    }

    private async Task<Guid> ProfileWithRunAsync()
    {
        var profile = await database.NewProfileAsync();
        var check = Content.Catalog.Checks.Values.First(c => c.Skill == "numbers.addition-within-20");
        var first = check.Questions[0];
        await ApplyAsync(
            profile,
            new CheckRunWrite("w1", "r1", check.Id, check.Version, check.Skill, check.Questions, Start),
            new DeliveryWrite("w2", "q1", "check", first.Definition, first.Version, first.Seed, Start, CheckRunId: "r1", Position: 1));
        return profile;
    }

    private async Task ApplyAsync(Guid profile, params RecordWrite[] writes)
    {
        await using var scope = database.Services.CreateAsyncScope();
        Assert.IsType<WriteOutcome.Applied>(await scope.ServiceProvider.GetRequiredService<RecordWriter>().ApplyAsync(profile, writes));
    }

    private async Task<SubmissionOutcome> SubmitAsync(Guid profile, string deliveryId, string submissionId, string text)
    {
        await using var scope = database.Services.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<RecordWriter>().SubmitAsync(profile, deliveryId, submissionId, text);
    }

    private async Task<SaveOutcome> SaveAsync(Guid profile, long baseSeq, PracticeState? state, long? upToSeq = null)
    {
        await using var scope = database.Services.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<ResumeStates>().SavePracticeAsync(profile, baseSeq, state, upToSeq);
    }

    private async Task<SaveOutcome> SaveRunAsync(Guid profile, long baseSeq, CheckResumeState? resume, string runId = "r1", long? upToSeq = null)
    {
        await using var scope = database.Services.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<ResumeStates>().SaveCheckAsync(profile, runId, baseSeq, resume, upToSeq);
    }

    private async Task<JsonObject> RecordAsync(Guid profile)
    {
        await using var scope = database.Services.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<RecordReader>().ReadAsync(profile);
    }

    private async Task<T> ReadAsync<T>(Func<ProfilesDbContext, Task<T>> read)
    {
        await using var scope = database.Services.CreateAsyncScope();
        return await read(scope.ServiceProvider.GetRequiredService<ProfilesDbContext>());
    }
}
