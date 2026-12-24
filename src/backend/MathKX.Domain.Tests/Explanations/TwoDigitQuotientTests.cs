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
/// Dividing larger numbers (specs/098): the generator, judging the answer, the split rectangle in the working, and when a lesson shows
/// the answer.
/// </summary>
public sealed class TwoDigitQuotientTests
{
    private static readonly TopicHarness Topic = new("numbers.dividing-larger-numbers", "dividing-larger-numbers", QuestionForms.TwoDigitQuotient, "split-quotient", SignedGenerator.TwoDigitQuotient());

    private static Instance Question(int a, int b) => Topic.Question(a, b);

    // The generator (FR-001, FR-002).

    [Theory]
    [InlineData(0, 34)]
    [InlineData(1, 58)]
    [InlineData(2, 556)]
    public void Each_family_has_its_questions(int family, int size)
    {
        var questions = Topic.Pool(Topic.Families[family]);
        Assert.Equal((size, size), (questions.Count, questions.Select(q => q.Prompt).Distinct().Count()));
        Assert.All(questions, q => Assert.True(TwoDigitQuotient.Supports(q.A, q.B)));
        Assert.All(questions, q => Assert.Equal(family, q.A >= 100 ? 2 : q.A / 10 % q.B == 0 ? 0 : 1));
    }

    [Theory]
    [InlineData(84, 6, true)]
    [InlineData(22, 2, true)]
    [InlineData(891, 9, true)]
    [InlineData(85, 6, false)] // something is left over
    [InlineData(80, 4, false)] // whole tens
    [InlineData(54, 6, false)] // in the times tables
    [InlineData(606, 6, false)]
    [InlineData(84, 1, false)]
    [InlineData(110, 10, false)]
    [InlineData(84, 0, false)]
    [InlineData(-84, 6, false)]
    [InlineData(int.MinValue, -1, false)]
    public void The_answer_has_two_digits_and_nothing_is_left_over(int a, int b, bool supported) => Assert.Equal(supported, TwoDigitQuotient.Supports(a, b));

    // Judging (FR-001).

    [Theory]
    [InlineData(96, 4, "24", "twoquot.correct")]
    [InlineData(96, 4, "384", "twoquot.times")]
    [InlineData(96, 4, "20", "twoquot.part")]
    [InlineData(96, 4, "4", "twoquot.part")]
    [InlineData(96, 4, "21", "twoquot.regroup")]
    [InlineData(96, 4, "204", "twoquot.joined")]
    [InlineData(96, 4, "14", "twoquot.ten")]
    [InlineData(96, 4, "34", "twoquot.ten")]
    [InlineData(96, 4, "23", "twoquot.near")]
    [InlineData(96, 4, "25", "twoquot.near")]
    [InlineData(96, 4, "28", "twoquot.generic")]
    [InlineData(156, 4, "31", "twoquot.regroup")]
    [InlineData(84, 6, "10", "twoquot.part")] // the 4 ones alone are too few to share
    [InlineData(84, 4, "20", "twoquot.part")] // also one too few
    [InlineData(135, 3, "405", "twoquot.times")] // also 40 and 5 side by side
    [InlineData(96, 4, "?", "invalid.notAnInteger")]
    public void An_answer_is_named(int a, int b, string text, string code)
    {
        var result = Topic.Judge(Question(a, b), text);
        Assert.Equal(code, result.Code);
        Assert.Equal(code == "twoquot.correct", result.Values.ContainsKey("x"));
    }

    private static IEnumerable<(int Value, string Code)> Slips(Instance q)
    {
        var x = q.A / q.B;
        var (tens, ones, forgotten) = (x - (x % 10), x % 10, q.A % 10 / q.B);
        yield return (q.A * q.B, "times");
        yield return (tens, "part");
        yield return (ones, "part");
        if (q.A / 10 % q.B > 0 && forgotten > 0)
        {
            yield return (tens + forgotten, "regroup");
        }

        if (((tens * 10) + ones) != q.A * q.B)
        {
            yield return ((tens * 10) + ones, "joined");
        }

        yield return (x + 10, "ten");
        yield return (x + 1, "near");
        yield return (99999, "generic");
    }

    [Fact]
    public void Every_slip_gets_its_own_code()
    {
        Assert.All(Topic.Everything, q => Assert.All(Slips(q), slip => Assert.Equal((q.Prompt, slip.Value, $"twoquot.{slip.Code}"), (q.Prompt, slip.Value, Topic.Judge(q, slip.Value.ToString(CultureInfo.InvariantCulture)).Code))));
        Topic.AssertDeclaredCodes(q => Slips(q).Select(slip => $"twoquot.{slip.Code}"));
        Assert.Equal(FeedbackCodes.TwoDigitQuotientMisconceptions, TopicHarness.Catalog.Validators["two-digit-quotient-answer@1"].Emits);
    }

    // The working (FR-003).

    [Fact]
    public void The_number_is_split_and_each_part_divided()
    {
        var steps = Topic.Steps(Question(156, 4));
        Assert.Equal(["explain.twoQuot.split", "explain.twoQuot.tens", "explain.twoQuot.ones", "explain.twoQuot.solved"], steps.Select(s => s.Text.Code));
        Assert.Equal((156, 120, 36, 4), ((int)steps[0].Text.Values["a"], (int)steps[0].Text.Values["m"], (int)steps[0].Text.Values["n"], (int)steps[0].Text.Values["b"]));
        Assert.Equal((120, 30), ((int)steps[1].Text.Values["m"], (int)steps[1].Visual["tens"]));
        Assert.Equal((36, 9), ((int)steps[2].Text.Values["m"], (int)steps[2].Visual["ones"]));
        Assert.Equal((30, 9, 39), ((int)steps[3].Text.Values["t"], (int)steps[3].Text.Values["e"], (int)steps[3].Visual["x"]));
    }

    [Fact]
    public void Only_the_last_step_says_the_answer() => Assert.All(Topic.Everything, q =>
    {
        // A part may be as large as the answer, as the 12 in 48 : 4 = 12 would be if it were split so; it is never given as the answer.
        var steps = Topic.Steps(q);
        Assert.Equal([false, false, false, true], steps.Select(s => s.Reveals));
        Assert.All(steps, s => Assert.Equal((s.Reveals, s.Reveals), (s.Visual.ContainsKey("x"), s.Text.Values.ContainsKey("x"))));
        Assert.Equal(q.A, (int)steps[0].Visual["large"] + (int)steps[0].Visual["small"]);
        Assert.Equal(q.A / q.B, (int)steps[^1].Visual["x"]);
        Assert.All(steps, s => Assert.Contains(s.Text.Code, StepModels.TextCodes));
    });

    [Fact]
    public void Numbers_the_working_does_not_take_are_refused() => Assert.Throws<UnsupportedStepsException>(() => Topic.Steps(Question(85, 6)));

    // Lessons (FR-004).

    private static bool Reads(Instance question, string expression) => LessonDisclosure.For(new LessonFacts([new LessonExpression(expression)], []), question).Discloses;

    [Theory]
    [InlineData("84 : 6 = 14", true)]
    [InlineData("84 : 6 = 10 + 4 = 14", true)]
    [InlineData("14 \\cdot 6 = 84", true)]
    [InlineData("84 = 6 \\cdot 14", true)]
    [InlineData("\\frac{84}{6} = 14", true)]
    [InlineData("\\frac{84}{6}", false)]
    [InlineData("84 : 6", false)]
    [InlineData("60 : 6 = 10", false)]
    [InlineData("84 : 6 = 10", false)]
    [InlineData("10 + 4 = 14", false)]
    public void The_division_or_the_product_that_checks_it_shows_the_answer(string expression, bool discloses) => Assert.Equal(discloses, Reads(Question(84, 6), expression));

    [Fact]
    public void Visuals_show_the_calculations_of_other_topics()
    {
        Assert.True(TopicHarness.Shown(Question(84, 6), QuestionForms.TwoDigitQuotient, 84, 6));
        Assert.True(TopicHarness.Shown(Question(84, 6), QuestionForms.TwoDigitProduct, 14, 6));
        Assert.False(TopicHarness.Shown(Question(84, 6), QuestionForms.TwoDigitQuotient, 84, 4));
        Assert.True(TopicHarness.Shown(Topic.Asked(QuestionForms.TwoDigitProduct, 14, 6), QuestionForms.TwoDigitQuotient, 84, 6));
        Assert.True(TopicHarness.Shown(Topic.Asked(QuestionForms.Quotient, 24, 6), QuestionForms.TwoDigitQuotient, 84, 6));
        Assert.True(TopicHarness.Shown(Topic.Asked(QuestionForms.Times, 4, 6), QuestionForms.TwoDigitQuotient, 84, 6));
        Assert.True(TopicHarness.Shown(Topic.Asked(QuestionForms.IntegerSum, 10, 4), QuestionForms.TwoDigitQuotient, 84, 6));
        Assert.True(TopicHarness.Shown(Topic.Asked(QuestionForms.IntegerSum, 60, 24), QuestionForms.TwoDigitQuotient, 84, 6));
        Assert.False(TopicHarness.Shown(Topic.Asked(QuestionForms.IntegerSum, 60, 4), QuestionForms.TwoDigitQuotient, 84, 6));
        Assert.False(TopicHarness.Shown(Topic.Asked(QuestionForms.Quotient, 24, 6), QuestionForms.TwoDigitQuotient, 85, 6)); // one that cannot be shown
    }

    [Theory]
    [InlineData(48, 4, QuestionForms.UnitRate, 4, 48, 6)] // 48 ÷ 4 = 12 kr for one
    [InlineData(72, 6, QuestionForms.UnitRate, 4, 48, 6)] // 6 · 12 = 72 kr for six
    [InlineData(66, 3, QuestionForms.Mean, 21, 22, 23)]
    [InlineData(66, 3, QuestionForms.MeanMissing, 22, 20, 21)]
    [InlineData(60, 5, QuestionForms.RatioShare, 2, 3, 60)]
    [InlineData(90, 2, QuestionForms.TravelSpeed, 90, 4, 0)]
    public void Visuals_that_share_or_find_one_show_the_division(int a, int b, string type, int va, int vb, int vc) =>
        Assert.True(TopicHarness.Shown(Question(a, b), type, [va, vb, vc]));

    [Fact]
    public void Those_that_cannot_be_shown_or_divide_something_else_do_not()
    {
        Assert.False(TopicHarness.Shown(Question(48, 4), QuestionForms.UnitRate, 4, 52, 6));
        Assert.False(TopicHarness.Shown(Question(66, 3), QuestionForms.Mean, 21, 22, 24));
        Assert.False(TopicHarness.Shown(Question(75, 3), QuestionForms.TravelSpeed, 75, 3)); // one and a half hours
    }

    [Fact]
    public void The_check_asks_nothing_the_lesson_has_answered() => Topic.AssertLesson(
        worked: [],
        stepped: [Question(48, 4), Question(84, 6), Question(156, 4)],
        left: [Question(63, 3), Question(75, 5), Question(192, 8)]);

    // The loader (FR-002).

    [Fact]
    public void A_fixed_question_loads_if_the_working_takes_it()
    {
        var question = Topic.Fixed("""{ "a": 84, "b": 6 }""", "14");
        Assert.Equal(("84 : 6", 14), (question.Prompt, (int)Topic.Steps(question)[^1].Visual["x"]));
        Assert.Contains("needs a number a up to 999", Assert.Throws<ContentLoadException>(() => Topic.Fixed("""{ "a": 80, "b": 4 }""", "20")).Message, StringComparison.Ordinal);
    }
}
