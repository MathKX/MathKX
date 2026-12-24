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
/// Two equations with two unknowns (specs/092): the generator, judging x, the columns in the working, and when a lesson shows the
/// answer. A second number below 0 stands for an equation that subtracts y.
/// </summary>
public sealed class EquationPairTests
{
    private static readonly TopicHarness Topic = new("algebra.equation-pairs", "equation-pairs", QuestionForms.EquationPair, "equation-columns", SignedGenerator.EquationPair());

    private static Instance Question(int a, int b, int c, int d) => Topic.Question(a, b, c, d);

    // The generator (FR-001, FR-002).

    [Theory]
    [InlineData(0, 56, true)]
    [InlineData(1, 673, true)]
    [InlineData(2, 640, false)]
    public void Each_family_has_its_questions(int family, int size, bool adds)
    {
        var questions = Topic.Pool(Topic.Families[family]);
        Assert.Equal((size, size), (questions.Count, questions.Select(q => q.Prompt).Distinct().Count()));
        Assert.All(questions, q => Assert.Equal((true, adds), (EquationPair.Supports(q.A, q.B, q.C!.Value, q.D!.Value), q.B < 0)));
    }

    [Fact]
    public void Both_equations_are_true_for_the_answer_and_the_other_number() => Assert.All(Topic.Everything, q =>
    {
        var (x, y) = (EquationPair.Answer(q.A, q.B, q.C!.Value, q.D!.Value), EquationPair.Other(q.A, q.B, q.C.Value, q.D.Value));
        Assert.Equal((q.C.Value, q.D.Value), ((q.A * x) + y, (Math.Abs(q.B) * x) + (Math.Sign(q.B) * y)));
        Assert.True(x is >= 1 and <= 12 && y is >= 1 and <= 12 && x != y);
    });

    [Theory]
    [InlineData(1, -1, 10, 4, true)]
    [InlineData(2, -3, 11, 4, true)]
    [InlineData(3, 1, 19, 9, true)]
    [InlineData(1, -1, 12, 4, false)] // the difference of the totals is the answer
    [InlineData(1, -1, 11, 4, false)] // x is 7.5
    [InlineData(1, -1, 4, 10, false)] // y is below 0
    [InlineData(3, 1, 12, 6, false)] // x and y are both 3
    [InlineData(3, 1, 11, 7, false)] // x is 2, and so is the number of x left
    [InlineData(3, 2, 19, 14, false)] // only one x is left
    [InlineData(1, 3, 9, 19, false)]
    [InlineData(3, 0, 19, 4, false)]
    [InlineData(6, 1, 34, 9, false)]
    [InlineData(1, -5, 9, 21, false)]
    [InlineData(1, -1, 26, 2, false)] // x is 14
    [InlineData(int.MaxValue, int.MinValue, 10, 4, false)]
    [InlineData(1, -1, int.MaxValue, int.MaxValue, false)]
    [InlineData(1, -1, int.MinValue, int.MinValue, false)]
    public void Only_equations_whose_slips_can_be_told_apart_are_asked(int a, int b, int c, int d, bool supported) => Assert.Equal(supported, EquationPair.Supports(a, b, c, d));

    [Fact]
    public void The_prompt_writes_one_x_without_a_number() =>
        Assert.Equal(("x + y = 10, x - y = 4, x = ?", "3x + y = 19, x + y = 9, x = ?", "2x + y = 11, 3x - y = 4, x = ?"), (Question(1, -1, 10, 4).Prompt, Question(3, 1, 19, 9).Prompt, Question(2, -3, 11, 4).Prompt));

    // Judging (FR-001).

    [Theory]
    [InlineData(1, -1, 10, 4, "7", "pair.correct")]
    [InlineData(1, -1, 10, 4, "3", "pair.other")]
    [InlineData(1, -1, 10, 4, "14", "pair.undivided")]
    [InlineData(1, -1, 10, 4, "6", "pair.wrongway")]
    [InlineData(1, -1, 10, 4, "10", "pair.ignored")]
    [InlineData(1, -1, 10, 4, "4", "pair.ignored")]
    [InlineData(1, -1, 10, 4, "8", "pair.generic")]
    [InlineData(1, -1, 10, 4, "-7", "pair.generic")]
    [InlineData(1, -1, 10, 4, "y", "invalid.notAnInteger")]
    [InlineData(2, -3, 11, 4, "3", "pair.correct")]
    [InlineData(2, -3, 11, 4, "7", "pair.wrongway")]
    [InlineData(2, -3, 11, 4, "-7", "pair.wrongway")]
    [InlineData(3, 1, 19, 9, "5", "pair.correct")]
    [InlineData(3, 1, 19, 9, "4", "pair.other")]
    [InlineData(3, 1, 19, 9, "10", "pair.undivided")]
    [InlineData(3, 1, 19, 9, "28", "pair.wrongway")]
    [InlineData(3, 1, 19, 9, "7", "pair.wrongway")]
    [InlineData(3, 1, 19, 9, "9", "pair.ignored")]
    public void An_answer_is_named(int a, int b, int c, int d, string text, string code)
    {
        var result = Topic.Judge(Question(a, b, c, d), text);
        Assert.Equal(code, result.Code);
        Assert.Equal(code == "pair.correct", result.Values.ContainsKey("x"));
    }

    private static IEnumerable<(int Value, string Code)> Slips(Instance q)
    {
        var (a, b, c, d) = (q.A, q.B, q.C!.Value, q.D!.Value);
        var (right, wrong) = b < 0 ? (c + d, c - d) : (c - d, c + d);
        yield return (c - (a * (right / (a - b))), "other");
        yield return (right, "undivided");
        yield return (wrong, "wrongway");
        if (a + b != 0 && wrong % (a + b) == 0)
        {
            yield return (wrong / (a + b), "wrongway");
        }

        foreach (var (total, count) in new[] { (c, a), (d, Math.Abs(b)) }.Where(one => one.Item1 % one.Item2 == 0))
        {
            yield return (total / count, "ignored");
        }

        yield return (1000, "generic");
    }

    [Fact]
    public void Every_slip_gets_its_own_code_in_every_question()
    {
        Assert.All(Topic.Everything, q => Assert.All(Slips(q), slip => Assert.Equal((q.Prompt, slip.Value, $"pair.{slip.Code}"), (q.Prompt, slip.Value, Topic.Judge(q, slip.Value.ToString(CultureInfo.InvariantCulture)).Code))));
        Topic.AssertDeclaredCodes(q => Slips(q).Select(slip => $"pair.{slip.Code}"));
        Assert.Equal(FeedbackCodes.EquationPairMisconceptions, TopicHarness.Catalog.Validators["equation-pair-answer@1"].Emits);
    }

    // The working (FR-003).

    [Theory]
    [InlineData(2, -3, 11, 4, "add", 5, 15, 3, "startAdd", "added")]
    [InlineData(3, 1, 19, 9, "subtract", 2, 10, 5, "startSubtract", "subtracted")]
    public void Y_goes_away_before_x_is_found(int a, int b, int c, int d, string combine, int count, int total, int x, string start, string together)
    {
        var steps = Topic.Steps(Question(a, b, c, d));
        Assert.Equal([$"explain.pair.{start}", $"explain.pair.{together}", "explain.pair.solved"], steps.Select(s => s.Text.Code));
        Assert.All(steps, s => Assert.Equal(combine, (string)s.Visual["combine"]));
        Assert.Equal([false, true, true], steps.Select(s => s.Visual.ContainsKey("count")));
        Assert.All(steps.Skip(1), s => Assert.Equal((count, total), ((int)s.Visual["count"], (int)s.Visual["amount"])));
        Assert.Equal((count, total), ((int)steps[1].Text.Values["m"], (int)steps[1].Text.Values["n"]));
        Assert.Equal((x, x), ((int)steps[2].Visual["x"], (int)steps[2].Text.Values["x"]));
    }

    [Fact]
    public void Every_question_has_help_whose_last_step_alone_is_right() => Topic.AssertHelpNamesTheAnswerLast();

    [Fact]
    public void Numbers_the_working_does_not_take_are_refused() => Assert.Throws<UnsupportedStepsException>(() => Topic.Steps(Question(1, -1, 11, 4)));

    // Lessons (FR-004).

    [Theory]
    [InlineData(2, -3, 11, 4, true)]
    [InlineData(2, -3, 14, 6, false)]
    [InlineData(3, 1, 19, 9, false)]
    [InlineData(2, -3, 11, 5, false)] // a visual that cannot be shown
    public void A_visual_of_the_same_equations_shows_the_answer(int a, int b, int c, int d, bool discloses) =>
        Assert.Equal(discloses, TopicHarness.Shown(Question(2, -3, 11, 4), QuestionForms.EquationPair, a, b, c, d));

    private static bool Reads(Instance question, params string[] expressions) => LessonDisclosure.For(new LessonFacts([.. expressions.Select(e => new LessonExpression(e))], []), question).Discloses;

    [Theory]
    [InlineData(true, "2x + y = 11", "3x - y = 4", "x = 3")]
    [InlineData(true, "3x − y = 4", "2x + y = 11", "5x = 15", "x = 15 : 5 = 3")]
    [InlineData(true, "11 = y + 2x", "4 = 3 \\cdot x - y", "3 = x")]
    [InlineData(true, "2x + y = 11 \\text{ og } 3x - y = 4", "x = 3")]
    [InlineData(true, "\\begin{cases} 2x + y = 11 \\\\ 3x - y = 4 \\end{cases}", "(x, y) = (3, 5)")]
    [InlineData(true, "2x + y = 11, 3x - y = 4", "x = 3, y = 5")]
    [InlineData(true, "y = 11 - 2x", "3x - y = 4", "3x - (11 - 2x) = 4", "x = 3")]
    [InlineData(true, "y = -2x + 11", "y = 3x - 4", "11 - 2x = 3x - 4", "x = 3")]
    [InlineData(true, "4x + 2y = 22", "3x - y = 4", "x = 3")]
    [InlineData(true, "2a + b = 11", "3a - b = 4", "a = 3")]
    [InlineData(true, "2X + Y = 11", "3X - Y = 4", "X = 3")]
    [InlineData(true, "2x + y = 11", "3x - y = 4", "2 \\cdot 3 + y = 11", "y = 5", "x = 3")]
    [InlineData(true, "2p + a = 11", "3p - a = 4", "p = 3")] // PR 175 review: the later letter may be x
    [InlineData(true, "2p + a = 11", "3p - a = 4", "(a, p) = (5, 3)")]
    [InlineData(true, "2x+y=11,3x-y=4", "x=3")] // PR 175 review: no space after the comma
    [InlineData(true, "11=2x+y,4=3x-y", "x=3,y=5")]
    [InlineData(true, "2x + y = 11; 3x - y = 4", "(x; y) = (3; 5)")]
    [InlineData(true, "x + 0,5y = 5,5", "3x - y = 4", "x = 3")]
    [InlineData(true, "x + \\frac{y}{2} = \\frac{11}{2}", "3x - y = 4", "5x = 15 \\to x = 3")]
    [InlineData(true, "2x + y = 11", "3x - y = 4", "2x + 3x = 11 + 4", "x = \\frac{15}{5} = 3")]
    [InlineData(false, "2x+y=11", "3x-y=4", "x/3+y=7", "x/3-y=-5", "x=3")] // PR 175 review: another pair, with fractions
    [InlineData(false, "2x+y=11", "3x-y=4", "\\frac{x}{3}+y=7", "x=3")]
    [InlineData(false, "2x+y=11", "3x-y=4", "2(x + y) = 18", "x = 3")]
    [InlineData(false, "2p + a = 11", "3p - a = 4", "a = 3")]
    [InlineData(false, "2x + y = 1,1", "3x - y = 4", "x = 3")]
    [InlineData(false, "xy = 11", "2xy + y = 11", "3x - y = 4", "x = 3")]
    [InlineData(false, "2x + 0y = 11", "x/0 = 4", "x = 3")]
    [InlineData(true, "(2x + y)/10000000 = 11/10000000", "3x - y = 4", "x = 3")] // PR 175 review: from here on, how a side is read
    [InlineData(true, "\\frac{2x + y}{3} = \\frac{11}{3}", "2(x + y) + x - 3y = 4", "x = 3")]
    [InlineData(false, "2x + y = 11", "3x - y = 4", "x=3,5 \\quad y=2")]
    [InlineData(false, "(2x + y)(x - 3)/(x - 3) = 11", "3x - y = 4", "x = 3")]
    [InlineData(false, "2x + y = 11", "3x - y = 4", "1/(x - 3) = y", "x = 3")]
    [InlineData(false, "2.0000001x + y = 11", "3x - y = 4", "x = 3")]
    [InlineData(false, "2x + y = 11", "3x - y = 4", "x + 1000000/(0.000001 \\cdot 0.000001 \\cdot 0.000001 \\cdot 0.000001) = y", "x = 3")]
    [InlineData(false, "99999999999999999999999999999999x + y = 11", "3x - y = 4", "x = 3")]
    [InlineData(true, "x+0,5y=5,5,3x-y=4", "x=3")]
    [InlineData(true, "3x-y=4,x+0,5y=5,5", "x=3,y=5")]
    [InlineData(false, "2x + y = 11", "3x - y = 4", "xy = 20", "x = 3")]
    [InlineData(false, "2x + y = 11", "3x - y = 4", "0.000000000001x = 0.000000000004", "x = 3")]
    [InlineData(false, "2x + y = 11", "3x - y = 4")]
    [InlineData(false, "2x + y = 11", "x = 3")]
    [InlineData(false, "x = 3", "2x + y = 11", "3x - y = 4")]
    [InlineData(false, "2x + y = 11", "3x - y = 4", "x + y = 15", "x - y = 1", "x = 3")] // another pair begins
    [InlineData(false, "2x + y = 11", "3x - y = 4", "4x = 20", "x = 3")]
    [InlineData(false, "2x + y = 11", "3x - y = 4", "y = 5")]
    [InlineData(false, "2x + y = 11", "3x - y = 4", "x = 4")]
    [InlineData(false, "2x + y = 11", "3a - b = 4", "x = 3")]
    [InlineData(false, "2x + y = 11", "3x + y = 4", "x = 3")]
    [InlineData(false, "99999999999x + y = 11", "3x - y = 4", "x = 3")]
    public void The_value_of_x_after_both_equations_shows_the_answer(bool discloses, params string[] expressions) => Assert.Equal(discloses, Reads(Question(2, -3, 11, 4), expressions));

    [Fact]
    public void A_side_nested_without_end_is_not_read() // PR 175 review
    {
        var nested = new string('(', 100_000) + "x" + new string(')', 100_000) + " = 3";
        Assert.False(Reads(Question(2, -3, 11, 4), "2x + y = 11", "3x - y = 4", nested, new string('-', 100_001) + "x = 3", "x = 3"));
    }

    [Theory]
    [InlineData(QuestionForms.Addition, 11, 4, true)]
    [InlineData(QuestionForms.Addition, 4, 11, true)]
    [InlineData(QuestionForms.Addition, 2, 3, true)] // 2x and 3x are 5x
    [InlineData(QuestionForms.Addition, 11, 5, false)]
    [InlineData(QuestionForms.UnknownFactor, 5, 15, true)]
    [InlineData(QuestionForms.UnknownFactor, 3, 15, false)]
    [InlineData(QuestionForms.Quotient, 15, 5, true)]
    [InlineData(QuestionForms.Quotient, 20, 5, false)]
    [InlineData(QuestionForms.Times, 5, 3, true)]
    [InlineData(QuestionForms.Times, 5, 4, false)]
    [InlineData(QuestionForms.IntegerDifference, 11, 4, false)]
    public void The_working_also_shows_its_own_calculations(string form, int a, int b, bool discloses) =>
        Assert.Equal(discloses, TopicHarness.Shown(Topic.Asked(form, a, b), QuestionForms.EquationPair, 2, -3, 11, 4));

    [Fact]
    public void The_working_of_a_subtraction_shows_a_difference()
    {
        Assert.True(TopicHarness.Shown(Topic.Asked(QuestionForms.IntegerDifference, 19, 9), QuestionForms.EquationPair, 3, 1, 19, 9));
        Assert.False(TopicHarness.Shown(Topic.Asked(QuestionForms.IntegerSum, 19, 9), QuestionForms.EquationPair, 3, 1, 19, 9));
    }

    [Fact]
    public void The_check_asks_nothing_the_lesson_has_answered() => Topic.AssertLesson(
        worked: [Question(1, -1, 10, 4), Question(2, -3, 11, 4), Question(3, 1, 19, 9)],
        stepped: [Question(1, -1, 10, 4), Question(2, -3, 11, 4), Question(3, 1, 19, 9)],
        left: [Question(1, -1, 15, 1), Question(3, -2, 14, 6), Question(4, 1, 23, 8)]);

    // The loader (FR-002).

    [Fact]
    public void A_fixed_question_loads_if_the_working_takes_it()
    {
        var question = Topic.Fixed("""{ "a": 2, "b": -3, "c": 11, "d": 4 }""", "3");
        Assert.Equal(("2x + y = 11, 3x - y = 4, x = ?", 3), (question.Prompt, (int)Topic.Steps(question)[^1].Visual["x"]));
        Assert.Contains("needs numbers a from 1 to 5", Assert.Throws<ContentLoadException>(() => Topic.Fixed("""{ "a": 1, "b": -1, "c": 12, "d": 4 }""", "8")).Message, StringComparison.Ordinal);
    }
}
