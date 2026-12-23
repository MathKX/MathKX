using System.Globalization;
using MathKX.Content;
using MathKX.Domain.Explanations;
using MathKX.Domain.Generators;
using MathKX.Domain.Instances;
using MathKX.Domain.Results;
using MathKX.Domain.Validators;

namespace MathKX.Domain.Tests.Explanations;

/// <summary>
/// Powers of the same base multiplied or divided (specs/085): the generator, judging an answer, the factors in the working, and
/// when a lesson shows the answer. A negative <c>c</c> divides.
/// </summary>
public sealed class PowerRuleTests
{
    private static readonly TopicHarness Topic = new("numbers.power-rules", "power-rules", QuestionForms.PowerRule, "factor-rows", SignedGenerator.PowerRule());

    private static Instance Question(int a, int b, int c) => Topic.Question(a, b, c);

    // The generator (FR-001, FR-002).

    [Theory]
    [InlineData(0, 50, false)]
    [InlineData(1, 109, false)]
    [InlineData(2, 133, true)]
    public void Each_family_has_its_questions(int family, int size, bool divided)
    {
        var questions = Topic.Pool(Topic.Families[family]);
        Assert.Equal((size, size), (questions.Count, questions.Select(q => q.Prompt).Distinct().Count()));
        Assert.All(questions, q => Assert.Equal((true, divided), (PowerRule.Supports(q.A, q.B, q.C!.Value), q.C < 0)));
    }

    [Theory]
    [InlineData(2, 3, 4, true)]
    [InlineData(2, 4, 3, true)]
    [InlineData(10, 6, 2, true)]
    [InlineData(5, 6, -2, true)]
    [InlineData(10, 9, -2, true)]
    [InlineData(3, 2, 2, false)] // 2 · 2 is also 2 + 2
    [InlineData(3, 4, 2, false)] // 4 − 2 is also one of the exponents
    [InlineData(5, 2, 3, false)] // the answer is the base
    [InlineData(10, 6, 3, false)] // a billion
    [InlineData(5, 4, -2, false)] // 4 : 2 is also 4 − 2
    [InlineData(5, 9, -3, false)] // 9 : 3 is also one of the exponents
    [InlineData(5, 4, -3, false)] // the answer would be 1
    [InlineData(5, 4, -4, false)]
    [InlineData(5, 3, -5, false)]
    [InlineData(1, 3, 4, false)]
    [InlineData(11, 3, 4, false)]
    [InlineData(2, 1, 4, false)]
    [InlineData(2, 10, 4, false)]
    [InlineData(2, 3, 1, false)]
    [InlineData(2, 3, 10, false)]
    [InlineData(2, 9, -8, false)]
    [InlineData(2, 3, 0, false)]
    [InlineData(int.MaxValue, int.MaxValue, int.MaxValue, false)]
    [InlineData(2, 9, int.MinValue, false)]
    public void Only_powers_whose_slips_differ_are_asked(int a, int b, int c, bool supported) => Assert.Equal(supported, PowerRule.Supports(a, b, c));

    [Fact]
    public void The_prompt_writes_both_powers() =>
        Assert.Equal(("2^3 · 2^4", "5^6 : 5^2"), (Question(2, 3, 4).Prompt, Question(5, 6, -2).Prompt));

    // Judging (FR-001).

    [Theory]
    [InlineData(2, 3, 4, "7", "powrule.correct")]
    [InlineData(2, 3, 4, "12", "powrule.multiplied")]
    [InlineData(2, 3, 4, "1", "powrule.subtracted")]
    [InlineData(2, 3, 4, "-1", "powrule.subtracted")]
    [InlineData(2, 3, 4, "3", "powrule.one")]
    [InlineData(2, 3, 4, "4", "powrule.one")]
    [InlineData(2, 3, 4, "128", "powrule.value")]
    [InlineData(2, 3, 4, "2", "powrule.generic")]
    [InlineData(2, 3, 4, "2^7", "invalid.notAnInteger")]
    [InlineData(5, 6, -2, "4", "powrule.correct")]
    [InlineData(5, 6, -2, "3", "powrule.divided")]
    [InlineData(5, 6, -2, "8", "powrule.added")]
    [InlineData(5, 6, -2, "6", "powrule.one")]
    [InlineData(5, 6, -2, "2", "powrule.one")]
    [InlineData(5, 6, -2, "625", "powrule.value")]
    [InlineData(5, 6, -2, "12", "powrule.generic")]
    [InlineData(5, 6, -2, "-2", "powrule.generic")]
    [InlineData(10, 6, 2, "100000000", "powrule.value")]
    [InlineData(5, 7, -3, "2", "powrule.generic")] // 7 : 3 is no whole number
    public void An_answer_is_named(int a, int b, int c, string text, string code)
    {
        var result = Topic.Judge(Question(a, b, c), text);
        Assert.Equal(code, result.Code);
        Assert.Equal(code == "powrule.correct", result.Values.ContainsKey("x"));
    }

    private static IEnumerable<(long Value, string Code)> Slips(Instance q)
    {
        var (b, second) = (q.B, Math.Abs(q.C!.Value));
        var x = q.C > 0 ? b + second : b - second;
        (long, string)[] shared = [(b, "one"), (second, "one"), ((long)Math.Pow(q.A, x), "value"), (-20, "generic")];
        return q.C > 0 ? [.. shared, (b * second, "multiplied"), (b - second, "subtracted"), (second - b, "subtracted")]
            : b % second == 0 ? [.. shared, (b + second, "added"), (b / second, "divided")]
            : [.. shared, (b + second, "added")];
    }

    [Fact]
    public void Every_slip_gets_its_own_code_in_every_question()
    {
        Assert.All(Topic.Everything, q => Assert.All(Slips(q), slip => Assert.Equal((q.Prompt, slip.Value, $"powrule.{slip.Code}"), (q.Prompt, slip.Value, Topic.Judge(q, slip.Value.ToString(CultureInfo.InvariantCulture)).Code))));
        Topic.AssertDeclaredCodes(q => Slips(q).Select(slip => $"powrule.{slip.Code}"));
        Assert.Equal(FeedbackCodes.PowerRuleMisconceptions, TopicHarness.Catalog.Validators["power-rule-answer@1"].Emits);
    }

    // The working (FR-003).

    [Fact]
    public void Powers_multiplied_go_by_way_of_counting_the_factors()
    {
        var steps = Topic.Steps(Question(2, 3, 4));
        Assert.Equal(["explain.powerRule.startTimes", "explain.powerRule.countTimes", "explain.powerRule.solvedTimes"], steps.Select(s => s.Text.Code));
        Assert.All(steps, s => Assert.Equal((2, 3, 4, 0), ((int)s.Visual["base"], (int)s.Visual["first"], (int)s.Visual["second"], (int)s.Visual["divide"])));
        Assert.Equal([false, true, true], steps.Select(s => s.Visual.ContainsKey("counted")));
        Assert.Equal(7, (int)steps[2].Visual["x"]);
    }

    [Fact]
    public void Powers_divided_go_by_way_of_crossing_out_factors()
    {
        var steps = Topic.Steps(Question(5, 6, -2));
        Assert.Equal(["explain.powerRule.startOver", "explain.powerRule.crossOver", "explain.powerRule.solvedOver"], steps.Select(s => s.Text.Code));
        Assert.All(steps, s => Assert.Equal((5, 6, 2, 1), ((int)s.Visual["base"], (int)s.Visual["first"], (int)s.Visual["second"], (int)s.Visual["divide"])));
        Assert.False(steps[0].Visual.ContainsKey("crossed"));
        Assert.Equal((2, 4), ((int)steps[1].Visual["crossed"], (int)steps[2].Visual["x"]));
    }

    [Fact]
    public void Every_question_has_help_whose_last_step_alone_is_right() => Topic.AssertHelpNamesTheAnswerLast();

    [Fact]
    public void Numbers_the_working_does_not_take_are_refused() => Assert.Throws<UnsupportedStepsException>(() => Topic.Steps(Question(3, 2, 2)));

    // Lessons (FR-004).

    [Theory]
    [InlineData(2, 3, 4, true)]
    [InlineData(2, 4, 3, true)]
    [InlineData(6, 3, 4, true)] // the base does not matter
    [InlineData(6, 7, -3, true)] // the same relation read backwards
    [InlineData(6, 7, -4, true)]
    [InlineData(2, 3, 5, false)]
    [InlineData(2, 9, -2, false)]
    [InlineData(2, 2, 2, false)] // a visual that cannot be shown
    public void A_visual_with_the_same_exponents_shows_the_answer(int a, int b, int c, bool discloses)
    {
        Assert.Equal(discloses, TopicHarness.Shown(Question(2, 3, 4), QuestionForms.PowerRule, a, b, c));
        Assert.Equal(discloses, TopicHarness.Shown(Question(8, 7, -3), QuestionForms.PowerRule, a, b, c));
    }

    [Theory]
    [InlineData("2^3 \\cdot 2^4 = 2^7", true)]
    [InlineData("2^{3} \\times 2^{4} = 2^{7}", true)]
    [InlineData("(2^4)(2^3) = 2^7", true)]
    [InlineData("\\left(5^3\\right) \\cdot \\left(5^4\\right) = 5^7", true)]
    [InlineData("a^3 \\cdot a^4 = a^7", true)]
    [InlineData("2³ · 2⁴ = 2⁷", true)]
    [InlineData("a^3 a^4 = a^7", true)] // no sign (PR 168 review)
    [InlineData("a^3a^4 = a^7", true)]
    [InlineData("2^3 2^4 = 2^7", true)]
    [InlineData("2^{3}2^{4} = 2^{7}", true)]
    [InlineData("a^3 \\, a^4 = a^7", true)]
    [InlineData("2³2⁴ = 2⁷", true)]
    [InlineData("2^3(2^4) = 2^7", true)]
    [InlineData("(2^3)2^4 = 2^7", true)]
    [InlineData("a^3 b^4 = a^7", false)]
    [InlineData("a^3 a^5 = a^8", false)]
    [InlineData("2^7 = 2^3 \\cdot 2^4", true)]
    [InlineData("2^3 \\cdot 2^4 = 2^{3 + 4} = 2^7", true)]
    [InlineData("2^{3 + 4} = 2^7", true)]
    [InlineData("3 + 4 = 7", true)]
    [InlineData("7 - 3 = 4", true)]
    [InlineData("6^7 : 6^3 = 6^4", true)]
    [InlineData("6^7 \\div 6^4 = 6^3", true)]
    [InlineData("\\frac{6^7}{6^3} = 6^4", true)]
    [InlineData("6^{7 - 3} = 6^4", true)]
    [InlineData("2^3 \\cdot 2^4", false)]
    [InlineData("2^{3 + 4}", false)]
    [InlineData("2^3 \\cdot 2^4 = 2^{3 + 4}", false)]
    [InlineData("2^3 \\cdot 5^4 = 2^7", false)]
    [InlineData("2^3 \\cdot 2^4 = 4^7", false)]
    [InlineData("2^3 \\cdot 2^5 = 2^8", false)]
    [InlineData("2^3 = 8", false)]
    public void The_same_exponents_worked_show_the_answer(string written, bool discloses)
    {
        Assert.Equal(discloses, TopicHarness.Written(Question(9, 3, 4), written));
        Assert.Equal(discloses, TopicHarness.Written(Question(9, 7, -4), written));
    }

    [Fact]
    public void The_check_asks_nothing_the_lesson_has_answered() => Topic.AssertLesson(
        worked: [Question(2, 3, 4), Question(5, 6, -2)],
        stepped: [Question(2, 3, 4), Question(5, 6, -2)],
        left: [Question(3, 2, 6), Question(7, 4, 5), Question(2, 8, -3)]);

    // The loader (FR-002).

    [Fact]
    public void A_fixed_question_loads_if_the_working_takes_it()
    {
        var question = Topic.Fixed("""{ "a": 5, "b": 6, "c": -2 }""", "4");
        Assert.Equal(("5^6 : 5^2", 4), (question.Prompt, (int)Topic.Steps(question)[^1].Visual["x"]));
        Assert.Contains("a fixed question on the exponent when powers are multiplied or divided needs", Assert.Throws<ContentLoadException>(() => Topic.Fixed("""{ "a": 3, "b": 2, "c": 2 }""", "4")).Message, StringComparison.Ordinal);
    }
}
