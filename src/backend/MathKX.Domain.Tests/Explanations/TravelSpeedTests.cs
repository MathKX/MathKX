using System.Globalization;
using MathKX.Content;
using MathKX.Domain.Explanations;
using MathKX.Domain.Generators;
using MathKX.Domain.Instances;
using MathKX.Domain.Results;
using MathKX.Domain.Validators;

namespace MathKX.Domain.Tests.Explanations;

/// <summary>
/// The speed from a distance and a time (specs/081): the generator, judging an answer, the road in the working, and when a lesson
/// shows the answer. The car drives <c>a</c> km in <c>b</c> half hours.
/// </summary>
public sealed class TravelSpeedTests
{
    private static readonly TopicHarness Topic = new("numbers.travel-speed", "travel-speed", QuestionForms.TravelSpeed, "road-speed", SignedGenerator.TravelSpeed());

    private static Instance Question(int a, int b) => Topic.Question(a, b);

    // The generator (FR-001, FR-002).

    [Theory]
    [InlineData(0, 40, 0)]
    [InlineData(1, 60, 0)]
    [InlineData(2, 40, 1)]
    public void Each_family_has_its_questions(int family, int size, int half)
    {
        var questions = Topic.Pool(Topic.Families[family]);
        Assert.Equal((size, size), (questions.Count, questions.Select(q => q.Prompt).Distinct().Count()));
        Assert.All(questions, q => Assert.Equal((true, half), (TravelSpeed.Supports(q.A, q.B), q.B % 2)));
    }

    [Theory]
    [InlineData(180, 6, true)]
    [InlineData(200, 5, true)]
    [InlineData(720, 12, true)]
    [InlineData(40, 4, false)] // 20 km/h
    [InlineData(90, 3, false)] // 1.5 hours
    [InlineData(200, 6, false)] // the speed is not whole
    [InlineData(183, 6, false)]
    [InlineData(250, 4, false)]
    [InlineData(180, 0, false)]
    [InlineData(-180, 6, false)]
    [InlineData(-180, -6, false)]
    [InlineData(int.MaxValue, 4, false)]
    [InlineData(int.MinValue, 4, false)]
    public void Only_speeds_in_fives_for_whole_and_half_hours_are_asked(int a, int b, bool supported) => Assert.Equal(supported, TravelSpeed.Supports(a, b));

    [Fact]
    public void The_prompt_gives_the_distance_and_the_time() =>
        Assert.Equal(("speed(180 km, 3 h)", "speed(200 km, 2.5 h)"), (Question(180, 6).Prompt, Question(200, 5).Prompt));

    // Judging (FR-001).

    [Theory]
    [InlineData(200, 5, "80", "kmh.correct")]
    [InlineData(200, 5, "80 km/t", "kmh.correct")]
    [InlineData(200, 5, "80.0km/h", "kmh.correct")]
    [InlineData(200, 5, "40", "kmh.half")]
    [InlineData(200, 5, "100", "kmh.rounded")]
    [InlineData(200, 5, "66,67", "kmh.rounded")]
    [InlineData(200, 5, "67", "kmh.rounded")]
    [InlineData(200, 5, "86,96", "kmh.minutes")]
    [InlineData(200, 5, "87", "kmh.minutes")]
    [InlineData(200, 5, "500", "kmh.multiplied")]
    [InlineData(200, 5, "197,5", "kmh.subtracted")]
    [InlineData(200, 5, "0,0125", "kmh.swapped")]
    [InlineData(200, 5, "0,01", "kmh.swapped")]
    [InlineData(200, 5, "8", "kmh.point")]
    [InlineData(200, 5, "70", "kmh.generic")]
    [InlineData(180, 6, "60", "kmh.correct")]
    [InlineData(180, 6, "30", "kmh.generic")] // no half hour in the question
    [InlineData(180, 6, "540", "kmh.multiplied")]
    [InlineData(180, 6, "177", "kmh.subtracted")]
    [InlineData(180, 6, "0,02", "kmh.swapped")]
    [InlineData(180, 6, "600", "kmh.point")]
    [InlineData(180, 6, "60 km", "invalid.notADecimal")]
    [InlineData(180, 6, "-60", "kmh.generic")]
    public void An_answer_is_named(int a, int b, string text, string code)
    {
        var result = Topic.Judge(Question(a, b), text);
        Assert.Equal(code, result.Code);
        Assert.Equal(code == "kmh.correct", result.Values.ContainsKey("x"));
    }

    private static IEnumerable<(decimal Value, string Code)> Slips(Instance q)
    {
        var (far, hours, whole) = ((decimal)q.A, q.B / 2m, q.B / 2);
        var speed = far / hours;
        IEnumerable<(decimal, string)> half = q.B % 2 == 0 ? [] :
            [(speed / 2, "half"), (Math.Round(far / whole, 2), "rounded"), (Math.Round(far / (whole + 1), 2), "rounded"), (Math.Round(far / (whole + 0.3m), 2), "minutes")];
        return [.. half, (far * hours, "multiplied"), (far - hours, "subtracted"), (Math.Round(hours / far, 4), "swapped"), (speed * 10, "point"), (speed / 10, "point"), (0.77m, "generic")];
    }

    [Fact]
    public void Every_slip_gets_its_own_code_in_every_question()
    {
        Assert.All(Topic.Everything, q => Assert.All(Slips(q), slip => Assert.Equal($"kmh.{slip.Code}", Topic.Judge(q, slip.Value.ToString(CultureInfo.InvariantCulture)).Code)));
        Topic.AssertDeclaredCodes(q => Slips(q).Select(slip => $"kmh.{slip.Code}"));
        Assert.Equal(FeedbackCodes.TravelSpeedMisconceptions, TopicHarness.Catalog.Validators["travel-speed-answer@1"].Emits);
    }

    // The working (FR-003).

    [Fact]
    public void Half_an_hour_is_found_by_way_of_half_hours()
    {
        var steps = Topic.Steps(Question(200, 5));
        Assert.Equal(["explain.travelSpeed.start", "explain.travelSpeed.halves", "explain.travelSpeed.half"], steps.Select(s => s.Text.Code));
        Assert.Equal(("2.5", 2, 1), ((string)steps[0].Visual["hours"], (int)steps[0].Visual["whole"], (int)steps[0].Visual["half"]));
        Assert.Equal((5, 40, 80), ((int)steps[2].Visual["halves"], (int)steps[2].Visual["each"], (int)steps[2].Visual["x"]));
        Assert.False(steps[1].Visual.ContainsKey("speed"));
    }

    [Fact]
    public void Whole_hours_are_divided_at_once()
    {
        var steps = Topic.Steps(Question(180, 6));
        Assert.Equal(["explain.travelSpeed.start", "explain.travelSpeed.divide", "explain.travelSpeed.whole"], steps.Select(s => s.Text.Code));
        Assert.Equal((3, 60), ((int)steps[2].Visual["divide"], (int)steps[2].Visual["speed"]));
        Assert.False(steps[2].Visual.ContainsKey("halves"));
    }

    [Fact]
    public void Every_question_has_help_whose_last_step_alone_is_right() => Topic.AssertHelpNamesTheAnswerLast();

    [Fact]
    public void A_drive_the_working_does_not_take_is_refused() => Assert.Throws<UnsupportedStepsException>(() => Topic.Steps(Question(200, 6)));

    // Lessons (FR-004).

    [Theory]
    [InlineData(QuestionForms.TravelSpeed, 200, 5, true)]
    [InlineData(QuestionForms.TravelSpeed, 240, 6, false)]
    [InlineData(QuestionForms.TravelTime, 200, 80, true)]
    [InlineData(QuestionForms.TravelTime, 160, 80, false)]
    [InlineData(QuestionForms.Distance, 80, 2, false)]
    public void A_visual_of_the_same_drive_shows_the_answer(string type, int a, int b, bool discloses) => Assert.Equal(discloses, TopicHarness.Shown(Question(200, 5), type, a, b));

    [Theory]
    [InlineData(QuestionForms.TravelTime, 180, 60, true)]
    [InlineData(QuestionForms.TravelTime, 180, 45, false)]
    [InlineData(QuestionForms.Distance, 60, 3, true)]
    [InlineData(QuestionForms.Distance, 60, 4, false)]
    public void Its_visual_shows_the_time_and_the_distance_too(string form, int a, int b, bool discloses) =>
        Assert.Equal(discloses, TopicHarness.Shown(Topic.Asked(form, a, b), QuestionForms.TravelSpeed, 180, 6));

    [Theory]
    [InlineData("200 : 2,5 = 80", true)]
    [InlineData("200 ÷ 2.5 = 80", true)]
    [InlineData("\\frac{200}{2,5} = 80", true)]
    [InlineData("80 = 200 / 2,5", true)]
    [InlineData("80 \\cdot 2,5 = 200", true)]
    [InlineData("200 : 80 = 2,5", true)]
    [InlineData("200 : 5 \\cdot 2 = 80", true)] // by way of half hours
    [InlineData("(200 : 5) \\cdot 2 = 80", true)] // PR 164 review
    [InlineData("\\frac{200}{5} \\cdot 2 = 80", true)]
    [InlineData("2 \\cdot (200 / 5) = 80", true)]
    [InlineData("200 \\cdot 2 : 5 = 80", true)]
    [InlineData("(200 : 5) \\cdot 2", false)]
    [InlineData("(200 : 5) \\cdot 3 = 120", false)]
    [InlineData("40 \\cdot 2 = 80", false)]
    [InlineData("200 : 5 = 40", false)]
    [InlineData("200 : 2,5", false)]
    [InlineData("180 : 3 = 60", false)]
    public void The_division_and_its_value_written_equal_show_it(string written, bool discloses) => Assert.Equal(discloses, TopicHarness.Written(Question(200, 5), written));

    [Fact]
    public void The_check_asks_nothing_the_lesson_has_answered() => Topic.AssertLesson(
        worked: [Question(240, 8), Question(225, 5)],
        stepped: [Question(240, 8), Question(225, 5)],
        left: [Question(160, 4), Question(350, 10), Question(140, 7)]);

    // The loader (FR-002).

    [Fact]
    public void A_fixed_question_loads_if_the_working_takes_it()
    {
        Assert.Equal("speed(200 km, 2.5 h)", Topic.Fixed("""{ "a": 200, "b": 5 }""", "\"80\"").Prompt);
        Assert.Contains("a fixed question on the speed from a distance and a time needs", Assert.Throws<ContentLoadException>(() => Topic.Fixed("""{ "a": 200, "b": 6 }""", "\"66.67\"")).Message, StringComparison.Ordinal);
    }
}
