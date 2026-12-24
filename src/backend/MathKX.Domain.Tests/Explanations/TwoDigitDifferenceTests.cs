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
/// Subtracting two-digit numbers (specs/095): the generator, judging what is left, the jumps in the working, and when a lesson shows
/// the answer.
/// </summary>
public sealed class TwoDigitDifferenceTests
{
    private static readonly TopicHarness Topic = new("numbers.subtracting-two-digit-numbers", "subtracting-two-digit-numbers", QuestionForms.TwoDigitDifference, "jumps-back", SignedGenerator.TwoDigitDifference());

    private static Instance Question(int a, int b) => Topic.Question(a, b);

    // The generator (FR-001, FR-002).

    [Theory]
    [InlineData(0, 1619, false, false)]
    [InlineData(1, 1260, true, false)]
    [InlineData(2, 2466, null, true)]
    public void Each_family_has_its_questions(int family, int size, bool? lacks, bool hundred)
    {
        var questions = Topic.Pool(Topic.Families[family]);
        Assert.Equal((size, size), (questions.Count, questions.Select(q => q.Prompt).Distinct().Count()));
        Assert.All(questions, q => Assert.True(TwoDigitDifference.Supports(q.A, q.B) && q.A - q.B is >= 10 and <= 99));
        Assert.All(questions, q => Assert.Equal(hundred, q.A >= 100));
        Assert.All(questions, q => Assert.Equal(lacks ?? q.A % 10 < q.B % 10, TwoDigitDifference.Missing(q.A, q.B) > 0));
    }

    [Theory]
    [InlineData(52, 28, true)]
    [InlineData(140, 89, true)]
    [InlineData(60, 24, true)]
    [InlineData(12, 11, true)]
    [InlineData(141, 28, false)]
    [InlineData(52, 20, false)]
    [InlineData(52, 9, false)]
    [InlineData(28, 28, false)]
    [InlineData(28, 52, false)]
    [InlineData(140, 91, false)]
    [InlineData(int.MinValue, int.MaxValue, false)]
    public void Only_two_digit_numbers_with_ones_are_taken_away(int a, int b, bool supported) => Assert.Equal(supported, TwoDigitDifference.Supports(a, b));

    // Judging (FR-001).

    [Theory]
    [InlineData(52, 28, "24", "twodiff.correct")]
    [InlineData(52, 28, "80", "twodiff.added")]
    [InlineData(52, 28, "34", "twodiff.ten")]
    [InlineData(52, 28, "14", "twodiff.ten")]
    [InlineData(52, 28, "32", "twodiff.part")]
    [InlineData(52, 28, "44", "twodiff.part")]
    [InlineData(52, 28, "36", "twodiff.ones")]
    [InlineData(52, 28, "23", "twodiff.near")]
    [InlineData(52, 28, "25", "twodiff.near")]
    [InlineData(52, 28, "-24", "twodiff.generic")]
    [InlineData(57, 23, "37", "twodiff.part")]
    [InlineData(57, 23, "42", "twodiff.generic")] // it has enough ones
    [InlineData(52, 27, "35", "twodiff.ten")] // the ones swapped, and also ten too many
    [InlineData(52, 28, "?", "invalid.notAnInteger")]
    public void An_answer_is_named(int a, int b, string text, string code)
    {
        var result = Topic.Judge(Question(a, b), text);
        Assert.Equal(code, result.Code);
        Assert.Equal(code == "twodiff.correct", result.Values.ContainsKey("x"));
    }

    private static IEnumerable<(int Value, string Code)> Slips(Instance q)
    {
        var (x, ones, missing) = (q.A - q.B, q.B % 10, (q.B % 10) - (q.A % 10));
        yield return (q.A + q.B, "added");
        yield return (x + 10, "ten");
        yield return (x - 10, "ten");
        yield return (x + ones, "part");
        yield return (x - 1, "near");
        if (missing > 0 && missing != 5 && 2 * missing != ones)
        {
            yield return (x + (2 * missing), "ones"); // otherwise it is ten off, or the tens alone, and that is named
        }

        yield return (1000, "generic");
    }

    [Fact]
    public void Every_slip_gets_its_own_code()
    {
        Assert.All(Topic.Everything, q => Assert.All(Slips(q), slip => Assert.Equal((q.Prompt, slip.Value, $"twodiff.{slip.Code}"), (q.Prompt, slip.Value, Topic.Judge(q, slip.Value.ToString(CultureInfo.InvariantCulture)).Code))));
        Topic.AssertDeclaredCodes(q => Slips(q).Select(slip => $"twodiff.{slip.Code}"));
        Assert.Equal(FeedbackCodes.TwoDigitDifferenceMisconceptions, TopicHarness.Catalog.Validators["two-digit-difference-answer@1"].Emits);
    }

    // The working (FR-003).

    [Fact]
    public void Too_few_ones_go_by_way_of_whole_tens()
    {
        var steps = Topic.Steps(Question(52, 28));
        Assert.Equal(["explain.twoDiff.tens", "explain.twoDiff.toTen", "explain.twoDiff.solvedFromTen"], steps.Select(s => s.Text.Code));
        Assert.Equal((52, 20, 32), ((int)steps[0].Text.Values["a"], (int)steps[0].Text.Values["n"], (int)steps[0].Visual["low"]));
        Assert.Equal((8, 2, 30), ((int)steps[1].Text.Values["e"], (int)steps[1].Text.Values["n"], (int)steps[1].Visual["ten"]));
        Assert.Equal((6, 24), ((int)steps[2].Text.Values["n"], (int)steps[2].Visual["x"]));
    }

    [Theory]
    [InlineData(57, 23, 37, 34)]
    [InlineData(57, 27, 37, 30)] // down to whole tens, and not past them
    [InlineData(60, 24, 40, 36)] // already there
    [InlineData(100, 37, 70, 63)]
    public void Otherwise_the_ones_go_at_once(int a, int b, int low, int x)
    {
        var steps = Topic.Steps(Question(a, b));
        Assert.Equal(["explain.twoDiff.tens", "explain.twoDiff.solved"], steps.Select(s => s.Text.Code));
        Assert.Equal((low, x), ((int)steps[0].Visual["low"], (int)steps[1].Visual["x"]));
    }

    [Fact]
    public void Only_the_last_step_says_what_is_left() => Assert.All(Topic.Everything, q =>
    {
        // A number to take away may be the answer too, as the 20 in 47 − 27: it is never given as what is left.
        var steps = Topic.Steps(q);
        Assert.Equal(steps.Select((_, i) => i == steps.Count - 1), steps.Select(s => s.Reveals));
        Assert.All(steps, s => Assert.Equal((s.Reveals, s.Reveals), (s.Visual.ContainsKey("x"), s.Text.Values.ContainsKey("x"))));
        Assert.Equal(q.A - q.B, (int)steps[^1].Visual["x"]);
        Assert.All(steps.SkipLast(1).SelectMany(s => s.Visual.Values), landing => Assert.NotEqual(q.A - q.B, (int)landing));
        Assert.All(steps, s => Assert.Contains(s.Text.Code, StepModels.TextCodes));
    });

    [Theory]
    [InlineData(30, 16, QuestionForms.MeanMissing, 10, 7, 9)] // 30 − 16 = 14
    [InlineData(38, 12, QuestionForms.DataRange, 21, 12, 38, 30)]
    [InlineData(80, 20, QuestionForms.Discount, 80, 25)]
    [InlineData(35, 12, QuestionForms.PerimeterSide, 70, 12)]
    [InlineData(80, 60, QuestionForms.CutPercent, 80, 60)]
    [InlineData(60, 40, QuestionForms.RisePercent, 40, 60)]
    public void Visuals_show_the_subtractions_of_other_topics(int a, int b, string type, params int[] operands)
    {
        Assert.True(TopicHarness.Shown(Topic.Asked(QuestionForms.IntegerDifference, a, b), type, operands));
        Assert.False(TopicHarness.Shown(Topic.Asked(QuestionForms.IntegerDifference, a, b + 1), type, operands));
    }

    [Fact]
    public void Numbers_the_working_does_not_take_are_refused() => Assert.Throws<UnsupportedStepsException>(() => Topic.Steps(Question(28, 52)));

    // Lessons (FR-004).

    private static bool Reads(Instance question, string expression) => LessonDisclosure.For(new LessonFacts([new LessonExpression(expression)], []), question).Discloses;

    [Theory]
    [InlineData("52 - 28 = 24", true)]
    [InlineData("52 - 28 = 32 - 8 = 24", true)]
    [InlineData("24 = 52 - 28", true)]
    [InlineData("24 + 28 = 52", true)]
    [InlineData("52 = 28 + 24", true)]
    [InlineData("52 - 28", false)]
    [InlineData("52 - 20 = 32", false)]
    [InlineData("52 - 24 = 28", false)]
    [InlineData("52 - 28 = 36", false)]
    public void The_subtraction_with_what_is_left_shows_the_answer(string expression, bool discloses) => Assert.Equal(discloses, Reads(Question(52, 28), expression));

    [Theory]
    [InlineData(52, 28, 52, 28, true)]
    [InlineData(52, 20, 52, 28, true)]
    [InlineData(32, 2, 52, 28, true)]
    [InlineData(30, 6, 52, 28, true)]
    [InlineData(8, 2, 52, 28, true)] // how many of the ones are left to take away
    [InlineData(32, 8, 52, 28, false)] // not written at once
    [InlineData(28, 52, 52, 28, false)]
    [InlineData(37, 3, 57, 23, true)]
    [InlineData(3, 7, 57, 23, false)]
    [InlineData(40, 4, 60, 24, true)]
    [InlineData(4, 0, 60, 24, false)]
    [InlineData(52, 20, 52, 20, false)] // a visual that cannot be shown
    public void A_visual_shows_its_own_subtractions(int a, int b, int va, int vb, bool discloses) =>
        Assert.Equal(discloses, TopicHarness.Shown(Topic.Asked(QuestionForms.IntegerDifference, a, b), QuestionForms.TwoDigitDifference, va, vb));

    [Fact]
    public void Visuals_of_other_topics_show_it_too()
    {
        Assert.True(TopicHarness.Shown(Question(52, 28), QuestionForms.TwoDigitDifference, 52, 28));
        Assert.True(TopicHarness.Shown(Question(52, 28), QuestionForms.TwoDigitSum, 28, 24)); // the sum that checks it
        Assert.True(TopicHarness.Shown(Question(50, 28), QuestionForms.MinusTimes, 50, 4, 7));
        Assert.False(TopicHarness.Shown(Question(52, 28), QuestionForms.MinusTimes, 50, 4, 7));
        Assert.True(TopicHarness.Shown(Topic.Asked(QuestionForms.TakeAway, 8, 2), QuestionForms.TwoDigitDifference, 52, 28));
        Assert.False(TopicHarness.Shown(Question(52, 27), QuestionForms.TwoDigitDifference, 52, 28));
    }

    [Fact]
    public void The_check_asks_nothing_the_lesson_has_answered() => Topic.AssertLesson(
        worked: [Question(71, 68), Question(52, 28)],
        stepped: [Question(57, 23), Question(52, 28), Question(125, 58)],
        left: [Question(48, 15), Question(83, 47), Question(110, 36)]);

    // The loader (FR-002).

    [Fact]
    public void A_fixed_question_loads_if_the_working_takes_it()
    {
        var question = Topic.Fixed("""{ "a": 52, "b": 28 }""", "24");
        Assert.Equal(("52 − 28", 24), (question.Prompt, (int)Topic.Steps(question)[^1].Visual["x"]));
        Assert.Contains("needs a first number a up to 140", Assert.Throws<ContentLoadException>(() => Topic.Fixed("""{ "a": 52, "b": 20 }""", "32")).Message, StringComparison.Ordinal);
    }
}
