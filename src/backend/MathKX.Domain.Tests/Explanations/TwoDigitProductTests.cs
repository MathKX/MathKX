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
/// Multiplying two-digit numbers (specs/096): the generator, judging the product, the split rectangle in the working, and when a
/// lesson shows the answer.
/// </summary>
public sealed class TwoDigitProductTests
{
    private static readonly TopicHarness Topic = new("numbers.multiplying-two-digit-numbers", "multiplying-two-digit-numbers", QuestionForms.TwoDigitProduct, "split-rectangle", SignedGenerator.TwoDigitProduct());

    private static Instance Question(int a, int b) => Topic.Question(a, b);

    // The generator (FR-001, FR-002).

    [Theory]
    [InlineData(0, 56, false, false)]
    [InlineData(1, 232, true, false)]
    [InlineData(2, 290, true, true)]
    public void Each_family_has_its_questions(int family, int size, bool carries, bool large)
    {
        var questions = Topic.Pool(Topic.Families[family]);
        Assert.Equal((size, size), (questions.Count, questions.Select(q => q.Prompt).Distinct().Count()));
        Assert.All(questions, q => Assert.True(TwoDigitProduct.Supports(q.A, q.B)));
        Assert.All(questions, q => Assert.Equal((carries, large), (q.A % 10 * q.B >= 10, q.A > 50)));
    }

    [Theory]
    [InlineData(23, 4, true)]
    [InlineData(11, 2, true)]
    [InlineData(99, 9, true)]
    [InlineData(20, 4, false)]
    [InlineData(9, 4, false)]
    [InlineData(101, 4, false)]
    [InlineData(23, 1, false)]
    [InlineData(23, 10, false)]
    [InlineData(-23, 4, false)]
    [InlineData(int.MinValue, int.MaxValue, false)]
    public void Only_two_digit_numbers_with_ones_are_multiplied(int a, int b, bool supported) => Assert.Equal(supported, TwoDigitProduct.Supports(a, b));

    // Judging (FR-001).

    [Theory]
    [InlineData(23, 4, "92", "twoprod.correct")]
    [InlineData(23, 4, "27", "twoprod.added")]
    [InlineData(23, 4, "82", "twoprod.carry")]
    [InlineData(23, 4, "812", "twoprod.joined")]
    [InlineData(23, 4, "8012", "twoprod.joined")] // as the parts stand in the help
    [InlineData(23, 4, "80", "twoprod.part")]
    [InlineData(23, 4, "12", "twoprod.part")]
    [InlineData(23, 4, "83", "twoprod.part")]
    [InlineData(23, 4, "32", "twoprod.part")]
    [InlineData(23, 4, "69", "twoprod.once")]
    [InlineData(23, 4, "115", "twoprod.once")]
    [InlineData(23, 4, "93", "twoprod.generic")]
    [InlineData(67, 8, "486", "twoprod.carry")] // all five tens from the ones
    [InlineData(12, 4, "408", "twoprod.generic")] // the ones come to less than 10
    [InlineData(12, 2, "14", "twoprod.added")] // the sum, and also the ones alone multiplied
    [InlineData(23, 4, "?", "invalid.notAnInteger")]
    public void An_answer_is_named(int a, int b, string text, string code)
    {
        var result = Topic.Judge(Question(a, b), text);
        Assert.Equal(code, result.Code);
        Assert.Equal(code == "twoprod.correct", result.Values.ContainsKey("x"));
    }

    private static IEnumerable<(int Value, string Code)> Slips(Instance q)
    {
        var (x, ones, tens) = (q.A * q.B, q.A % 10 * q.B, q.A / 10 * 10 * q.B);
        yield return (q.A + q.B, "added");
        if (ones >= 10)
        {
            yield return (tens + (ones % 10), "carry");
            yield return (int.Parse($"{tens / 10}{ones}", CultureInfo.InvariantCulture), "joined");
        }

        yield return (tens + (q.A % 10), q.A % 10 == ones % 10 && ones >= 10 ? "carry" : "part"); // 12 · 6 = 72: 62 is both
        yield return (x + q.A, "once");
        yield return (9999, "generic");
    }

    [Fact]
    public void Every_slip_gets_its_own_code()
    {
        Assert.All(Topic.Everything, q => Assert.All(Slips(q), slip => Assert.Equal((q.Prompt, slip.Value, $"twoprod.{slip.Code}"), (q.Prompt, slip.Value, Topic.Judge(q, slip.Value.ToString(CultureInfo.InvariantCulture)).Code))));
        Topic.AssertDeclaredCodes(q => Slips(q).Select(slip => $"twoprod.{slip.Code}"));
        Assert.Equal(FeedbackCodes.TwoDigitProductMisconceptions, TopicHarness.Catalog.Validators["two-digit-product-answer@1"].Emits);
    }

    // The working (FR-003).

    [Fact]
    public void The_tens_are_multiplied_first_and_then_the_ones()
    {
        var steps = Topic.Steps(Question(23, 4));
        Assert.Equal(["explain.twoProd.tens", "explain.twoProd.ones", "explain.twoProd.solved"], steps.Select(s => s.Text.Code));
        Assert.Equal((20, 4, 80), ((int)steps[0].Text.Values["m"], (int)steps[0].Text.Values["b"], (int)steps[0].Visual["tens"]));
        Assert.Equal((3, 4, 12), ((int)steps[1].Text.Values["m"], (int)steps[1].Text.Values["b"], (int)steps[1].Visual["ones"]));
        Assert.Equal((80, 12, 92), ((int)steps[2].Text.Values["t"], (int)steps[2].Text.Values["e"], (int)steps[2].Visual["x"]));
    }

    [Fact]
    public void Every_question_has_help_whose_last_step_alone_is_right() => Topic.AssertHelpNamesTheAnswerLast();

    [Fact]
    public void Numbers_the_working_does_not_take_are_refused() => Assert.Throws<UnsupportedStepsException>(() => Topic.Steps(Question(20, 4)));

    // Lessons (FR-004).

    private static bool Reads(Instance question, string expression) => LessonDisclosure.For(new LessonFacts([new LessonExpression(expression)], []), question).Discloses;

    [Theory]
    [InlineData("23 \\cdot 4 = 92", true)]
    [InlineData("4 \\cdot 23 = 92", true)]
    [InlineData("23 \\cdot 4 = 80 + 12 = 92", true)]
    [InlineData("23 + 23 + 23 + 23 = 92", true)]
    [InlineData("92 = 23 \\cdot 4", true)]
    [InlineData("23 \\cdot 4", false)]
    [InlineData("20 \\cdot 4 = 80", false)]
    [InlineData("80 + 12 = 92", false)]
    [InlineData("23 \\cdot 4 = 82", false)]
    public void The_product_with_its_value_shows_the_answer(string expression, bool discloses) => Assert.Equal(discloses, Reads(Question(23, 4), expression));

    [Theory]
    [InlineData(23, 4, true)]
    [InlineData(20, 4, true)]
    [InlineData(3, 4, true)]
    [InlineData(4, 3, true)]
    [InlineData(23, 3, false)]
    [InlineData(2, 4, false)]
    public void A_visual_shows_its_own_products(int a, int b, bool discloses)
    {
        Assert.Equal(discloses, TopicHarness.Shown(Topic.Asked(QuestionForms.Times, a, b), QuestionForms.TwoDigitProduct, 23, 4));
        Assert.Equal(discloses, TopicHarness.Shown(Topic.Asked(QuestionForms.Quotient, a * b, b), QuestionForms.TwoDigitProduct, 23, 4)); // the same product, the other way
        Assert.False(TopicHarness.Shown(Topic.Asked(QuestionForms.Times, a, b), QuestionForms.TwoDigitProduct, 20, 4)); // one that cannot be shown
    }

    [Fact]
    public void Visuals_show_the_calculations_of_other_topics()
    {
        Assert.True(TopicHarness.Shown(Topic.Asked(QuestionForms.IntegerSum, 80, 12), QuestionForms.TwoDigitProduct, 23, 4));
        Assert.True(TopicHarness.Shown(Topic.Asked(QuestionForms.Times, 5, 9), QuestionForms.PlusTimes, 38, 5, 9));
        Assert.True(TopicHarness.Shown(Topic.Asked(QuestionForms.Times, 4, 3), QuestionForms.MinusTimes, 38, 4, 3));
        Assert.True(TopicHarness.Shown(Topic.Asked(QuestionForms.Times, 7, 2), QuestionForms.BracketsTimes, 3, 4, 2));
        Assert.False(TopicHarness.Shown(Topic.Asked(QuestionForms.Times, 4, 2), QuestionForms.BracketsTimes, 3, 4, 2));
        Assert.True(TopicHarness.Shown(Topic.Asked(QuestionForms.Quotient, 45, 9), QuestionForms.PlusTimes, 38, 5, 9));
    }

    [Fact]
    public void The_check_asks_nothing_the_lesson_has_answered() => Topic.AssertLesson(
        worked: [],
        stepped: [Question(12, 4), Question(23, 4), Question(67, 8)],
        left: [Question(21, 3), Question(36, 4), Question(74, 6)]);

    // The loader (FR-002).

    [Fact]
    public void A_fixed_question_loads_if_the_working_takes_it()
    {
        var question = Topic.Fixed("""{ "a": 23, "b": 4 }""", "92");
        Assert.Equal(("23 · 4", 92), (question.Prompt, (int)Topic.Steps(question)[^1].Visual["x"]));
        Assert.Contains("needs a number a from 11 to 99", Assert.Throws<ContentLoadException>(() => Topic.Fixed("""{ "a": 20, "b": 4 }""", "80")).Message, StringComparison.Ordinal);
    }
}
