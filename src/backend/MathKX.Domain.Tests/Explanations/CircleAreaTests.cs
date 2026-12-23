using MathKX.Content;
using MathKX.Domain.Explanations;
using MathKX.Domain.Generators;
using MathKX.Domain.Instances;
using MathKX.Domain.Results;
using MathKX.Domain.Validators;

namespace MathKX.Domain.Tests.Explanations;

/// <summary>
/// The area of a circle (specs/077): the generator, judging an answer, the circle in the working, and when a lesson shows the
/// answer. The question gives <c>a</c> cm, the diameter when <c>b</c> is 1 and the radius when it is 2.
/// </summary>
public sealed class CircleAreaTests
{
    private static readonly TopicHarness Topic = new("geometry.circle-area", "circle-area", QuestionForms.CircleArea, "circle-sectors", SignedGenerator.CircleArea());

    private static Instance Question(int a, int b) => Topic.Question(a, b);

    // The generator (FR-001, FR-002).

    [Theory]
    [InlineData(0, 7, 2)]
    [InlineData(1, 9, 2)]
    [InlineData(2, 12, 1)]
    public void Each_family_has_its_questions(int family, int size, int given)
    {
        var questions = Topic.Pool(Topic.Families[family]);
        Assert.Equal((size, size), (questions.Count, questions.Select(q => q.Prompt).Distinct().Count()));
        Assert.All(questions, q => Assert.Equal((true, given), (CircleArea.Supports(q.A, q.B), q.B)));
    }

    [Theory]
    [InlineData(3, 2, true)]
    [InlineData(19, 2, true)]
    [InlineData(6, 1, true)]
    [InlineData(30, 1, true)]
    [InlineData(2, 2, false)] // the circumference is as many
    [InlineData(10, 2, false)] // 31.4 and 314
    [InlineData(20, 1, false)]
    [InlineData(20, 2, false)]
    [InlineData(4, 1, false)]
    [InlineData(7, 1, false)] // no whole radius
    [InlineData(32, 1, false)]
    [InlineData(5, 0, false)]
    [InlineData(5, 3, false)]
    [InlineData(int.MinValue, 1, false)]
    [InlineData(int.MaxValue, 2, false)]
    public void Only_circles_with_slips_of_their_own_are_asked(int a, int b, bool supported) => Assert.Equal(supported, CircleArea.Supports(a, b));

    [Fact]
    public void The_prompt_says_which_length_is_given() =>
        Assert.Equal(("area(circle, diameter 8)", "area(circle, radius 3)"), (Question(8, 1).Prompt, Question(3, 2).Prompt));

    // Judging (FR-001).

    [Theory]
    [InlineData(3, 2, "28,26", "carea.correct")]
    [InlineData(3, 2, "28.260", "carea.correct")]
    [InlineData(3, 2, "28,26 cm²", "carea.correct")]
    [InlineData(3, 2, "28,26cm^2", "carea.correct")]
    [InlineData(3, 2, "18,84", "carea.circumference")]
    [InlineData(3, 2, "9,42", "carea.once")]
    [InlineData(3, 2, "113,04", "carea.diameter")]
    [InlineData(3, 2, "9", "carea.pi")]
    [InlineData(3, 2, "27", "carea.three")]
    [InlineData(3, 2, "282,6", "carea.point")]
    [InlineData(3, 2, "28", "carea.near")] // rounded
    [InlineData(3, 2, "28,27", "carea.near")] // with more decimals of pi
    [InlineData(3, 2, "27,9", "carea.near")] // with 3.1
    [InlineData(3, 2, "6", "carea.generic")]
    [InlineData(3, 2, "-28,26", "carea.generic")]
    [InlineData(8, 1, "50,24", "carea.correct")]
    [InlineData(8, 1, "25,12", "carea.circumference")]
    [InlineData(8, 1, "12,56", "carea.once")]
    [InlineData(8, 1, "200,96", "carea.diameter")]
    [InlineData(8, 1, "16", "carea.pi")]
    [InlineData(8, 1, "48", "carea.three")]
    [InlineData(8, 1, "5,024", "carea.point")]
    [InlineData(8, 1, "50", "carea.near")]
    public void An_answer_is_named(int a, int b, string text, string code)
    {
        var result = Topic.Judge(Question(a, b), text);
        Assert.Equal(code, result.Code);
        Assert.Equal(code == "carea.correct", result.Values.ContainsKey("x"));
    }

    [Theory]
    [InlineData("3/4")]
    [InlineData("cm²")]
    [InlineData("28,26 cm")] // a length is no area
    public void Only_a_decimal_in_square_centimetres_can_be_read(string text) => Assert.Equal("invalid.notADecimal", Topic.Judge(Question(3, 2), text).Code);

    private static IEnumerable<(decimal Value, string Code)> Slips(Instance q)
    {
        decimal r = CircleArea.Radius(q.A, q.B);
        return
        [
            (6.28m * r, "circumference"), (3.14m * r, "once"), (12.56m * r * r, "diameter"), (r * r, "pi"), (3 * r * r, "three"),
            (314 * r * r, "point"), (31.4m * r * r, "point"), (0.314m * r * r, "point"), (3.1m * r * r, "near"), (3.1416m * r * r, "near"), (0.5m, "generic"),
        ];
    }

    [Fact]
    public void Every_slip_gets_its_own_code_in_every_question()
    {
        Assert.All(Topic.Everything, q => Assert.All(Slips(q), slip =>
            Assert.Equal($"carea.{slip.Code}", Topic.Judge(q, slip.Value.ToString(System.Globalization.CultureInfo.InvariantCulture)).Code)));
        Topic.AssertDeclaredCodes(q => Slips(q).Select(slip => $"carea.{slip.Code}"));
        Assert.Equal(FeedbackCodes.CircleAreaMisconceptions, TopicHarness.Catalog.Validators["circle-area-answer@1"].Emits);
    }

    // The working (FR-003).

    [Fact]
    public void A_diameter_is_halved_and_the_pieces_laid_side_by_side()
    {
        var steps = Topic.Steps(Question(8, 1));
        Assert.Equal(["explain.circleArea.startDiameter", "explain.circleArea.radius", "explain.circleArea.sectors", "explain.circleArea.solved"], steps.Select(s => s.Text.Code));
        Assert.Equal(["diameter"], steps[0].Visual.Keys);
        Assert.Equal((8, 4, "12.56", "50.24"), ((int)steps[3].Visual["diameter"], (int)steps[3].Visual["radius"], (string)steps[3].Visual["half"], (string)steps[3].Visual["x"]));
        Assert.Equal(["explain.circleArea.startRadius", "explain.circleArea.sectors", "explain.circleArea.solved"], Topic.Steps(Question(3, 2)).Select(s => s.Text.Code));
    }

    [Fact]
    public void Every_question_has_help_whose_last_step_alone_is_right() => Topic.AssertHelpNamesTheAnswerLast();

    [Fact]
    public void Lengths_the_working_does_not_take_are_refused()
    {
        Assert.Throws<UnsupportedStepsException>(() => Topic.Steps(Question(7, 1)));
        Assert.Throws<UnsupportedStepsException>(() => Topic.Steps(Question(10, 2)));
    }

    // Lessons (FR-004).

    [Theory]
    [InlineData(QuestionForms.CircleArea, 3, 2, true)]
    [InlineData(QuestionForms.CircleArea, 6, 1, true)] // the same circle
    [InlineData(QuestionForms.CircleArea, 6, 2, false)]
    [InlineData(QuestionForms.CircleArea, 9, 2, true)] // half its circumference, 3.14 · 9 = 28.26 (PR 160 review)
    [InlineData(QuestionForms.CircleArea, 18, 1, true)]
    [InlineData(QuestionForms.CircleCircumference, 9, 1, true)] // 3.14 · 9 = 28.26
    [InlineData(QuestionForms.CircleCircumference, 9, 2, false)]
    [InlineData(QuestionForms.CircleCircumference, 3, 2, false)] // its circumference
    public void A_visual_of_the_same_product_shows_the_answer(string type, int a, int b, bool discloses)
    {
        Assert.Equal(discloses, TopicHarness.Shown(Question(3, 2), type, a, b));
        Assert.Equal(discloses, TopicHarness.Shown(Question(6, 1), type, a, b));
    }

    [Theory]
    [InlineData(QuestionForms.CircleCircumference, 5, 1, 5, 2, true)] // half the circumference, 3.14 · 5 = 15.7
    [InlineData(QuestionForms.CircleCircumference, 9, 1, 3, 2, true)] // 28.26
    [InlineData(QuestionForms.CircleCircumference, 10, 1, 5, 2, false)] // the same circle, whose circumference is not worked out
    [InlineData(QuestionForms.Quotient, 8, 2, 8, 1, true)]
    [InlineData(QuestionForms.Times, 2, 4, 8, 1, true)]
    [InlineData(QuestionForms.Quotient, 8, 2, 4, 2, false)] // the radius was given
    public void Its_visual_shows_what_else_it_works_out(string form, int a, int b, int length, int given, bool discloses) =>
        Assert.Equal(discloses, TopicHarness.Shown(Topic.Asked(form, a, b), QuestionForms.CircleArea, length, given));

    [Theory]
    [InlineData("3,14 \\cdot 3 \\cdot 3 = 28,26", true)]
    [InlineData("3.14 \\cdot 3^2 = 28.26", true)]
    [InlineData("3,14 \\cdot 3² = 28,26", true)]
    [InlineData("3^{2} \\cdot 3,14 = 28,26", true)]
    [InlineData("\\pi \\cdot 3^2 \\approx 28,26", true)]
    [InlineData("π3² ≈ 28,26", true)]
    [InlineData("A = \\pi \\cdot r^2 = 3,14 \\cdot 9 = 28,26", true)]
    [InlineData("9,42 \\cdot 3 = 28,26", true)]
    [InlineData("3,14 \\cdot (3 \\cdot 3) = 28,26", true)]
    [InlineData("28,26 : 3,14 = 9", true)]
    [InlineData("28,26 / 9 = 3,14", true)]
    [InlineData("28,26 : π = 3^2", true)]
    [InlineData("\\frac{28,26}{3} = 9,42", true)]
    [InlineData("3,14 \\cdot (6 : 2)^2 = 28,26", true)] // the diameter halved on the way (PR 160 review)
    [InlineData("3.14 \\cdot (6 ÷ 2)² = 28.26", true)]
    [InlineData("3,14 \\cdot \\left(\\frac{6}{2}\\right)^2 = 28,26", true)]
    [InlineData("3,14 \\cdot (6/2) \\cdot (6/2) = 28,26", true)]
    [InlineData("3,14 \\cdot \\frac{6}{2} \\cdot \\frac{6}{2} = 28,26", true)]
    [InlineData("3,14 \\cdot (8 : 2)^2 = 50,24", false)]
    [InlineData("28,26 : 3", false)]
    [InlineData("3,14 \\cdot 3 = 9,42", false)]
    [InlineData("3 \\cdot 3^2 = 27", false)]
    [InlineData("3,14 \\cdot 6 = 18,84", false)]
    [InlineData("3,14 \\cdot 6 \\cdot 6 = 113,04", false)]
    [InlineData("3,14 \\cdot 3^2", false)]
    [InlineData("3,14 \\cdot 3^2 = \\pi \\cdot 3^2", false)]
    [InlineData("2 \\cdot 14,13 = 28,26", false)] // not from a circle
    [InlineData("28,26 = 28,26", false)]
    public void The_product_and_its_value_written_equal_show_it(string written, bool discloses)
    {
        Assert.Equal(discloses, TopicHarness.Written(Question(3, 2), written));
        Assert.Equal(discloses, TopicHarness.Written(Question(6, 1), written));
    }

    [Fact]
    public void The_check_asks_nothing_the_lesson_has_answered() => Topic.AssertLesson(
        worked: [Question(3, 2), Question(8, 1), Question(5, 2)],
        stepped: [Question(3, 2), Question(8, 1)],
        left: [Question(6, 2), Question(12, 2), Question(14, 1)]);

    // The loader (FR-002).

    [Fact]
    public void A_fixed_question_loads_if_the_working_takes_it()
    {
        Assert.Equal("area(circle, diameter 8)", Topic.Fixed("""{ "a": 8, "b": 1 }""", "\"50.24\"").Prompt);
        Assert.Contains("a fixed question on the area of a circle needs", Assert.Throws<ContentLoadException>(() => Topic.Fixed("""{ "a": 7, "b": 1 }""", "\"38.465\"")).Message, StringComparison.Ordinal);
    }
}
