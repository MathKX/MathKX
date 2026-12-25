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
/// Where a line crosses the x-axis (specs/104): the generator, judging an answer, the working, and when a lesson shows the answer. The
/// line is <c>y = ax + b</c>.
/// </summary>
public sealed class LineZeroTests
{
    private static readonly TopicHarness Topic = new("functions.line-zero", "line-zero", QuestionForms.LineZero, "line-axes", SignedGenerator.LineZero());

    private static Instance Question(int a, int b) => Topic.Question(a, b);

    // The generator (FR-001, FR-002).

    [Theory]
    [InlineData(0, 31)]
    [InlineData(1, 31)]
    [InlineData(2, 62)]
    public void Each_family_has_its_questions(int family, int size)
    {
        var questions = Topic.Pool(Topic.Families[family]);
        Assert.Equal((size, size), (questions.Count, questions.Select(q => q.Prompt).Distinct().Count()));
        Assert.All(questions, q => Assert.True(LineZero.Supports(q.A, q.B)));
        Assert.All(questions, q => Assert.Equal(0, (q.A * LineZero.Answer(q.A, q.B)) + q.B));
        Assert.All(questions, q => Assert.Equal(family, q.A < 0 ? 2 : q.B < 0 ? 0 : 1));
    }

    [Theory]
    [InlineData(2, -6, true)]
    [InlineData(-6, 30, true)]
    [InlineData(5, -40, true)]
    [InlineData(6, 42, false)]
    [InlineData(7, 14, false)]
    [InlineData(1, 5, false)] // nothing to divide by
    [InlineData(-1, 5, false)]
    [InlineData(0, 5, false)]
    [InlineData(2, 0, false)]
    [InlineData(2, 7, false)] // 3.5
    [InlineData(3, 3, false)]
    [InlineData(3, -9, false)] // the slope is the answer
    [InlineData(2, 20, false)]
    [InlineData(int.MinValue, 4, false)]
    [InlineData(2, int.MinValue, false)]
    public void Only_lines_with_a_whole_zero_are_asked(int a, int b, bool supported) => Assert.Equal(supported, LineZero.Supports(a, b));

    [Fact]
    public void The_prompt_gives_the_line() => Assert.Equal(("zero(y = 2x - 6)", "zero(y = -2x + 10)"), (Question(2, -6).Prompt, Question(-2, 10).Prompt));

    // Judging (FR-001).

    [Theory]
    [InlineData(2, -6, "3", "zero.correct")]
    [InlineData(2, -6, "-3", "zero.sign")]
    [InlineData(2, -6, "-6", "zero.intercept")]
    [InlineData(2, -6, "6", "zero.undivided")]
    [InlineData(2, -6, "2", "zero.slope")]
    [InlineData(2, -6, "4", "zero.minus")]
    [InlineData(2, -6, "0", "zero.generic")]
    [InlineData(2, -6, "?", "invalid.notAnInteger")]
    [InlineData(3, 12, "-4", "zero.correct")]
    [InlineData(3, 12, "−4", "zero.correct")]
    [InlineData(3, 12, "4", "zero.sign")]
    [InlineData(3, 12, "12", "zero.intercept")]
    [InlineData(3, 12, "-12", "zero.undivided")]
    [InlineData(3, 12, "-15", "zero.minus")]
    [InlineData(-2, 10, "5", "zero.correct")]
    [InlineData(-2, 10, "-5", "zero.sign")]
    [InlineData(-2, 10, "-10", "zero.undivided")]
    [InlineData(-2, 10, "-8", "zero.minus")]
    [InlineData(3, -6, "3", "zero.slope")] // also 6 - 3
    public void An_answer_is_named(int a, int b, string text, string code)
    {
        var result = Topic.Judge(Question(a, b), text);
        Assert.Equal(code, result.Code);
        Assert.Equal(code == "zero.correct", result.Values.ContainsKey("x"));
    }

    private static IEnumerable<(int Value, string Code)> Slips(Instance q)
    {
        var (a, b) = (q.A, q.B);
        IEnumerable<(int, string)> slips = [(b / a, "sign"), (b, "intercept"), (-b, "undivided"), (a, "slope"), (0, "generic")];
        return -b - a == a ? slips : slips.Append((-b - a, "minus"));
    }

    [Fact]
    public void Every_slip_gets_its_own_code_in_every_question()
    {
        Assert.All(Topic.Everything, q => Assert.All(Slips(q), slip => Assert.Equal((q.Prompt, slip.Value, $"zero.{slip.Code}"), (q.Prompt, slip.Value, Topic.Judge(q, slip.Value.ToString(CultureInfo.InvariantCulture)).Code))));
        Topic.AssertDeclaredCodes(q => Slips(q).Select(slip => $"zero.{slip.Code}"));
        Assert.Equal(FeedbackCodes.LineZeroMisconceptions, TopicHarness.Catalog.Validators["line-zero-answer@1"].Emits);
    }

    // The working (FR-003).

    [Theory]
    [InlineData(2, -6, "add", "2x\u00a0−\u00a06", "2x", 6, 3)]
    [InlineData(3, 12, "take", "3x\u00a0+\u00a012", "3x", -12, -4)]
    [InlineData(-2, 10, "take", "−2x\u00a0+\u00a010", "−2x", -10, 5)]
    [InlineData(-4, -20, "add", "−4x\u00a0−\u00a020", "−4x", 20, -5)]
    public void The_constant_moves_before_the_division(int a, int b, string way, string line, string term, int right, int x)
    {
        var steps = Topic.Steps(Question(a, b));
        Assert.Equal(["explain.lineZero.start", $"explain.lineZero.{way}", "explain.lineZero.solved"], steps.Select(s => s.Text.Code));
        Assert.All(steps, s => Assert.Equal((a, b), ((int)s.Visual["a"], (int)s.Visual["b"])));
        Assert.Equal(line, (string)steps[0].Text.Values["e"]);
        Assert.False(steps[0].Visual.ContainsKey("right"));
        Assert.Equal((term, right, right, Math.Abs(b)), ((string)steps[1].Text.Values["t"], (int)steps[1].Text.Values["r"], (int)steps[1].Visual["right"], (int)steps[1].Text.Values["n"]));
        Assert.Equal((x, x), ((int)steps[2].Visual["x"], (int)steps[2].Text.Values["x"]));
    }

    [Fact]
    public void Every_question_has_help_whose_last_step_alone_is_right() => Topic.AssertHelpNamesTheAnswerLast();

    [Fact]
    public void A_line_the_working_does_not_take_is_refused() => Assert.Throws<UnsupportedStepsException>(() => Topic.Steps(Question(2, 7)));

    // Lessons (FR-004).

    private static bool Solved(Instance question, params string[] lines) => LessonDisclosure.For(new LessonFacts([.. lines.Select(l => new LessonExpression(l))], []), question).Discloses;

    [Fact]
    public void An_equation_solved_shows_the_answer()
    {
        Assert.True(Solved(Question(2, -6), "2x - 6 = 0", "2x = 6", "x = 3"));
        Assert.True(Solved(Question(2, -6), "2x − 6 = 0", "x = 6 : 2 = 3"));
        Assert.True(Solved(Question(-2, 10), "-2x + 10 = 0", "-2x = -10", "x = 5"));
        Assert.True(Solved(Question(2, -6), "0 = 2x - 6", "2x = 6", "x = 3"));
        Assert.True(Solved(Question(3, 12), "0 = 3x + 12", "-12 = 3x", "x = -4"));
        Assert.True(Solved(Question(3, 12), "0 = 3x + 12", "-12 = 3x", "-4 = x"));
        Assert.False(Solved(Question(2, -8), "0 = 2x - 6", "2x = 6", "x = 3"));
        Assert.False(Solved(Question(2, -6), "2x - 6 = 0", "2x = 6"));
        Assert.False(Solved(Question(2, -6), "x = 3"));
        Assert.False(Solved(Question(2, -8), "2x - 6 = 0", "2x = 6", "x = 3"));
    }

    [Fact]
    public void Visuals_show_the_equations_and_divisions_of_other_topics()
    {
        Assert.True(TopicHarness.Shown(Question(2, -6), QuestionForms.LineZero, 2, -6));
        Assert.False(TopicHarness.Shown(Question(2, -8), QuestionForms.LineZero, 2, -6));
        Assert.False(TopicHarness.Shown(Question(-2, 6), QuestionForms.LineZero, 2, -6)); // the same zero, but another equation
        Assert.True(TopicHarness.Shown(Topic.Asked(QuestionForms.SignedQuotient, -12, 3), QuestionForms.LineZero, 3, 12));
        Assert.False(TopicHarness.Shown(Topic.Asked(QuestionForms.SignedQuotient, 12, -3), QuestionForms.LineZero, 3, 12));
        Assert.True(TopicHarness.Shown(Topic.Asked(QuestionForms.Quotient, 6, 2), QuestionForms.LineZero, 2, -6));
        Assert.False(TopicHarness.Shown(Topic.Asked(QuestionForms.Quotient, 12, 3), QuestionForms.LineZero, 3, 12));
        Assert.True(TopicHarness.Shown(Topic.Asked(QuestionForms.SignedEquation, 3, 0, 12), QuestionForms.LineZero, 3, 12)); // 3x + 12 = 0
        Assert.True(TopicHarness.Shown(Topic.Asked(QuestionForms.SignedEquation, 3, -12, 0), QuestionForms.LineZero, 3, 12)); // 3x = -12
        Assert.False(TopicHarness.Shown(Topic.Asked(QuestionForms.SignedEquation, 3, 12, 0), QuestionForms.LineZero, 3, 12));
        Assert.True(TopicHarness.Shown(Topic.Asked(QuestionForms.UnknownFactor, 4, 12), QuestionForms.LineZero, 4, -12)); // 4x = 12
        Assert.False(TopicHarness.Shown(Topic.Asked(QuestionForms.UnknownFactor, 4, 16), QuestionForms.LineZero, 4, -12));
        Assert.False(TopicHarness.Shown(Topic.Asked(QuestionForms.UnknownFactor, 3, 12), QuestionForms.LineZero, 3, 12)); // 3x = -12
    }

    [Fact]
    public void The_check_asks_nothing_the_lesson_has_answered() => Topic.AssertLesson(
        worked: [Question(2, -6)],
        stepped: [Question(2, -6), Question(3, 12), Question(-2, 10)],
        left: [Question(4, -12), Question(2, 14), Question(-3, -15)]);

    // The loader (FR-002).

    [Fact]
    public void A_fixed_question_loads_if_the_working_takes_it()
    {
        var question = Topic.Fixed("""{ "a": 3, "b": 12 }""", "-4");
        Assert.Equal(("zero(y = 3x + 12)", -4), (question.Prompt, (int)Topic.Steps(question)[^1].Visual["x"]));
        Assert.Contains("a fixed question on where a line crosses the x-axis needs", Assert.Throws<ContentLoadException>(() => Topic.Fixed("""{ "a": 2, "b": 7 }""", "-3")).Message, StringComparison.Ordinal);
    }
}
