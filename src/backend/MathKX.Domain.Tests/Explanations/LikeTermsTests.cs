using System.Globalization;
using MathKX.Content;
using MathKX.Domain.Explanations;
using MathKX.Domain.Generators;
using MathKX.Domain.Instances;
using MathKX.Domain.Results;
using MathKX.Domain.Validators;

namespace MathKX.Domain.Tests.Explanations;

/// <summary>
/// Collecting like terms (specs/087): the generator, judging the number before x, the tiles in the working, and when a lesson
/// shows the answer. The third number is negative when the last term is subtracted.
/// </summary>
public sealed class LikeTermsTests
{
    private static readonly TopicHarness Topic = new("algebra.like-terms", "like-terms", QuestionForms.LikeTerms, "x-tiles", SignedGenerator.LikeTerms());

    private static Instance Question(int a, int b, int c) => Topic.Question(a, b, c);

    // The generator (FR-001, FR-002).

    [Theory]
    [InlineData(0, 528, 1, 1)]
    [InlineData(1, 105, -1, 1)]
    [InlineData(2, 111, -1, -1)]
    public void Each_family_has_its_questions(int family, int size, int last, int answer)
    {
        var questions = Topic.Pool(Topic.Families[family]);
        Assert.Equal((size, size), (questions.Count, questions.Select(q => q.Prompt).Distinct().Count()));
        Assert.All(questions, q => Assert.Equal((true, last, answer), (LikeTerms.Supports(q.A, q.B, q.C!.Value), Math.Sign(q.C.Value), Math.Sign(LikeTerms.Answer(q.A, q.C.Value)))));
    }

    [Theory]
    [InlineData(3, 4, 5, true)]
    [InlineData(9, 4, -3, true)]
    [InlineData(2, 3, -6, true)]
    [InlineData(10, 9, 9, true)]
    [InlineData(2, 3, 2, false)] // 2 · 2 is 2 + 2
    [InlineData(3, 8, 5, false)] // the answer is the number without x
    [InlineData(4, 1, -2, false)] // what is left is one of the two numbers
    [InlineData(2, 3, -7, false)] // the number without x counted too gives -2, the first number with its sign turned
    [InlineData(5, 3, -4, false)] // 1x is written x
    [InlineData(5, 3, -5, false)]
    [InlineData(4, 3, -5, false)]
    [InlineData(3, 4, 1, false)]
    [InlineData(3, 4, 10, false)]
    [InlineData(1, 4, 5, false)]
    [InlineData(11, 4, 5, false)]
    [InlineData(3, 0, 5, false)]
    [InlineData(3, 10, 5, false)]
    [InlineData(3, 4, -11, false)]
    [InlineData(int.MaxValue, int.MaxValue, int.MaxValue, false)]
    [InlineData(int.MinValue, int.MinValue, int.MinValue, false)]
    public void Only_terms_whose_slips_can_be_told_apart_are_asked(int a, int b, int c, bool supported) => Assert.Equal(supported, LikeTerms.Supports(a, b, c));

    [Fact]
    public void The_prompt_writes_a_subtracted_term_with_a_minus_sign() =>
        Assert.Equal(("3x + 4 + 5x = ?x + 4", "2x + 3 - 6x = ?x + 3"), (Question(3, 4, 5).Prompt, Question(2, 3, -6).Prompt));

    // Judging (FR-001).

    [Theory]
    [InlineData(3, 4, 5, "8", "liketerms.correct")]
    [InlineData(3, 4, 5, "12", "liketerms.constant")]
    [InlineData(3, 4, 5, "15", "liketerms.multiplied")]
    [InlineData(3, 4, 5, "3", "liketerms.one")]
    [InlineData(3, 4, 5, "5", "liketerms.one")]
    [InlineData(3, 4, 5, "4", "liketerms.generic")]
    [InlineData(3, 4, 5, "-8", "liketerms.generic")]
    [InlineData(9, 4, -3, "6", "liketerms.correct")]
    [InlineData(9, 4, -3, "10", "liketerms.constant")]
    [InlineData(9, 4, -3, "12", "liketerms.added")]
    [InlineData(9, 4, -3, "-6", "liketerms.sign")]
    [InlineData(9, 4, -3, "27", "liketerms.multiplied")]
    [InlineData(9, 4, -3, "-27", "liketerms.multiplied")]
    [InlineData(9, 4, -3, "3", "liketerms.one")]
    [InlineData(9, 4, -3, "-9", "liketerms.one")] // PR 170 review
    [InlineData(2, 3, -6, "-2", "liketerms.one")]
    [InlineData(9, 4, -3, "-3", "liketerms.one")]
    [InlineData(2, 3, -6, "-4", "liketerms.correct")]
    [InlineData(2, 3, -6, "−4", "liketerms.correct")]
    [InlineData(2, 3, -6, "4", "liketerms.sign")]
    [InlineData(2, 3, -6, "-1", "liketerms.constant")]
    [InlineData(2, 3, -6, "8", "liketerms.added")]
    [InlineData(2, 3, -6, "-4x", "invalid.notAnInteger")]
    public void An_answer_is_named(int a, int b, int c, string text, string code)
    {
        var result = Topic.Judge(Question(a, b, c), text);
        Assert.Equal(code, result.Code);
        Assert.Equal(code == "liketerms.correct", result.Values.ContainsKey("x"));
    }

    private static IEnumerable<(int Value, string Code)> Slips(Instance q)
    {
        var (a, c) = (q.A, q.C!.Value);
        IEnumerable<(int, string)> either = [(a + q.B + c, "constant"), (a * c, "multiplied"), (a, "one"), (c, "one"), (1000, "generic")];
        return c > 0 ? either : [.. either, (-a * c, "multiplied"), (-a, "one"), (-c, "one"), (a - c, "added"), (-a - c, "sign")];
    }

    [Fact]
    public void Every_slip_gets_its_own_code_in_every_question()
    {
        Assert.All(Topic.Everything, q => Assert.All(Slips(q), slip => Assert.Equal((q.Prompt, slip.Value, $"liketerms.{slip.Code}"), (q.Prompt, slip.Value, Topic.Judge(q, slip.Value.ToString(CultureInfo.InvariantCulture)).Code))));
        Topic.AssertDeclaredCodes(q => Slips(q).Select(slip => $"liketerms.{slip.Code}"));
        Assert.Equal(FeedbackCodes.LikeTermsMisconceptions, TopicHarness.Catalog.Validators["like-terms-answer@1"].Emits);
    }

    // The working (FR-003).

    [Fact]
    public void Terms_that_are_added_are_put_together()
    {
        var steps = Topic.Steps(Question(3, 4, 5));
        Assert.Equal(["explain.likeTerms.startPlus", "explain.likeTerms.group", "explain.likeTerms.solvedPlus"], steps.Select(s => s.Text.Code));
        Assert.All(steps, s => Assert.Equal((3, 4, 5, false), ((int)s.Visual["a"], (int)s.Visual["b"], (int)s.Visual["c"], s.Visual.ContainsKey("crossed"))));
        Assert.Equal([false, true, true], steps.Select(s => s.Visual.ContainsKey("grouped")));
        Assert.Equal(8, (int)steps[2].Visual["x"]);
    }

    [Theory]
    [InlineData(9, 4, -3, 3, 6)]
    [InlineData(2, 3, -6, 2, -4)]
    public void Pairs_are_crossed_out_when_a_term_is_subtracted(int a, int b, int c, int pairs, int x)
    {
        var steps = Topic.Steps(Question(a, b, c));
        Assert.Equal(["explain.likeTerms.startMinus", "explain.likeTerms.group", "explain.likeTerms.pairs", "explain.likeTerms.solvedMinus"], steps.Select(s => s.Text.Code));
        Assert.Equal([false, false, true, true], steps.Select(s => s.Visual.ContainsKey("crossed")));
        Assert.Equal((pairs, pairs, x), ((int)steps[2].Visual["crossed"], (int)steps[3].Visual["crossed"], (int)steps[3].Visual["x"]));
    }

    [Fact]
    public void Every_question_has_help_whose_last_step_alone_is_right() => Topic.AssertHelpNamesTheAnswerLast();

    [Fact]
    public void Numbers_the_working_does_not_take_are_refused() => Assert.Throws<UnsupportedStepsException>(() => Topic.Steps(Question(2, 3, 2)));

    // Lessons (FR-004).

    [Theory]
    [InlineData(3, 4, 5, true)]
    [InlineData(5, 9, 3, true)] // the same terms the other way round, with another number without x
    [InlineData(3, 4, 6, false)]
    [InlineData(5, 4, -3, false)]
    [InlineData(3, 8, 5, false)] // a visual that cannot be shown
    public void A_visual_of_the_same_terms_shows_the_answer(int a, int b, int c, bool discloses) =>
        Assert.Equal(discloses, TopicHarness.Shown(Question(3, 4, 5), QuestionForms.LikeTerms, a, b, c));

    [Theory]
    [InlineData("3x + 4 + 5x = 8x + 4", true)]
    [InlineData("8x + 4 = 3x + 4 + 5x", true)]
    [InlineData("3x + 5x = 8x", true)]
    [InlineData("5x + 3x + 1 = 8x + 1", true)]
    [InlineData("3a + 5a = 8a", true)]
    [InlineData("4 + 3x + 5x = 4 + 8x", true)]
    [InlineData("3 \\cdot x + 5 \\cdot x = 8 \\cdot x", true)]
    [InlineData("3x + 4 + 5x = 3x + 5x + 4 = 8x + 4", true)]
    [InlineData("(3 + 5)x = 8x", true)]
    [InlineData("3x + (5x) = 8x", true)]
    [InlineData("3 + 5 = 8", true)]
    // PR 170 review: any letter of the notation, terms in brackets, and the same letter on both sides.
    [InlineData("3A + 5A = 8A", true)]
    [InlineData("3\\pi + 5\\pi = 8\\pi", true)]
    [InlineData("(3x + 5x) + 4 = 8x + 4", true)]
    [InlineData("4 + (3x + 5x) = 4 + 8x", true)]
    [InlineData("-(-3x - 5x) + 4 = 8x + 4", true)]
    [InlineData("4 - (-3x - 5x) = 8x + 4", true)]
    [InlineData("x(3 + 5) = 8x", true)]
    [InlineData("((3x) + ((5)x)) = (8x)", true)]
    [InlineData("4 - (3x + 5x) = 4 - 8x", false)]
    [InlineData("3x + 5x = 8y", false)]
    [InlineData("3x + 5x = 8X", false)]
    [InlineData("3x \\cdot 5x = 8x", false)]
    [InlineData("3x^2 + 5x^2 = 8x^2", false)]
    [InlineData("(3x + 5x = 8x", false)]
    [InlineData("3x + 5x) = 8x", false)]
    [InlineData("3x + = 8x", false)]
    [InlineData("3x + 4 + 5x", false)]
    [InlineData("3x + 4 + 5x = 3x + 5x + 4", false)]
    [InlineData("3x + 4 - 5x = -2x + 4", false)]
    [InlineData("3a + 5b = 8a", false)]
    [InlineData("3x + 5 = 8x", false)]
    [InlineData("3x + 5x = 9x", false)]
    [InlineData("8x + 4 = 20", false)]
    [InlineData("99999999999x + 5x = 8x", false)]
    public void The_same_terms_collected_show_the_answer(string written, bool discloses) => Assert.Equal(discloses, TopicHarness.Written(Question(3, 4, 5), written));

    [Theory]
    [InlineData("2x + 3 - 6x = -4x + 3", true)]
    [InlineData("2x − 6x = −4x", true)]
    [InlineData("-6x + 2x = -4x", true)]
    [InlineData("2x + (-6x) = -4x", true)]
    [InlineData("(2 - 6)x = -4x", true)]
    [InlineData("2 - 6 = -4", true)]
    [InlineData("2 + (-6) = -4", true)]
    [InlineData("6x - 2x = 4x", false)]
    [InlineData("2x + 6x = 8x", false)]
    public void So_do_terms_that_are_subtracted(string written, bool discloses) => Assert.Equal(discloses, TopicHarness.Written(Question(2, 3, -6), written));

    [Theory]
    [InlineData("x + 4x = 5x", 4, 1)]
    public void An_x_alone_is_read_as_one(string written, int a, int c) => Assert.False(TopicHarness.Written(Question(a, 3, c + 1), written));

    [Fact]
    public void The_working_also_shows_the_difference_of_the_two_numbers()
    {
        var difference = Topic.Asked(QuestionForms.IntegerDifference, 2, 6);
        Assert.True(TopicHarness.Shown(difference, QuestionForms.LikeTerms, 2, 3, -6));
        Assert.False(TopicHarness.Shown(difference, QuestionForms.LikeTerms, 6, 3, -2));
        Assert.False(TopicHarness.Shown(difference, QuestionForms.LikeTerms, 2, 3, 6));
        Assert.False(TopicHarness.Shown(Topic.Asked(QuestionForms.IntegerDifference, 3, -5), QuestionForms.LikeTerms, 3, 4, 5)); // PR 170 review
        Assert.False(TopicHarness.Shown(Topic.Asked(QuestionForms.IntegerSum, 2, 6), QuestionForms.LikeTerms, 2, 3, -6));
    }

    [Theory]
    [InlineData(3, 5, true)]
    [InlineData(5, 3, true)]
    [InlineData(3, 4, false)]
    [InlineData(2, 6, false)]
    public void The_working_shows_the_sum_of_the_two_numbers_when_they_are_added(int a, int b, bool discloses) // PR 170 review
    {
        Assert.Equal(discloses, TopicHarness.Shown(Topic.Asked(QuestionForms.Addition, a, b), QuestionForms.LikeTerms, 3, 4, 5));
        Assert.Equal(discloses, TopicHarness.Shown(Topic.Asked(QuestionForms.IntegerSum, a, b), QuestionForms.LikeTerms, 3, 4, 5));
        Assert.False(TopicHarness.Shown(Topic.Asked(QuestionForms.Addition, a, b), QuestionForms.LikeTerms, 2, 3, -6));
    }

    [Fact]
    public void The_check_asks_nothing_the_lesson_has_answered() => Topic.AssertLesson(
        worked: [Question(3, 4, 5), Question(9, 4, -3), Question(2, 3, -6)],
        stepped: [Question(3, 4, 5), Question(9, 4, -3), Question(2, 3, -6)],
        left: [Question(4, 1, 6), Question(7, 6, -2), Question(3, 8, -10)]);

    // The loader (FR-002).

    [Fact]
    public void A_fixed_question_loads_if_the_working_takes_it()
    {
        var question = Topic.Fixed("""{ "a": 2, "b": 3, "c": -6 }""", "-4");
        Assert.Equal(("2x + 3 - 6x = ?x + 3", -4), (question.Prompt, (int)Topic.Steps(question)[^1].Visual["x"]));
        Assert.Contains("needs numbers a from 2 to 10", Assert.Throws<ContentLoadException>(() => Topic.Fixed("""{ "a": 3, "b": 8, "c": 5 }""", "8")).Message, StringComparison.Ordinal);
    }
}
