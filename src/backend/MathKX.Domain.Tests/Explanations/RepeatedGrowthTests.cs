using System.Globalization;
using MathKX.Content;
using MathKX.Domain.Explanations;
using MathKX.Domain.Generators;
using MathKX.Domain.Instances;
using MathKX.Domain.Results;
using MathKX.Domain.Validators;

namespace MathKX.Domain.Tests.Explanations;

/// <summary>
/// An amount after several years of growth (specs/091): the generator, judging an answer, the bars in the working, and when a
/// lesson shows the answer. The amount is <c>a</c> kr, and it changes by <c>b</c> percent a year for <c>c</c> years.
/// </summary>
public sealed class RepeatedGrowthTests
{
    private static readonly TopicHarness Topic = new("numbers.repeated-growth", "repeated-growth", QuestionForms.RepeatedGrowth, "growth-years", SignedGenerator.RepeatedGrowth());

    private static Instance Question(int a, int b, int c) => Topic.Question(a, b, c);

    // The generator (FR-001, FR-002).

    [Theory]
    [InlineData(0, 76, 2, 2)]
    [InlineData(1, 42, 3, 3)]
    [InlineData(2, 202, 2, 3)]
    public void Each_family_has_its_questions(int family, int size, int from, int to)
    {
        var questions = Topic.Pool(Topic.Families[family]);
        Assert.Equal((size, size), (questions.Count, questions.Select(q => q.Prompt).Distinct().Count()));
        Assert.All(questions, q => Assert.True(RepeatedGrowth.Supports(q.A, q.B, q.C!.Value)));
        Assert.All(questions, q => Assert.Equal(family == 2, q.B < 0));
        Assert.Equal((from, to), (questions.Min(q => q.C!.Value), questions.Max(q => q.C!.Value)));
    }

    [Theory]
    [InlineData(2000, 5, 2, true)]
    [InlineData(20000, 20, 3, true)]
    [InlineData(10000, 3, 2, true)]
    [InlineData(100000, -10, 3, true)]
    [InlineData(400000, -20, 3, true)]
    [InlineData(1000, 10, 2, false)]
    [InlineData(2500, 10, 2, false)]
    [InlineData(21000, 10, 2, false)]
    [InlineData(2000, 5, 3, false)] // 2315.25 kr
    [InlineData(3000, 5, 2, false)] // 3307.50 kr
    [InlineData(10000, 7, 2, false)]
    [InlineData(2000, 0, 2, false)]
    [InlineData(2000, -10, 2, false)] // only a car's value falls
    [InlineData(100000, 10, 2, false)]
    [InlineData(105000, -10, 2, false)]
    [InlineData(2000, 10, 1, false)]
    [InlineData(2000, 10, 4, false)]
    [InlineData(2000, 10, 0, false)]
    [InlineData(int.MaxValue, 10, 2, false)]
    [InlineData(2000, int.MinValue, 2, false)]
    [InlineData(2000, 10, int.MaxValue, false)]
    public void Only_amounts_in_whole_kroner_are_asked(int a, int b, int c, bool supported) => Assert.Equal(supported, RepeatedGrowth.Supports(a, b, c));

    [Fact]
    public void Every_year_is_in_whole_kroner() => Assert.All(Topic.Everything, q =>
        Assert.Equal(Enumerable.Range(0, q.C!.Value + 1).Select(year => Enumerable.Repeat(1 + (q.B / 100m), year).Aggregate((decimal)q.A, (n, f) => n * f)), RepeatedGrowth.Amount(q.A, q.B, q.C.Value).Select(n => (decimal)n)));

    [Fact]
    public void The_prompt_gives_the_amount_the_change_and_the_years() =>
        Assert.Equal(("growth(2000 kr, +5%, 2 years)", "growth(200000 kr, -10%, 3 years)"), (Question(2000, 5, 2).Prompt, Question(200000, -10, 3).Prompt));

    // Judging (FR-001).

    [Theory]
    [InlineData(2000, 5, 2, "2205", "regrow.correct")]
    [InlineData(2000, 5, 2, "2 205 kr", "regrow.correct")]
    [InlineData(2000, 5, 2, "2205,00 kroner", "regrow.correct")]
    [InlineData(2000, 5, 2, "2100", "regrow.years")]
    [InlineData(2000, 5, 2, "2315,25", "regrow.years")]
    [InlineData(2000, 5, 2, "2315", "regrow.years")]
    [InlineData(2000, 5, 2, "2200", "regrow.simple")]
    [InlineData(2000, 5, 2, "205", "regrow.change")]
    [InlineData(2000, 5, 2, "1805", "regrow.direction")]
    [InlineData(2000, 5, 2, "4200", "regrow.times")]
    [InlineData(2000, 5, 2, "4500", "regrow.place")]
    [InlineData(2000, 5, 2, "2000", "regrow.generic")]
    [InlineData(2000, 5, 2, "-2205", "regrow.generic")]
    [InlineData(2000, 5, 2, "2205 %", "invalid.notADecimal")]
    [InlineData(4000, 10, 3, "5324", "regrow.correct")]
    [InlineData(4000, 10, 3, "4400", "regrow.years")]
    [InlineData(4000, 10, 3, "4840", "regrow.years")]
    [InlineData(4000, 10, 3, "5856,4", "regrow.years")]
    [InlineData(4000, 10, 3, "5200", "regrow.simple")]
    [InlineData(4000, 10, 3, "32000", "regrow.generic")] // 10 % is not read as 100 %
    [InlineData(200000, -10, 2, "162 000", "regrow.correct")]
    [InlineData(200000, -10, 2, "180000", "regrow.years")]
    [InlineData(200000, -10, 2, "160000", "regrow.simple")]
    [InlineData(200000, -10, 2, "38000", "regrow.change")]
    [InlineData(200000, -10, 2, "242000", "regrow.direction")]
    [InlineData(200000, -10, 2, "360000", "regrow.times")]
    [InlineData(200000, -5, 2, "50000", "regrow.place")]
    public void An_answer_is_named(int a, int b, int c, string text, string code)
    {
        var result = Topic.Judge(Question(a, b, c), text);
        Assert.Equal(code, result.Code);
        Assert.Equal(code == "regrow.correct", result.Values.ContainsKey("x"));
    }

    [Theory]
    [InlineData(2000, 5, 2, "2205,00", "2205")]
    [InlineData(200000, -10, 2, "162000", "162\u00a0000")]
    public void A_right_answer_is_written_as_the_working_writes_it(int a, int b, int c, string text, string written) =>
        Assert.Equal(written, (string)Topic.Judge(Question(a, b, c), text).Values["x"]);

    private static IEnumerable<(decimal Value, string Code)> Slips(Instance q)
    {
        var (a, part, years) = (q.A, q.B / 100m, q.C!.Value);
        decimal Times(decimal factor, int times) => Enumerable.Repeat(factor, times).Aggregate((decimal)a, (n, f) => n * f);
        var x = Times(1 + part, years);
        IEnumerable<(decimal, string)> slips = [
            (Times(1 + part, 1), "years"), (Times(1 + part, years - 1), "years"), (Times(1 + part, years + 1), "years"),
            (a * (1 + (part * years)), "simple"), (Math.Abs(x - a), "change"), (Times(1 - part, years), "direction"), (a * (1 + part) * years, "times"), (0.77m, "generic")];
        return Math.Abs(q.B) < 10 ? slips.Append((Times(1 + (part * 10), years), "place")) : slips;
    }

    [Fact]
    public void Every_slip_gets_its_own_code_in_every_question()
    {
        Assert.All(Topic.Everything, q => Assert.All(Slips(q).SelectMany(slip => new[] { slip, (Value: Math.Round(slip.Value, slip.Code == "generic" ? 2 : 0, MidpointRounding.AwayFromZero), slip.Code) }), slip =>
            Assert.Equal((q.Prompt, slip.Value, $"regrow.{slip.Code}"), (q.Prompt, slip.Value, Topic.Judge(q, Math.Round(slip.Value, 6).ToString(CultureInfo.InvariantCulture)).Code))));
        Topic.AssertDeclaredCodes(q => Slips(q).Select(slip => $"regrow.{slip.Code}"));
        Assert.Equal(FeedbackCodes.RepeatedGrowthMisconceptions, TopicHarness.Catalog.Validators["repeated-growth-answer@1"].Emits);
    }

    // The working (FR-003).

    private static int[] Amounts(IReadOnlyDictionary<string, object> visual) => (int[])visual["amounts"];

    [Fact]
    public void Two_years_are_worked_out_one_by_one()
    {
        var steps = Topic.Steps(Question(20000, 5, 2));
        Assert.Equal(["explain.regrow.startUp", "explain.regrow.first", "explain.regrow.solved"], steps.Select(s => s.Text.Code));
        Assert.Equal([[20000], [20000, 21000], [20000, 21000, 22050]], steps.Select(s => Amounts(s.Visual)));
        Assert.All(steps, s => Assert.Equal("1.05", (string)s.Visual["factor"]));
        Assert.Equal((5, "1.05"), ((int)steps[0].Text.Values["p"], (string)steps[0].Text.Values["f"]));
        Assert.Equal(("20\u00a0000", "21\u00a0000"), ((string)steps[1].Text.Values["a"], (string)steps[1].Text.Values["v"]));
        Assert.Equal(("21\u00a0000", 2, "22\u00a0050"), ((string)steps[2].Text.Values["a"], (int)steps[2].Text.Values["n"], (string)steps[2].Text.Values["x"]));
        Assert.Equal(22050, (int)steps[2].Visual["x"]);
    }

    [Fact]
    public void Of_three_years_the_first_two_come_together()
    {
        var steps = Topic.Steps(Question(200000, -10, 3));
        Assert.Equal(["explain.regrow.startDown", "explain.regrow.both", "explain.regrow.solved"], steps.Select(s => s.Text.Code));
        Assert.Equal([[200000], [200000, 180000, 162000], [200000, 180000, 162000, 145800]], steps.Select(s => Amounts(s.Visual)));
        Assert.Equal((10, "0.9"), ((int)steps[0].Text.Values["p"], (string)steps[0].Text.Values["f"]));
        Assert.Equal("162\u00a0000", (string)steps[2].Text.Values["a"]);
    }

    [Theory]
    [InlineData(5324, "5324")]
    [InlineData(10000, "10\u00a0000")]
    [InlineData(291600, "291\u00a0600")]
    public void An_amount_has_a_space_from_ten_thousand(int n, string written) => Assert.Equal(written, RepeatedGrowth.Written(n));

    [Fact]
    public void Every_question_has_help_whose_last_step_alone_is_right() => Topic.AssertHelpNamesTheAnswerLast();

    [Fact]
    public void An_amount_the_working_does_not_take_is_refused() => Assert.Throws<UnsupportedStepsException>(() => Topic.Steps(Question(3000, 5, 2)));

    // Lessons (FR-004).

    [Theory]
    [InlineData(4000, 10, 2, true)]
    [InlineData(4000, 10, 3, true)] // its second year is the same
    [InlineData(4000, 20, 2, false)]
    [InlineData(5000, 10, 2, false)]
    [InlineData(4000, 7, 2, false)] // a visual that cannot be shown
    public void A_visual_that_works_out_the_last_year_shows_the_answer(int a, int b, int c, bool discloses) =>
        Assert.Equal(discloses, TopicHarness.Shown(Question(4000, 10, 2), QuestionForms.RepeatedGrowth, a, b, c));

    [Fact]
    public void Fewer_years_do_not_show_the_last_one() => Assert.False(TopicHarness.Shown(Question(4000, 10, 3), QuestionForms.RepeatedGrowth, 4000, 10, 2));

    [Theory]
    [InlineData("2000 \\cdot 1,05 \\cdot 1,05 = 2205", true)]
    [InlineData("2000 \\cdot 1,05^2 = 2205", true)]
    [InlineData("2 000 \\times 1.05^{2} = 2 205", true)]
    [InlineData("2205 = 1,05² · 2000", true)]
    [InlineData("2000 \\cdot (1,05)^2 = 2205", true)]
    [InlineData("2000 \\cdot 1{,}05^2 = 2205", true)]
    [InlineData("2000 \\cdot (1 + 0,05)^2 = 2205", true)]
    [InlineData("2000 \\cdot (1 + \\frac{5}{100})^2 = 2205", true)]
    [InlineData("2000 \\cdot (1 + 5/100)^2 = 2205", true)]
    [InlineData("2000(1 + 5 %)^2 = 2205", true)]
    [InlineData("2000 \\cdot (100 % + 5 %)^2 = 2205", true)]
    [InlineData("2000 \\cdot (\\frac{105}{100})^2 = 2205", true)]
    [InlineData("2000 \\cdot 105 % \\cdot 105 % = 2205", true)]
    [InlineData("2100 \\cdot 1,05 = 2205", true)]
    [InlineData("2100 + 105 = 2205", true)]
    [InlineData("105 + 2100 = 2205", true)]
    [InlineData("2100 + 2100 \\cdot 5 % = 2205", true)]
    [InlineData("2100 + 2100 \\cdot 0,05 = 2205", true)]
    [InlineData("2100 + 5 % \\cdot 2100 = 2205", true)]
    [InlineData("2100 + \\frac{5}{100} \\cdot 2100 = 2205", true)]
    [InlineData("2100 + 2100 \\cdot 5 : 100 = 2205", true)]
    [InlineData("2205 = 2100 + \\frac{2100 \\cdot 5}{100}", true)]
    [InlineData("2000 \\cdot (1 + 5 : 100)^2 = 2205", true)]
    [InlineData("2000 \\cdot (105 : 100)^2 = 2205", true)]
    [InlineData("2000 \\cdot \\left(\\frac{100 + 5}{100}\\right)^2 = 2205", true)]
    [InlineData("2000 \\cdot (1 + 5 : 0)^2 = 2205", false)]
    [InlineData("2000 + 2000 \\cdot 5 % = 2100", false)]
    [InlineData("2100 + 2100 \\cdot 5 %", false)]
    [InlineData("2100 - 2100 \\cdot 5 % = 2205", false)]
    [InlineData("2000 \\cdot 1,05 \\cdot 1,05 = 2100 \\cdot 1,05 = 2205", true)]
    [InlineData("2205 : 1,05 = 2100", true)]
    [InlineData("\\frac{2205}{1,05^2} = 2000", true)]
    [InlineData("2000 \\cdot 1,05 = 2100", false)] // the first year only
    [InlineData("2000 \\cdot 1,05^2", false)]
    [InlineData("2000 \\cdot 1,05^2 = 2100 \\cdot 1,05", false)]
    [InlineData("2000 \\cdot 1,05^3 = 2315,25", false)]
    [InlineData("4000 \\cdot 1,05^2 = 4410", false)]
    [InlineData("2000 \\cdot 1,1025 = 2205", false)]
    [InlineData("2000 + 205 = 2205", false)]
    [InlineData("2205", false)]
    [InlineData("999999999 \\cdot 999999999^5 \\cdot 999999999^5 = 2205", false)]
    public void An_equality_with_the_last_amount_shows_the_answer(string written, bool discloses) => Assert.Equal(discloses, TopicHarness.Written(Question(2000, 5, 2), written));

    [Theory]
    [InlineData("200 000 \\cdot 0,9^3 = 145 800", true)]
    [InlineData("180 000 \\cdot 0,9^2 = 145 800", true)]
    [InlineData("200 000 \\cdot (1 − 0,1)^3 = 145 800", true)]
    [InlineData("200 000 \\cdot (100 % − 10 %)^3 = 145 800", true)]
    [InlineData("162 000 − 16 200 = 145 800", true)]
    [InlineData("162 000 − 162 000 \\cdot 10 % = 145 800", true)]
    [InlineData("162 000 − 162 000 \\cdot 0,1 = 145 800", true)]
    [InlineData("200 000 \\cdot (1 − 10 : 100)^3 = 145 800", true)]
    [InlineData("200 000 \\cdot 0,9^2 = 162 000", false)]
    [InlineData("180 000 \\cdot 0,9 = 162 000", false)]
    [InlineData("16 200 − 162 000 = 145 800", false)]
    public void So_does_one_for_a_fall(string written, bool discloses) => Assert.Equal(discloses, TopicHarness.Written(Question(200000, -10, 3), written));

    [Theory]
    [InlineData(5, 1, 2000, 5, true)]
    [InlineData(5, 2, 2000, 5, false)]
    [InlineData(10, 2, 200000, -10, true)]
    [InlineData(10, 1, 200000, -10, false)]
    [InlineData(10, 1, 2000, 5, false)]
    public void Its_visual_shows_the_growth_factor_too(int percent, int way, int a, int b, bool discloses)
    {
        var factor = new TopicHarness("numbers.growth-factors", "growth-factors", QuestionForms.GrowthFactor, "growth-bar", SignedGenerator.GrowthFactor());
        Assert.Equal(discloses, TopicHarness.Shown(factor.Question(percent, way), QuestionForms.RepeatedGrowth, a, b, 2));
    }

    [Fact]
    public void The_check_asks_nothing_the_lesson_has_answered() => Topic.AssertLesson(
        worked: [Question(2000, 5, 2), Question(4000, 10, 3), Question(200000, -10, 2)],
        stepped: [Question(2000, 5, 2), Question(4000, 10, 3), Question(200000, -10, 2)],
        left: [Question(6000, 10, 2), Question(5000, 20, 3), Question(300000, -20, 2)]);

    // The loader (FR-002).

    [Fact]
    public void A_fixed_question_loads_if_the_working_takes_it()
    {
        var question = Topic.Fixed("""{ "a": 2000, "b": 5, "c": 2 }""", "\"2205\"");
        Assert.Equal(("growth(2000 kr, +5%, 2 years)", 2205), (question.Prompt, (int)Topic.Steps(question)[^1].Visual["x"]));
        Assert.Contains("a fixed question on an amount after several years of growth needs", Assert.Throws<ContentLoadException>(() => Topic.Fixed("""{ "a": 3000, "b": 5, "c": 2 }""", "\"3307.5\"")).Message, StringComparison.Ordinal);
    }
}
