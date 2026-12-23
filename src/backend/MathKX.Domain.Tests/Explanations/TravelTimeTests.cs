using System.Globalization;
using MathKX.Content;
using MathKX.Domain.Explanations;
using MathKX.Domain.Generators;
using MathKX.Domain.Instances;
using MathKX.Domain.Results;
using MathKX.Domain.Validators;

namespace MathKX.Domain.Tests.Explanations;

/// <summary>
/// The time from a distance and a speed (specs/080): the generator, judging an answer, the road in the working, and when a lesson
/// shows the answer. The car is to drive <c>a</c> km at <c>b</c> km/h.
/// </summary>
public sealed class TravelTimeTests
{
    private static readonly TopicHarness Topic = new("numbers.travel-time", "travel-time", QuestionForms.TravelTime, "road-hours", SignedGenerator.TravelTime());

    private static Instance Question(int a, int b) => Topic.Question(a, b);

    // The generator (FR-001, FR-002).

    [Theory]
    [InlineData(0, 40, true)]
    [InlineData(1, 60, true)]
    [InlineData(2, 40, false)]
    public void Each_family_has_its_questions(int family, int size, bool whole)
    {
        var questions = Topic.Pool(Topic.Families[family]);
        Assert.Equal((size, size), (questions.Count, questions.Select(q => q.Prompt).Distinct().Count()));
        Assert.All(questions, q => Assert.Equal((true, whole), (TravelTime.Supports(q.A, q.B), q.A % q.B == 0)));
    }

    [Theory]
    [InlineData(180, 60, true)]
    [InlineData(200, 80, true)]
    [InlineData(720, 120, true)]
    [InlineData(50, 25, true)]
    [InlineData(40, 20, false)] // 40 - 20 and 2 with the point elsewhere are both 20
    [InlineData(60, 60, false)]
    [InlineData(90, 60, false)] // 1.5 hours is not "hours" in every text
    [InlineData(390, 60, false)]
    [InlineData(200, 60, false)] // neither whole nor half hours
    [InlineData(183, 61, false)]
    [InlineData(250, 125, false)]
    [InlineData(180, 0, false)]
    [InlineData(-180, 60, false)]
    [InlineData(-180, -60, false)]
    [InlineData(int.MaxValue, 25, false)]
    [InlineData(int.MinValue, 25, false)]
    public void Only_whole_and_half_hours_from_two_to_six_are_asked(int a, int b, bool supported) => Assert.Equal(supported, TravelTime.Supports(a, b));

    [Fact]
    public void The_prompt_gives_the_distance_and_the_speed() => Assert.Equal("time(180 km, 60 km/h)", Question(180, 60).Prompt);

    // Judging (FR-001).

    [Theory]
    [InlineData(200, 80, "2,5", "trip.correct")]
    [InlineData(200, 80, "2.50 timer", "trip.correct")]
    [InlineData(200, 80, "2,5 t", "trip.correct")]
    [InlineData(200, 80, "2.5 hours", "trip.correct")]
    [InlineData(200, 80, "2.5h", "trip.correct")]
    [InlineData(200, 80, "2,3", "trip.minutes")]
    [InlineData(200, 80, "2,30", "trip.minutes")]
    [InlineData(200, 80, "2", "trip.rounded")]
    [InlineData(200, 80, "3", "trip.rounded")]
    [InlineData(200, 80, "16000", "trip.multiplied")]
    [InlineData(200, 80, "120", "trip.subtracted")]
    [InlineData(200, 80, "0,4", "trip.swapped")]
    [InlineData(200, 80, "25", "trip.point")]
    [InlineData(200, 80, "4", "trip.generic")]
    [InlineData(180, 60, "3", "trip.correct")]
    [InlineData(180, 60, "3 timer", "trip.correct")]
    [InlineData(180, 60, "3,3", "trip.generic")] // no half hour to write as minutes
    [InlineData(180, 60, "2", "trip.generic")]
    [InlineData(180, 60, "0,33", "trip.swapped")]
    [InlineData(180, 60, "0,3333", "trip.swapped")]
    [InlineData(180, 60, "0,335", "trip.generic")]
    [InlineData(180, 60, "30", "trip.point")]
    [InlineData(180, 60, "3 km", "invalid.notADecimal")]
    [InlineData(200, 80, "2 t 30 min", "invalid.notADecimal")]
    public void An_answer_is_named(int a, int b, string text, string code)
    {
        var result = Topic.Judge(Question(a, b), text);
        Assert.Equal(code, result.Code);
        Assert.Equal(code == "trip.correct", result.Values.ContainsKey("x"));
    }

    private static IEnumerable<(decimal Value, string Code)> Slips(Instance q)
    {
        var (a, b) = ((decimal)q.A, (decimal)q.B);
        var whole = Math.Floor(a / b);
        IEnumerable<(decimal, string)> half = a % b == 0 ? [] : [(whole + 0.3m, "minutes"), (whole, "rounded"), (whole + 1, "rounded")];
        return [.. half, (a * b, "multiplied"), (a - b, "subtracted"), (Math.Round(b / a, 2), "swapped"), (a / b * 10, "point"), (a / b / 10, "point"), (0.01m, "generic")];
    }

    [Fact]
    public void Every_slip_gets_its_own_code_in_every_question()
    {
        Assert.All(Topic.Everything, q => Assert.All(Slips(q), slip => Assert.Equal($"trip.{slip.Code}", Topic.Judge(q, slip.Value.ToString(CultureInfo.InvariantCulture)).Code)));
        Topic.AssertDeclaredCodes(q => Slips(q).Select(slip => $"trip.{slip.Code}"));
        Assert.Equal(FeedbackCodes.TravelTimeMisconceptions, TopicHarness.Catalog.Validators["travel-time-answer@1"].Emits);
    }

    // The working (FR-003).

    [Fact]
    public void The_road_is_cut_into_hours_and_what_is_left()
    {
        var steps = Topic.Steps(Question(200, 80));
        Assert.Equal(["explain.travelTime.start", "explain.travelTime.hour", "explain.travelTime.half"], steps.Select(s => s.Text.Code));
        Assert.Equal(["distance", "speed"], steps[0].Visual.Keys.Order());
        Assert.Equal((2, 40, "2.5"), ((int)steps[2].Visual["whole"], (int)steps[2].Visual["rest"], (string)steps[2].Visual["x"]));
        var whole = Topic.Steps(Question(180, 60));
        Assert.Equal("explain.travelTime.whole", whole[2].Text.Code);
        Assert.False(whole[2].Visual.ContainsKey("rest"));
    }

    [Fact]
    public void Every_question_has_help_whose_last_step_alone_is_right() => Topic.AssertHelpNamesTheAnswerLast();

    [Fact]
    public void A_drive_the_working_does_not_take_is_refused() => Assert.Throws<UnsupportedStepsException>(() => Topic.Steps(Question(200, 60)));

    // Lessons (FR-004).

    [Theory]
    [InlineData(QuestionForms.TravelTime, 180, 60, true)]
    [InlineData(QuestionForms.TravelTime, 240, 60, false)]
    [InlineData(QuestionForms.Distance, 60, 3, true)]
    [InlineData(QuestionForms.Distance, 90, 2, false)]
    public void A_visual_of_the_same_drive_shows_the_answer(string type, int a, int b, bool discloses) => Assert.Equal(discloses, TopicHarness.Shown(Question(180, 60), type, a, b));

    [Theory]
    [InlineData(60, 3, true)]
    [InlineData(60, 4, false)]
    [InlineData(45, 4, false)]
    public void Its_visual_shows_the_distance_too(int speed, int hours, bool discloses) =>
        Assert.Equal(discloses, TopicHarness.Shown(Topic.Asked(QuestionForms.Distance, speed, hours), QuestionForms.TravelTime, 180, 60));

    [Fact]
    public void Multiplying_by_a_hundred_shows_a_drive_at_that_speed()
    {
        Assert.True(DecimalShift.Supports(250, 10000)); // a lesson can show 2.5 · 100 = 250
        Assert.True(TopicHarness.Shown(Question(250, 100), QuestionForms.DecimalShift, 250, 10000));
        Assert.False(TopicHarness.Shown(Question(350, 100), QuestionForms.DecimalShift, 250, 10000));
    }

    [Theory]
    [InlineData("200 : 80 = 2,5", true)]
    [InlineData("200 ÷ 80 = 2.5", true)]
    [InlineData("200 / 80 = 2,5", true)]
    [InlineData("\\frac{200}{80} = 2,5", true)]
    [InlineData("2,5 = 200 : 80", true)]
    [InlineData("80 \\cdot 2,5 = 200", true)]
    [InlineData("2,5 \\cdot 80 = 200", true)]
    [InlineData("200 : 2,5 = 80", true)]
    [InlineData("200 : 80", false)]
    [InlineData("200/80", false)] // a division is not its own result (PR 163 review)
    [InlineData("200/80 = ?", false)]
    [InlineData("\\frac{200}{80}", false)]
    [InlineData("(200 : 80) = 2,5", true)]
    [InlineData("2 \\cdot 80 = 160", false)]
    [InlineData("180 : 60 = 3", false)]
    [InlineData("400 : 160 = 2,5", false)]
    public void The_division_and_its_value_written_equal_show_it(string written, bool discloses) => Assert.Equal(discloses, TopicHarness.Written(Question(200, 80), written));

    [Theory]
    [InlineData("180 : 60 = 3", true)]
    [InlineData("(180 : 60) = 3", true)]
    [InlineData("180/60", false)]
    [InlineData("180 : 3 = 60", true)]
    [InlineData("60 + 60 + 60 = 180", true)]
    [InlineData("180 : 60", false)]
    public void A_distance_is_shown_by_its_divisions_too(string written, bool discloses) => Assert.Equal(discloses, TopicHarness.Written(Topic.Asked(QuestionForms.Distance, 60, 3), written));

    [Fact]
    public void The_check_asks_nothing_the_lesson_has_answered() => Topic.AssertLesson(
        worked: [Question(180, 60), Question(200, 80)],
        stepped: [Question(180, 60), Question(200, 80)],
        left: [Question(270, 90), Question(280, 70), Question(105, 30)]);

    // The loader (FR-002).

    [Fact]
    public void A_fixed_question_loads_if_the_working_takes_it()
    {
        Assert.Equal("time(200 km, 80 km/h)", Topic.Fixed("""{ "a": 200, "b": 80 }""", "\"2.5\"").Prompt);
        Assert.Contains("a fixed question on the time from a distance and a speed needs", Assert.Throws<ContentLoadException>(() => Topic.Fixed("""{ "a": 200, "b": 60 }""", "\"3.33\"")).Message, StringComparison.Ordinal);
    }
}
