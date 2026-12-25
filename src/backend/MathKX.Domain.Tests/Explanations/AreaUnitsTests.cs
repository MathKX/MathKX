using System.Globalization;
using MathKX.Content;
using MathKX.Domain.Explanations;
using MathKX.Domain.Generators;
using MathKX.Domain.Instances;
using MathKX.Domain.Lessons;
using MathKX.Domain.Results;
using MathKX.Domain.Validators;

namespace MathKX.Domain.Tests.Explanations;

/// <summary>
/// Units of area (specs/106): the generator, judging an answer, the working, and when a lesson shows the answer. An area is <c>a</c> in
/// the unit <c>b</c>, asked for in the unit <c>c</c>; a unit is the side of its square in millimetres.
/// </summary>
public sealed class AreaUnitsTests
{
    private static readonly TopicHarness Topic = new("geometry.area-units", "area-units", QuestionForms.AreaUnit, "area-grid", SignedGenerator.AreaUnit());

    private static Instance Question(int a, int b, int c) => Topic.Question(a, b, c);

    // The generator (FR-001, FR-002).

    [Theory]
    [InlineData(0, 54)]
    [InlineData(1, 54)]
    [InlineData(2, 36)]
    public void Each_family_has_its_questions(int family, int size)
    {
        var questions = Topic.Pool(Topic.Families[family]);
        Assert.Equal((size, size), (questions.Count, questions.Select(q => q.Prompt).Distinct().Count()));
        Assert.All(questions, q => Assert.True(AreaUnits.Supports(q.A, q.B, q.C!.Value)));
        // The same area in square millimetres, before and after.
        Assert.All(questions, q => Assert.Equal((long)q.A * q.B * q.B, (long)AreaUnits.Answer(q.A, q.B, q.C!.Value) * q.C.Value * q.C.Value));
        Assert.All(questions, q => Assert.Equal(family, LengthUnits.Factor(q.B, q.C!.Value) == 100 ? 2 : q.B > q.C ? 0 : 1));
    }

    [Theory]
    [InlineData(3, 100, 10, true)]
    [InlineData(20, 10, 1, true)]
    [InlineData(30000, 10, 1000, true)]
    [InlineData(3, 100, 1, true)]
    [InlineData(1, 100, 10, false)] // the fact the lesson states
    [InlineData(10, 100, 10, false)]
    [InlineData(1000, 10, 100, false)] // 10
    [InlineData(21, 100, 10, false)]
    [InlineData(350, 10, 100, false)] // 3.5
    [InlineData(3, 1000, 1, false)] // three steps
    [InlineData(3, 10, 10, false)]
    [InlineData(3, 1_000_000, 1000, false)]
    [InlineData(3, 0, 10, false)]
    [InlineData(int.MinValue, 10, 100, false)]
    public void Only_whole_areas_in_units_near_each_other_are_asked(int a, int b, int c, bool supported) => Assert.Equal(supported, AreaUnits.Supports(a, b, c));

    // Judging (FR-001).

    [Theory]
    [InlineData(3, 1000, 10, "30000", "areaunit.correct")]
    [InlineData(3, 1000, 10, "30 000", "areaunit.correct")]
    [InlineData(3, 1000, 10, "300", "areaunit.length")]
    [InlineData(3, 1000, 10, "3", "areaunit.same")]
    [InlineData(3, 1000, 10, "3000", "areaunit.factor")]
    [InlineData(3, 1000, 10, "300000", "areaunit.factor")]
    [InlineData(3, 1000, 10, "10000", "areaunit.generic")]
    [InlineData(3, 1000, 10, "0", "areaunit.generic")]
    [InlineData(3, 1000, 10, "-3", "areaunit.generic")]
    [InlineData(3, 1000, 10, "?", "invalid.notAnInteger")]
    [InlineData(20, 100, 10, "2", "areaunit.way")]
    [InlineData(20, 100, 10, "200", "areaunit.length")]
    [InlineData(500, 10, 100, "5", "areaunit.correct")]
    [InlineData(500, 10, 100, "50", "areaunit.length")]
    [InlineData(500, 10, 100, "500", "areaunit.same")]
    [InlineData(500, 10, 100, "5000", "areaunit.way")]
    [InlineData(500, 10, 100, "50000", "areaunit.way")]
    [InlineData(2000, 1, 10, "2", "areaunit.factor")]
    [InlineData(500, 10, 100, "0", "areaunit.generic")]
    [InlineData(500, 10, 100, "400", "areaunit.generic")]
    public void An_answer_is_named(int a, int b, int c, string text, string code)
    {
        var result = Topic.Judge(Question(a, b, c), text);
        Assert.Equal(code, result.Code);
        Assert.Equal(code == "areaunit.correct", result.Values.ContainsKey("x"));
    }

    private static IEnumerable<(long Value, string Code)> Slips(Instance q)
    {
        var (a, down, side) = (q.A, q.B > q.C, LengthUnits.Factor(q.B, q.C!.Value));
        yield return (a, "same");
        yield return (down ? a * side : a / side, "length");
        yield return (0, "generic");
        if (down || a % (side * side * 10) == 0)
        {
            yield return (down ? a * side * side * 10L : a / (side * side * 10), "factor");
        }

        if (!down || a % 10 == 0)
        {
            yield return (down ? a / 10 : a * 10L, "way");
        }
    }

    [Fact]
    public void Every_slip_gets_its_own_code_in_every_question()
    {
        Assert.All(Topic.Everything, q => Assert.All(Slips(q), slip => Assert.Equal((q.Prompt, slip.Value, $"areaunit.{slip.Code}"), (q.Prompt, slip.Value, Topic.Judge(q, slip.Value.ToString(CultureInfo.InvariantCulture)).Code))));
        Topic.AssertDeclaredCodes(q => Slips(q).Select(slip => $"areaunit.{slip.Code}"));
        Assert.Equal(FeedbackCodes.AreaUnitMisconceptions, TopicHarness.Catalog.Validators["area-unit-answer@1"].Emits);
    }

    // The working (FR-003).

    [Theory]
    [InlineData(3, 100, 10, "times", "dm", "cm", 10, 100, "100", "3", "300")]
    [InlineData(2, 1000, 10, "times", "m", "cm", 100, 10000, "10\u00a0000", "2", "20\u00a0000")]
    [InlineData(700, 1, 10, "divided", "cm", "mm", 10, 100, "100", "700", "7")]
    [InlineData(50000, 10, 1000, "divided", "m", "cm", 100, 10000, "10\u00a0000", "50\u00a0000", "5")]
    public void The_squares_are_counted_before_the_answer(int a, int b, int c, string last, string big, string small, int side, int squares, string n, string given, string x)
    {
        var steps = Topic.Steps(Question(a, b, c));
        Assert.Equal(["explain.areaUnit.start", "explain.areaUnit.fill", $"explain.areaUnit.{last}"], steps.Select(s => s.Text.Code));
        Assert.All(steps, s => Assert.Equal((side, big, small), ((int)s.Visual["side"], (string)s.Text.Values["big"], (string)s.Text.Values["small"])));
        Assert.False(steps[0].Visual.ContainsKey("squares"));
        Assert.Equal((squares, n, side), ((int)steps[1].Visual["squares"], (string)steps[1].Text.Values["n"], (int)steps[1].Text.Values["f"]));
        Assert.Equal((n, given, x), ((string)steps[2].Text.Values["n"], (string)steps[2].Text.Values["a"], (string)steps[2].Text.Values["x"]));
        Assert.Equal(AreaUnits.Answer(a, b, c), (int)steps[2].Visual["x"]);
    }

    [Fact]
    public void Every_question_has_help_whose_last_step_alone_is_right() => Topic.AssertHelpNamesTheAnswerLast();

    [Fact]
    public void An_area_the_working_does_not_take_is_refused() => Assert.Throws<UnsupportedStepsException>(() => Topic.Steps(Question(350, 10, 100)));

    // Lessons (FR-004).

    [Theory]
    [InlineData("3 \\cdot 10000 = 30000", true)]
    [InlineData("3 \\cdot 10\\,000 = 30\\,000", true)]
    [InlineData("3 \\cdot 100 \\cdot 100 = 30000", true)]
    [InlineData("30000 : 10000 = 3", true)]
    [InlineData("30000 : 100 : 100 = 3", true)]
    [InlineData("3 \\cdot 10^4 = 30000", true)]
    [InlineData("3 \\cdot 10^{4} = 30\\,000", true)]
    [InlineData("3 · 10⁴ = 30000", true)]
    [InlineData("3 \\cdot 100^2 = 30000", true)]
    [InlineData("3 · 100² = 30000", true)]
    [InlineData("30000 : 10^4 = 3", true)]
    [InlineData("3 \\cdot 10^2 \\cdot 10^2 = 30000", true)]
    [InlineData("30000 \\cdot 10^{-4} = 3", true)]
    [InlineData("30 000 · 10⁻⁴ = 3", true)]
    [InlineData("30000 \\cdot 0,0001 = 3", true)]
    [InlineData("30 000 · 10⁻² · 10⁻² = 3", true)]
    [InlineData("30000 \\cdot 10^{-4}", false)]
    [InlineData("30000 \\cdot 10^{-2} = 300", false)]
    [InlineData("3 \\cdot 10^3 = 3000", false)]
    [InlineData("3 \\cdot 100 = 300", false)]
    [InlineData("100 \\cdot 100 = 10000", false)]
    [InlineData("3 \\cdot 10000", false)]
    [InlineData("4 \\cdot 10000 = 40000", false)]
    public void The_whole_calculation_shows_the_answer_both_ways(string expression, bool shown)
    {
        Assert.Equal(shown, TopicHarness.Written(Question(3, 1000, 10), expression));
        Assert.Equal(shown, TopicHarness.Written(Question(30000, 10, 1000), expression));
    }

    [Fact]
    public void Visuals_show_the_same_area_and_the_calculations_of_other_topics()
    {
        Assert.True(TopicHarness.Shown(Question(3, 1000, 10), QuestionForms.AreaUnit, 3, 1000, 10));
        Assert.True(TopicHarness.Shown(Question(30000, 10, 1000), QuestionForms.AreaUnit, 3, 1000, 10));
        Assert.False(TopicHarness.Shown(Question(4, 1000, 10), QuestionForms.AreaUnit, 3, 1000, 10));
        Assert.False(TopicHarness.Shown(Question(3, 1000, 100), QuestionForms.AreaUnit, 3, 100, 10)); // other units
        Assert.False(TopicHarness.Shown(Question(3, 100, 10), QuestionForms.AreaUnit, 1, 100, 10)); // not a question
        Assert.True(TopicHarness.Shown(Topic.Asked(QuestionForms.Times, 10, 10), QuestionForms.AreaUnit, 3, 100, 10));
        Assert.True(TopicHarness.Shown(Topic.Asked(QuestionForms.Times, 3, 100), QuestionForms.AreaUnit, 3, 100, 10));
        Assert.True(TopicHarness.Shown(Topic.Asked(QuestionForms.Quotient, 700, 100), QuestionForms.AreaUnit, 700, 1, 10));
        Assert.True(TopicHarness.Shown(Topic.Asked(QuestionForms.SideArea, 10, 10), QuestionForms.AreaUnit, 3, 100, 10));
        Assert.False(TopicHarness.Shown(Topic.Asked(QuestionForms.SideArea, 3, 100), QuestionForms.AreaUnit, 3, 100, 10)); // not drawn
        Assert.True(TopicHarness.Shown(Topic.Asked(QuestionForms.GridArea, 10, 10), QuestionForms.AreaUnit, 2, 1000, 10)); // the grid of dm²
        Assert.True(TopicHarness.Shown(Topic.Asked(QuestionForms.SideArea, 100, 100), QuestionForms.AreaUnit, 2, 1000, 10));
        Assert.True(TopicHarness.Shown(Topic.Asked(QuestionForms.Times, 10, 10), QuestionForms.AreaUnit, 2, 1000, 10));
        Assert.True(TopicHarness.Shown(Topic.Asked(QuestionForms.Quotient, 100, 10), QuestionForms.AreaUnit, 2, 1000, 10));
        Assert.True(TopicHarness.Shown(Topic.Asked(QuestionForms.Power, 10, 2), QuestionForms.AreaUnit, 2, 1000, 10));
        Assert.False(TopicHarness.Shown(Topic.Asked(QuestionForms.SideArea, 100, 100), QuestionForms.AreaUnit, 3, 100, 10));
        Assert.True(TopicHarness.Shown(Topic.Asked(QuestionForms.Power, 10, 2), QuestionForms.AreaUnit, 3, 100, 10));
        Assert.False(TopicHarness.Shown(Topic.Asked(QuestionForms.Power, 10, 3), QuestionForms.AreaUnit, 3, 100, 10));
        Assert.True(TopicHarness.Shown(Topic.Asked(QuestionForms.SquareRoot, 100, 2), QuestionForms.AreaUnit, 3, 100, 10));
        Assert.False(TopicHarness.Shown(Topic.Asked(QuestionForms.SquareRoot, 81, 2), QuestionForms.AreaUnit, 3, 100, 10));
    }

    [Fact]
    public void The_check_asks_nothing_the_lesson_has_answered() => Topic.AssertLesson(
        worked: [Question(3, 100, 10)],
        stepped: [Question(3, 100, 10), Question(2, 1000, 10), Question(700, 1, 10)],
        left: [Question(6, 100, 10), Question(1200, 10, 100), Question(4, 1000, 10)]);

    // The loader (FR-002).

    [Fact]
    public void A_fixed_question_loads_if_the_working_takes_it()
    {
        var question = Topic.Fixed("""{ "a": 400, "b": 100, "c": 1000 }""", "4");
        Assert.Equal(("areaunit(400, 100, 1000)", 4), (question.Prompt, (int)Topic.Steps(question)[^1].Visual["x"]));
        Assert.Contains("a fixed question on an area in another unit needs", Assert.Throws<ContentLoadException>(() => Topic.Fixed("""{ "a": 350, "b": 10, "c": 100 }""", "3")).Message, StringComparison.Ordinal);
    }
}
