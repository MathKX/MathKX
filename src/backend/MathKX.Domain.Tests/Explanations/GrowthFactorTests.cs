using System.Globalization;
using MathKX.Content;
using MathKX.Domain.Explanations;
using MathKX.Domain.Generators;
using MathKX.Domain.Instances;
using MathKX.Domain.Results;
using MathKX.Domain.Validators;

namespace MathKX.Domain.Tests.Explanations;

/// <summary>
/// The growth factor of a change in percent (specs/090): the generator, judging an answer, the bars in the working, and when a
/// lesson shows the answer. The change is <c>a</c> percent, up when <c>b</c> is 1 and down when it is 2.
/// </summary>
public sealed class GrowthFactorTests
{
    private static readonly TopicHarness Topic = new("numbers.growth-factors", "growth-factors", QuestionForms.GrowthFactor, "growth-bar", SignedGenerator.GrowthFactor());

    private static Instance Question(int a, int b) => Topic.Question(a, b);

    // The generator (FR-001, FR-002).

    [Theory]
    [InlineData(0, 90)]
    [InlineData(1, 89)]
    [InlineData(2, 18)]
    public void Each_family_has_its_questions(int family, int size)
    {
        var questions = Topic.Pool(Topic.Families[family]);
        Assert.Equal((size, size), (questions.Count, questions.Select(q => q.Prompt).Distinct().Count()));
        Assert.All(questions, q => Assert.True(GrowthFactor.Supports(q.A, q.B)));
        Assert.Equal(family switch { 0 => [1], 1 => [2], _ => [1, 2] }, questions.Select(q => q.B).Distinct().Order());
        Assert.All(questions, q => Assert.Equal(family == 2, q.A < 10));
    }

    [Theory]
    [InlineData(25, 1, true)]
    [InlineData(50, 1, true)]
    [InlineData(1, 2, true)]
    [InlineData(99, 2, true)]
    [InlineData(50, 2, false)] // the change alone is the answer
    [InlineData(0, 1, false)]
    [InlineData(100, 1, false)]
    [InlineData(100, 2, false)]
    [InlineData(-25, 1, false)]
    [InlineData(25, 0, false)]
    [InlineData(25, 3, false)]
    [InlineData(int.MaxValue, 1, false)]
    [InlineData(int.MinValue, 2, false)]
    public void Only_changes_whose_slips_differ_are_asked(int a, int b, bool supported) => Assert.Equal(supported, GrowthFactor.Supports(a, b));

    [Fact]
    public void The_prompt_gives_the_change_with_its_sign() => Assert.Equal(("growth(+25%)", "growth(-15%)"), (Question(25, 1).Prompt, Question(15, 2).Prompt));

    // Judging (FR-001).

    [Theory]
    [InlineData(25, 1, "1,25", "growth.correct")]
    [InlineData(25, 1, "1.250", "growth.correct")]
    [InlineData(25, 1, "0,25", "growth.part")]
    [InlineData(25, 1, "25", "growth.part")]
    [InlineData(25, 1, "0,75", "growth.direction")]
    [InlineData(25, 1, "125", "growth.percent")]
    [InlineData(25, 1, "1,025", "growth.place")]
    [InlineData(25, 1, "12,5", "growth.point")]
    [InlineData(25, 1, "2,5", "growth.generic")]
    [InlineData(25, 1, "3,5", "growth.generic")]
    [InlineData(25, 1, "-1,25", "growth.generic")]
    [InlineData(25, 1, "125 %", "invalid.notADecimal")]
    [InlineData(50, 1, "1,5", "growth.correct")]
    [InlineData(50, 1, "0,5", "growth.part")] // also the factor of 50 percent down
    [InlineData(15, 2, "0,85", "growth.correct")]
    [InlineData(15, 2, "0,15", "growth.part")]
    [InlineData(15, 2, "1,15", "growth.direction")]
    [InlineData(15, 2, "85", "growth.percent")]
    [InlineData(15, 2, "0,985", "growth.place")]
    [InlineData(15, 2, "8,5", "growth.point")]
    [InlineData(4, 1, "1,04", "growth.correct")]
    [InlineData(4, 1, "1,4", "growth.place")]
    [InlineData(4, 1, "1,004", "growth.place")]
    [InlineData(4, 1, "0,04", "growth.part")]
    [InlineData(4, 1, "0,4", "growth.generic")]
    [InlineData(4, 1, "10,4", "growth.point")]
    [InlineData(3, 2, "0,97", "growth.correct")]
    [InlineData(3, 2, "0,7", "growth.place")]
    [InlineData(3, 2, "1,03", "growth.direction")]
    [InlineData(80, 2, "0,2", "growth.correct")]
    [InlineData(80, 2, "20", "growth.percent")]
    [InlineData(80, 2, "2", "growth.point")]
    public void An_answer_is_named(int a, int b, string text, string code)
    {
        var result = Topic.Judge(Question(a, b), text);
        Assert.Equal(code, result.Code);
        Assert.Equal(code == "growth.correct", result.Values.ContainsKey("x"));
    }

    private static IEnumerable<(decimal Value, string Code)> Slips(Instance q)
    {
        var part = q.A / 100m;
        var way = q.B == GrowthFactor.Down ? -1 : 1;
        var x = 1 + (way * part);
        IEnumerable<(decimal, string)> slips = [(part, "part"), (q.A, "part"), (x * 100, "percent"), (1 + (way * part / 10), "place"), (x * 10, "point"), (x / 10, "point"), (3.77m, "generic")];
        slips = q.A == 50 ? slips : slips.Append((1 - (way * part), "direction"));
        return q.A < 10 ? slips.Append((1 + (way * part * 10), "place")) : slips;
    }

    [Fact]
    public void Every_slip_gets_its_own_code_in_every_question()
    {
        Assert.All(Topic.Everything, q => Assert.All(Slips(q), slip => Assert.Equal((q.Prompt, slip.Value, $"growth.{slip.Code}"), (q.Prompt, slip.Value, Topic.Judge(q, slip.Value.ToString(CultureInfo.InvariantCulture)).Code))));
        Topic.AssertDeclaredCodes(q => Slips(q).Select(slip => $"growth.{slip.Code}"));
        Assert.Equal(FeedbackCodes.GrowthFactorMisconceptions, TopicHarness.Catalog.Validators["growth-factor-answer@1"].Emits);
    }

    // The working (FR-003).

    [Theory]
    [InlineData(25, 1, "Up", 125, "1.25")]
    [InlineData(15, 2, "Down", 85, "0.85")]
    [InlineData(4, 1, "Up", 104, "1.04")]
    [InlineData(80, 2, "Down", 20, "0.2")]
    public void The_new_percent_comes_before_the_decimal(int a, int b, string way, int after, string x)
    {
        var steps = Topic.Steps(Question(a, b));
        Assert.Equal([$"explain.growth.start{way}", $"explain.growth.after{way}", "explain.growth.solved"], steps.Select(s => s.Text.Code));
        Assert.All(steps, s => Assert.Equal((a, b), ((int)s.Visual["a"], (int)s.Visual["b"])));
        Assert.Equal([false, true, true], steps.Select(s => s.Visual.ContainsKey("after")));
        Assert.Equal((after, after), ((int)steps[1].Visual["after"], (int)steps[1].Text.Values["n"]));
        Assert.Equal((x, x), ((string)steps[2].Visual["x"], (string)steps[2].Text.Values["x"]));
    }

    [Fact]
    public void Every_question_has_help_whose_last_step_alone_is_right() => Topic.AssertHelpNamesTheAnswerLast();

    [Fact]
    public void A_change_the_working_does_not_take_is_refused() => Assert.Throws<UnsupportedStepsException>(() => Topic.Steps(Question(50, 2)));

    // Lessons (FR-004).

    [Theory]
    [InlineData(QuestionForms.GrowthFactor, 15, 2, true)]
    [InlineData(QuestionForms.GrowthFactor, 15, 1, false)]
    [InlineData(QuestionForms.GrowthFactor, 85, 2, false)]
    [InlineData(QuestionForms.PlaceQuotient, 8500, 10000, true)] // 85 : 100
    [InlineData(QuestionForms.PlaceQuotient, 1500, 10000, false)]
    [InlineData(QuestionForms.DecimalFraction, 85, 100, true)]
    [InlineData(QuestionForms.DecimalDifference, 100, 15, true)] // 1 - 0.15
    [InlineData(QuestionForms.DecimalDifference, 200, 15, false)]
    [InlineData(QuestionForms.Discount, 200, 15, false)] // in kroner only
    public void A_visual_that_works_out_the_factor_shows_the_answer(string type, int a, int b, bool discloses) =>
        Assert.Equal(discloses, TopicHarness.Shown(Question(15, 2), type, a, b));

    [Theory]
    [InlineData("125 % = 1,25", true)]
    [InlineData("125 \\% = 125 : 100 = 1,25", true)]
    [InlineData("1.25 = 125 ÷ 100", true)]
    [InlineData("\\frac{125}{100} = 1,25", true)]
    [InlineData("100 % + 25 % = 125 % = 1,25", true)]
    [InlineData("100 % + 25 % = 1,25", true)]
    [InlineData("25 % + 100 % = 1,25", true)]
    [InlineData("(100 + 25) % = 1,25", true)]
    [InlineData("(100 + 25) : 100 = 1,25", true)]
    [InlineData("\\frac{100 + 25}{100} = 1,25", true)]
    [InlineData("1 + 0,25 = 1,25", true)]
    [InlineData("0,25 + 1 = 1,25", true)]
    [InlineData("1 + \\frac{25}{100} = 1,25", true)]
    [InlineData("1 + 25 % = 1,25", true)]
    [InlineData("1{,}25 = 1 + 25 : 100", true)]
    [InlineData("1,25 \\cdot 100 = 125", true)]
    [InlineData("100 % \\cdot 1,25 = 125 %", true)]
    [InlineData("1,25 \\cdot 100 = 5 \\cdot 25", false)]
    [InlineData("125 : 100 = \\frac{5}{4}", false)] // the factor, but not as a decimal (PR 173 review)
    [InlineData("\\frac{5}{4} \\cdot 100 = 125", false)]
    [InlineData("100 % + 25 % = 125 %", false)] // no factor
    [InlineData("\\frac{125}{100} = 125 : 100", false)]
    [InlineData("1 + 0,25", false)]
    [InlineData("1,25", false)]
    [InlineData("400 \\cdot 1,25 = 500", false)] // not what 1.25 is the factor of
    [InlineData("25 % = 0,25", false)]
    [InlineData("1 - 0,25 = 0,75", false)]
    [InlineData("1,5 - 0,25 = 1,25", false)]
    [InlineData("99999999999 % + 25 % = 1,25", false)]
    public void An_equality_with_the_factor_shows_the_answer(string written, bool discloses) => Assert.Equal(discloses, TopicHarness.Written(Question(25, 1), written));

    [Theory]
    [InlineData("85 % = 0,85", true)]
    [InlineData("100 % − 15 % = 0,85", true)]
    [InlineData("1 − 0,15 = 0,85", true)]
    [InlineData("(100 - 15) : 100 = 0,85", true)]
    [InlineData("85 : 100 = \\frac{17}{20}", false)]
    [InlineData("1 - \\frac{15}{100} = \\frac{17}{20}", false)]
    [InlineData("15 % - 100 % = 0,85", false)]
    [InlineData("1 + 0,15 = 1,15", false)]
    [InlineData("100 % − 15 % = 85 %", false)]
    public void So_does_one_for_a_change_down(string written, bool discloses) => Assert.Equal(discloses, TopicHarness.Written(Question(15, 2), written));

    [Fact]
    public void Its_visual_shows_the_division_and_the_decimal_of_a_fraction()
    {
        var over = new TopicHarness("numbers.dividing-by-ten", "dividing-by-ten", QuestionForms.PlaceQuotient, "place-shift", SignedGenerator.GrowthFactor());
        Assert.True(TopicHarness.Shown(over.Question(8500, 10000), QuestionForms.GrowthFactor, 15, 2));
        Assert.False(TopicHarness.Shown(over.Question(8500, 10000), QuestionForms.GrowthFactor, 15, 1));
        Assert.False(TopicHarness.Shown(over.Question(850, 1000), QuestionForms.GrowthFactor, 15, 2));
        var fraction = new TopicHarness("numbers.decimals-as-fractions", "decimals-as-fractions", QuestionForms.DecimalFraction, "decimal-square", SignedGenerator.GrowthFactor());
        Assert.True(TopicHarness.Shown(fraction.Question(85, 100), QuestionForms.GrowthFactor, 15, 2));
        Assert.False(TopicHarness.Shown(fraction.Question(15, 100), QuestionForms.GrowthFactor, 15, 2));
        Assert.False(TopicHarness.Shown(fraction.Question(5, 10), QuestionForms.GrowthFactor, 50, 2)); // a visual that cannot be shown
    }

    [Fact]
    public void The_check_asks_nothing_the_lesson_has_answered() => Topic.AssertLesson(
        worked: [Question(25, 1), Question(15, 2), Question(4, 1), Question(40, 1)],
        stepped: [Question(25, 1), Question(15, 2), Question(4, 1)],
        left: [Question(32, 1), Question(45, 2), Question(6, 2)]);

    // The loader (FR-002).

    [Fact]
    public void A_fixed_question_loads_if_the_working_takes_it()
    {
        var question = Topic.Fixed("""{ "a": 15, "b": 2 }""", "\"0.85\"");
        Assert.Equal(("growth(-15%)", "0.85"), (question.Prompt, (string)Topic.Steps(question)[^1].Visual["x"]));
        Assert.Contains("a fixed question on the growth factor of a change in percent needs", Assert.Throws<ContentLoadException>(() => Topic.Fixed("""{ "a": 50, "b": 2 }""", "\"0.5\"")).Message, StringComparison.Ordinal);
    }
}
