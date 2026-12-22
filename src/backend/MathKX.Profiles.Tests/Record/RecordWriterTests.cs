using System.Text.Json;
using System.Text.Json.Nodes;
using MathKX.Domain.Content;
using MathKX.Domain.Explanations;
using MathKX.Domain.Instances;
using MathKX.Domain.Random;
using MathKX.Profiles.Record;
using MathKX.Profiles.Storage;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace MathKX.Profiles.Tests.Record;

/// <summary>
/// Writes to a profile's record (specs/007 FR-021 to FR-023, research R10 and R12): each is applied once, in order, whole
/// batch or nothing, and the questions, results, and reveals are the service's own.
/// </summary>
public sealed class RecordWriterTests(ProfilesDatabase database) : IClassFixture<ProfilesDatabase>
{
    private const string Within10 = "numbers.addition.within-10";

    private static readonly DateTimeOffset Start = new(2026, 12, 1, 9, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task A_delivery_is_stored_with_the_services_operands_and_versions()
    {
        var profile = await database.NewProfileAsync();

        await AppliedAsync(profile, Delivery("d1") with { OriginLessonId = "no-such-lesson" });

        var row = Assert.Single(await DeliveriesAsync(profile));
        var expected = Resolve(Within10, "22");
        Assert.Equal((expected.A, expected.B, expected.C, expected.D, expected.Form), (row.A, row.B, row.C, row.D, row.Form));
        Assert.Equal((expected.Validator.Name, expected.Validator.Version), (row.ValidatorName, row.ValidatorVersion));
        Assert.Equal(expected.Generator!.Version, row.GeneratorVersion);
        Assert.Equal((Within10, 1, "22"), (row.DefinitionId, row.DefinitionVersion, row.Seed));
        Assert.Equal(("practice", "own", "[]"), (row.Purpose, row.Provenance, row.Events));
        Assert.Null(row.OriginLessonId);
        Assert.Equal(Start, row.StartedAt);
    }

    [Fact]
    public async Task A_batch_with_an_identity_that_does_not_resolve_is_refused_whole_and_names_the_write()
    {
        var profile = await database.NewProfileAsync();

        var outcome = await ApplyAsync(profile, Delivery("d1"), Delivery("d2") with { DefinitionId = "no.such.definition" });

        Assert.Equal(new WriteOutcome.Refused("unresolvable", "w-d2"), outcome);
        Assert.Empty(await DeliveriesAsync(profile));
        Assert.Equal(0, await ReadAsync(db => db.AppliedWrites.CountAsync(w => w.ProfileId == profile)));
        await AppliedAsync(profile, Delivery("d1")); // its write ID was not used up
    }

    [Theory]
    [InlineData(1, null)] // a generated question without its seed
    [InlineData(1, "022")]
    [InlineData(99, "22")]
    public async Task An_identity_without_a_question_is_unresolvable(int version, string? seed)
    {
        var profile = await database.NewProfileAsync();

        Assert.Equal("unresolvable", await RefusedAsync(profile, Delivery("d1") with { Version = version, Seed = seed }));
    }

    [Fact]
    public async Task A_write_already_applied_succeeds_again_and_changes_nothing()
    {
        var profile = await database.NewProfileAsync();
        RecordWrite[] batch = [Delivery("d1"), Event("e1", "d1", "ended"), new LessonViewWrite("v1", Lesson, "nb", Start)];

        Assert.Equal(["w-d1", "e1", "v1"], await AppliedAsync(profile, batch));
        Assert.Equal(["w-d1", "e1", "v1"], await AppliedAsync(profile, batch));

        Assert.Single(await EventsAsync(profile, "d1"));
        Assert.Equal("v1", Assert.Single(await ReadAsync(db => db.LessonViews.Where(v => v.ProfileId == profile).ToListAsync())).Id);
    }

    [Fact]
    public async Task The_same_write_sent_many_times_at_once_is_applied_once()
    {
        var profile = await database.NewProfileAsync();
        await AppliedAsync(profile, Delivery("d1"));

        var outcomes = await Task.WhenAll(Enumerable.Range(0, 10).Select(_ => ApplyAsync(profile, Event("e1", "d1", "skipped"))));

        Assert.All(outcomes, outcome => Assert.IsType<WriteOutcome.Applied>(outcome));
        Assert.Single(await EventsAsync(profile, "d1"));
    }

    [Fact]
    public async Task Events_and_answers_sent_at_once_are_all_kept()
    {
        var profile = await database.NewProfileAsync();
        await AppliedAsync(profile, Delivery("d1"));

        await Task.WhenAll(Enumerable.Range(0, 10).Select(n => n % 2 == 0
            ? (Task)ApplyAsync(profile, Support($"e{n}", "d1", "counting"))
            : SubmitAsync(profile, "d1", $"s{n}", "1")));

        Assert.Equal(10, (await EventsAsync(profile, "d1")).Count);
    }

    [Fact]
    public async Task Events_are_kept_in_order_and_a_second_genuine_one_is_stored_too()
    {
        var profile = await database.NewProfileAsync();
        await AppliedAsync(
            profile,
            Delivery("d1"),
            Support("e1", "d1", "visual-help-opened"),
            Support("e2", "d1", "visual-help-opened"),
            new EventWrite("e3", "d1", "challenge-request", Request: "harder", Outcome: "requested"),
            Event("e4", "d1", "skipped"));

        var events = await EventsAsync(profile, "d1");

        Assert.Equal(["e1", "e2", "e3", "e4"], events.Select(e => e.GetProperty("writeId").GetString()));
        Assert.Equal(["support", "support", "challenge-request", "skipped"], events.Select(e => e.GetProperty("type").GetString()));
        Assert.Equal("visual-help-opened", events[1].GetProperty("kind").GetString());
        Assert.Equal(("harder", "requested"), (events[2].GetProperty("request").GetString(), events[2].GetProperty("outcome").GetString()));
    }

    [Fact]
    public async Task A_steps_reveals_is_the_services_own()
    {
        var profile = await database.NewProfileAsync();
        var instance = Resolve(Within10, "22");
        var steps = StepModels.For(instance, StepModels.RepresentationFor(instance, StepKind.Help)!, StepKind.Help);
        await AppliedAsync(
            profile,
            [Delivery("d1"), .. steps.Select(step => Support($"e{step.Index}", "d1", "help-step") with { Step = step.Index })]);

        var events = await EventsAsync(profile, "d1");

        Assert.Equal(steps.Select(s => s.Reveals), events.Select(e => e.GetProperty("reveals").GetBoolean()));
        Assert.Contains(events, e => e.GetProperty("reveals").GetBoolean());
        Assert.Equal("unknown-step", await RefusedAsync(profile, Support("late", "d1", "help-step") with { Step = steps.Count }));
        Assert.Equal("unknown-step", await RefusedAsync(profile, Support("none", "d1", "explanation-step")));
    }

    [Theory]
    [InlineData("submission")]
    [InlineData("input-guidance")]
    [InlineData("support")]
    [InlineData("challenge-request")]
    [InlineData("anything")]
    public async Task An_answer_or_an_unknown_event_is_not_taken_as_an_event(string type)
    {
        var profile = await database.NewProfileAsync();
        await AppliedAsync(profile, Delivery("d1"));

        Assert.Equal("invalid-write", await RefusedAsync(profile, Event("e1", "d1", type)));
        Assert.Empty(await EventsAsync(profile, "d1"));
    }

    [Fact]
    public async Task The_apps_ids_are_stored_as_they_are_and_belong_to_one_profile()
    {
        const string id = "1733400000000-9f3a2c";
        var (profile, other) = (await database.NewProfileAsync(), await database.NewProfileAsync());

        await AppliedAsync(profile, Delivery(id));
        await AppliedAsync(other, Delivery(id) with { Seed = "24" });

        Assert.Equal((id, "22"), (Assert.Single(await DeliveriesAsync(profile)).Id, (await DeliveriesAsync(profile))[0].Seed));
        Assert.Equal((id, "24"), (Assert.Single(await DeliveriesAsync(other)).Id, (await DeliveriesAsync(other))[0].Seed));
        Assert.Equal("id-used", await RefusedAsync(profile, Delivery(id) with { WriteId = "another" }));
        Assert.Equal("invalid-write", await RefusedAsync(profile, Delivery(new string('x', 65)) with { WriteId = "long" }));
    }

    [Fact]
    public async Task Another_profiles_delivery_is_unknown()
    {
        var (profile, other) = (await database.NewProfileAsync(), await database.NewProfileAsync());
        await AppliedAsync(other, Delivery("theirs"));

        Assert.Equal("unknown-delivery", await RefusedAsync(profile, Event("e1", "theirs", "ended")));
        Assert.Equal(new SubmissionOutcome.Refused("unknown-delivery"), await SubmitAsync(profile, "theirs", "s1", "3"));
        Assert.Empty(await EventsAsync(other, "theirs"));
    }

    [Fact]
    public async Task A_profile_that_is_gone_takes_no_write()
    {
        Assert.IsType<WriteOutcome.ProfileGone>(await ApplyAsync(Guid.NewGuid(), Delivery("d1")));
        Assert.IsType<SubmissionOutcome.ProfileGone>(await SubmitAsync(Guid.NewGuid(), "d1", "s1", "3"));
    }

    [Fact]
    public async Task The_record_is_deleted_with_its_profile()
    {
        var profile = await database.NewProfileAsync();
        await AppliedAsync(profile, Run("r1"), RunDelivery("q1", "r1", 1), Delivery("d1"), new LessonViewWrite("v1", Lesson, "en", Start));

        await ReadAsync(db => db.Users.Where(p => p.Id == profile).ExecuteDeleteAsync());

        Assert.Empty(await DeliveriesAsync(profile));
        Assert.Equal(0, await ReadAsync(db => db.CheckRuns.CountAsync(r => r.ProfileId == profile)));
        Assert.Equal(0, await ReadAsync(db => db.LessonViews.CountAsync(v => v.ProfileId == profile)));
        Assert.Equal(0, await ReadAsync(db => db.AppliedWrites.CountAsync(w => w.ProfileId == profile)));
    }

    // Answers (FR-023)

    [Fact]
    public async Task An_answer_is_validated_by_the_service_and_stored_with_its_full_response()
    {
        var profile = await database.NewProfileAsync();
        await AppliedAsync(profile, Delivery("d1"));
        var instance = Resolve(Within10, "22");
        var answer = $" {instance.A + instance.B} ";

        var recorded = Assert.IsType<SubmissionOutcome.Recorded>(await SubmitAsync(profile, "d1", "s1", answer));

        Assert.Equal("correct", (string?)recorded.Response["status"]);
        Assert.Equal("s1", (string?)recorded.Response["submissionId"]);
        var stored = Assert.Single(await EventsAsync(profile, "d1"));
        Assert.Equal("submission", stored.GetProperty("type").GetString());
        Assert.Equal(answer, stored.GetProperty("originalText").GetString());
        Assert.Equal(instance.A + instance.B, stored.GetProperty("value").GetInt32());
        Assert.Equal("s1", stored.GetProperty("writeId").GetString());
        AssertSame(recorded.Response, stored.GetProperty("response"));
    }

    [Theory]
    [InlineData(" 6 / 8", "correct", "6/8")]
    [InlineData("3", "incorrect", "3")]
    public async Task A_fraction_is_stored_as_the_learner_wrote_it(string text, string status, string value)
    {
        var profile = await database.NewProfileAsync();
        await AppliedAsync(profile, new DeliveryWrite("w-d1", "d1", "practice", "numbers.fractions.read-a-bar", 1, "1", Start)); // 3/4

        Assert.IsType<SubmissionOutcome.Recorded>(await SubmitAsync(profile, "d1", "s1", text));

        var stored = Assert.Single(await EventsAsync(profile, "d1"));
        Assert.Equal((status, value), (stored.GetProperty("status").GetString(), stored.GetProperty("value").GetString()));
        Assert.Equal(value, stored.GetProperty("response").GetProperty("values").GetProperty("v").GetString()); // the two agree
    }

    [Theory]
    [InlineData(" 1,10", "correct", "1.10")]
    [InlineData("0.11", "incorrect", "0.11")]
    [InlineData("11", "incorrect", "11")]
    public async Task A_decimal_is_stored_with_a_point_and_the_learners_decimals(string text, string status, string value)
    {
        var profile = await database.NewProfileAsync();
        await AppliedAsync(profile, new DeliveryWrite("w-d1", "d1", "practice", "numbers.adding-decimals.decimal-sum-small", 1, "5", Start)); // 0.2 + 0.9

        Assert.IsType<SubmissionOutcome.Recorded>(await SubmitAsync(profile, "d1", "s1", text));

        var stored = Assert.Single(await EventsAsync(profile, "d1"));
        Assert.Equal((status, value), (stored.GetProperty("status").GetString(), stored.GetProperty("value").GetString()));
        Assert.Equal(value, stored.GetProperty("response").GetProperty("values").GetProperty("v").GetString()); // the two agree
        Assert.Equal(text, stored.GetProperty("originalText").GetString());
    }

    [Theory]
    [InlineData(" 1  7/8", "correct", "1\u00a07/8")]
    [InlineData("7/8", "incorrect", "7/8")]
    [InlineData("1", "incorrect", "1")]
    public async Task A_mixed_number_is_stored_with_a_space_that_never_breaks(string text, string status, string value)
    {
        var profile = await database.NewProfileAsync();
        await AppliedAsync(profile, new DeliveryWrite("w-d1", "d1", "practice", "numbers.fractions-as-mixed-numbers.fraction-mixed-small", 1, "1", Start)); // 15/8

        Assert.IsType<SubmissionOutcome.Recorded>(await SubmitAsync(profile, "d1", "s1", text));

        var stored = Assert.Single(await EventsAsync(profile, "d1"));
        Assert.Equal((status, value), (stored.GetProperty("status").GetString(), stored.GetProperty("value").GetString()));
        Assert.Equal(value, stored.GetProperty("response").GetProperty("values").GetProperty("v").GetString()); // the two agree
        Assert.Equal(text, stored.GetProperty("originalText").GetString());
    }

    [Fact]
    public async Task An_answer_that_cannot_be_read_is_stored_as_guidance_without_a_status()
    {
        var profile = await database.NewProfileAsync();
        await AppliedAsync(profile, Delivery("d1"));

        var recorded = Assert.IsType<SubmissionOutcome.Recorded>(await SubmitAsync(profile, "d1", "s1", "three"));

        var stored = Assert.Single(await EventsAsync(profile, "d1"));
        Assert.Equal("input-guidance", stored.GetProperty("type").GetString());
        Assert.Equal((string?)recorded.Response["code"], stored.GetProperty("code").GetString());
        Assert.False(stored.TryGetProperty("status", out _));
        Assert.False(stored.TryGetProperty("value", out _));
        AssertSame(recorded.Response, stored.GetProperty("response"));
    }

    [Fact]
    public async Task A_retried_answer_returns_the_stored_result_and_is_stored_once()
    {
        var profile = await database.NewProfileAsync();
        await AppliedAsync(profile, Delivery("d1"), Delivery("d2"));
        var first = Assert.IsType<SubmissionOutcome.Recorded>(await SubmitAsync(profile, "d1", "s1", "1"));

        // Even with another text: the submission ID names the answer already given.
        var retry = Assert.IsType<SubmissionOutcome.Recorded>(await SubmitAsync(profile, "d1", "s1", "2"));

        AssertSame(first.Response, JsonSerializer.SerializeToElement(retry.Response));
        Assert.Single(await EventsAsync(profile, "d1"));
        Assert.Equal(new SubmissionOutcome.Refused("id-used"), await SubmitAsync(profile, "d2", "s1", "1"));
        Assert.Equal(new SubmissionOutcome.Refused("id-used"), await SubmitAsync(profile, "d1", "w-d1", "1"));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("1\0")]
    public async Task A_text_that_cannot_be_stored_is_refused(string? text)
    {
        var profile = await database.NewProfileAsync();
        await AppliedAsync(profile, Delivery("d1"));

        Assert.Equal(new SubmissionOutcome.Refused("invalid-write"), await SubmitAsync(profile, "d1", "s1", text));
    }

    [Fact]
    public async Task Nothing_is_recorded_on_a_question_whose_identity_now_gives_another_one()
    {
        var profile = await database.NewProfileAsync();
        await AppliedAsync(profile, Delivery("d1"));
        await ReadAsync(db => db.Deliveries.Where(d => d.ProfileId == profile).ExecuteUpdateAsync(set => set.SetProperty(d => d.B, d => d.B + 1)));

        Assert.Equal(new SubmissionOutcome.Refused("unresolvable"), await SubmitAsync(profile, "d1", "s1", "3"));
        Assert.Equal("unresolvable", await RefusedAsync(profile, Support("e1", "d1", "help-step") with { Step = 0 }));
        Assert.Empty(await EventsAsync(profile, "d1"));
    }

    // Self-checks (spec 006)

    [Fact]
    public async Task A_new_run_ends_the_unfinished_one_of_the_same_skill_and_no_other()
    {
        var profile = await database.NewProfileAsync();
        await AppliedAsync(profile, Run("r1"), Run("bonds", "numbers.number-bonds-to-ten"));

        await AppliedAsync(profile, Run("r2") with { StartedAt = Start.AddMinutes(5) });

        var runs = await ReadAsync(db => db.CheckRuns.Where(r => r.ProfileId == profile).ToDictionaryAsync(r => r.Id));
        Assert.Equal(Start.AddMinutes(5), runs["r1"].EndedAt);
        Assert.Null(runs["r2"].EndedAt);
        Assert.Null(runs["bonds"].EndedAt);
        Assert.Equal("run-over", await RefusedAsync(profile, new CheckRunChangeWrite("late", "r1", SwitchAt: 1)));
    }

    [Fact]
    public async Task A_run_with_other_questions_than_its_check_is_refused()
    {
        var profile = await database.NewProfileAsync();
        var run = Run("r1");

        Assert.Equal("unknown-check", await RefusedAsync(profile, run with { Questions = run.Questions.Skip(1).ToList() }));
        Assert.Equal("unknown-check", await RefusedAsync(profile, run with { CheckVersion = 99 }));
        Assert.Equal("unknown-check", await RefusedAsync(profile, run with { SkillId = "numbers.number-bonds-to-ten" }));
    }

    [Fact]
    public async Task A_run_is_worked_question_by_question_to_its_finish()
    {
        var profile = await database.NewProfileAsync();
        var run = Run("r1");
        await AppliedAsync(profile, run);
        Assert.Equal("invalid-write", await RefusedAsync(profile, new CheckRunChangeWrite("skip", "r1", Position: 2))); // question 1 not reached

        for (var position = 1; position <= run.Questions.Count; position++)
        {
            await AppliedAsync(profile, RunDelivery($"q{position}", "r1", position));
            Assert.Equal("invalid-write", await RefusedAsync(profile, RunDelivery($"again{position}", "r1", position)));
            Assert.Equal("invalid-write", await RefusedAsync(profile, new CheckRunChangeWrite($"early{position}", "r1", FinishedAt: Start)));
            Assert.IsType<SubmissionOutcome.Recorded>(await SubmitAsync(profile, $"q{position}", $"s{position}", "1"));
        }

        var row = await RunRowAsync(profile, "r1");
        Assert.Equal((run.Questions.Count, database.Time.GetUtcNow()), (row.Position, row.FinishedAt));
        Assert.Equal(new SubmissionOutcome.Refused("run-over"), await SubmitAsync(profile, "q1", "late", "1"));
        Assert.Equal("run-over", await RefusedAsync(profile, Event("e", "q1", "ended")));
    }

    [Fact]
    public async Task A_runs_delivery_must_be_the_checks_own_question_at_its_position()
    {
        var profile = await database.NewProfileAsync();
        await AppliedAsync(profile, Run("r1"));

        Assert.Equal("invalid-write", await RefusedAsync(profile, RunDelivery("q1", "r1", 1) with { Seed = "24" }));
        Assert.Equal("invalid-write", await RefusedAsync(profile, RunDelivery("q1", "r1", 1) with { Purpose = "practice" }));
        Assert.Equal("unknown-run", await RefusedAsync(profile, RunDelivery("q1", "r1", 1) with { CheckRunId = "r9" }));
    }

    [Fact]
    public async Task The_switch_to_supported_practice_never_moves_and_a_run_never_goes_back()
    {
        var profile = await database.NewProfileAsync();
        await AppliedAsync(
            profile,
            Run("r1"),
            RunDelivery("q1", "r1", 1),
            Event("e1", "q1", "skipped"),
            new CheckRunChangeWrite("c1", "r1", Position: 2), // the skip moved it there already
            new CheckRunChangeWrite("c2", "r1", SwitchAt: 2),
            RunDelivery("q2", "r1", 2),
            Event("e2", "q2", "skipped"),
            new CheckRunChangeWrite("c3", "r1", Position: 3),
            new CheckRunChangeWrite("c4", "r1", SwitchAt: 3),
            new CheckRunChangeWrite("c5", "r1", Position: 1));

        var row = await RunRowAsync(profile, "r1");

        Assert.Equal((2, 3), (row.SwitchAt, row.Position));
    }

    [Fact]
    public async Task An_independent_answer_is_the_questions_only_one_and_moves_the_run_on()
    {
        var profile = await database.NewProfileAsync();
        await AppliedAsync(profile, Run("r1"), RunDelivery("q1", "r1", 1));

        Assert.IsType<SubmissionOutcome.Recorded>(await SubmitAsync(profile, "q1", "unreadable", "three"));
        Assert.Equal(1, (await RunRowAsync(profile, "r1")).Position); // guidance leaves the question open

        var answers = await Task.WhenAll(Enumerable.Range(0, 5).Select(n => SubmitAsync(profile, "q1", $"s{n}", $"{n}")));

        var kept = Assert.Single(answers.OfType<SubmissionOutcome.Recorded>());
        Assert.All(answers.Where(a => a != kept), a => Assert.Equal(new SubmissionOutcome.Refused("not-current"), a));
        Assert.Equal(2, (await RunRowAsync(profile, "r1")).Position);
        Assert.Equal(2, (await EventsAsync(profile, "q1")).Count);
        var retry = Assert.IsType<SubmissionOutcome.Recorded>(await SubmitAsync(profile, "q1", (string)kept.Response["submissionId"]!, "7"));
        AssertSame(kept.Response, JsonSerializer.SerializeToElement(retry.Response));
    }

    [Fact]
    public async Task A_supported_question_stays_open_until_the_learner_moves_on()
    {
        var profile = await database.NewProfileAsync();
        await AppliedAsync(profile, Run("r1"), RunDelivery("q1", "r1", 1), new CheckRunChangeWrite("c1", "r1", SwitchAt: 1));
        Assert.Equal("invalid-write", await RefusedAsync(profile, new CheckRunChangeWrite("c2", "r1", Position: 2)));
        await SubmitAsync(profile, "q1", "s1", "three");
        Assert.Equal("invalid-write", await RefusedAsync(profile, new CheckRunChangeWrite("c2", "r1", Position: 2))); // guidance is no answer

        Assert.IsType<SubmissionOutcome.Recorded>(await SubmitAsync(profile, "q1", "s2", "1"));
        Assert.IsType<SubmissionOutcome.Recorded>(await SubmitAsync(profile, "q1", "s3", "2"));
        var opened = Support("e1", "q1", "counting");
        await AppliedAsync(profile, opened, new CheckRunChangeWrite("c2", "r1", Position: 2));

        Assert.Equal(new SubmissionOutcome.Refused("not-current"), await SubmitAsync(profile, "q1", "s4", "3"));
        Assert.Equal("not-current", await RefusedAsync(profile, Support("e2", "q1", "counting")));
        await AppliedAsync(profile, opened); // a retry of what was recorded before still succeeds
        Assert.Equal(4, (await EventsAsync(profile, "q1")).Count);
    }

    [Fact]
    public async Task A_supported_run_finishes_only_once_its_last_question_is_answered()
    {
        var profile = await database.NewProfileAsync();
        var run = Run("r1");
        var last = run.Questions.Count;
        await AppliedAsync(profile, run);
        for (var position = 1; position < last; position++)
        {
            await AppliedAsync(profile, RunDelivery($"q{position}", "r1", position), Event($"e{position}", $"q{position}", "skipped"));
        }

        await AppliedAsync(profile, new CheckRunChangeWrite("switch", "r1", SwitchAt: last), RunDelivery("last", "r1", last));
        var finish = new CheckRunChangeWrite("finish", "r1", FinishedAt: Start.AddMinutes(9));
        Assert.Equal("invalid-write", await RefusedAsync(profile, finish));

        await SubmitAsync(profile, "last", "s1", "1");
        await AppliedAsync(profile, finish);

        Assert.Equal(Start.AddMinutes(9), (await RunRowAsync(profile, "r1")).FinishedAt);
    }

    [Fact]
    public async Task Skipping_the_last_question_finishes_the_run()
    {
        var profile = await database.NewProfileAsync();
        var run = Run("r1");
        await AppliedAsync(profile, run);

        for (var position = 1; position <= run.Questions.Count; position++)
        {
            await AppliedAsync(profile, RunDelivery($"q{position}", "r1", position), Event($"e{position}", $"q{position}", "skipped"));
        }

        Assert.NotNull((await RunRowAsync(profile, "r1")).FinishedAt);
    }

    // Helpers

    private static string Lesson => Content.Catalog.Lessons.Keys.Order(StringComparer.Ordinal).First();

    private static Instance Resolve(string definition, string seed)
    {
        Assert.True(Seed.TryParse(seed, out var parsed));
        return Content.Resolver.Resolve(new InstanceIdentity(definition, 1, parsed));
    }

    private static DeliveryWrite Delivery(string id) => new("w-" + id, id, "practice", Within10, 1, "22", Start);

    private static EventWrite Event(string writeId, string deliveryId, string type) => new(writeId, deliveryId, type);

    private static EventWrite Support(string writeId, string deliveryId, string kind) => new(writeId, deliveryId, "support", kind);

    private static CheckRunWrite Run(string id, string skill = "numbers.addition-within-20")
    {
        var check = Content.Catalog.Checks.Values.First(c => c.Skill == skill);
        return new CheckRunWrite("w-" + id, id, check.Id, check.Version, skill, check.Questions, Start);
    }

    private static DeliveryWrite RunDelivery(string id, string runId, int position)
    {
        var question = Run(runId).Questions[position - 1];
        return new DeliveryWrite("w-" + id, id, "check", question.Definition, question.Version, question.Seed, Start, CheckRunId: runId, Position: position);
    }

    private static void AssertSame(JsonObject expected, JsonElement actual) =>
        Assert.True(JsonNode.DeepEquals(expected, JsonNode.Parse(actual.GetRawText())), $"{expected.ToJsonString()} is not {actual.GetRawText()}");

    private async Task<WriteOutcome> ApplyAsync(Guid profile, params RecordWrite[] writes)
    {
        await using var scope = database.Services.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<RecordWriter>().ApplyAsync(profile, writes);
    }

    private async Task<IReadOnlyList<string>> AppliedAsync(Guid profile, params RecordWrite[] writes) =>
        Assert.IsType<WriteOutcome.Applied>(await ApplyAsync(profile, writes)).WriteIds;

    private async Task<string> RefusedAsync(Guid profile, RecordWrite write) =>
        Assert.IsType<WriteOutcome.Refused>(await ApplyAsync(profile, write)).Code;

    private async Task<SubmissionOutcome> SubmitAsync(Guid profile, string deliveryId, string submissionId, string? text)
    {
        await using var scope = database.Services.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<RecordWriter>().SubmitAsync(profile, deliveryId, submissionId, text);
    }

    private async Task<T> ReadAsync<T>(Func<ProfilesDbContext, Task<T>> read)
    {
        await using var scope = database.Services.CreateAsyncScope();
        return await read(scope.ServiceProvider.GetRequiredService<ProfilesDbContext>());
    }

    private Task<List<DeliveryRow>> DeliveriesAsync(Guid profile) => ReadAsync(db => db.Deliveries.Where(d => d.ProfileId == profile).ToListAsync());

    private Task<CheckRunRow> RunRowAsync(Guid profile, string id) => ReadAsync(db => db.CheckRuns.SingleAsync(r => r.ProfileId == profile && r.Id == id));

    private async Task<List<JsonElement>> EventsAsync(Guid profile, string deliveryId)
    {
        var events = await ReadAsync(db => db.Deliveries.Where(d => d.ProfileId == profile && d.Id == deliveryId).Select(d => d.Events).SingleAsync());
        return JsonSerializer.Deserialize<List<JsonElement>>(events)!;
    }
}
