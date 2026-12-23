using System.Globalization;
using MathKX.Content;
using MathKX.Domain.Explanations;
using MathKX.Domain.Generators;
using MathKX.Domain.Instances;
using MathKX.Domain.Results;
using MathKX.Domain.Validators;

namespace MathKX.Domain.Tests.Explanations;

/// <summary>
/// A number outside brackets (specs/089): the generator, judging the number, the box and the lists in the working, and when a
/// lesson shows the answer. The second number is negative when it is subtracted.
/// </summary>
public sealed class FactorOutTests
{
    private static readonly TopicHarness Topic = new("algebra.factorizing", "factorizing", QuestionForms.FactorOut, "factor-box", SignedGenerator.FactorOut());

    private static Instance Question(int a, int b) => Topic.Question(a, b);

    // The generator (FR-001, FR-002).

    [Fact]
    public void Each_family_has_its_questions()
    {
        (int Size, Func<Instance, bool> Fits)[] families =
        [
            (76, q => q.B > 0 && FactorOut.Answer(q.A, q.B) is 2 or 3),
            (176, q => q.B > 0 && FactorOut.Answer(q.A, q.B) is >= 4 and <= 9),
            (104, q => q.B < 0 && FactorOut.Answer(q.A, q.B) is >= 4 and <= 9),
        ];
        Assert.All(families.Zip(Topic.Families), pair =>
        {
            var questions = Topic.Pool(pair.Second);
            Assert.Equal((pair.First.Size, pair.First.Size), (questions.Count, questions.Select(q => q.Prompt).Distinct().Count()));
            Assert.All(questions, q => Assert.True(pair.First.Fits(q) && FactorOut.Supports(q.A, q.B)));
        });
    }

    [Theory]
    [InlineData(12, 18, true)]
    [InlineData(18, 12, true)]
    [InlineData(20, -12, true)]
    [InlineData(18, -30, true)]
    [InlineData(18, -12, false)] // 18 − 12 is the answer
    [InlineData(12, -18, false)] // and 12 − 18 is, with a minus sign
    [InlineData(6, 18, false)] // the number before x is the answer
    [InlineData(18, 6, false)]
    [InlineData(18, 18, false)]
    [InlineData(7, 12, false)] // only 1 goes into both
    [InlineData(24, 36, false)] // 12 does
    [InlineData(4, 22, false)] // 11 is left
    [InlineData(22, 4, false)]
    [InlineData(63, 14, false)]
    [InlineData(14, 63, false)]
    [InlineData(14, -63, false)]
    [InlineData(12, 0, false)]
    [InlineData(0, 12, false)]
    [InlineData(-12, 18, false)]
    [InlineData(int.MaxValue, int.MaxValue, false)]
    [InlineData(int.MinValue, int.MinValue, false)]
    public void Only_expressions_whose_answer_no_slip_gives_are_asked(int a, int b, bool supported) => Assert.Equal(supported, FactorOut.Supports(a, b));

    [Fact]
    public void The_prompt_writes_a_subtracted_number() => Assert.Equal(("12x + 18", "20x - 12"), (Question(12, 18).Prompt, Question(20, -12).Prompt));

    // Judging (FR-001).

    [Theory]
    [InlineData(12, 18, "6", "outside.correct")]
    [InlineData(12, 18, "-6", "outside.sign")]
    [InlineData(12, 18, "−6", "outside.sign")]
    [InlineData(12, 18, "1", "outside.smaller")]
    [InlineData(12, 18, "2", "outside.smaller")]
    [InlineData(12, 18, "3", "outside.smaller")]
    [InlineData(12, 18, "4", "outside.oneSide")]
    [InlineData(12, 18, "9", "outside.oneSide")]
    [InlineData(12, 18, "12", "outside.oneSide")]
    [InlineData(12, 18, "18", "outside.oneSide")]
    [InlineData(12, 18, "30", "outside.collected")]
    [InlineData(12, 18, "5", "outside.generic")]
    [InlineData(12, 18, "0", "outside.generic")]
    [InlineData(12, 18, "-3", "outside.generic")]
    [InlineData(12, 18, "6(2x + 3)", "invalid.notAnInteger")]
    [InlineData(20, -12, "4", "outside.correct")]
    [InlineData(20, -12, "-4", "outside.sign")]
    [InlineData(20, -12, "8", "outside.collected")]
    [InlineData(20, -12, "12", "outside.oneSide")]
    [InlineData(12, -20, "-8", "outside.collected")]
    public void An_answer_is_named(int a, int b, string text, string code)
    {
        var result = Topic.Judge(Question(a, b), text);
        Assert.Equal(code, result.Code);
        Assert.Equal(code == "outside.correct", result.Values.ContainsKey("x"));
    }

    [Fact]
    public void Every_answer_is_told_from_the_right_one_and_what_is_said_of_it_is_true()
    {
        Assert.All(Topic.Everything, q => Assert.All(Enumerable.Range(-70, 200), v =>
        {
            var (code, both, one) = (Topic.Judge(q, v.ToString(CultureInfo.InvariantCulture)).Code, v != 0 && q.A % v == 0 && q.B % v == 0, v != 0 && (q.A % v == 0 ^ q.B % v == 0));
            var x = CommonFactors.Gcd(q.A, Math.Abs(q.B));
            Assert.True(code switch
            {
                "outside.correct" => v == x,
                "outside.sign" => v == -x,
                "outside.smaller" => both && v >= 1 && v < x,
                "outside.collected" => v == q.A + q.B && !both,
                "outside.oneSide" => one && v > 1,
                "outside.generic" => v < 1 || !(both || one),
                _ => false,
            }, $"{q.Prompt}: {v} gets {code}");
        }));
        Topic.AssertDeclaredCodes(q => new[] { 1, q.A, q.A + q.B, -FactorOut.Answer(q.A, q.B), 1000 }.Select(v => Topic.Judge(q, v.ToString(CultureInfo.InvariantCulture)).Code));
        Assert.Equal(FeedbackCodes.FactorOutMisconceptions, TopicHarness.Catalog.Validators["factor-out-answer@1"].Emits);
    }

    // The working (FR-003).

    [Theory]
    [InlineData(12, 18, 2, 3, 6)]
    [InlineData(20, -12, 5, -3, 4)]
    public void The_factors_are_listed_before_the_greatest_is_taken_outside(int a, int b, int first, int last, int x)
    {
        var steps = Topic.Steps(Question(a, b));
        Assert.Equal(["explain.factorOut.start", "explain.factorOut.lists", "explain.factorOut.solved"], steps.Select(s => s.Text.Code));
        Assert.All(steps, s => Assert.Equal((a, b), ((int)s.Visual["a"], (int)s.Visual["b"])));
        Assert.Equal([false, true, true], steps.Select(s => s.Visual.ContainsKey("lists")));
        Assert.Equal([false, false, true], steps.Select(s => s.Visual.ContainsKey("common")));
        Assert.Equal([a, Math.Abs(b)], (int[])steps[1].Visual["of"]);
        Assert.Equal([CommonFactors.Factors(a), CommonFactors.Factors(Math.Abs(b))], (int[][])steps[1].Visual["lists"]);
        Assert.Equal((first, last, x, x), ((int)steps[2].Visual["first"], (int)steps[2].Visual["last"], (int)steps[2].Visual["x"], ((int[])steps[2].Visual["common"])[^1]));
    }

    [Fact]
    public void Every_question_has_help_whose_last_step_alone_is_right() => Topic.AssertHelpNamesTheAnswerLast();

    [Fact]
    public void Numbers_the_working_does_not_take_are_refused() => Assert.Throws<UnsupportedStepsException>(() => Topic.Steps(Question(24, 36)));

    // Lessons (FR-004).

    [Theory]
    [InlineData(12, 18, true)]
    [InlineData(18, 12, true)] // the same two lists
    [InlineData(18, -30, false)]
    [InlineData(12, 30, false)]
    [InlineData(12, -18, false)] // a visual that cannot be shown
    public void A_visual_of_the_same_two_numbers_shows_the_answer(int a, int b, bool discloses) =>
        Assert.Equal(discloses, TopicHarness.Shown(Question(12, 18), QuestionForms.FactorOut, a, b));

    [Theory]
    [InlineData("12x + 18 = 6(2x + 3)", true)]
    [InlineData("6(2x + 3) = 12x + 18", true)]
    [InlineData("18 + 12x = 6(3 + 2x)", true)]
    [InlineData("12x + 18 = 2(6x + 9) = 6(2x + 3)", true)]
    [InlineData("12x + 18 = 6 \\cdot (2x + 3)", true)]
    [InlineData("12x + 18 = (2x + 3) \\cdot 6", true)]
    [InlineData("12a + 18 = 6(2a + 3)", true)]
    [InlineData("12x + 18 = 6 \\cdot 2x + 6 \\cdot 3", true)]
    [InlineData("12x + 18 = 2x \\cdot 6 + 3 \\cdot 6", true)]
    // PR 172 review: brackets round a product.
    [InlineData("12x + 18 = (6 \\cdot 2)x + 6 \\cdot 3", true)]
    [InlineData("12x + 18 = (6 \\cdot 2x) + (6 \\cdot 3)", true)]
    [InlineData("12x + 18 = 6 \\cdot (2x) + 6 \\cdot (3)", true)]
    [InlineData("12x + 18 = (6)(2)x + (6)(3)", true)]
    [InlineData("12x + 18 = ((6) \\cdot 2)x + 6 \\cdot 3", true)]
    [InlineData("12x + 18 = 2 \\cdot 6x + 3 \\cdot 6", true)]
    [InlineData("12x + 18 = (3 \\cdot 4)x + 3 \\cdot 6", false)]
    [InlineData("12x + 18 = (6 \\cdot 2)x + 18", false)]
    [InlineData("12x + 18 = (12)x + (18)", false)]
    [InlineData("12x + 18 = 2(6x + 9)", false)]
    [InlineData("12x + 18 = 3 \\cdot 4x + 3 \\cdot 6", false)]
    [InlineData("12x + 18 = 6 \\cdot 2x + 18", false)]
    [InlineData("12x + 18", false)]
    [InlineData("6(2x + 3)", false)]
    [InlineData("12y + 18 = 6(2x + 3)", false)]
    [InlineData("12x + 18 = 6(2x + 18)", false)]
    [InlineData("12x + 30 = 6(2x + 5)", false)]
    [InlineData("12x - 18 = 6(2x - 3)", false)]
    public void The_expression_written_with_the_answer_outside_shows_it(string written, bool discloses) => Assert.Equal(discloses, TopicHarness.Written(Question(12, 18), written));

    [Theory]
    [InlineData("20x - 12 = 4(5x - 3)", true)]
    [InlineData("20x - 12 = 4(5x + (-3))", true)]
    [InlineData("20x + (-12) = 4(5x - 3)", true)]
    [InlineData("20x - 12 = 4 \\cdot 5x - 4 \\cdot 3", true)]
    [InlineData("20x - 12 = 4 \\cdot 5x + 4 \\cdot (-3)", true)]
    [InlineData("20x - 12 = (4 \\cdot 5)x - (4 \\cdot 3)", true)]
    [InlineData("20x - 12 = (4 \\cdot 5)x + (-4 \\cdot 3)", true)]
    [InlineData("20x - 12 = 2(10x - 6)", false)]
    [InlineData("20x + 12 = 4(5x + 3)", false)]
    public void So_does_one_with_a_minus_sign(string written, bool discloses) => Assert.Equal(discloses, TopicHarness.Written(Question(20, -12), written));

    [Fact]
    public void Lessons_on_common_factors_and_on_brackets_count_for_each_other()
    {
        var common = Topic.Asked(QuestionForms.CommonFactor, 12, 18);
        Assert.True(TopicHarness.Shown(Question(12, 18), QuestionForms.CommonFactor, 12, 18));
        Assert.True(TopicHarness.Shown(Question(18, 12), QuestionForms.CommonFactor, 12, 18));
        Assert.True(TopicHarness.Shown(Question(20, -12), QuestionForms.CommonFactor, 12, 20));
        Assert.False(TopicHarness.Shown(Question(12, 18), QuestionForms.CommonFactor, 12, 20));
        Assert.True(TopicHarness.Shown(Question(12, 18), QuestionForms.SimplifyFraction, 12, 18));
        Assert.True(TopicHarness.Shown(common, QuestionForms.FactorOut, 12, 18));
        Assert.True(TopicHarness.Shown(common, QuestionForms.FactorOut, 18, 12));
        Assert.True(TopicHarness.Shown(Topic.Asked(QuestionForms.CommonFactor, 12, 20), QuestionForms.FactorOut, 20, -12));
        Assert.False(TopicHarness.Shown(Topic.Asked(QuestionForms.CommonFactor, 12, 30), QuestionForms.FactorOut, 12, 18));
        // The last step's box shows 6 · 3 = 18, so also what 6(2x + 3) is without brackets, and 18 : 6.
        Assert.True(TopicHarness.Shown(Topic.Asked(QuestionForms.ExpandBrackets, 6, 2, 3), QuestionForms.FactorOut, 12, 18));
        Assert.True(TopicHarness.Shown(Topic.Asked(QuestionForms.Times, 3, 6), QuestionForms.FactorOut, 12, 18));
        Assert.True(TopicHarness.Shown(Topic.Asked(QuestionForms.Quotient, 18, 6), QuestionForms.FactorOut, 12, 18));
        Assert.True(TopicHarness.Shown(Topic.Asked(QuestionForms.SignedProduct, 4, -3), QuestionForms.FactorOut, 20, -12));
        Assert.False(TopicHarness.Shown(Topic.Asked(QuestionForms.Times, 3, 5), QuestionForms.FactorOut, 12, 18));
        // The box of an expansion shows the same equation from the other side.
        Assert.True(TopicHarness.Shown(Question(12, 18), QuestionForms.ExpandBrackets, 6, 2, 3));
        Assert.True(TopicHarness.Shown(Question(20, -12), QuestionForms.ExpandBrackets, 4, 5, -3));
        Assert.False(TopicHarness.Shown(Question(12, 18), QuestionForms.ExpandBrackets, 2, 5, 9));
    }

    [Fact]
    public void The_check_asks_nothing_the_lesson_has_answered() => Topic.AssertLesson(
        worked: [Question(10, 15), Question(12, 18), Question(20, -12)],
        stepped: [Question(10, 15), Question(12, 18), Question(20, -12)],
        left: [Question(14, 21), Question(16, 40), Question(15, -35)]);

    // The loader (FR-002).

    [Fact]
    public void A_fixed_question_loads_if_the_working_takes_it()
    {
        var question = Topic.Fixed("""{ "a": 20, "b": -12 }""", "4");
        Assert.Equal(("20x - 12", 4), (question.Prompt, (int)Topic.Steps(question)[^1].Visual["x"]));
        Assert.Contains("needs a number a before x", Assert.Throws<ContentLoadException>(() => Topic.Fixed("""{ "a": 24, "b": 36 }""", "12")).Message, StringComparison.Ordinal);
    }
}
