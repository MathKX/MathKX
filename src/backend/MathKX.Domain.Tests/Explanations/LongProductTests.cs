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
/// Multiplying two two-digit numbers (specs/100): the generator, judging the answer, the rectangle split in four, and when a lesson
/// shows the answer.
/// </summary>
public sealed class LongProductTests
{
    private static readonly TopicHarness Topic = new("numbers.two-digit-times-two-digit", "two-digit-times-two-digit", QuestionForms.LongProduct, "four-parts", SignedGenerator.LongProduct());

    private static Instance Question(int a, int b) => Topic.Question(a, b);

    // The generator (FR-001, FR-002).

    [Theory]
    [InlineData(0, 324)]
    [InlineData(1, 729)]
    [InlineData(2, 1215)]
    public void Each_family_has_its_questions(int family, int size)
    {
        var questions = Topic.Pool(Topic.Families[family]);
        Assert.Equal((size, size), (questions.Count, questions.Select(q => q.Prompt).Distinct().Count()));
        Assert.All(questions, q => Assert.True(LongProduct.Supports(q.A, q.B)));
    }

    [Theory]
    [InlineData(11, 11, true)]
    [InlineData(99, 99, true)]
    [InlineData(20, 14, false)]
    [InlineData(23, 10, false)]
    [InlineData(23, 9, false)]
    [InlineData(101, 23, false)]
    [InlineData(-23, 14, false)]
    [InlineData(int.MinValue, int.MaxValue, false)]
    public void Both_have_tens_and_ones(int a, int b, bool supported) => Assert.Equal(supported, LongProduct.Supports(a, b));

    // Judging (FR-001).

    [Theory]
    [InlineData(23, 14, "322", "longprod.correct")]
    [InlineData(23, 14, "37", "longprod.added")]
    [InlineData(23, 14, "212", "longprod.corners")]
    [InlineData(23, 14, "115", "longprod.place")]
    [InlineData(23, 14, "230", "longprod.part")]
    [InlineData(23, 19, "230", "longprod.part")] // also 23 times 1 + 9
    [InlineData(23, 19, "253", "longprod.generic")]
    [InlineData(23, 14, "92", "longprod.part")]
    [InlineData(23, 14, "280", "longprod.part")]
    [InlineData(23, 14, "200", "longprod.part")]
    [InlineData(23, 14, "242", "longprod.part")]
    [InlineData(23, 14, "142", "longprod.zeros")]
    [InlineData(23, 14, "222", "longprod.sum")]
    [InlineData(23, 14, "422", "longprod.sum")]
    [InlineData(23, 14, "312", "longprod.sum")]
    [InlineData(23, 14, "332", "longprod.sum")]
    [InlineData(23, 14, "300", "longprod.generic")]
    [InlineData(23, 14, "0", "longprod.generic")]
    [InlineData(23, 14, "?", "invalid.notAnInteger")]
    public void An_answer_is_named(int a, int b, string text, string code)
    {
        var result = Topic.Judge(Question(a, b), text);
        Assert.Equal(code, result.Code);
        Assert.Equal(code == "longprod.correct", result.Values.ContainsKey("x"));
    }

    [Fact]
    public void No_slip_is_the_answer_and_every_code_is_given_in_every_family()
    {
        static int[] Values(Instance q)
        {
            var ((m, n, k, l), x) = (LongProduct.Split(q.A, q.B), q.A * q.B);
            return [q.A + q.B, (m * k) + (n * l), q.A * ((k / 10) + l), q.A * k, x - (m * k) + (m * k / 10), x + 100, 99999];
        }

        string Code(Instance q, int value) => Topic.Judge(q, value.ToString(CultureInfo.InvariantCulture)).Code;
        Assert.All(Topic.Everything, q => Assert.All(Values(q), value => Assert.NotEqual("longprod.correct", Code(q, value))));
        Topic.AssertDeclaredCodes(q => Values(q).Select(value => Code(q, value)));
        Assert.Equal(FeedbackCodes.LongProductMisconceptions, TopicHarness.Catalog.Validators["long-product-answer@1"].Emits);
    }

    // The working (FR-003).

    [Fact]
    public void Each_part_is_multiplied_and_the_four_are_added()
    {
        var steps = Topic.Steps(Question(23, 14));
        Assert.Equal(["explain.longProd.split", "explain.longProd.tens", "explain.longProd.ones", "explain.longProd.solved"], steps.Select(s => s.Text.Code));
        Assert.Equal([20, 3, 10, 4], new[] { "m", "n", "k", "l" }.Select(name => (int)steps[0].Text.Values[name]));
        Assert.Equal([200, 30], (int[])steps[1].Visual["upper"]);
        Assert.Equal([80, 12], (int[])steps[2].Visual["lower"]);
        Assert.Equal((322, 322), ((int)steps[3].Visual["x"], (int)steps[3].Text.Values["x"]));
    }

    [Fact]
    public void The_help_names_the_answer_on_its_last_step_only()
    {
        Topic.AssertHelpNamesTheAnswerLast();
        Assert.All(Topic.Everything, q =>
        {
            var last = Topic.Steps(q)[^1];
            Assert.Equal(q.A * q.B, ((int[])last.Visual["upper"]).Concat((int[])last.Visual["lower"]).Sum());
            Assert.Equal(q.A * q.B, (int)last.Visual["x"]);
        });
    }

    [Fact]
    public void Numbers_the_working_does_not_take_are_refused() => Assert.Throws<UnsupportedStepsException>(() => Topic.Steps(Question(20, 14)));

    // Lessons (FR-004).

    private static bool Reads(Instance question, string expression) => LessonDisclosure.For(new LessonFacts([new LessonExpression(expression)], []), question).Discloses;

    [Theory]
    [InlineData("23 \\cdot 14 = 322", true)]
    [InlineData("14 \\cdot 23 = 322", true)]
    [InlineData("23 \\cdot 10 + 23 \\cdot 4 = 230 + 92 = 322", true)]
    [InlineData("20 \\cdot 14 + 3 \\cdot 14 = 322", true)]
    [InlineData("20 \\cdot 10 + 3 \\cdot 10 + 20 \\cdot 4 + 3 \\cdot 4 = 322", true)]
    [InlineData("23 \\cdot 4 + 23 \\cdot 10 = 322", true)]
    [InlineData("(23 \\cdot 10) + (4 \\cdot 23) = 322", true)]
    [InlineData("23 \\cdot (10 + 4) = 322", true)]
    [InlineData("(20 + 3) \\cdot 14 = 322", true)]
    [InlineData("(20 + 3)(10 + 4) = 322", true)]
    [InlineData("23 \\cdot (10 + 5) = 322", false)]
    [InlineData("20 \\cdot 10 + 3 \\cdot 4 = 322", false)]
    [InlineData("20 \\cdot 10 + 3 \\cdot 10 + 20 \\cdot 4 + 3 \\cdot 4", false)]
    [InlineData("23 \\cdot 14", false)]
    [InlineData("23 \\cdot 10 = 230", false)]
    [InlineData("230 + 92 = 322", false)]
    [InlineData("23 \\cdot 10 + 23 \\cdot 4", false)]
    public void The_product_shows_the_answer_also_when_a_number_is_split(string expression, bool discloses) => Assert.Equal(discloses, Reads(Question(23, 14), expression));

    [Fact]
    public void Parts_written_one_by_one_show_the_answer_with_their_sum()
    {
        static bool Shows(params string[] expressions) => LessonDisclosure.For(new LessonFacts([.. expressions.Select(e => new LessonExpression(e))], []), Question(23, 14)).Discloses;
        Assert.True(Shows("23 \\cdot 10 = 230", "23 \\cdot 4 = 92", "230 + 92 = 322"));
        Assert.True(Shows("20 \\cdot 10 = 200", "3 \\cdot 10 = 30", "20 \\cdot 4 = 80", "3 \\cdot 4 = 12", "200 + 30 + 80 + 12 = 322"));
        string[] four = ["20 \\cdot 10 = 200", "3 \\cdot 10 = 30", "20 \\cdot 4 = 80", "3 \\cdot 4 = 12"];
        Assert.True(Shows([.. four, "200 + 30 = 230", "80 + 12 = 92", "230 + 92 = 322"]));
        Assert.False(Shows([.. four, "200 + 30 = 230", "230 + 92 = 322"]));
        Assert.False(Shows("23 \\cdot 10 = 230", "23 \\cdot 4 = 92"));
        Assert.False(Shows("23 \\cdot 10 = 230", "230 + 92 = 322"));
    }

    [Fact]
    public void Visuals_show_the_products_of_other_topics()
    {
        Assert.True(TopicHarness.Shown(Question(16, 12), QuestionForms.DecimalProduct, 160, 120));
        Assert.True(TopicHarness.Shown(Question(15, 12), QuestionForms.SideArea, 15, 12));
        Assert.True(TopicHarness.Shown(Question(12, 12), QuestionForms.Hypotenuse, 12, 16));
        Assert.True(TopicHarness.Shown(Question(12, 12), QuestionForms.Leg, 12, 20));
        Assert.True(TopicHarness.Shown(Question(12, 24), QuestionForms.TimeUnit, 12, 86_400, 3600));
        Assert.True(TopicHarness.Shown(Question(12, 24), QuestionForms.TimeUnit, 288, 3600, 86_400));
        Assert.True(TopicHarness.Shown(Question(13, 13), QuestionForms.Hypotenuse, 5, 12));
        Assert.True(TopicHarness.Shown(Question(12, 12), QuestionForms.Leg, 5, 13));
        Assert.True(TopicHarness.Shown(Topic.Asked(QuestionForms.Times, 8, 5), QuestionForms.TriangleArea, 8, 5));
        Assert.True(TopicHarness.Shown(Topic.Asked(QuestionForms.Times, 8, 5), QuestionForms.ParallelogramArea, 8, 5));
        Assert.True(TopicHarness.Shown(Topic.Asked(QuestionForms.Times, 7, 7), QuestionForms.SquareNumber, 7, 2));
        Assert.True(TopicHarness.Shown(Topic.Asked(QuestionForms.Times, 3, 10), QuestionForms.FractionOf, 3, 4, 40));
        Assert.True(TopicHarness.Shown(Topic.Asked(QuestionForms.Quotient, 40, 4), QuestionForms.FractionOf, 3, 4, 40));
        Assert.False(TopicHarness.Shown(Topic.Asked(QuestionForms.Times, 2, 10), QuestionForms.FractionOf, 3, 4, 40));
        Assert.True(TopicHarness.Shown(Topic.Asked(QuestionForms.Times, 3, 5), QuestionForms.PercentOf, 75, 20));
        Assert.False(TopicHarness.Shown(Question(12, 16), QuestionForms.Hypotenuse, 12, 16));
        Assert.False(TopicHarness.Shown(Question(12, 13), QuestionForms.Hypotenuse, 12, 13)); // no whole hypotenuse
        Assert.True(TopicHarness.Shown(Question(23, 14), QuestionForms.LongProduct, 23, 14));
        Assert.True(TopicHarness.Shown(Question(23, 14), QuestionForms.LongProduct, 14, 23));
        Assert.False(TopicHarness.Shown(Question(23, 14), QuestionForms.LongProduct, 24, 13));
        Assert.False(TopicHarness.Shown(Question(23, 14), QuestionForms.TwoDigitProduct, 23, 4));
        Assert.True(TopicHarness.Shown(Topic.Asked(QuestionForms.Times, 3, 4), QuestionForms.LongProduct, 23, 14));
        Assert.True(TopicHarness.Shown(Topic.Asked(QuestionForms.Quotient, 12, 4), QuestionForms.LongProduct, 23, 14));
        Assert.False(TopicHarness.Shown(Topic.Asked(QuestionForms.TwoDigitProduct, 23, 4), QuestionForms.LongProduct, 23, 14));
        Assert.False(TopicHarness.Shown(Topic.Asked(QuestionForms.Times, 3, 4), QuestionForms.LongProduct, 23, 10)); // one that cannot be shown
    }

    [Fact]
    public void The_check_asks_nothing_the_lesson_has_answered() => Topic.AssertLesson(
        worked: [],
        stepped: [Question(23, 14), Question(46, 38)],
        left: [Question(32, 13), Question(27, 35), Question(64, 28)]);

    // The loader (FR-002).

    [Fact]
    public void A_fixed_question_loads_if_the_working_takes_it()
    {
        var question = Topic.Fixed("""{ "a": 23, "b": 14 }""", "322");
        Assert.Equal(("23 · 14", 322), (question.Prompt, (int)Topic.Steps(question)[^1].Visual["x"]));
        Assert.Contains("needs two numbers a and b from 11 to 99", Assert.Throws<ContentLoadException>(() => Topic.Fixed("""{ "a": 20, "b": 14 }""", "280")).Message, StringComparison.Ordinal);
    }
}
