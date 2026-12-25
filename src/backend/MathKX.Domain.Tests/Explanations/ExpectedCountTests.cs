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
/// Expected numbers (specs/101): the generator, judging the answer, the working, and when a lesson shows the answer. The bag holds
/// <c>a</c> red and <c>b</c> blue balls, and there are <c>c</c> draws.
/// </summary>
public sealed class ExpectedCountTests
{
    private static readonly TopicHarness Topic = new("statistics.expected-number", "expected-number", QuestionForms.ExpectedCount, "draws-bar", SignedGenerator.ExpectedCount());

    private static Instance Question(int a, int b, int c) => Topic.Question(a, b, c);

    private static int Red(Instance q) => q.A * q.C!.Value / (q.A + q.B);

    // The generator (FR-001, FR-002).

    [Theory]
    [InlineData(0, 34)]
    [InlineData(1, 80)]
    [InlineData(2, 393)]
    public void Each_family_has_its_questions(int family, int size)
    {
        var questions = Topic.Pool(Topic.Families[family]);
        Assert.Equal((size, size), (questions.Count, questions.Select(q => q.Prompt).Distinct().Count()));
        Assert.All(questions, q => Assert.True(ExpectedCount.Supports(q.A, q.B, q.C!.Value)));
        Assert.All(questions, q => Assert.Equal(q.C, Red(q) + (q.B * q.C / (q.A + q.B)))); // whole numbers of both colours
        Assert.All(questions, q => Assert.True(family == 2 ? q.A >= 6 : q.A <= 5 && q.B <= 5 && q.C > 100 == (family == 1)));
    }

    [Theory]
    [InlineData(3, 2, 50, true)]
    [InlineData(8, 12, 100, true)]
    [InlineData(2, 18, 40, true)]
    [InlineData(3, 3, 60, false)] // equally many
    [InlineData(1, 4, 50, false)]
    [InlineData(9, 12, 210, false)] // 21 balls
    [InlineData(3, 2, 55, false)] // no whole tens
    [InlineData(3, 4, 50, false)] // not to be divided by 7
    [InlineData(8, 12, 20, false)] // one draw for each ball
    [InlineData(3, 2, 10, false)]
    [InlineData(3, 2, 310, false)]
    [InlineData(-3, 13, 50, false)]
    [InlineData(3, 2, int.MinValue, false)]
    [InlineData(int.MaxValue, int.MaxValue, int.MaxValue, false)]
    public void The_draws_can_be_shared_among_the_balls(int a, int b, int c, bool supported) => Assert.Equal(supported, ExpectedCount.Supports(a, b, c));

    // Judging (FR-001).

    [Theory]
    [InlineData(3, 2, 50, "30", "expect.correct")]
    [InlineData(3, 2, 50, "20", "expect.other")]
    [InlineData(3, 2, 50, "10", "expect.part")]
    [InlineData(3, 2, 50, "25", "expect.half")]
    [InlineData(3, 2, 50, "150", "expect.times")]
    [InlineData(3, 2, 50, "75", "expect.toOther")]
    [InlineData(3, 2, 50, "3", "expect.balls")]
    [InlineData(3, 2, 50, "28", "expect.generic")]
    [InlineData(3, 2, 50, "-30", "expect.generic")]
    [InlineData(4, 2, 60, "30", "expect.half")] // also 60 : 2, without the red balls
    [InlineData(15, 5, 60, "15", "expect.other")] // also the red balls
    [InlineData(3, 2, 50, "?", "invalid.notAnInteger")]
    public void An_answer_is_named(int a, int b, int c, string text, string code)
    {
        var result = Topic.Judge(Question(a, b, c), text);
        Assert.Equal(code, result.Code);
        Assert.Equal(code == "expect.correct", result.Values.ContainsKey("x"));
    }

    private static IEnumerable<(int Value, string Code)> Slips(Instance q)
    {
        var (a, b, c) = (q.A, q.B, q.C!.Value);
        var each = c / (a + b);
        yield return (b * each, "other");
        yield return (each, "part");
        yield return (c / 2, "half");
        yield return (a * c, "times");
        if (a * c % b == 0 && a != 2 * b && a * c / b != c / 2)
        {
            yield return (a * c / b, "toOther");
        }

        if (a != each && a != b * each)
        {
            yield return (a, "balls");
        }

        yield return (99999, "generic");
    }

    [Fact]
    public void Every_slip_gets_its_own_code_and_none_is_the_answer()
    {
        Assert.All(Topic.Everything, q => Assert.All(Slips(q), slip => Assert.Equal((q.Prompt, slip.Value, $"expect.{slip.Code}"), (q.Prompt, slip.Value, Topic.Judge(q, slip.Value.ToString(CultureInfo.InvariantCulture)).Code))));
        Topic.AssertDeclaredCodes(q => Slips(q).Select(slip => $"expect.{slip.Code}"));
        Assert.Equal(FeedbackCodes.ExpectedCountMisconceptions, TopicHarness.Catalog.Validators["expected-count-answer@1"].Emits);
    }

    // The working (FR-003).

    [Fact]
    public void A_part_for_each_ball_and_then_the_red_ones()
    {
        var steps = Topic.Steps(Question(3, 2, 50));
        Assert.Equal(["explain.expect.share", "explain.expect.part", "explain.expect.solved"], steps.Select(s => s.Text.Code));
        Assert.All(steps, s => Assert.Equal((5, 3), ((int)s.Visual["parts"], (int)s.Visual["marked"])));
        Assert.Equal((false, 10, 10), (steps[0].Visual.ContainsKey("each"), (int)steps[1].Visual["each"], (int)steps[1].Text.Values["k"]));
        Assert.Equal((30, 30), ((int)steps[2].Visual["x"], (int)steps[2].Text.Values["x"]));
    }

    [Fact]
    public void Only_the_last_step_says_the_answer() => Assert.All(Topic.Everything, q =>
    {
        var steps = Topic.Steps(q);
        Assert.Equal([false, false, true], steps.Select(s => s.Reveals));
        Assert.All(steps, s => Assert.Equal((s.Reveals, s.Reveals), (s.Visual.ContainsKey("x"), s.Text.Values.ContainsKey("x"))));
        Assert.Equal(Red(q), (int)steps[^1].Visual["x"]);
        Assert.All(steps, s => Assert.Contains(s.Text.Code, StepModels.TextCodes));
    });

    [Fact]
    public void Numbers_the_working_does_not_take_are_refused() => Assert.Throws<UnsupportedStepsException>(() => Topic.Steps(Question(3, 4, 50)));

    // Lessons (FR-004).

    private static bool Reads(Instance question, params string[] expressions) => LessonDisclosure.For(new LessonFacts([.. expressions.Select(e => new LessonExpression(e))], []), question).Discloses;

    [Theory]
    [InlineData(3, 2, 50, "\\frac{3}{5} \\cdot 50 = 30", true)]
    [InlineData(6, 4, 50, "\\frac{3}{5} \\cdot 50 = 30", true)]
    [InlineData(6, 4, 50, "\\frac{6}{10} \\cdot 50 = 30", true)]
    [InlineData(3, 2, 50, "10 \\cdot 3 = 30", true)]
    [InlineData(3, 2, 50, "3 \\cdot 10 = 30", true)]
    [InlineData(3, 2, 50, "50 : 5 \\cdot 3 = 30", true)]
    [InlineData(3, 2, 50, "\\frac{3 \\cdot 50}{5} = 30", true)]
    [InlineData(3, 2, 50, "150 : 5 = 30", true)]
    [InlineData(3, 2, 50, "0,6 \\cdot 50 = 30", true)]
    [InlineData(6, 4, 50, "\\frac{3}{5} = \\frac{30}{50}", true)]
    [InlineData(3, 2, 50, "\\frac{3}{5} = \\frac{6}{10}", false)]
    [InlineData(3, 2, 50, "80 - 50 = 30", false)]
    [InlineData(3, 2, 50, "50 : 5 = 10", false)]
    [InlineData(3, 2, 50, "\\frac{2}{5} \\cdot 50 = 20", false)]
    [InlineData(3, 2, 50, "20 + 10 = 30", false)]
    public void The_share_or_the_last_calculation_shows_the_answer(int a, int b, int c, string expression, bool discloses) => Assert.Equal(discloses, Reads(Question(a, b, c), expression));

    [Fact]
    public void Visuals_show_the_calculations_of_other_topics()
    {
        Assert.True(TopicHarness.Shown(Question(3, 2, 50), QuestionForms.ExpectedCount, 3, 2, 50));
        Assert.True(TopicHarness.Shown(Question(6, 4, 50), QuestionForms.ExpectedCount, 3, 2, 50)); // as large a share
        Assert.False(TopicHarness.Shown(Question(3, 2, 60), QuestionForms.ExpectedCount, 3, 2, 50));
        Assert.True(TopicHarness.Shown(Question(3, 2, 50), QuestionForms.FractionOf, 3, 5, 50));
        Assert.False(TopicHarness.Shown(Question(3, 2, 50), QuestionForms.FractionOf, 2, 5, 50));
        Assert.True(TopicHarness.Shown(Topic.Asked(QuestionForms.FractionOf, 3, 5, 50), QuestionForms.ExpectedCount, 3, 2, 50));
        Assert.True(TopicHarness.Shown(Topic.Asked(QuestionForms.FractionOf, 1, 5, 50), QuestionForms.ExpectedCount, 3, 2, 50));
        Assert.False(TopicHarness.Shown(Topic.Asked(QuestionForms.FractionOf, 2, 5, 50), QuestionForms.ExpectedCount, 3, 2, 50));
        Assert.True(TopicHarness.Shown(Topic.Asked(QuestionForms.Quotient, 50, 5), QuestionForms.ExpectedCount, 3, 2, 50));
        Assert.True(TopicHarness.Shown(Topic.Asked(QuestionForms.RatioShare, 3, 2, 50), QuestionForms.ExpectedCount, 3, 2, 50));
        Assert.False(TopicHarness.Shown(Topic.Asked(QuestionForms.RatioShare, 2, 3, 50), QuestionForms.ExpectedCount, 3, 2, 50));
        Assert.True(TopicHarness.Shown(Question(6, 4, 50), QuestionForms.RatioShare, 3, 2, 50));
        Assert.False(TopicHarness.Shown(Question(4, 6, 50), QuestionForms.RatioShare, 3, 2, 50));
        Assert.True(TopicHarness.Shown(Topic.Asked(QuestionForms.Times, 8, 5), QuestionForms.ExpectedCount, 8, 12, 100));
        Assert.False(TopicHarness.Shown(Topic.Asked(QuestionForms.Times, 3, 10), QuestionForms.ExpectedCount, 3, 4, 50)); // one that cannot be shown
    }

    [Fact]
    public void The_check_asks_nothing_the_lesson_has_answered() => Topic.AssertLesson(
        worked: [],
        stepped: [Question(3, 2, 50), Question(8, 12, 100)],
        left: [Question(4, 6, 30), Question(5, 3, 40), Question(7, 8, 150)]);

    // The loader (FR-002).

    [Fact]
    public void A_fixed_question_loads_if_the_working_takes_it()
    {
        var question = Topic.Fixed("""{ "a": 3, "b": 2, "c": 50 }""", "30");
        Assert.Equal(("expected(3 red, 2 blue, 50 draws)", 30), (question.Prompt, (int)Topic.Steps(question)[^1].Visual["x"]));
        Assert.Contains("needs different numbers a of red and b of blue balls", Assert.Throws<ContentLoadException>(() => Topic.Fixed("""{ "a": 3, "b": 4, "c": 50 }""", "21")).Message, StringComparison.Ordinal);
    }
}
