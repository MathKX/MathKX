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
/// The volume of a pyramid (specs/107): the generator, judging an answer, the working, and when a lesson shows the answer. The pyramid is
/// <c>c</c> high, on a rectangle <c>a</c> long and <c>b</c> wide.
/// </summary>
public sealed class PyramidTests
{
    private static readonly TopicHarness Topic = new("geometry.pyramid-volume", "pyramid-volume", QuestionForms.PyramidVolume, "pyramid-box", SignedGenerator.PyramidVolume());

    private static Instance Question(int a, int b, int c) => Topic.Question(a, b, c);

    // The generator (FR-001, FR-002).

    [Theory]
    [InlineData(0, 26)]
    [InlineData(1, 108)]
    [InlineData(2, 143)]
    public void Each_family_has_its_questions(int family, int size)
    {
        var questions = Topic.Pool(Topic.Families[family]);
        Assert.Equal((size, size), (questions.Count, questions.Select(q => q.Prompt).Distinct().Count()));
        Assert.All(questions, q => Assert.True(Pyramid.Supports(q.A, q.B, q.C!.Value)));
        Assert.All(questions, q => Assert.Equal(q.A * q.B * q.C!.Value, 3 * Pyramid.Answer(q.A, q.B, q.C.Value)));
        Assert.All(questions, q => Assert.Equal(family, q.C!.Value % 3 != 0 ? 2 : q.A == q.B ? 0 : 1));
    }

    [Theory]
    [InlineData(6, 4, 9, true)]
    [InlineData(2, 2, 6, true)]
    [InlineData(10, 10, 12, true)]
    [InlineData(9, 4, 7, true)]
    [InlineData(4, 6, 9, false)] // wider than it is long
    [InlineData(5, 4, 7, false)] // 46 and two thirds
    [InlineData(6, 4, 3, false)] // the area of the base is the answer
    [InlineData(2, 2, 12, false)] // 16 = 2 + 2 + 12
    [InlineData(3, 2, 5, false)] // 10 = 3 + 2 + 5
    [InlineData(11, 3, 6, false)]
    [InlineData(6, 1, 6, false)]
    [InlineData(6, 4, 15, false)]
    [InlineData(6, 0, 9, false)]
    [InlineData(int.MaxValue, int.MaxValue, 9, false)]
    public void Only_whole_volumes_that_no_slip_gives_are_asked(int a, int b, int c, bool supported) => Assert.Equal(supported, Pyramid.Supports(a, b, c));

    // Judging (FR-001).

    [Theory]
    [InlineData(6, 4, 9, "72", "pyramid.correct")]
    [InlineData(6, 4, 9, "72 cm³", "pyramid.correct")]
    [InlineData(6, 4, 9, "72 cm3", "pyramid.correct")]
    [InlineData(6, 4, 9, "216", "pyramid.box")]
    [InlineData(6, 4, 9, "108", "pyramid.half")]
    [InlineData(6, 4, 9, "24", "pyramid.base")]
    [InlineData(6, 4, 9, "19", "pyramid.added")]
    [InlineData(6, 4, 9, "8", "pyramid.generic")]
    [InlineData(6, 4, 9, "0", "pyramid.generic")]
    [InlineData(6, 4, 9, "-72", "pyramid.generic")]
    [InlineData(6, 4, 9, "?", "invalid.notAnInteger")]
    [InlineData(9, 5, 7, "157", "pyramid.generic")] // half of 315 is not whole
    public void An_answer_is_named(int a, int b, int c, string text, string code)
    {
        var result = Topic.Judge(Question(a, b, c), text);
        Assert.Equal(code, result.Code);
        Assert.Equal(code == "pyramid.correct", result.Values.ContainsKey("x"));
    }

    private static IEnumerable<(long Value, string Code)> Slips(Instance q)
    {
        var (a, b, c) = (q.A, q.B, q.C!.Value);
        yield return (a * b * c, "box");
        yield return (a * b, "base");
        yield return (0, "generic");
        if (a * b * c % 2 == 0)
        {
            yield return (a * b * c / 2, "half");
        }

        if (a + b + c != a * b)
        {
            yield return (a + b + c, a * b * c == 2 * (a + b + c) ? "half" : "added");
        }
    }

    [Fact]
    public void Every_slip_gets_its_own_code_in_every_question()
    {
        Assert.All(Topic.Everything, q => Assert.All(Slips(q), slip => Assert.Equal((q.Prompt, slip.Value, $"pyramid.{slip.Code}"), (q.Prompt, slip.Value, Topic.Judge(q, slip.Value.ToString(CultureInfo.InvariantCulture)).Code))));
        Topic.AssertDeclaredCodes(q => Slips(q).Select(slip => $"pyramid.{slip.Code}"));
        Assert.Equal(FeedbackCodes.PyramidVolumeMisconceptions, TopicHarness.Catalog.Validators["pyramid-volume-answer@1"].Emits);
    }

    // The working (FR-003).

    [Fact]
    public void The_base_and_the_box_come_before_the_answer()
    {
        var steps = Topic.Steps(Question(6, 4, 9));
        Assert.Equal(["explain.pyramid.base", "explain.pyramid.box", "explain.pyramid.solved"], steps.Select(s => s.Text.Code));
        Assert.Equal((6, 4, 24), ((int)steps[0].Text.Values["a"], (int)steps[0].Text.Values["b"], (int)steps[0].Text.Values["g"]));
        Assert.Equal((24, 9, 216), ((int)steps[1].Text.Values["g"], (int)steps[1].Text.Values["c"], (int)steps[1].Text.Values["p"]));
        Assert.Equal((216, 72), ((int)steps[2].Text.Values["p"], (int)steps[2].Text.Values["x"]));
        Assert.All(steps, s => Assert.Equal(24, (int)s.Visual["base"]));
        Assert.Equal([false, true, true], steps.Select(s => s.Visual.ContainsKey("box")));
        Assert.Equal((216, 72), ((int)steps[2].Visual["box"], (int)steps[2].Visual["x"]));
    }

    [Fact]
    public void Every_question_has_help_whose_last_step_alone_is_right() => Topic.AssertHelpNamesTheAnswerLast();

    [Fact]
    public void A_pyramid_the_working_does_not_take_is_refused() => Assert.Throws<UnsupportedStepsException>(() => Topic.Steps(Question(5, 4, 7)));

    // Lessons (FR-004).

    [Theory]
    [InlineData("216 : 3 = 72", true)]
    [InlineData("\\frac{216}{3} = 72", true)]
    [InlineData("6 \\cdot 4 \\cdot 9 : 3 = 72", true)]
    [InlineData("\\frac{6 \\cdot 4 \\cdot 9}{3} = 72", true)]
    [InlineData("V = \\frac{24 \\cdot 9}{3} = \\frac{216}{3} = 72", true)]
    [InlineData("\\frac{1}{3} \\cdot 24 \\cdot 9 = 72", true)]
    [InlineData("\\frac{1}{3} \\cdot 216 = 72", true)]
    [InlineData("9 \\cdot 6 \\cdot 4 : 3 = 72", true)]
    [InlineData("24 \\cdot 3 = 72", true)]
    [InlineData("8 \\cdot 9 = 72", true)]
    [InlineData("2 \\cdot 4 \\cdot 9 = 72", true)]
    [InlineData("24 \\cdot 9 = 216", false)]
    [InlineData("6 \\cdot 4 = 24", false)]
    [InlineData("216 : 3", false)]
    [InlineData("144 : 2 = 72", false)]
    [InlineData("219 : 3 = 73", false)]
    public void Any_of_the_last_calculations_shows_the_answer(string expression, bool shown) => Assert.Equal(shown, TopicHarness.Written(Question(6, 4, 9), expression));

    [Theory]
    [InlineData("\\frac{6^2 \\cdot 5}{3} = 60")]
    [InlineData("6² \\cdot 5 : 3 = 60")]
    [InlineData("6^{2} \\cdot 5 : 3 = 60")]
    public void The_square_of_a_side_is_read(string expression) => Assert.True(TopicHarness.Written(Question(6, 6, 5), expression));

    [Theory]
    [InlineData("6³ : 3 = 72", true)]
    [InlineData("\\frac{6^3}{3} = 72", true)]
    [InlineData("6^{3} : 3 = 72", true)]
    [InlineData("6^{4} : 18 = 72", false)]
    public void The_cube_of_a_side_is_read(string expression, bool shown) => Assert.Equal(shown, TopicHarness.Written(Question(6, 6, 6), expression));

    [Fact]
    public void Visuals_show_a_volume_of_the_same_size_and_the_calculations_of_other_topics()
    {
        Assert.True(TopicHarness.Shown(Question(6, 4, 9), QuestionForms.PyramidVolume, 6, 4, 9));
        Assert.True(TopicHarness.Shown(Question(6, 4, 9), QuestionForms.PyramidVolume, 9, 4, 6)); // also 216 : 3
        Assert.False(TopicHarness.Shown(Question(6, 4, 9), QuestionForms.PyramidVolume, 6, 5, 9));
        Assert.False(TopicHarness.Shown(Question(6, 4, 9), QuestionForms.CuboidVolume, 6, 4, 9)); // only the box
        Assert.True(TopicHarness.Shown(Topic.Asked(QuestionForms.CuboidVolume, 6, 4, 9), QuestionForms.PyramidVolume, 6, 4, 9));
        Assert.False(TopicHarness.Shown(Topic.Asked(QuestionForms.CuboidVolume, 6, 4, 8), QuestionForms.PyramidVolume, 6, 4, 9));
        Assert.True(TopicHarness.Shown(Topic.Asked(QuestionForms.BoxHeight, 216, 6, 4), QuestionForms.PyramidVolume, 6, 4, 9));
        Assert.True(TopicHarness.Shown(Topic.Asked(QuestionForms.Times, 6, 4), QuestionForms.PyramidVolume, 6, 4, 9));
        Assert.True(TopicHarness.Shown(Topic.Asked(QuestionForms.Times, 24, 9), QuestionForms.PyramidVolume, 6, 4, 9));
        Assert.True(TopicHarness.Shown(Topic.Asked(QuestionForms.Quotient, 216, 3), QuestionForms.PyramidVolume, 6, 4, 9));
        // PR 191 review: a product with 3 divided out first, the base as a rectangle, and a third of the box.
        Assert.True(TopicHarness.Shown(Question(9, 2, 6), QuestionForms.PyramidVolume, 9, 4, 7)); // 9 · 4 = 36, as 9 · (2 · 6 : 3)
        Assert.True(TopicHarness.Shown(Question(9, 2, 6), QuestionForms.Times, 9, 4));
        Assert.False(TopicHarness.Shown(Question(9, 2, 6), QuestionForms.Times, 9, 5));
        Assert.True(TopicHarness.Shown(Topic.Asked(QuestionForms.GridArea, 4, 6), QuestionForms.PyramidVolume, 6, 4, 9));
        Assert.True(TopicHarness.Shown(Topic.Asked(QuestionForms.SideArea, 6, 4), QuestionForms.PyramidVolume, 6, 4, 9));
        Assert.False(TopicHarness.Shown(Topic.Asked(QuestionForms.GridArea, 24, 9), QuestionForms.PyramidVolume, 6, 4, 9));
        Assert.True(TopicHarness.Shown(Topic.Asked(QuestionForms.FractionOf, 1, 3, 24), QuestionForms.PyramidVolume, 2, 2, 6));
        Assert.False(TopicHarness.Shown(Topic.Asked(QuestionForms.FractionOf, 2, 3, 24), QuestionForms.PyramidVolume, 2, 2, 6));
        Assert.True(TopicHarness.Shown(Question(2, 2, 6), QuestionForms.FractionOf, 1, 3, 24));
        Assert.False(TopicHarness.Shown(Topic.Asked(QuestionForms.Times, 6, 9), QuestionForms.PyramidVolume, 6, 4, 9));
        Assert.False(TopicHarness.Shown(Topic.Asked(QuestionForms.Times, 5, 4), QuestionForms.PyramidVolume, 5, 4, 7)); // not a question
    }

    [Fact]
    public void The_check_asks_nothing_the_lesson_has_answered() => Topic.AssertLesson(
        worked: [Question(6, 4, 9), Question(9, 4, 7)],
        stepped: [Question(6, 4, 9), Question(5, 5, 6), Question(9, 4, 7)],
        left: [Question(4, 4, 9), Question(8, 5, 6), Question(6, 5, 4)]);

    // The loader (FR-002).

    [Fact]
    public void A_fixed_question_loads_if_the_working_takes_it()
    {
        var question = Topic.Fixed("""{ "a": 6, "b": 4, "c": 9 }""", "72");
        Assert.Equal(("pyramid(6, 4, 9)", 72), (question.Prompt, (int)Topic.Steps(question)[^1].Visual["x"]));
        Assert.Contains("a fixed question on the volume of a pyramid needs", Assert.Throws<ContentLoadException>(() => Topic.Fixed("""{ "a": 5, "b": 4, "c": 7 }""", "46")).Message, StringComparison.Ordinal);
    }
}
