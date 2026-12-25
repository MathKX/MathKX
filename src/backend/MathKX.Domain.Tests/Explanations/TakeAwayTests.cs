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
/// Subtraction within 20 (specs/093): the generator, judging what is left, the counters in the working, and when a lesson shows
/// the answer.
/// </summary>
public sealed class TakeAwayTests
{
    private static readonly TopicHarness Topic = new("numbers.subtraction-within-20", "subtraction-within-20", QuestionForms.TakeAway, "counters-crossed", SignedGenerator.TakeAway());

    private static Instance Question(int a, int b) => Topic.Question(a, b);

    // The generator (FR-001, FR-002).

    [Theory]
    [InlineData(0, 44, false)]
    [InlineData(1, 54, false)]
    [InlineData(2, 36, true)]
    public void Each_family_has_its_questions(int family, int size, bool crosses)
    {
        var questions = Topic.Pool(Topic.Families[family]);
        Assert.Equal((size, size), (questions.Count, questions.Select(q => q.Prompt).Distinct().Count()));
        Assert.All(questions, q => Assert.Equal((true, crosses), (TakeAway.Supports(q.A, q.B), TakeAway.OverTen(q.A, q.B) > 0)));
        Assert.All(questions, q => Assert.Equal(family == 0, q.A <= 10));
    }

    [Theory]
    [InlineData(13, 5, true)]
    [InlineData(20, 9, true)]
    [InlineData(2, 1, true)]
    [InlineData(21, 5, false)]
    [InlineData(5, 5, false)]
    [InlineData(5, 7, false)]
    [InlineData(20, 10, false)]
    [InlineData(5, 0, false)]
    [InlineData(int.MinValue, int.MaxValue, false)]
    public void Only_numbers_within_twenty_with_something_left_are_asked(int a, int b, bool supported) => Assert.Equal(supported, TakeAway.Supports(a, b));

    // Judging (FR-001).

    [Theory]
    [InlineData(13, 5, "8", "away.correct")]
    [InlineData(13, 5, "18", "away.added")]
    [InlineData(13, 5, "12", "away.ones")]
    [InlineData(13, 5, "7", "away.near")]
    [InlineData(13, 5, "9", "away.near")]
    [InlineData(13, 5, "5", "away.generic")]
    [InlineData(13, 5, "-8", "away.generic")]
    [InlineData(17, 4, "13", "away.correct")]
    [InlineData(17, 4, "7", "away.generic")]
    [InlineData(6, 5, "0", "away.near")]
    [InlineData(13, 5, "åtte", "invalid.notAnInteger")]
    public void An_answer_is_named(int a, int b, string text, string code)
    {
        var result = Topic.Judge(Question(a, b), text);
        Assert.Equal(code, result.Code);
        Assert.Equal(code == "away.correct", result.Values.ContainsKey("x"));
    }

    private static IEnumerable<(int Value, string Code)> Slips(Instance q)
    {
        yield return (q.A + q.B, "added");
        yield return (q.A - q.B - 1, "near");
        yield return (q.A - q.B + 1, "near");
        if (q.A > 10 && q.A - q.B < 10)
        {
            yield return (10 + (q.B - (q.A % 10)), "ones");
        }

        yield return (1000, "generic");
    }

    [Fact]
    public void Every_slip_gets_its_own_code_in_every_question()
    {
        Assert.All(Topic.Everything, q => Assert.All(Slips(q), slip => Assert.Equal((q.Prompt, slip.Value, $"away.{slip.Code}"), (q.Prompt, slip.Value, Topic.Judge(q, slip.Value.ToString(CultureInfo.InvariantCulture)).Code))));
        Topic.AssertDeclaredCodes(q => Slips(q).Select(slip => $"away.{slip.Code}"));
        Assert.Equal(FeedbackCodes.TakeAwayMisconceptions, TopicHarness.Catalog.Validators["take-away-answer@1"].Emits);
    }

    // The working (FR-003).

    [Fact]
    public void Across_ten_the_counters_over_ten_go_first()
    {
        var steps = Topic.Steps(Question(13, 5));
        Assert.Equal(["explain.away.toTen", "explain.away.rest", "explain.away.solvedFromTen"], steps.Select(s => s.Text.Code));
        Assert.Equal([3, 5, 5], steps.Select(s => (int)s.Visual["gone"]));
        Assert.All(steps, s => Assert.Equal(13, (int)s.Visual["all"]));
        Assert.Equal((5, 3, 2), ((int)steps[1].Text.Values["b"], (int)steps[1].Text.Values["m"], (int)steps[1].Text.Values["n"]));
        Assert.Equal((8, 2), ((int)steps[2].Visual["x"], (int)steps[2].Text.Values["n"]));
    }

    [Theory]
    [InlineData(7, 3)]
    [InlineData(17, 4)]
    [InlineData(17, 7)] // down to ten, and not past it
    [InlineData(20, 9)]
    public void Otherwise_they_are_taken_away_at_once(int a, int b)
    {
        var steps = Topic.Steps(Question(a, b));
        Assert.Equal(["explain.away.start", "explain.away.take", "explain.away.solved"], steps.Select(s => s.Text.Code));
        Assert.Equal([0, b, b], steps.Select(s => (int)s.Visual["gone"]));
        Assert.Equal(a - b, (int)steps[2].Visual["x"]);
    }

    [Fact]
    public void Only_the_last_step_says_what_is_left() => Assert.All(Topic.Everything, q =>
    {
        // The numbers are so small that a number to take away may be the answer too, as in 8 − 4: it is never given as what is left.
        var steps = Topic.Steps(q);
        Assert.Equal([false, false, true], steps.Select(s => s.Reveals));
        Assert.Equal([(false, false), (false, false), (true, true)], steps.Select(s => (s.Visual.ContainsKey("x"), s.Text.Values.ContainsKey("x"))));
        Assert.Equal(TakeAway.Answer(q.A, q.B), (int)steps[^1].Visual["x"]);
        Assert.All(steps, s => Assert.Contains(s.Text.Code, StepModels.TextCodes));
    });

    [Fact]
    public void Numbers_the_working_does_not_take_are_refused() => Assert.Throws<UnsupportedStepsException>(() => Topic.Steps(Question(5, 7)));

    // Lessons (FR-004).

    private static bool Reads(Instance question, string expression) => LessonDisclosure.For(new LessonFacts([new LessonExpression(expression)], []), question).Discloses;

    [Theory]
    [InlineData("13 - 5 = 8", true)]
    [InlineData("13 − 5 = 13 - 3 - 2 = 8", true)]
    [InlineData("8 = 13 - 5", true)]
    [InlineData("8 + 5 = 13", true)]
    [InlineData("5 + 8 = 13", true)]
    [InlineData("13 = 8 + 5", true)]
    [InlineData("13 - 5", false)]
    [InlineData("13 - 8 = 5", false)]
    [InlineData("13 - 3 = 10", false)]
    [InlineData("13 - 5 = 9", false)]
    [InlineData("18 - 5 = 13", false)]
    public void The_subtraction_with_what_is_left_shows_the_answer(string expression, bool discloses) => Assert.Equal(discloses, Reads(Question(13, 5), expression));

    [Theory]
    [InlineData(13, 5, 13, 5, true)]
    [InlineData(13, 8, 13, 5, false)]
    [InlineData(10, 2, 13, 5, true)] // the last step from ten
    [InlineData(5, 3, 13, 5, true)] // how many are left to take away
    [InlineData(5, 2, 13, 5, false)]
    [InlineData(10, 5, 13, 5, false)]
    [InlineData(10, 4, 17, 4, false)]
    [InlineData(5, 7, 5, 7, false)] // a visual that cannot be shown
    public void A_visual_shows_its_own_subtractions(int a, int b, int va, int vb, bool discloses)
    {
        Assert.Equal(discloses, TopicHarness.Shown(Topic.Asked(QuestionForms.IntegerDifference, a, b), QuestionForms.TakeAway, va, vb));
        if (TakeAway.Supports(a, b))
        {
            Assert.Equal(discloses, TopicHarness.Shown(Question(a, b), QuestionForms.TakeAway, va, vb));
        }
    }

    [Theory]
    [InlineData("number-line-difference", 13, 5, true)]
    [InlineData("number-line-difference", 13, 8, false)]
    [InlineData("make-ten", 8, 5, true)] // the sum that checks it
    [InlineData("make-ten", 13, 5, false)]
    [InlineData("number-line-sum", 8, 5, true)]
    [InlineData("number-line-sum", 5, 8, true)]
    [InlineData("number-line-sum", 13, 5, false)]
    public void Other_visuals_show_it_too(string type, int a, int b, bool discloses) => Assert.Equal(discloses, TopicHarness.Shown(Question(13, 5), type, a, b));

    [Fact]
    public void The_check_asks_nothing_the_lesson_has_answered() => Topic.AssertLesson(
        worked: [Question(13, 5), Question(17, 7)],
        stepped: [Question(7, 3), Question(17, 4), Question(13, 5)],
        left: [Question(9, 4), Question(18, 6), Question(12, 7)]);

    // The loader (FR-002).

    [Fact]
    public void A_fixed_question_loads_if_the_working_takes_it()
    {
        var question = Topic.Fixed("""{ "a": 13, "b": 5 }""", "8");
        Assert.Equal(("13 − 5", 8), (question.Prompt, (int)Topic.Steps(question)[^1].Visual["x"]));
        Assert.Contains("needs a first number a from 2 to 20", Assert.Throws<ContentLoadException>(() => Topic.Fixed("""{ "a": 5, "b": 7 }""", "-2")).Message, StringComparison.Ordinal);
    }
}
