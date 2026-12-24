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
/// Adding two-digit numbers (specs/094): the generator, judging the sum, the tens and ones in the working, and when a lesson shows
/// the answer.
/// </summary>
public sealed class TwoDigitSumTests
{
    private static readonly TopicHarness Topic = new("numbers.adding-two-digit-numbers", "adding-two-digit-numbers", QuestionForms.TwoDigitSum, "tens-and-ones", SignedGenerator.TwoDigitSum());

    private static Instance Question(int a, int b) => Topic.Question(a, b);

    // The generator (FR-001, FR-002).

    [Theory]
    [InlineData(0, 1296, false, false)]
    [InlineData(1, 1260, true, false)]
    [InlineData(2, 1773, null, true)]
    public void Each_family_has_its_questions(int family, int size, bool? carries, bool hundred)
    {
        var questions = Topic.Pool(Topic.Families[family]);
        Assert.Equal((size, size), (questions.Count, questions.Select(q => q.Prompt).Distinct().Count()));
        Assert.All(questions, q => Assert.True(TwoDigitSum.Supports(q.A, q.B)));
        Assert.All(questions, q => Assert.Equal(hundred, q.A + q.B > 100));
        Assert.All(questions, q => Assert.Equal(carries ?? TwoDigitSum.Ones(q.A, q.B) >= 10, TwoDigitSum.Ones(q.A, q.B) >= 10));
    }

    [Theory]
    [InlineData(38, 45, true)]
    [InlineData(11, 11, true)]
    [InlineData(89, 89, true)]
    [InlineData(38, 40, false)]
    [InlineData(30, 45, false)]
    [InlineData(9, 45, false)]
    [InlineData(38, 91, false)]
    [InlineData(-38, 45, false)]
    [InlineData(int.MinValue, int.MaxValue, false)]
    public void Only_two_digit_numbers_with_ones_are_asked(int a, int b, bool supported) => Assert.Equal(supported, TwoDigitSum.Supports(a, b));

    // Judging (FR-001).

    [Theory]
    [InlineData(38, 45, "83", "twosum.correct")]
    [InlineData(38, 45, "73", "twosum.carry")]
    [InlineData(38, 45, "713", "twosum.joined")]
    [InlineData(38, 45, "70", "twosum.part")]
    [InlineData(38, 45, "13", "twosum.part")]
    [InlineData(38, 45, "78", "twosum.part")]
    [InlineData(38, 45, "75", "twosum.part")]
    [InlineData(38, 45, "43", "twosum.part")]
    [InlineData(38, 45, "53", "twosum.part")]
    [InlineData(38, 45, "7", "twosum.subtracted")]
    [InlineData(38, 45, "82", "twosum.near")]
    [InlineData(38, 45, "84", "twosum.near")]
    [InlineData(38, 45, "93", "twosum.generic")]
    [InlineData(24, 35, "49", "twosum.generic")] // no ten from the ones to forget
    [InlineData(38, 45, "?", "invalid.notAnInteger")]
    public void An_answer_is_named(int a, int b, string text, string code)
    {
        var result = Topic.Judge(Question(a, b), text);
        Assert.Equal(code, result.Code);
        Assert.Equal(code == "twosum.correct", result.Values.ContainsKey("x"));
    }

    private static IEnumerable<(int Value, string Code)> Slips(Instance q)
    {
        var (sum, tens, ones) = (q.A + q.B, (q.A / 10 * 10) + (q.B / 10 * 10), (q.A % 10) + (q.B % 10));
        if (ones >= 10)
        {
            yield return (sum - 10, "carry");
            yield return (int.Parse($"{tens / 10}{ones}", CultureInfo.InvariantCulture), "joined");
        }

        yield return (ones, "part");
        int[] parts = [tens, ones, sum - (q.A % 10), sum - (q.B % 10), q.A + (q.B % 10), q.B + (q.A % 10)];
        if (!parts.Contains(Math.Abs(q.A - q.B)))
        {
            yield return (Math.Abs(q.A - q.B), "subtracted"); // where the difference is a part too, as in 15 + 31, the part is named
        }

        yield return (sum + 1, "near");
        yield return (1000, "generic");
    }

    [Fact]
    public void Every_slip_gets_its_own_code()
    {
        Assert.All(Topic.Everything, q => Assert.All(Slips(q), slip =>
            Assert.Equal((q.Prompt, slip.Value, $"twosum.{slip.Code}"), (q.Prompt, slip.Value, Topic.Judge(q, slip.Value.ToString(CultureInfo.InvariantCulture)).Code))));
        Topic.AssertDeclaredCodes(q => Slips(q).Select(slip => $"twosum.{slip.Code}"));
        Assert.Equal(FeedbackCodes.TwoDigitSumMisconceptions, TopicHarness.Catalog.Validators["two-digit-sum-answer@1"].Emits);
    }

    // The working (FR-003).

    [Fact]
    public void The_tens_are_added_first_and_then_the_ones()
    {
        var steps = Topic.Steps(Question(38, 45));
        Assert.Equal(["explain.twoSum.tens", "explain.twoSum.ones", "explain.twoSum.solved"], steps.Select(s => s.Text.Code));
        Assert.Equal((30, 40, 70), ((int)steps[0].Text.Values["m"], (int)steps[0].Text.Values["n"], (int)steps[0].Text.Values["t"]));
        Assert.Equal((8, 5, 13), ((int)steps[1].Text.Values["m"], (int)steps[1].Text.Values["n"], (int)steps[1].Text.Values["e"]));
        Assert.Equal((70, 13, 83), ((int)steps[2].Visual["tens"], (int)steps[2].Visual["ones"], (int)steps[2].Visual["x"]));
    }

    [Fact]
    public void Every_question_has_help_whose_last_step_alone_is_right() => Topic.AssertHelpNamesTheAnswerLast();

    [Fact]
    public void Numbers_the_working_does_not_take_are_refused() => Assert.Throws<UnsupportedStepsException>(() => Topic.Steps(Question(38, 40)));

    // Lessons (FR-004).

    private static bool Reads(Instance question, string expression) => LessonDisclosure.For(new LessonFacts([new LessonExpression(expression)], []), question).Discloses;

    [Theory]
    [InlineData("38 + 45 = 83", true)]
    [InlineData("45 + 38 = 70 + 13 = 83", true)]
    [InlineData("83 = 38 + 45", true)]
    [InlineData("38 + 45", false)]
    [InlineData("30 + 40 = 70", false)]
    [InlineData("70 + 13 = 83", false)]
    [InlineData("38 + 45 = 73", false)]
    public void The_addition_with_its_sum_shows_the_answer(string expression, bool discloses) => Assert.Equal(discloses, Reads(Question(38, 45), expression));

    [Theory]
    [InlineData(38, 45, true)]
    [InlineData(45, 38, true)]
    [InlineData(30, 40, true)]
    [InlineData(5, 8, true)]
    [InlineData(70, 13, true)]
    [InlineData(38, 44, false)]
    [InlineData(38, 5, false)]
    public void A_visual_shows_its_own_additions(int a, int b, bool discloses)
    {
        Assert.Equal(discloses, TopicHarness.Shown(Topic.Asked(QuestionForms.IntegerSum, a, b), QuestionForms.TwoDigitSum, 38, 45));
        Assert.Equal(discloses, TopicHarness.Shown(Topic.Asked(QuestionForms.Addition, a, b), QuestionForms.TwoDigitSum, 38, 45));
        Assert.False(TopicHarness.Shown(Topic.Asked(QuestionForms.IntegerSum, a, b), QuestionForms.TwoDigitSum, 38, 40)); // one that cannot be shown
    }

    [Fact]
    public void A_visual_shows_no_other_question()
    {
        Assert.True(TopicHarness.Shown(Question(45, 38), QuestionForms.TwoDigitSum, 38, 45));
        Assert.False(TopicHarness.Shown(Question(38, 46), QuestionForms.TwoDigitSum, 38, 45));
        Assert.True(TopicHarness.Shown(Question(45, 38), "number-line-sum", 38, 45));
        Assert.False(TopicHarness.Shown(Topic.Asked(QuestionForms.IntegerDifference, 45, 38), QuestionForms.TwoDigitSum, 45, 38));
    }

    [Fact]
    public void A_visual_of_another_topic_shows_the_sum_it_writes()
    {
        Assert.True(TopicHarness.Shown(Question(38, 45), QuestionForms.PlusTimes, 38, 5, 9));
        Assert.True(TopicHarness.Shown(Question(45, 38), QuestionForms.PlusTimes, 38, 5, 9));
        Assert.False(TopicHarness.Shown(Question(38, 44), QuestionForms.PlusTimes, 38, 5, 9));
        Assert.False(TopicHarness.Shown(Question(38, 45), QuestionForms.MinusTimes, 38, 5, 9));
        Assert.True(TopicHarness.Shown(Topic.Asked(QuestionForms.IntegerDifference, 38, 12), QuestionForms.MinusTimes, 38, 4, 3));
        Assert.True(TopicHarness.Shown(Topic.Asked(QuestionForms.Addition, 3, 4), QuestionForms.BracketsTimes, 3, 4, 2));
        Assert.True(TopicHarness.Shown(Question(38, 45), QuestionForms.MeanMissing, 40, 38, 45)); // the sum of the two known values
        Assert.True(TopicHarness.Shown(Question(45, 38), QuestionForms.MeanMissing, 40, 38, 45));
        Assert.False(TopicHarness.Shown(Question(38, 40), QuestionForms.MeanMissing, 40, 38, 45));
    }

    [Fact]
    public void An_explorer_shows_every_sum_from_its_start()
    {
        bool Explored(Instance question, int start) =>
            LessonDisclosure.For(new LessonFacts([], [new LessonVisual("number-line-explorer", new Dictionary<string, int> { ["start"] = start })]), question).Discloses;

        Assert.True(Explored(Topic.Asked(QuestionForms.PowerRule, 2, 3, 4), 3)); // 3 + 4 = 7
        Assert.True(Explored(Topic.Asked(QuestionForms.PowerRule, 2, 3, 4), 4));
        Assert.False(Explored(Topic.Asked(QuestionForms.PowerRule, 2, 3, 4), 5));
        Assert.True(Explored(Topic.Asked(QuestionForms.IntegerSum, 3, 4), 3));
        Assert.False(Explored(Topic.Asked(QuestionForms.IntegerSum, 3, 4), 4)); // it writes 4 + 3
    }

    [Fact]
    public void Its_visual_shows_the_sums_of_like_terms_and_of_exponents()
    {
        // 8x + 2 + 5x and 2^8 · 2^5 are both answered by 8 + 5 = 13.
        Assert.True(TopicHarness.Shown(Topic.Asked(QuestionForms.LikeTerms, 8, 2, 5), QuestionForms.TwoDigitSum, 38, 45));
        Assert.False(TopicHarness.Shown(Topic.Asked(QuestionForms.LikeTerms, 8, 2, 6), QuestionForms.TwoDigitSum, 38, 45));
        Assert.True(TopicHarness.Shown(Topic.Asked(QuestionForms.DataRange, -5, 0, 3, 8), QuestionForms.TwoDigitSum, 38, 45)); // from −5 to 8
        Assert.False(TopicHarness.Shown(Topic.Asked(QuestionForms.DataRange, -5, 0, 3, 7), QuestionForms.TwoDigitSum, 38, 45));
        Assert.True(TopicHarness.Shown(Topic.Asked(QuestionForms.LikeTerms, 9, 4, -3), "number-line-sum", -3, 9));
        Assert.True(TopicHarness.Shown(Topic.Asked(QuestionForms.PowerRule, 2, 8, 5), QuestionForms.TwoDigitSum, 38, 45));
        Assert.True(TopicHarness.Shown(Topic.Asked(QuestionForms.PowerRule, 2, 9, -5), QuestionForms.TwoDigitSum, 34, 45));
        Assert.True(TopicHarness.Shown(Topic.Asked(QuestionForms.LikeTerms, 9, 4, -3), QuestionForms.TakeAway, 9, 3));
        Assert.False(TopicHarness.Shown(Topic.Asked(QuestionForms.PowerRule, 2, 8, 6), QuestionForms.TwoDigitSum, 38, 45));
    }

    [Fact]
    public void The_check_asks_nothing_the_lesson_has_answered() => Topic.AssertLesson(
        worked: [],
        stepped: [Question(24, 35), Question(38, 45), Question(67, 58)],
        left: [Question(42, 17), Question(46, 29), Question(85, 34)]);

    // The loader (FR-002).

    [Fact]
    public void A_fixed_question_loads_if_the_working_takes_it()
    {
        var question = Topic.Fixed("""{ "a": 38, "b": 45 }""", "83");
        Assert.Equal(("38 + 45", 83), (question.Prompt, (int)Topic.Steps(question)[^1].Visual["x"]));
        Assert.Contains("needs two numbers a and b from 11 to 89", Assert.Throws<ContentLoadException>(() => Topic.Fixed("""{ "a": 38, "b": 40 }""", "78")).Message, StringComparison.Ordinal);
    }
}
