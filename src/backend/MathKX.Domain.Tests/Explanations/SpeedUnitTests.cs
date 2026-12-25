using System.Globalization;
using MathKX.Content;
using MathKX.Domain.Explanations;
using MathKX.Domain.Generators;
using MathKX.Domain.Instances;
using MathKX.Domain.Results;
using MathKX.Domain.Validators;

namespace MathKX.Domain.Tests.Explanations;

/// <summary>
/// A speed in another unit (specs/103): the generator, judging an answer, the working, and when a lesson shows the answer. The speed is
/// <c>a</c> metres per second when <c>b</c> is 1, and <c>a</c> kilometres per hour when it is 2.
/// </summary>
public sealed class SpeedUnitTests
{
    private static readonly TopicHarness Topic = new("numbers.speed-units", "speed-units", QuestionForms.SpeedUnit, "speed-table", SignedGenerator.SpeedUnit());

    private static Instance Question(int a, int b) => Topic.Question(a, b);

    private static decimal Right(Instance q) => q.B == 1 ? q.A * 3.6m : q.A / 3.6m;

    // The generator (FR-001, FR-002).

    [Theory]
    [InlineData(0, 19)]
    [InlineData(1, 30)]
    [InlineData(2, 16)]
    public void Each_family_has_its_questions(int family, int size)
    {
        var questions = Topic.Pool(Topic.Families[family]);
        Assert.Equal((size, size), (questions.Count, questions.Select(q => q.Prompt).Distinct().Count()));
        Assert.All(questions, q => Assert.True(SpeedUnit.Supports(q.A, q.B)));
        Assert.All(questions, q => Assert.Equal(family == 2 ? 2 : 1, q.B));
        Assert.All(questions, q => Assert.Equal(Math.Round(Right(q), 1), Right(q))); // at most one decimal
    }

    [Theory]
    [InlineData(2, 1, true)]
    [InlineData(50, 1, true)]
    [InlineData(1, 1, false)]
    [InlineData(51, 1, false)]
    [InlineData(9, 2, true)]
    [InlineData(144, 2, true)]
    [InlineData(100, 2, false)] // 27.777…
    [InlineData(0, 2, false)]
    [InlineData(153, 2, false)]
    [InlineData(18, 0, false)]
    [InlineData(18, 3, false)]
    [InlineData(int.MaxValue, 1, false)]
    [InlineData(int.MinValue, 2, false)]
    public void Only_speeds_with_a_short_answer_are_asked(int a, int b, bool supported) => Assert.Equal(supported, SpeedUnit.Supports(a, b));

    [Fact]
    public void The_prompt_gives_both_units() => Assert.Equal(("speed(5 m/s in km/h)", "speed(90 km/h in m/s)"), (Question(5, 1).Prompt, Question(90, 2).Prompt));

    // Judging (FR-001).

    [Theory]
    [InlineData(5, 1, "18", "speedunit.correct")]
    [InlineData(5, 1, "18,0", "speedunit.correct")]
    [InlineData(5, 1, "1,39", "speedunit.way")]
    [InlineData(5, 1, "1,4", "speedunit.way")]
    [InlineData(5, 1, "18000", "speedunit.metres")]
    [InlineData(5, 1, "18 000", "speedunit.metres")]
    [InlineData(5, 1, "300", "speedunit.minute")]
    [InlineData(5, 1, "5", "speedunit.same")]
    [InlineData(5, 1, "15", "speedunit.about")]
    [InlineData(5, 1, "20", "speedunit.about")]
    [InlineData(5, 1, "1,8", "speedunit.point")]
    [InlineData(5, 1, "180", "speedunit.point")]
    [InlineData(5, 1, "8,6", "speedunit.generic")] // 3.6 added
    [InlineData(5, 1, "1", "speedunit.generic")]
    [InlineData(5, 1, "-18", "speedunit.generic")]
    [InlineData(5, 1, "?", "invalid.notADecimal")]
    [InlineData(2, 1, "7,2", "speedunit.correct")]
    [InlineData(2, 1, "7.2", "speedunit.correct")]
    [InlineData(90, 2, "25", "speedunit.correct")]
    [InlineData(90, 2, "324", "speedunit.way")]
    [InlineData(90, 2, "90000", "speedunit.metres")]
    [InlineData(90, 2, "1500", "speedunit.minute")]
    [InlineData(90, 2, "90", "speedunit.same")]
    [InlineData(90, 2, "30", "speedunit.about")]
    [InlineData(90, 2, "22,5", "speedunit.about")]
    [InlineData(90, 2, "2,5", "speedunit.point")]
    [InlineData(90, 2, "26", "speedunit.generic")]
    [InlineData(45, 2, "12,5", "speedunit.correct")]
    [InlineData(18, 2, "5", "speedunit.correct")]
    public void An_answer_is_named(int a, int b, string text, string code)
    {
        var result = Topic.Judge(Question(a, b), text);
        Assert.Equal(code, result.Code);
        Assert.Equal(code == "speedunit.correct", result.Values.ContainsKey("x"));
    }

    private static IEnumerable<(decimal Value, string Code)> Slips(Instance q)
    {
        var metres = q.B == 1 ? q.A * 3600m : q.A * 1000m;
        return
        [
            (Math.Round(q.B == 1 ? q.A / 3.6m : q.A * 3.6m, 2, MidpointRounding.AwayFromZero), "way"),
            (metres, "metres"), (metres / 60, "minute"), (q.A, "same"),
            (q.B == 1 ? q.A * 3 : Math.Round(q.A / 3m, 2, MidpointRounding.AwayFromZero), "about"), (q.B == 1 ? q.A * 4 : q.A / 4m, "about"),
            (Right(q) * 10, "point"), (Right(q) / 10, "point"), (0.017m, "generic"),
        ];
    }

    [Fact]
    public void Every_slip_gets_its_own_code_in_every_question()
    {
        Assert.All(Topic.Everything, q => Assert.All(Slips(q), slip => Assert.Equal((q.Prompt, slip.Value, $"speedunit.{slip.Code}"), (q.Prompt, slip.Value, Topic.Judge(q, slip.Value.ToString(CultureInfo.InvariantCulture)).Code))));
        Topic.AssertDeclaredCodes(q => Slips(q).Select(slip => $"speedunit.{slip.Code}"));
        Assert.Equal(FeedbackCodes.SpeedUnitMisconceptions, TopicHarness.Catalog.Validators["speed-unit-answer@1"].Emits);
    }

    // The working (FR-003).

    [Theory]
    [InlineData(5, 1, "hour far solvedKilometres", "18\u00a0000", "18")]
    [InlineData(2, 1, "hour far solvedKilometres", "7\u00a0200", "7.2")]
    [InlineData(90, 2, "metres hour solvedMetres", "90\u00a0000", "25")]
    [InlineData(45, 2, "metres hour solvedMetres", "45\u00a0000", "12.5")]
    public void The_metres_in_an_hour_come_before_the_answer(int a, int b, string codes, string metres, string x)
    {
        var steps = Topic.Steps(Question(a, b));
        Assert.Equal(codes.Split(' ').Select(code => $"explain.speedUnit.{code}"), steps.Select(s => s.Text.Code));
        Assert.Equal([b == 2, true, true], steps.Select(s => s.Visual.ContainsKey("metres")));
        Assert.Equal([b == 1, true, true], steps.Select(s => s.Visual.ContainsKey("seconds")));
        Assert.Equal((metres, 3600, x), ((string)steps[2].Visual["metres"], (int)steps[2].Visual["seconds"], (string)steps[2].Visual["x"]));
        Assert.Equal((metres, x), ((string)steps[2].Text.Values["m"], (string)steps[2].Text.Values["x"]));
    }

    [Fact]
    public void Every_question_has_help_whose_last_step_alone_is_right() => Topic.AssertHelpNamesTheAnswerLast();

    [Fact]
    public void A_speed_the_working_does_not_take_is_refused() => Assert.Throws<UnsupportedStepsException>(() => Topic.Steps(Question(100, 2)));

    // Lessons (FR-004).

    [Theory]
    [InlineData(5, 1, "5 \\cdot 3,6 = 18", true)]
    [InlineData(5, 1, "3{,}6 \\cdot 5 = 18", true)]
    [InlineData(5, 1, "18 : 3,6 = 5", true)] // the same two speeds
    [InlineData(5, 1, "5 \\cdot 3600 : 1000 = 18", true)]
    [InlineData(5, 1, "\\frac{5 \\cdot 3600}{1000} = 18", true)]
    [InlineData(5, 1, "5 \\cdot 60 \\cdot 60 : 1000 = 18", true)]
    [InlineData(5, 1, "5 \\cdot 3600 = 18000", false)] // still metres
    [InlineData(5, 1, "5 \\cdot 3,6", false)]
    [InlineData(5, 1, "6 \\cdot 3 = 18", false)]
    [InlineData(5, 1, "6 \\cdot 3,6 = 21,6", false)]
    [InlineData(90, 2, "90 : 3,6 = 25", true)]
    [InlineData(90, 2, "\\frac{90}{3,6} = 25", true)]
    [InlineData(5, 1, "18 000 : 1000 = 18", true)]
    [InlineData(5, 1, "\\frac{18 000}{1000} = 18", true)]
    [InlineData(7, 1, "25 200 : 1000 = 25,2", true)]
    [InlineData(25, 1, "90 \\cdot 1000 = 90 000", false)] // no metres per second
    [InlineData(25, 1, "90 \\cdot 1000 : 3600 = 25", true)]
    [InlineData(18, 2, "\\frac{5 \\cdot 3600}{1000} = 18", true)]
    [InlineData(18, 2, "5 \\cdot 60 \\cdot 60 : 1000 = 18", true)]
    [InlineData(18, 2, "18 000 : 1000 = 18", false)] // no metres per second
    [InlineData(90, 2, "90 000/3600 = 25", true)]
    [InlineData(90, 2, "90 000 / 3600 = 25", true)]
    [InlineData(90, 2, "90000 : 3600 = 25", true)]
    [InlineData(90, 2, "90 \\cdot 1000 : 3600 = 25", true)]
    [InlineData(90, 2, "25 \\cdot 3,6 = 90", true)]
    [InlineData(90, 2, "90 \\cdot 1000 = 90000", false)]
    [InlineData(90, 2, "50 : 2 = 25", false)]
    public void The_two_speeds_in_one_calculation_show_the_answer(int a, int b, string written, bool discloses) => Assert.Equal(discloses, TopicHarness.Written(Question(a, b), written));

    [Theory]
    [InlineData(18, 2, QuestionForms.SpeedUnit, 5, 1, true)] // the other way
    [InlineData(5, 1, QuestionForms.SpeedUnit, 5, 1, true)]
    [InlineData(5, 1, QuestionForms.SpeedUnit, 6, 1, false)]
    [InlineData(5, 1, QuestionForms.SpeedUnit, 5, 2, false)]
    [InlineData(5, 1, QuestionForms.DecimalProduct, 360, 500, true)]
    [InlineData(5, 1, QuestionForms.DecimalProduct, 360, 600, false)]
    [InlineData(18, 2, QuestionForms.DecimalQuotient, 1800, 360, true)]
    public void A_visual_that_works_out_the_speed_shows_the_answer(int a, int b, string type, int va, int vb, bool discloses) => Assert.Equal(discloses, TopicHarness.Shown(Question(a, b), type, va, vb));

    [Fact]
    public void Its_visual_shows_the_products_it_writes()
    {
        Assert.True(TopicHarness.Shown(Topic.Asked(QuestionForms.Times, 60, 60), QuestionForms.SpeedUnit, 5, 1));
        Assert.True(TopicHarness.Shown(Topic.Asked(QuestionForms.Quotient, 90000, 3600), QuestionForms.SpeedUnit, 90, 2));
        Assert.False(TopicHarness.Shown(Topic.Asked(QuestionForms.Quotient, 45000, 3600), QuestionForms.SpeedUnit, 90, 2));
    }

    [Fact]
    public void The_check_asks_nothing_the_lesson_has_answered() => Topic.AssertLesson(
        worked: [Question(5, 1), Question(90, 2)],
        stepped: [Question(5, 1), Question(90, 2)],
        left: [Question(10, 1), Question(12, 1), Question(54, 2)]);

    // The loader (FR-002).

    [Fact]
    public void A_fixed_question_loads_if_the_working_takes_it()
    {
        var question = Topic.Fixed("""{ "a": 45, "b": 2 }""", "\"12.5\"");
        Assert.Equal(("speed(45 km/h in m/s)", "12.5"), (question.Prompt, (string)Topic.Steps(question)[^1].Visual["x"]));
        Assert.Contains("a fixed question on a speed in another unit needs", Assert.Throws<ContentLoadException>(() => Topic.Fixed("""{ "a": 100, "b": 2 }""", "\"27.8\"")).Message, StringComparison.Ordinal);
    }
}
