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
/// Division with a remainder (specs/097): the generator, judging what is left over, the bar in the working, and when a lesson shows
/// the answer.
/// </summary>
public sealed class DivisionRemainderTests
{
    private static readonly TopicHarness Topic = new("numbers.division-with-remainder", "division-with-remainder", QuestionForms.DivisionRemainder, "remainder-bar", SignedGenerator.DivisionRemainder());

    private static Instance Question(int a, int b) => Topic.Question(a, b);

    // The generator (FR-001, FR-002).

    [Theory]
    [InlineData(0, 74, 2, 5, 2, 9)]
    [InlineData(1, 186, 6, 9, 2, 9)]
    [InlineData(2, 254, 2, 9, 10, 49)]
    public void Each_family_has_its_questions(int family, int size, int minBy, int maxBy, int minTimes, int maxTimes)
    {
        var questions = Topic.Pool(Topic.Families[family]);
        Assert.Equal((size, size), (questions.Count, questions.Select(q => q.Prompt).Distinct().Count()));
        Assert.All(questions, q => Assert.True(DivisionRemainder.Supports(q.A, q.B)));
        Assert.All(questions, q => Assert.True(q.B >= minBy && q.B <= maxBy && q.A / q.B >= minTimes && q.A / q.B <= maxTimes));
    }

    [Theory]
    [InlineData(17, 5, true)]
    [InlineData(5, 2, true)]
    [InlineData(99, 2, true)]
    [InlineData(15, 5, false)] // nothing is left over
    [InlineData(12, 5, false)] // 2 groups, and 2 left over
    [InlineData(7, 5, false)] // one group
    [InlineData(3, 5, false)]
    [InlineData(101, 5, false)]
    [InlineData(23, 10, false)]
    [InlineData(17, 1, false)]
    [InlineData(17, 0, false)]
    [InlineData(-17, 5, false)]
    [InlineData(int.MinValue, -1, false)]
    public void Something_is_always_left_over(int a, int b, bool supported) => Assert.Equal(supported, DivisionRemainder.Supports(a, b));

    // Judging (FR-001).

    [Theory]
    [InlineData(38, 7, "3", "rem.correct")]
    [InlineData(38, 7, "5", "rem.count")]
    [InlineData(38, 7, "35", "rem.used")]
    [InlineData(38, 7, "10", "rem.large")] // one group too few
    [InlineData(38, 7, "38", "rem.large")]
    [InlineData(38, 7, "7", "rem.large")]
    [InlineData(38, 7, "0", "rem.none")]
    [InlineData(38, 7, "4", "rem.missing")]
    [InlineData(38, 7, "2", "rem.generic")]
    [InlineData(38, 7, "-4", "rem.generic")]
    [InlineData(14, 4, "2", "rem.correct")] // as much is missing as is left over
    [InlineData(23, 7, "3", "rem.count")]
    [InlineData(31, 9, "3", "rem.count")]
    [InlineData(38, 7, "?", "invalid.notAnInteger")]
    public void An_answer_is_named(int a, int b, string text, string code)
    {
        var result = Topic.Judge(Question(a, b), text);
        Assert.Equal(code, result.Code);
        Assert.Equal(code == "rem.correct", result.Values.ContainsKey("x"));
    }

    private static IEnumerable<(int Value, string Code)> Slips(Instance q)
    {
        var (times, x) = (q.A / q.B, q.A % q.B);
        yield return (times, "count");
        yield return (q.A - x, "used");
        yield return (q.A, "large");
        yield return (0, "none");
        if (q.B - x != x && q.B - x != times)
        {
            yield return (q.B - x, "missing");
        }

        yield return (-1, "generic");
    }

    [Fact]
    public void Every_slip_gets_its_own_code()
    {
        Assert.All(Topic.Everything, q => Assert.All(Slips(q), slip => Assert.Equal((q.Prompt, slip.Value, $"rem.{slip.Code}"), (q.Prompt, slip.Value, Topic.Judge(q, slip.Value.ToString(CultureInfo.InvariantCulture)).Code))));
        Topic.AssertDeclaredCodes(q => Slips(q).Select(slip => $"rem.{slip.Code}"));
        Assert.Equal(FeedbackCodes.DivisionRemainderMisconceptions, TopicHarness.Catalog.Validators["division-remainder-answer@1"].Emits);
    }

    // The working (FR-003).

    [Fact]
    public void The_groups_come_first_and_then_what_is_left_over()
    {
        var steps = Topic.Steps(Question(17, 5));
        Assert.Equal(["explain.remainder.start", "explain.remainder.groups", "explain.remainder.solved"], steps.Select(s => s.Text.Code));
        Assert.Equal((3, 5, 15, 20), ((int)steps[1].Text.Values["n"], (int)steps[1].Text.Values["b"], (int)steps[1].Text.Values["u"], (int)steps[1].Text.Values["m"]));
        Assert.Equal((3, 15), ((int)steps[1].Visual["groups"], (int)steps[1].Visual["used"]));
        Assert.Equal((17, 15, 2), ((int)steps[2].Text.Values["a"], (int)steps[2].Text.Values["u"], (int)steps[2].Visual["x"]));
    }

    [Fact]
    public void Every_question_has_help_whose_last_step_alone_is_right() => Topic.AssertHelpNamesTheAnswerLast();

    [Fact]
    public void Numbers_the_working_does_not_take_are_refused() => Assert.Throws<UnsupportedStepsException>(() => Topic.Steps(Question(15, 5)));

    // Lessons (FR-004).

    private static bool Reads(Instance question, string expression) => LessonDisclosure.For(new LessonFacts([new LessonExpression(expression)], []), question).Discloses;

    [Theory]
    [InlineData("17 = 3 \\cdot 5 + 2", true)]
    [InlineData("5 \\cdot 3 + 2 = 17", true)]
    [InlineData("17 = 2 + 3 \\cdot 5", true)]
    [InlineData("17 - 15 = 2", true)]
    [InlineData("17 - 3 \\cdot 5 = 2", true)]
    [InlineData("15 + 2 = 17", true)]
    [InlineData("3 \\cdot 5 = 15", false)]
    [InlineData("17 - 10 = 7", false)]
    [InlineData("17 = 2 \\cdot 5 + 7", false)]
    [InlineData("17 = 3 \\cdot 5 + 3", false)]
    [InlineData("17 : 5", false)]
    public void The_groups_and_what_is_left_over_show_the_answer(string expression, bool discloses) => Assert.Equal(discloses, Reads(Question(17, 5), expression));

    [Fact]
    public void Visuals_show_the_answer_to_each_other()
    {
        Assert.True(TopicHarness.Shown(Question(17, 5), QuestionForms.DivisionRemainder, 17, 5));
        Assert.True(TopicHarness.Shown(Question(17, 5), QuestionForms.DivisionRemainder, 17, 3)); // 17 − 15 = 2 there too
        Assert.False(TopicHarness.Shown(Question(17, 5), QuestionForms.DivisionRemainder, 17, 4));
        Assert.False(TopicHarness.Shown(Question(17, 5), QuestionForms.DivisionRemainder, 22, 5));
        Assert.True(TopicHarness.Shown(Question(11, 4), QuestionForms.FractionMixed, 11, 4)); // 11 − 8 = 3
        Assert.True(TopicHarness.Shown(Question(17, 5), QuestionForms.MixedFraction, 3, 2, 5)); // 3 · 5 + 2 = 17
        Assert.True(TopicHarness.Shown(Question(17, 5), QuestionForms.Substitution, 5, 2, 3));
        Assert.False(TopicHarness.Shown(Question(17, 5), QuestionForms.MixedFraction, 3, 1, 5));
        Assert.True(TopicHarness.Shown(Topic.Asked(QuestionForms.TwoDigitProduct, 45, 2), QuestionForms.Distance, 45, 2));
        Assert.False(TopicHarness.Shown(Topic.Asked(QuestionForms.TwoDigitProduct, 45, 3), QuestionForms.Distance, 45, 2));
        Assert.True(TopicHarness.Shown(Topic.Asked(QuestionForms.IntegerDifference, 17, 15), QuestionForms.DivisionRemainder, 17, 5));
        Assert.True(TopicHarness.Shown(Topic.Asked(QuestionForms.Times, 5, 3), QuestionForms.DivisionRemainder, 17, 5));
        Assert.True(TopicHarness.Shown(Topic.Asked(QuestionForms.Quotient, 15, 5), QuestionForms.DivisionRemainder, 17, 5));
        Assert.True(TopicHarness.Shown(Topic.Asked(QuestionForms.Times, 2, 4), QuestionForms.FractionMixed, 11, 4));
        Assert.False(TopicHarness.Shown(Topic.Asked(QuestionForms.Times, 4, 5), QuestionForms.DivisionRemainder, 17, 5));
        Assert.False(TopicHarness.Shown(Topic.Asked(QuestionForms.Times, 3, 5), QuestionForms.DivisionRemainder, 15, 5)); // one that cannot be shown
    }

    [Fact]
    public void The_check_asks_nothing_the_lesson_has_answered() => Topic.AssertLesson(
        worked: [Question(23, 4)],
        stepped: [Question(17, 5), Question(50, 8), Question(47, 3)],
        left: [Question(22, 4), Question(38, 7), Question(85, 6)]);

    // The loader (FR-002).

    [Fact]
    public void A_fixed_question_loads_if_the_working_takes_it()
    {
        var question = Topic.Fixed("""{ "a": 17, "b": 5 }""", "2");
        Assert.Equal(("remainder(17, 5)", 2), (question.Prompt, (int)Topic.Steps(question)[^1].Visual["x"]));
        Assert.Contains("needs a number a up to 99", Assert.Throws<ContentLoadException>(() => Topic.Fixed("""{ "a": 15, "b": 5 }""", "0")).Message, StringComparison.Ordinal);
    }
}
