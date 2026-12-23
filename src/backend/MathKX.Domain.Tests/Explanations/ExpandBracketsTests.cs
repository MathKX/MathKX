using System.Globalization;
using MathKX.Content;
using MathKX.Domain.Explanations;
using MathKX.Domain.Generators;
using MathKX.Domain.Instances;
using MathKX.Domain.Results;
using MathKX.Domain.Validators;

namespace MathKX.Domain.Tests.Explanations;

/// <summary>
/// Expanding brackets (specs/088): the generator, judging the number without x, the box in the working, and when a lesson shows
/// the answer. The third number is negative when it is subtracted.
/// </summary>
public sealed class ExpandBracketsTests
{
    private static readonly TopicHarness Topic = new("algebra.expanding-brackets", "expanding-brackets", QuestionForms.ExpandBrackets, "bracket-box", SignedGenerator.ExpandBrackets());

    private static Instance Question(int a, int b, int c) => Topic.Question(a, b, c);

    // The generator (FR-001, FR-002).

    [Fact]
    public void Each_family_has_its_questions()
    {
        (int Size, Func<Instance, bool> Fits)[] families =
        [
            (56, q => q is { A: > 0, B: 1, C: > 0 }),
            (204, q => q is { A: > 0, B: > 1, C: < 0 }),
            (200, q => q is { A: < 0, B: > 1 }),
        ];
        Assert.All(families.Zip(Topic.Families), pair =>
        {
            var questions = Topic.Pool(pair.Second);
            Assert.Equal((pair.First.Size, pair.First.Size), (questions.Count, questions.Select(q => q.Prompt).Distinct().Count()));
            Assert.All(questions, q => Assert.True(pair.First.Fits(q) && ExpandBrackets.Supports(q.A, q.B, q.C!.Value)));
        });
        Assert.Equal([-1, 1], Topic.Pool(Topic.Families[2]).Select(q => Math.Sign(q.C!.Value)).Distinct().Order());
    }

    [Theory]
    [InlineData(3, 1, 4, true)]
    [InlineData(3, 2, -4, true)]
    [InlineData(-2, 3, -5, true)]
    [InlineData(-3, 1, 5, true)]
    [InlineData(2, 1, 2, false)] // 2 + 2 is 2 · 2
    [InlineData(3, 4, 4, false)] // the same number before x and without it
    [InlineData(3, 4, -4, false)]
    [InlineData(1, 2, 4, false)]
    [InlineData(-1, 2, 4, false)]
    [InlineData(0, 2, 4, false)]
    [InlineData(10, 2, 4, false)]
    [InlineData(-6, 2, 4, false)]
    [InlineData(3, 0, 4, false)]
    [InlineData(3, 6, 4, false)]
    [InlineData(3, 2, 1, false)]
    [InlineData(3, 2, 0, false)]
    [InlineData(3, 2, -1, false)]
    [InlineData(3, 2, 10, false)]
    [InlineData(3, 2, -10, false)]
    [InlineData(int.MaxValue, int.MaxValue, int.MaxValue, false)]
    [InlineData(int.MinValue, int.MinValue, int.MinValue, false)]
    public void Only_brackets_whose_slips_can_be_told_apart_are_asked(int a, int b, int c, bool supported) => Assert.Equal(supported, ExpandBrackets.Supports(a, b, c));

    [Fact]
    public void The_prompt_writes_x_alone_and_a_subtracted_number() =>
        Assert.Equal(("3(x + 4)", "3(2x - 4)", "-2(3x - 5)"), (Question(3, 1, 4).Prompt, Question(3, 2, -4).Prompt, Question(-2, 3, -5).Prompt));

    // Judging (FR-001).

    [Theory]
    [InlineData(3, 1, 4, "12", "expand.correct")]
    [InlineData(3, 1, 4, "4", "expand.kept")]
    [InlineData(3, 1, 4, "7", "expand.added")]
    [InlineData(3, 1, 4, "-12", "expand.sign")]
    [InlineData(3, 1, 4, "3", "expand.before")]
    [InlineData(3, 1, 4, "15", "expand.collected")]
    [InlineData(3, 1, 4, "5", "expand.generic")]
    [InlineData(3, 2, -4, "-12", "expand.correct")]
    [InlineData(3, 2, -4, "−12", "expand.correct")]
    [InlineData(3, 2, -4, "12", "expand.sign")]
    [InlineData(3, 2, -4, "-4", "expand.kept")]
    [InlineData(3, 2, -4, "-1", "expand.added")]
    [InlineData(-2, 3, -5, "10", "expand.correct")]
    [InlineData(-2, 3, -5, "-10", "expand.sign")]
    [InlineData(-2, 3, -5, "-6", "expand.before")]
    [InlineData(-2, 3, -5, "4", "expand.collected")]
    [InlineData(-2, 3, -5, "0", "expand.generic")]
    [InlineData(3, 1, 4, "3x + 12", "invalid.notAnInteger")]
    public void An_answer_is_named(int a, int b, int c, string text, string code)
    {
        var result = Topic.Judge(Question(a, b, c), text);
        Assert.Equal(code, result.Code);
        Assert.Equal(code == "expand.correct", result.Values.ContainsKey("x"));
    }

    private static IEnumerable<(int Value, string Code)> Slips(Instance q)
    {
        var (a, b, c) = (q.A, q.B, q.C!.Value);
        return [(c, "kept"), (a + c, "added"), (-a * c, "sign"), (a * b, "before"), (a * (b + c), "collected"), (1000, "generic")];
    }

    [Fact]
    public void Every_slip_gets_its_own_code_in_every_question()
    {
        Assert.All(Topic.Everything, q => Assert.All(Slips(q), slip => Assert.Equal((q.Prompt, slip.Value, $"expand.{slip.Code}"), (q.Prompt, slip.Value, Topic.Judge(q, slip.Value.ToString(CultureInfo.InvariantCulture)).Code))));
        Topic.AssertDeclaredCodes(q => Slips(q).Select(slip => $"expand.{slip.Code}"));
        Assert.Equal(FeedbackCodes.ExpandBracketsMisconceptions, TopicHarness.Catalog.Validators["expand-brackets-answer@1"].Emits);
    }

    // The working (FR-003).

    [Theory]
    [InlineData(3, 1, 4, "firstOne", "solvedPlus", 3, 12)]
    [InlineData(3, 2, -4, "first", "solvedMinus", 6, -12)]
    [InlineData(-2, 3, -5, "first", "solvedPlus", -6, 10)]
    public void Each_term_is_multiplied_in_turn(int a, int b, int c, string second, string third, int first, int x)
    {
        var steps = Topic.Steps(Question(a, b, c));
        Assert.Equal(["explain.expandBrackets.start", $"explain.expandBrackets.{second}", $"explain.expandBrackets.{third}"], steps.Select(s => s.Text.Code));
        Assert.All(steps, s => Assert.Equal((a, b, c), ((int)s.Visual["a"], (int)s.Visual["b"], (int)s.Visual["c"])));
        Assert.Equal([false, true, true], steps.Select(s => s.Visual.ContainsKey("first")));
        Assert.Equal((first, x), ((int)steps[1].Visual["first"], (int)steps[2].Visual["x"]));
    }

    [Fact]
    public void Every_question_has_help_whose_last_step_alone_is_right() => Topic.AssertHelpNamesTheAnswerLast();

    [Fact]
    public void Numbers_the_working_does_not_take_are_refused() => Assert.Throws<UnsupportedStepsException>(() => Topic.Steps(Question(3, 4, 4)));

    // Lessons (FR-004).

    [Theory]
    [InlineData(3, 2, -4, true)]
    [InlineData(3, 5, -4, true)] // it works out 3 · (−4) too
    [InlineData(-4, 2, 3, true)]
    [InlineData(3, 2, -5, false)]
    [InlineData(3, 2, 4, false)]
    [InlineData(3, 4, -4, false)] // a visual that cannot be shown
    public void A_visual_with_the_same_product_shows_the_answer(int a, int b, int c, bool discloses) =>
        Assert.Equal(discloses, TopicHarness.Shown(Question(3, 2, -4), QuestionForms.ExpandBrackets, a, b, c));

    [Theory]
    [InlineData("3(2x - 4) = 6x - 12", true)]
    [InlineData("6x − 12 = 3(2x − 4)", true)]
    [InlineData("3 \\cdot (2x - 4) = 6x - 12", true)]
    [InlineData("(2x - 4) \\cdot 3 = 6x - 12", true)]
    [InlineData("(3)(2x - 4) = 6x - 12", true)]
    [InlineData("3(-4 + 2x) = -12 + 6x", true)]
    [InlineData("3(2a - 4) = 6a - 12", true)]
    [InlineData("3(2A - 4) = 6A - 12", true)]
    [InlineData("3(2x - 4) = 6x + (-12)", true)]
    [InlineData("3(2x - 4) = 3 \\cdot 2x - 12", true)] // the number without x is worked out
    [InlineData("3(2x - 4) = 3 \\cdot 2x + 3 \\cdot (-4) = 6x - 12", true)]
    // PR 171 review: a signed number in the brackets, and x terms that are not collected yet.
    [InlineData("3(2x + (-4)) = 6x - 12", true)]
    [InlineData("(2x + (-4)) \\cdot 3 = 6x - 12", true)]
    [InlineData("3 \\cdot ((2x) - 4) = 6x - 12", true)]
    [InlineData("3(2x - 4) = 2x + 2x + 2x - 12", true)]
    [InlineData("3(2x - 4) = -12 + 2x + 4x", true)]
    [InlineData("3(2x - 4) = 2x + 2x - 12", false)]
    [InlineData("3(2x - 4) = 2x - 4 + 2x - 4 + 2x - 4", false)]
    [InlineData("(2x - 4) - 3 = 6x - 12", false)]
    [InlineData("2 + 3(2x - 4) = 6x - 12", false)]
    [InlineData("3(2x - 4 = 6x - 12", false)]
    [InlineData("3 \\cdot (-4) = -12", true)]
    [InlineData("(-4) \\cdot 3 = -12", true)]
    [InlineData("3(2x - 4)", false)]
    [InlineData("3(2x - 4) = 3 \\cdot 2x + 3 \\cdot (-4)", false)]
    [InlineData("3(2x - 4) = 6x - 3 \\cdot 4", false)]
    [InlineData("3(2x - 4) = 6y - 12", false)]
    [InlineData("3(2x - 4) = 6x - 4", false)]
    [InlineData("3(2x - 5) = 6x - 15", false)]
    [InlineData("3(2x + 4) = 6x + 12", false)]
    [InlineData("6x - 12 = 0", false)]
    [InlineData("3(2x - 4) = 12", false)]
    public void The_brackets_written_without_them_show_the_answer(string written, bool discloses) => Assert.Equal(discloses, TopicHarness.Written(Question(3, 2, -4), written));

    [Theory]
    [InlineData("-2(3x - 5) = -6x + 10", true)]
    [InlineData("-2(3x - 5) = 10 - 6x", true)]
    [InlineData("(-2)(3x - 5) = -6x + 10", true)]
    [InlineData("(3x - 5) \\cdot (-2) = -6x + 10", true)]
    [InlineData("2(3x - 5) = 6x - 10", false)]
    [InlineData("-2(3x - 5) = -6x - 10", false)]
    public void So_do_brackets_with_a_negative_number_in_front(string written, bool discloses) => Assert.Equal(discloses, TopicHarness.Written(Question(-2, 3, -5), written));

    [Fact]
    public void Lessons_on_the_product_and_on_the_brackets_count_for_each_other()
    {
        Assert.True(TopicHarness.Written(Question(3, 1, 4), "3(x + 4) = 3x + 12"));
        Assert.True(TopicHarness.Shown(Question(3, 1, 4), QuestionForms.Times, 4, 3));
        Assert.True(TopicHarness.Shown(Question(-2, 3, -5), QuestionForms.SignedProduct, -2, -5));
        Assert.True(TopicHarness.Shown(Topic.Asked(QuestionForms.Times, 4, 3), QuestionForms.ExpandBrackets, 3, 1, 4));
        Assert.True(TopicHarness.Shown(Topic.Asked(QuestionForms.SignedProduct, -5, -2), QuestionForms.ExpandBrackets, -2, 3, -5));
        Assert.False(TopicHarness.Shown(Topic.Asked(QuestionForms.Times, 3, 5), QuestionForms.ExpandBrackets, 3, 1, 4));
        Assert.False(TopicHarness.Shown(Topic.Asked(QuestionForms.SignedProduct, -2, 5), QuestionForms.ExpandBrackets, -2, 3, -5));
    }

    [Theory]
    [InlineData(QuestionForms.Quotient, 12, 3, true)]
    [InlineData(QuestionForms.Quotient, 12, 4, true)]
    [InlineData(QuestionForms.Quotient, 12, 6, false)]
    [InlineData(QuestionForms.Quotient, 15, 3, false)]
    public void The_product_shows_a_division_too(string form, int a, int b, bool discloses) => // PR 171 review
        Assert.Equal(discloses, TopicHarness.Shown(Topic.Asked(form, a, b), QuestionForms.ExpandBrackets, 3, 1, 4));

    [Theory]
    [InlineData(-12, 3, true)]
    [InlineData(-12, -4, true)]
    [InlineData(-12, -3, false)]
    [InlineData(-12, 6, false)]
    public void So_does_a_product_with_a_negative_number(int a, int b, bool discloses) =>
        Assert.Equal(discloses, TopicHarness.Shown(Topic.Asked(QuestionForms.SignedQuotient, a, b), QuestionForms.ExpandBrackets, 3, 2, -4));

    [Fact]
    public void The_check_asks_nothing_the_lesson_has_answered() => Topic.AssertLesson(
        worked: [Question(3, 1, 4), Question(3, 2, -4), Question(-2, 3, -5)],
        stepped: [Question(3, 1, 4), Question(3, 2, -4), Question(-2, 3, -5)],
        left: [Question(4, 1, 6), Question(5, 3, -2), Question(-3, 2, 7)]);

    // The loader (FR-002).

    [Fact]
    public void A_fixed_question_loads_if_the_working_takes_it()
    {
        var question = Topic.Fixed("""{ "a": -2, "b": 3, "c": -5 }""", "10");
        Assert.Equal(("-2(3x - 5)", 10), (question.Prompt, (int)Topic.Steps(question)[^1].Visual["x"]));
        Assert.Contains("needs a number a from 2 to 9", Assert.Throws<ContentLoadException>(() => Topic.Fixed("""{ "a": 3, "b": 4, "c": 4 }""", "12")).Message, StringComparison.Ordinal);
    }
}
