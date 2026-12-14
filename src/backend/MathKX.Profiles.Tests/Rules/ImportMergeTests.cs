using MathKX.Profiles.Rules;

namespace MathKX.Profiles.Tests.Rules;

/// <summary>Work in progress in both the browser and the profile (specs/007 FR-030, US4 scenarios 5 and 6).</summary>
public sealed class ImportMergeTests
{
    private const string Addition = "numbers.addition-within-20";
    private const string Equations = "algebra.one-step-equations";

    private static readonly DateTimeOffset Nine = new(2026, 12, 1, 9, 0, 0, TimeSpan.Zero);

    [Theory]
    [InlineData(0, 10, "profiles")]
    [InlineData(10, 0, "guests")]
    public void Of_two_unfinished_checks_of_a_skill_the_one_started_later_stays_open(int profilesMinute, int guestsMinute, string ended)
    {
        var runs = ImportMerge.RunsToEnd(
        [
            new UnfinishedRun("profiles", Addition, Nine.AddMinutes(profilesMinute), IsGuests: false),
            new UnfinishedRun("guests", Addition, Nine.AddMinutes(guestsMinute), IsGuests: true),
        ]);

        // It ends when the later one was started, as spec 006 FR-003 ends a check.
        Assert.Equal(new KeyValuePair<string, DateTimeOffset>(ended, Nine.AddMinutes(10)), Assert.Single(runs));
    }

    [Fact]
    public void Checks_started_at_the_same_moment_leave_the_profiles_own_open()
    {
        var runs = ImportMerge.RunsToEnd([new UnfinishedRun("profiles", Addition, Nine, false), new UnfinishedRun("guests", Addition, Nine, true)]);

        Assert.Equal("guests", Assert.Single(runs).Key);
    }

    [Fact]
    public void Unfinished_checks_of_different_skills_all_stay_open()
    {
        Assert.Empty(ImportMerge.RunsToEnd([new UnfinishedRun("profiles", Addition, Nine, false), new UnfinishedRun("guests", Equations, Nine, true)]));
        Assert.Empty(ImportMerge.RunsToEnd([]));
    }

    [Fact]
    public void Each_of_several_ends_when_the_next_was_started()
    {
        var runs = ImportMerge.RunsToEnd(
        [
            new UnfinishedRun("third", Addition, Nine.AddMinutes(3), true),
            new UnfinishedRun("first", Addition, Nine.AddMinutes(1), true),
            new UnfinishedRun("second", Addition, Nine.AddMinutes(2), false),
        ]);

        Assert.Equal(2, runs.Count);
        Assert.Equal(Nine.AddMinutes(2), runs["first"]);
        Assert.Equal(Nine.AddMinutes(3), runs["second"]);
    }

    [Fact]
    public void Of_two_questions_in_progress_the_one_delivered_later_stays_open()
    {
        var early = new OpenQuestion("early", Nine);
        var late = new OpenQuestion("late", Nine.AddMinutes(1));

        Assert.Equal(new QuestionMerge(ContinuesGuests: true, Closed: "early"), ImportMerge.Question(profiles: early, guests: late));
        Assert.Equal(new QuestionMerge(ContinuesGuests: false, Closed: "early"), ImportMerge.Question(profiles: late, guests: early));
        Assert.Equal(new QuestionMerge(ContinuesGuests: false, Closed: "late"), ImportMerge.Question(profiles: late with { DeliveryId = "own" }, guests: late));
    }

    [Fact]
    public void A_question_in_progress_on_one_side_only_stays_open()
    {
        var question = new OpenQuestion("only", Nine);

        Assert.Equal(new QuestionMerge(true, null), ImportMerge.Question(null, question));
        Assert.Equal(new QuestionMerge(false, null), ImportMerge.Question(question, null));
        Assert.Equal(new QuestionMerge(false, null), ImportMerge.Question(null, null));
    }
}
