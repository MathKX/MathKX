using System.Globalization;
using MathKX.Content;
using MathKX.Domain.Explanations;
using MathKX.Domain.Generators;
using MathKX.Domain.Instances;
using MathKX.Domain.Results;
using MathKX.Domain.Validators;

namespace MathKX.Domain.Tests.Explanations;

/// <summary>
/// A length from the scale of a map or a drawing (specs/082): the generator, judging an answer, the line in the working, and when
/// a lesson shows the answer. The scale is 1 : <c>b</c>; <c>a</c> is the length on paper in cm, or with <c>c</c> = 2 the real one in m.
/// </summary>
public sealed class MapScaleTests
{
    private static readonly TopicHarness Topic = new("numbers.map-scale", "map-scale", QuestionForms.MapScale, "scale-ruler", SignedGenerator.MapScale());

    private static Instance Question(int a, int b, int c = MapScale.Real) => Topic.Question(a, b, c);

    // The generator (FR-001, FR-002).

    [Theory]
    [InlineData(0, 14, MapScale.Real, true)]
    [InlineData(1, 35, MapScale.Real, false)]
    [InlineData(2, 49, MapScale.Paper, null)]
    public void Each_family_has_its_questions(int family, int size, int asked, bool? plan)
    {
        var questions = Topic.Pool(Topic.Families[family]);
        Assert.Equal((size, size), (questions.Count, questions.Select(q => q.Prompt).Distinct().Count()));
        Assert.All(questions, q => Assert.Equal((true, asked), (MapScale.Supports(q.A, q.B, q.C!.Value), q.C.Value)));
        Assert.All(questions, q => Assert.Equal(plan ?? MapScale.IsPlan(q.B), MapScale.IsPlan(q.B)));
    }

    [Theory]
    [InlineData(6, 50_000, 1, true)]
    [InlineData(12, 200, 1, true)]
    [InlineData(2250, 25_000, 2, true)] // 9 cm
    [InlineData(14, 200, 2, true)] // 7 cm
    [InlineData(5, 50_000, 1, false)]
    [InlineData(6, 100_000, 1, false)] // 1 cm is 1 km
    [InlineData(6, 1000, 1, false)]
    [InlineData(6, 0, 1, false)]
    [InlineData(6, 0, 2, false)]
    [InlineData(2500, 25_000, 2, false)] // 10 cm
    [InlineData(2251, 25_000, 2, false)]
    [InlineData(6, 50_000, 0, false)]
    [InlineData(6, 50_000, 3, false)]
    [InlineData(-6, 50_000, 1, false)]
    [InlineData(-14, 200, 2, false)]
    [InlineData(int.MaxValue, 500_000, 2, false)]
    [InlineData(int.MinValue, 200, 2, false)]
    public void Only_lengths_whose_slips_differ_are_asked(int a, int b, int c, bool supported) => Assert.Equal(supported, MapScale.Supports(a, b, c));

    [Fact]
    public void The_prompt_gives_the_length_and_the_scale() =>
        Assert.Equal(("real(paper 6 cm, scale 1:50000)", "paper(real 14 m, scale 1:200)"), (Question(6, 50_000).Prompt, Question(14, 200, MapScale.Paper).Prompt));

    // Judging (FR-001).

    [Theory]
    [InlineData(6, 50_000, 1, "3", "scale.correct")]
    [InlineData(6, 50_000, 1, "3,0", "scale.correct")]
    [InlineData(6, 50_000, 1, "300000", "scale.unit")] // cm
    [InlineData(6, 50_000, 1, "3000", "scale.unit")] // m
    [InlineData(6, 50_000, 1, "0,5", "scale.one")]
    [InlineData(6, 50_000, 1, "12", "scale.divided")]
    [InlineData(6, 50_000, 1, "6,5", "scale.added")]
    [InlineData(6, 50_000, 1, "30", "scale.point")]
    [InlineData(6, 50_000, 1, "0,3", "scale.point")]
    [InlineData(6, 50_000, 1, "5", "scale.generic")]
    [InlineData(7, 200, 1, "14", "scale.correct")]
    [InlineData(7, 200, 1, "1400", "scale.unit")]
    [InlineData(7, 200, 1, "14000", "scale.point")] // no smaller unit gives this for a drawing
    [InlineData(7, 200, 1, "3,5", "scale.divided")]
    [InlineData(7, 200, 1, "9", "scale.added")]
    [InlineData(7, 200, 1, "2", "scale.one")]
    [InlineData(2250, 25_000, 2, "9", "scale.correct")]
    [InlineData(2250, 25_000, 2, "2,25", "scale.real")]
    [InlineData(2250, 25_000, 2, "2250", "scale.real")]
    [InlineData(2250, 25_000, 2, "225000", "scale.real")]
    [InlineData(2250, 25_000, 2, "0,25", "scale.one")]
    [InlineData(2250, 25_000, 2, "0,5625", "scale.multiplied")]
    [InlineData(2250, 25_000, 2, "90", "scale.point")]
    [InlineData(2250, 25_000, 2, "8", "scale.generic")]
    [InlineData(2250, 25_000, 2, "9 cm", "invalid.notADecimal")]
    [InlineData(6, 50_000, 1, "-3", "scale.generic")]
    public void An_answer_is_named(int a, int b, int c, string text, string code)
    {
        var result = Topic.Judge(Question(a, b, c), text);
        Assert.Equal(code, result.Code);
        Assert.Equal(code == "scale.correct", result.Values.ContainsKey("x"));
    }

    private static IEnumerable<(decimal Value, string Code)> Slips(Instance q)
    {
        var (plan, toPaper) = (MapScale.IsPlan(q.B), q.C == MapScale.Paper);
        var each = plan ? q.B / 100m : q.B / 100_000m;
        var paper = toPaper ? q.A * 100m / q.B : q.A;
        var real = paper * each;
        var x = toPaper ? paper : real;
        decimal[] smaller = plan ? [real * 100] : [real * 1000, real * 100_000];
        var own = toPaper
            ? smaller.Append(real).Select(v => (v, "real")).Append((real * each, "multiplied"))
            : smaller.Select(v => (v, "unit")).Concat([(paper / each, "divided"), (paper + each, "added")]);
        return [.. own, (each, "one"), (x * 10, "point"), (x / 10, "point"), (0.77m, "generic")];
    }

    [Fact]
    public void Every_slip_gets_its_own_code_in_every_question()
    {
        Assert.All(Topic.Everything, q => Assert.All(Slips(q), slip => Assert.Equal((slip.Value, $"scale.{slip.Code}"), (slip.Value, Topic.Judge(q, slip.Value.ToString(CultureInfo.InvariantCulture)).Code))));
        Topic.AssertDeclaredCodes(q => Slips(q).Select(slip => $"scale.{slip.Code}"));
        Assert.Equal(FeedbackCodes.MapScaleMisconceptions, TopicHarness.Catalog.Validators["map-scale-answer@1"].Emits);
    }

    // The working (FR-003).

    [Fact]
    public void A_map_goes_by_way_of_kilometres()
    {
        var steps = Topic.Steps(Question(6, 50_000));
        Assert.Equal(["explain.mapScale.startMap", "explain.mapScale.eachMap", "explain.mapScale.realMap"], steps.Select(s => s.Text.Code));
        Assert.Equal(("50\u00a0000", "km", 6), ((string)steps[0].Visual["scale"], (string)steps[0].Visual["unit"], (int)steps[0].Visual["paper"]));
        Assert.Equal(("500", "0.5"), ((string)steps[1].Text.Values["m"], (string)steps[1].Visual["each"]));
        Assert.False(steps[1].Visual.ContainsKey("real"));
        Assert.Equal("3", steps[2].Visual["real"]);
    }

    [Fact]
    public void A_drawing_goes_by_way_of_metres_and_the_other_way_divides()
    {
        var steps = Topic.Steps(Question(14, 200, MapScale.Paper));
        Assert.Equal(["explain.mapScale.startPlan", "explain.mapScale.eachPlan", "explain.mapScale.paperPlan"], steps.Select(s => s.Text.Code));
        Assert.Equal(("m", "14"), ((string)steps[0].Visual["unit"], (string)steps[0].Visual["real"]));
        Assert.False(steps[1].Visual.ContainsKey("paper"));
        Assert.Equal((7, 7), ((int)steps[2].Visual["paper"], (int)steps[2].Visual["x"]));
    }

    [Fact]
    public void Every_question_has_help_whose_last_step_alone_is_right() => Topic.AssertHelpNamesTheAnswerLast();

    [Fact]
    public void A_length_the_working_does_not_take_is_refused() => Assert.Throws<UnsupportedStepsException>(() => Topic.Steps(Question(6, 100_000)));

    // Lessons (FR-004).

    [Theory]
    [InlineData(QuestionForms.MapScale, 6, 50_000, 1, true)]
    [InlineData(QuestionForms.MapScale, 3000, 50_000, 2, true)] // the same road, the other way
    [InlineData(QuestionForms.MapScale, 7, 50_000, 1, false)]
    [InlineData(QuestionForms.MapScale, 6, 500_000, 1, false)]
    public void A_visual_of_the_same_length_shows_the_answer(string type, int a, int b, int c, bool discloses)
    {
        Assert.Equal(discloses, TopicHarness.Shown(Question(6, 50_000), type, a, b, c));
        Assert.Equal(discloses, TopicHarness.Shown(Question(3000, 50_000, MapScale.Paper), type, a, b, c));
    }

    [Theory]
    [InlineData(QuestionForms.DecimalProduct, 50, 600, true)] // 0.5 · 6
    [InlineData(QuestionForms.DecimalProduct, 50, 700, false)]
    [InlineData(QuestionForms.DecimalQuotient, 300, 50, true)]
    [InlineData(QuestionForms.DecimalQuotient, 300, 600, true)]
    [InlineData(QuestionForms.DecimalQuotient, 350, 50, false)]
    public void Its_visual_shows_the_same_decimal_calculation(string form, int a, int b, bool discloses) =>
        Assert.Equal(discloses, TopicHarness.Shown(Topic.Asked(form, a, b), QuestionForms.MapScale, 6, 50_000, 1));

    [Theory]
    [InlineData(QuestionForms.DecimalProduct, 50, 600, true)]
    [InlineData(QuestionForms.DecimalQuotient, 300, 50, true)]
    [InlineData(QuestionForms.DecimalQuotient, 350, 50, false)]
    public void The_visual_of_a_decimal_calculation_shows_the_length(string type, int a, int b, bool discloses) =>
        Assert.Equal(discloses, TopicHarness.Shown(Question(6, 50_000), type, a, b));

    [Theory]
    [InlineData(6, 200, 12, 2, true)] // 6 cm of 2 m each is 12 m, as 6 · 2 = 12
    [InlineData(6, 200, 12, 3, false)]
    public void Its_visual_shows_a_whole_division(int paper, int scale, int dividend, int divisor, bool discloses) =>
        Assert.Equal(discloses, TopicHarness.Shown(Topic.Asked(QuestionForms.Quotient, dividend, divisor), QuestionForms.MapScale, paper, scale, 1));

    // PR 165 review: the same calculation in another unit, or by a visual of whole numbers.
    [Theory]
    [InlineData(QuestionForms.MapScale, 6, 200_000, 1, true)]
    [InlineData(QuestionForms.MapScale, 6, 500_000, 1, false)]
    [InlineData("times", 6, 2, 0, true)]
    [InlineData("times", 2, 6, 0, true)]
    [InlineData("times", 6, 3, 0, false)]
    [InlineData("quotient", 12, 2, 0, true)]
    [InlineData("quotient", 12, 6, 0, true)]
    [InlineData("quotient", 12, 4, 0, false)]
    public void A_visual_of_the_same_whole_numbers_shows_a_drawing(string type, int a, int b, int c, bool discloses)
    {
        Assert.Equal(discloses, c == 0 ? TopicHarness.Shown(Question(6, 200), type, a, b) : TopicHarness.Shown(Question(6, 200), type, a, b, c));
        Assert.Equal(discloses, c == 0 ? TopicHarness.Shown(Question(12, 200, MapScale.Paper), type, a, b) : TopicHarness.Shown(Question(12, 200, MapScale.Paper), type, a, b, c));
    }

    [Theory]
    [InlineData(7, 200, "7 \\cdot 0,002 = 0,014")] // a drawing in kilometres
    [InlineData(7, 200, "7 \\cdot 200 = 1400")]
    [InlineData(3, 500_000, "3 \\cdot 500000 = 1500000")]
    [InlineData(12, 500_000, "6000000 : 500000 = 12")]
    public void Every_unit_of_length_counts(int paper, int scale, string written) => Assert.True(TopicHarness.Written(Question(paper, scale), written));

    [Theory]
    [InlineData("6 \\cdot 0,5 = 3", true)]
    [InlineData("0.5 \\cdot 6 = 3", true)]
    [InlineData("3 : 0,5 = 6", true)]
    [InlineData("3 ÷ 6 = 0.50", true)]
    [InlineData("6 \\cdot 500 = 3000", true)] // in metres
    [InlineData("6 \\cdot 50000 = 300000", true)] // in centimetres
    [InlineData("(6 \\cdot 0,5) = 3", true)]
    [InlineData("6 \\cdot 0,5", false)]
    [InlineData("\\frac{3}{6}", false)]
    [InlineData("7 \\cdot 0,5 = 3,5", false)]
    [InlineData("6 \\cdot 5 = 30", false)]
    public void The_calculation_and_its_value_written_equal_show_it(string written, bool discloses)
    {
        Assert.Equal(discloses, TopicHarness.Written(Question(6, 50_000), written));
        Assert.Equal(discloses, TopicHarness.Written(Question(3000, 50_000, MapScale.Paper), written));
    }

    [Fact]
    public void The_check_asks_nothing_the_lesson_has_answered() => Topic.AssertLesson(
        worked: [Question(6, 50_000), Question(7, 200), Question(2250, 25_000, MapScale.Paper)],
        stepped: [Question(6, 50_000), Question(2250, 25_000, MapScale.Paper)],
        left: [Question(8, 20_000), Question(3, 500), Question(16_000, 200_000, MapScale.Paper)]);

    // The loader (FR-002).

    [Fact]
    public void A_fixed_question_loads_if_the_working_takes_it()
    {
        Assert.Equal("real(paper 6 cm, scale 1:50000)", Topic.Fixed("""{ "a": 6, "b": 50000, "c": 1 }""", "\"3\"").Prompt);
        var toPaper = Topic.Fixed("""{ "a": 2250, "b": 25000, "c": 2 }""", "\"9\"");
        Assert.Equal(("paper(real 2250 m, scale 1:25000)", 9), (toPaper.Prompt, (int)Topic.Steps(toPaper)[^1].Visual["x"]));
        Assert.Equal("scale.correct", Topic.Judge(toPaper, "9").Code);
        Assert.Contains("a fixed question on a length from the scale of a map or a drawing needs", Assert.Throws<ContentLoadException>(() => Topic.Fixed("""{ "a": 5, "b": 50000, "c": 1 }""", "\"2.5\"")).Message, StringComparison.Ordinal);
    }
}
