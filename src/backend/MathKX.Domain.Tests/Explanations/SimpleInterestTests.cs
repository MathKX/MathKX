using System.Globalization;
using MathKX.Content;
using MathKX.Domain.Explanations;
using MathKX.Domain.Generators;
using MathKX.Domain.Instances;
using MathKX.Domain.Results;
using MathKX.Domain.Validators;

namespace MathKX.Domain.Tests.Explanations;

/// <summary>
/// The interest on an amount (specs/083): the generator, judging an answer, the bar in the working, and when a lesson shows the
/// answer. The amount is <c>a</c> kr, the yearly rate <c>b</c> percent, and the time <c>c</c> months.
/// </summary>
public sealed class SimpleInterestTests
{
    private static readonly TopicHarness Topic = new("numbers.simple-interest", "simple-interest", QuestionForms.SimpleInterest, "interest-bar", SignedGenerator.SimpleInterest());

    private static Instance Question(int a, int b, int c) => Topic.Question(a, b, c);

    // The generator (FR-001, FR-002).

    [Theory]
    [InlineData(0, 80, true)]
    [InlineData(1, 144, true)]
    [InlineData(2, 178, false)]
    public void Each_family_has_its_questions(int family, int size, bool years)
    {
        var questions = Topic.Pool(Topic.Families[family]);
        Assert.Equal((size, size), (questions.Count, questions.Select(q => q.Prompt).Distinct().Count()));
        Assert.All(questions, q => Assert.Equal((true, years), (SimpleInterest.Supports(q.A, q.B, q.C!.Value), SimpleInterest.IsYears(q.C.Value))));
    }

    [Theory]
    [InlineData(2000, 4, 36, true)]
    [InlineData(700, 2, 24, true)]
    [InlineData(6000, 8, 60, true)]
    [InlineData(3000, 6, 8, true)]
    [InlineData(1000, 4, 36, false)]
    [InlineData(600, 2, 24, false)] // 24 kr for 24 months
    [InlineData(2000, 1, 36, false)]
    [InlineData(2000, 9, 36, false)]
    [InlineData(2000, 4, 12, false)]
    [InlineData(2000, 4, 30, false)]
    [InlineData(2000, 4, 0, false)]
    [InlineData(2000, 4, -36, false)]
    [InlineData(2000, 4, 3, false)] // the interest is 1 percent, 20 kr
    [InlineData(900, 4, 3, false)]
    [InlineData(900, 8, 6, false)] // a smaller amount for some months
    [InlineData(1500, 3, 6, false)] // 22.50 kr
    [InlineData(int.MaxValue, 8, 60, false)]
    [InlineData(int.MinValue, 8, 60, false)]
    public void Only_amounts_whose_slips_differ_are_asked(int a, int b, int c, bool supported) => Assert.Equal(supported, SimpleInterest.Supports(a, b, c));

    [Fact]
    public void The_prompt_gives_the_amount_the_rate_and_the_time() => Assert.Equal("interest(2000 kr, 4%, 36 months)", Question(2000, 4, 36).Prompt);

    // Judging (FR-001).

    [Theory]
    [InlineData(2000, 4, 36, "240", "interest.correct")]
    [InlineData(2000, 4, 36, "240 kr", "interest.correct")]
    [InlineData(2000, 4, 36, "240,00 kroner", "interest.correct")]
    [InlineData(2000, 4, 36, "80", "interest.year")]
    [InlineData(2000, 4, 36, "2240", "interest.total")]
    [InlineData(2000, 4, 36, "249,728", "interest.compound")]
    [InlineData(2000, 4, 36, "249,73", "interest.compound")]
    [InlineData(2000, 4, 36, "250", "interest.compound")]
    [InlineData(2000, 4, 36, "12", "interest.rate")]
    [InlineData(2000, 4, 36, "24000", "interest.hundred")]
    [InlineData(2000, 4, 36, "2400", "interest.point")]
    [InlineData(2000, 4, 36, "2,4", "interest.point")]
    [InlineData(2000, 4, 36, "2880", "interest.generic")] // a year's interest times the months: only for less than a year
    [InlineData(2000, 4, 36, "241", "interest.generic")]
    [InlineData(2000, 4, 36, "-240", "interest.generic")]
    [InlineData(2000, 4, 36, "240 %", "invalid.notADecimal")]
    [InlineData(3000, 6, 8, "120", "interest.correct")]
    [InlineData(3000, 6, 8, "180", "interest.year")]
    [InlineData(3000, 6, 8, "3120", "interest.total")]
    [InlineData(3000, 6, 8, "1440", "interest.months")]
    [InlineData(3000, 6, 8, "144", "interest.tenths")]
    [InlineData(3000, 6, 8, "4", "interest.rate")]
    [InlineData(3000, 6, 8, "12000", "interest.hundred")]
    [InlineData(3000, 6, 8, "12", "interest.point")]
    [InlineData(3000, 6, 8, "60", "interest.generic")]
    public void An_answer_is_named(int a, int b, int c, string text, string code)
    {
        var result = Topic.Judge(Question(a, b, c), text);
        Assert.Equal(code, result.Code);
        Assert.Equal(code == "interest.correct", result.Values.ContainsKey("x"));
    }

    private static IEnumerable<(decimal Value, string Code)> Slips(Instance q)
    {
        var (a, b, months) = (q.A, q.B, q.C!.Value);
        var year = a * b / 100m;
        var x = year * months / 12;
        var grown = Enumerable.Range(0, months / 12).Aggregate((decimal)a, (amount, _) => amount * (1 + (b / 100m)));
        (decimal, string)[] own = months >= 12 ? [(Math.Round(grown - a, 2), "compound")] : [(year * months, "months"), (year * months / 10, "tenths")];
        return [.. own, (year, "year"), (a + x, "total"), (Math.Round(b * months / 12m, 2, MidpointRounding.AwayFromZero), "rate"), (x * 100, "hundred"), (x * 10, "point"), (x / 10, "point"), (0.77m, "generic")];
    }

    [Fact]
    public void Every_slip_gets_its_own_code_in_every_question()
    {
        Assert.All(Topic.Everything, q => Assert.All(Slips(q), slip => Assert.Equal((q.Prompt, slip.Value, $"interest.{slip.Code}"), (q.Prompt, slip.Value, Topic.Judge(q, slip.Value.ToString(CultureInfo.InvariantCulture)).Code))));
        Topic.AssertDeclaredCodes(q => Slips(q).Select(slip => $"interest.{slip.Code}"));
        Assert.Equal(FeedbackCodes.SimpleInterestMisconceptions, TopicHarness.Catalog.Validators["simple-interest-answer@1"].Emits);
    }

    // The working (FR-003).

    [Fact]
    public void Whole_years_go_by_way_of_one()
    {
        var steps = Topic.Steps(Question(2000, 4, 36));
        Assert.Equal(["explain.interest.startYears", "explain.interest.year", "explain.interest.years"], steps.Select(s => s.Text.Code));
        Assert.Equal((2000, 4, 3), ((int)steps[0].Visual["amount"], (int)steps[0].Visual["rate"], (int)steps[0].Visual["years"]));
        Assert.False(steps[0].Visual.ContainsKey("year"));
        Assert.Equal((20, 80), ((int)steps[1].Text.Values["o"], (int)steps[1].Visual["year"]));
        Assert.Equal(240, (int)steps[2].Visual["x"]);
    }

    [Theory]
    [InlineData(3, 1, 4, "part")]
    [InlineData(4, 1, 3, "part")]
    [InlineData(6, 1, 2, "part")]
    [InlineData(8, 2, 3, "parts")]
    [InlineData(9, 3, 4, "parts")]
    public void Months_are_equal_parts_of_a_year(int months, int taken, int parts, string code)
    {
        var steps = Topic.Steps(Question(6000, 6, months));
        Assert.Equal(["explain.interest.startMonths", "explain.interest.year", $"explain.interest.{code}"], steps.Select(s => s.Text.Code));
        Assert.Equal((months, taken, parts), ((int)steps[0].Visual["months"], (int)steps[0].Visual["taken"], (int)steps[0].Visual["parts"]));
        Assert.Equal(360 / parts * taken, (int)steps[2].Visual["x"]);
        // The interest of one part is a number of its own only when several are taken.
        Assert.Equal(taken > 1, steps[2].Visual.ContainsKey("each"));
    }

    [Fact]
    public void Every_question_has_help_whose_last_step_alone_is_right() => Topic.AssertHelpNamesTheAnswerLast();

    [Fact]
    public void An_amount_the_working_does_not_take_is_refused() => Assert.Throws<UnsupportedStepsException>(() => Topic.Steps(Question(1000, 4, 36)));

    // Lessons (FR-004).

    [Theory]
    [InlineData(2000, 4, 36, true)]
    [InlineData(4000, 2, 36, true)] // 80 kr a year too
    [InlineData(2000, 4, 48, false)]
    [InlineData(2000, 5, 36, false)]
    public void A_visual_of_the_same_interest_shows_the_answer(int a, int b, int c, bool discloses) =>
        Assert.Equal(discloses, TopicHarness.Shown(Question(2000, 4, 36), QuestionForms.SimpleInterest, a, b, c));

    [Theory]
    [InlineData("quotient", 24, 4, true)]
    [InlineData("times", 4, 6, true)]
    [InlineData("quotient", 24, 3, false)]
    public void A_visual_of_the_last_division_shows_the_answer(string type, int a, int b, bool discloses) =>
        Assert.Equal(discloses, TopicHarness.Shown(Question(1200, 2, 3), type, a, b));

    [Theory]
    [InlineData("\\frac{24}{4}", false)] // no result is written (PR 166 review)
    [InlineData("24 : 4", false)]
    [InlineData("\\frac{24}{4} = 6", true)]
    [InlineData("24 : 4 = 6", true)]
    public void A_division_shows_the_answer_only_with_its_result(string written, bool discloses) => Assert.Equal(discloses, TopicHarness.Written(Question(1200, 2, 3), written));

    // PR 166 review: eight months are two thirds of a year.
    [Theory]
    [InlineData(2, 3, 24, true)]
    [InlineData(1, 3, 24, false)]
    [InlineData(2, 3, 30, false)]
    public void A_visual_of_the_same_share_shows_the_answer_and_the_other_way_round(int a, int b, int whole, bool discloses)
    {
        Assert.Equal(discloses, TopicHarness.Shown(Question(1200, 2, 8), "fraction-of", a, b, whole));
        Assert.Equal(whole == 24, TopicHarness.Shown(Topic.Asked(QuestionForms.FractionOf, a, b, whole), QuestionForms.SimpleInterest, 1200, 2, 8));
    }

    [Fact]
    public void A_single_part_multiplies_nothing()
    {
        Assert.True(TopicHarness.Shown(Topic.Asked(QuestionForms.Quotient, 24, 4), QuestionForms.SimpleInterest, 1200, 2, 3));
        Assert.False(TopicHarness.Shown(Topic.Asked(QuestionForms.Quotient, 6, 6), QuestionForms.SimpleInterest, 1200, 2, 3));
    }

    [Theory]
    [InlineData(42, 6, true)] // 6 % of 700 kr by way of 1 %: 7 · 6
    [InlineData(42, 7, true)]
    [InlineData(84, 2, true)] // two years
    [InlineData(84, 7, false)]
    public void Its_visual_shows_a_whole_division(int dividend, int divisor, bool discloses) =>
        Assert.Equal(discloses, TopicHarness.Shown(Topic.Asked(QuestionForms.Quotient, dividend, divisor), QuestionForms.SimpleInterest, 700, 6, 24));

    [Theory]
    [InlineData("3 \\cdot 80 = 240", true)]
    [InlineData("80 + 80 + 80 = 240", true)]
    [InlineData("240 : 3 = 80", true)]
    [InlineData("2000 \\cdot 0,04 \\cdot 3 = 240", true)]
    [InlineData("2000 \\cdot 4\\% \\cdot 3 = 240", true)]
    [InlineData("2000 : 100 \\cdot 4 \\cdot 3 = 240", true)]
    [InlineData("20 \\cdot 4 \\cdot 3 = 240", true)]
    [InlineData("\\frac{2000 \\cdot 4 \\cdot 3}{100} = 240", true)]
    [InlineData("(2000 : 100 \\cdot 4) \\cdot 3 = 240", true)]
    [InlineData("2000 : 100 \\cdot 4 = 80", false)]
    [InlineData("3 \\cdot 80", false)]
    [InlineData("2 \\cdot 120 = 240", false)]
    [InlineData("4 \\cdot 80 = 320", false)]
    public void The_interest_for_years_written_out_shows_it(string written, bool discloses) => Assert.Equal(discloses, TopicHarness.Written(Question(2000, 4, 36), written));

    [Theory]
    [InlineData("180 : 3 \\cdot 2 = 120", true)]
    [InlineData("180 \\cdot 8 : 12 = 120", true)]
    [InlineData("\\frac{2}{3} \\cdot 180 = 120", true)]
    [InlineData("3000 \\cdot 0,06 \\cdot \\frac{8}{12} = 120", true)]
    [InlineData("\\frac{3000 \\cdot 6 \\cdot 8}{100 \\cdot 12} = 120", true)]
    [InlineData("3000 \\cdot 6 \\cdot 8 : (100 \\cdot 12) = 120", true)]
    [InlineData("180 ÷ (12 ÷ 8) = 120", true)] // PR 166 review
    [InlineData("180 : \\frac{12}{8} = 120", true)]
    [InlineData("\\frac{3000 \\times 6 \\times 8}{100 \\times 12} = 120", true)]
    [InlineData("\\frac{180}{3} \\cdot 2 = 120", true)]
    [InlineData("100000 \\cdot 100000 \\cdot 100000 \\cdot 100000 \\cdot 100000 \\cdot 100000", false)]
    [InlineData("180 : 3 = 60", false)]
    [InlineData("60 \\cdot 2 = 120", false)]
    [InlineData("180 : 0 = 120", false)]
    public void The_interest_for_months_written_out_shows_it(string written, bool discloses) => Assert.Equal(discloses, TopicHarness.Written(Question(3000, 6, 8), written));

    [Fact]
    public void The_check_asks_nothing_the_lesson_has_answered() => Topic.AssertLesson(
        worked: [Question(2000, 4, 36), Question(3000, 6, 8)],
        stepped: [Question(2000, 4, 36), Question(3000, 6, 8)],
        left: [Question(1500, 3, 48), Question(5000, 3, 6), Question(4000, 6, 9)]);

    // The loader (FR-002).

    [Fact]
    public void A_fixed_question_loads_if_the_working_takes_it()
    {
        var question = Topic.Fixed("""{ "a": 3000, "b": 6, "c": 8 }""", "\"120\"");
        Assert.Equal(("interest(3000 kr, 6%, 8 months)", 120), (question.Prompt, (int)Topic.Steps(question)[^1].Visual["x"]));
        Assert.Contains("a fixed question on the interest on an amount needs", Assert.Throws<ContentLoadException>(() => Topic.Fixed("""{ "a": 1000, "b": 4, "c": 36 }""", "\"120\"")).Message, StringComparison.Ordinal);
    }
}
