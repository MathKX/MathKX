using System.Globalization;
using MathKX.Content;
using MathKX.Domain.Explanations;
using MathKX.Domain.Generators;
using MathKX.Domain.Instances;
using MathKX.Domain.Results;
using MathKX.Domain.Validators;

namespace MathKX.Domain.Tests.Explanations;

/// <summary>
/// The volume of a cylinder (specs/079): the generator, judging an answer, the working, and when a lesson shows the answer. The
/// bottom is <c>a</c> cm across when <c>c</c> is 1, or has a radius of <c>a</c> cm when it is 2, and the height is <c>b</c> cm.
/// </summary>
public sealed class CylinderTests
{
    private static readonly TopicHarness Topic = new("geometry.cylinder-volume", "cylinder-volume", QuestionForms.CylinderVolume, "cylinder-base", SignedGenerator.CylinderVolume());

    private static Instance Question(int a, int b, int c) => Topic.Question(a, b, c);

    // The generator (FR-001, FR-002).

    [Theory]
    [InlineData(0, 20, 2)]
    [InlineData(1, 59, 2)]
    [InlineData(2, 81, 1)]
    public void Each_family_has_its_questions(int family, int size, int given)
    {
        var questions = Topic.Pool(Topic.Families[family]);
        Assert.Equal((size, size), (questions.Count, questions.Select(q => q.Prompt).Distinct().Count()));
        Assert.All(questions, q => Assert.Equal((true, given), (Cylinder.Supports(q.A, q.B, q.C ?? 0), q.C)));
    }

    [Theory]
    [InlineData(4, 5, 2, true)]
    [InlineData(6, 8, 1, true)]
    [InlineData(9, 20, 2, true)]
    [InlineData(18, 2, 1, true)]
    [InlineData(4, 4, 2, false)] // the bottom and 3.14 · r · h are as many
    [InlineData(8, 4, 1, false)]
    [InlineData(6, 3, 2, false)] // the bottom and the curved side are
    [InlineData(5, 10, 2, false)] // the bottom has the volume's digits
    [InlineData(7, 8, 1, false)] // no whole radius
    [InlineData(2, 8, 2, false)]
    [InlineData(10, 8, 2, false)]
    [InlineData(20, 8, 1, false)]
    [InlineData(5, 1, 2, false)]
    [InlineData(5, 21, 2, false)]
    [InlineData(5, 8, 3, false)]
    [InlineData(int.MinValue, 8, 1, false)]
    [InlineData(5, int.MinValue, 2, false)]
    [InlineData(5, int.MaxValue, 2, false)]
    public void Only_cylinders_with_slips_of_their_own_are_asked(int a, int b, int c, bool supported) => Assert.Equal(supported, Cylinder.Supports(a, b, c));

    [Fact]
    public void The_prompt_says_which_length_is_given() =>
        Assert.Equal(("volume(cylinder, radius 4, height 5)", "volume(cylinder, diameter 6, height 8)"), (Question(4, 5, 2).Prompt, Question(6, 8, 1).Prompt));

    // Judging (FR-001).

    [Theory]
    [InlineData("251,2", "cyl.correct")]
    [InlineData("251.20 cm³", "cyl.correct")]
    [InlineData("251,2 cm^3", "cyl.correct")]
    [InlineData("125,6", "cyl.side")]
    [InlineData("62,8", "cyl.once")]
    [InlineData("1004,8", "cyl.diameter")]
    [InlineData("50,24", "cyl.base")]
    [InlineData("80", "cyl.pi")]
    [InlineData("240", "cyl.three")]
    [InlineData("55,24", "cyl.added")]
    [InlineData("25,12", "cyl.point")]
    [InlineData("251", "cyl.near")]
    [InlineData("251,33", "cyl.near")]
    [InlineData("9", "cyl.generic")]
    [InlineData("251,2 cm²", "invalid.notADecimal")] // an area is no volume
    [InlineData("?", "invalid.notADecimal")]
    public void An_answer_is_named(string text, string code)
    {
        foreach (var question in new[] { Question(4, 5, 2), Question(8, 5, 1) })
        {
            var result = Topic.Judge(question, text);
            Assert.Equal(code, result.Code);
            Assert.Equal(code == "cyl.correct", result.Values.ContainsKey("x"));
        }
    }

    private static IEnumerable<(decimal Value, string Code)> Slips(Instance q)
    {
        decimal r = Cylinder.Radius(q.A, q.C ?? 0);
        decimal h = q.B;
        return
        [
            (6.28m * r * h, "side"), (3.14m * r * h, "once"), (12.56m * r * r * h, "diameter"), (3.14m * r * r, "base"), (r * r * h, "pi"), (3 * r * r * h, "three"),
            ((3.14m * r * r) + h, "added"), (31.4m * r * r * h, "point"), (0.314m * r * r * h, "point"), (3.1416m * r * r * h, "near"), (0.5m, "generic"),
        ];
    }

    [Fact]
    public void Every_slip_gets_its_own_code_in_every_question()
    {
        Assert.All(Topic.Everything, q => Assert.All(Slips(q), slip => Assert.Equal($"cyl.{slip.Code}", Topic.Judge(q, slip.Value.ToString(CultureInfo.InvariantCulture)).Code)));
        Topic.AssertDeclaredCodes(q => Slips(q).Select(slip => $"cyl.{slip.Code}"));
        Assert.Equal(FeedbackCodes.CylinderVolumeMisconceptions, TopicHarness.Catalog.Validators["cylinder-volume-answer@1"].Emits);
    }

    // The working (FR-003).

    [Fact]
    public void A_diameter_is_halved_and_the_bottom_multiplied_by_the_height()
    {
        var steps = Topic.Steps(Question(6, 8, 1));
        Assert.Equal(["explain.cylinder.startDiameter", "explain.cylinder.radius", "explain.cylinder.bottom", "explain.cylinder.solved"], steps.Select(s => s.Text.Code));
        Assert.Equal(["diameter", "height"], steps[0].Visual.Keys.Order());
        Assert.Equal((3, 8, "28.26", "226.08"), ((int)steps[3].Visual["radius"], (int)steps[3].Visual["height"], (string)steps[3].Visual["bottom"], (string)steps[3].Visual["x"]));
        Assert.Equal(["explain.cylinder.startRadius", "explain.cylinder.bottom", "explain.cylinder.solved"], Topic.Steps(Question(4, 5, 2)).Select(s => s.Text.Code));
    }

    [Fact]
    public void Every_question_has_help_whose_last_step_alone_is_right() => Topic.AssertHelpNamesTheAnswerLast();

    [Fact]
    public void A_cylinder_the_working_does_not_take_is_refused() => Assert.Throws<UnsupportedStepsException>(() => Topic.Steps(Question(4, 4, 2)));

    // Lessons (FR-004).

    [Theory]
    [InlineData(QuestionForms.CylinderVolume, 3, 4, 2, true)]
    [InlineData(QuestionForms.CylinderVolume, 6, 4, 1, true)] // the same cylinder
    [InlineData(QuestionForms.CylinderVolume, 3, 5, 2, false)]
    [InlineData(QuestionForms.CylinderVolume, 4, 5, 2, false)]
    public void A_visual_of_the_same_cylinder_shows_the_answer(string type, int a, int b, int c, bool discloses) => Assert.Equal(discloses, TopicHarness.Shown(Question(3, 4, 2), type, a, b, c));

    [Theory]
    [InlineData(QuestionForms.CircleArea, 6, 2, true)] // 3.14 · 36 = 113.04
    [InlineData(QuestionForms.CircleArea, 3, 2, false)] // only the bottom
    public void A_circle_with_the_same_product_does_too(string type, int a, int b, bool discloses) => Assert.Equal(discloses, TopicHarness.Shown(Question(3, 4, 2), type, a, b));

    [Theory]
    [InlineData(QuestionForms.CircleArea, 3, 2, 6, 8, 1, true)] // its bottom
    [InlineData(QuestionForms.CircleArea, 6, 1, 3, 8, 2, true)]
    [InlineData(QuestionForms.CircleArea, 6, 2, 3, 4, 2, true)] // 3.14 · 36
    [InlineData(QuestionForms.CircleArea, 8, 2, 3, 8, 2, false)]
    [InlineData(QuestionForms.CircleCircumference, 9, 1, 3, 8, 2, true)] // 3.14 · 9
    [InlineData(QuestionForms.CircleCircumference, 3, 1, 3, 8, 2, false)]
    [InlineData(QuestionForms.Quotient, 6, 2, 6, 8, 1, true)]
    [InlineData(QuestionForms.Quotient, 6, 2, 3, 8, 2, false)]
    public void Its_visual_shows_what_else_it_works_out(string form, int a, int b, int length, int height, int given, bool discloses) =>
        Assert.Equal(discloses, TopicHarness.Shown(Topic.Asked(form, a, b), QuestionForms.CylinderVolume, length, height, given));

    [Theory]
    [InlineData("3,14 \\cdot 3 \\cdot 3 \\cdot 8 = 226,08", true)]
    [InlineData("3.14 \\cdot 3^2 \\cdot 8 = 226.08", true)]
    [InlineData("28,26 \\cdot 8 = 226,08", true)]
    [InlineData("75,36 \\cdot 3 = 226,08", true)]
    [InlineData("8 \\cdot 28,26 = 226,08", true)]
    [InlineData("\\pi \\cdot 3^2 \\cdot 8 \\approx 226,08", true)]
    [InlineData("V = \\pi \\cdot r^2 \\cdot h = 3,14 \\cdot 72 = 226,08", true)]
    [InlineData("226,08 : 8 = 28,26", true)]
    [InlineData("150,72 \\cdot 1,5 = 226,08", true)] // the curved side times half the radius (PR 162 review)
    [InlineData("226,08 : 150,72 = 1,5", true)]
    [InlineData("226,08 : 1,5 = 150,72", true)]
    [InlineData("18,84 \\cdot 12 = 226,08", true)]
    [InlineData("113,04 \\cdot 2 = 226,08", false)] // two halves of it, not of the circle
    [InlineData("226,08 / 28,26 = 8", true)]
    [InlineData("3,14 \\cdot 3 \\cdot 3 = 28,26", false)]
    [InlineData("3,14 \\cdot 3 \\cdot 3 \\cdot 8", false)]
    [InlineData("3 \\cdot 3 \\cdot 3 \\cdot 8 = 216", false)]
    [InlineData("2 \\cdot 113,04 = 226,08", false)] // not from a circle's own numbers
    [InlineData("226,08 = 226,08", false)]
    public void The_product_and_its_value_written_equal_show_it(string written, bool discloses)
    {
        Assert.Equal(discloses, TopicHarness.Written(Question(3, 8, 2), written));
        Assert.Equal(discloses, TopicHarness.Written(Question(6, 8, 1), written));
    }

    [Fact]
    public void The_check_asks_nothing_the_lesson_has_answered() => Topic.AssertLesson(
        worked: [Question(4, 5, 2), Question(6, 8, 1)],
        stepped: [Question(4, 5, 2), Question(6, 8, 1)],
        left: [Question(5, 4, 2), Question(3, 12, 2), Question(18, 7, 1)]);

    // The loader (FR-002).

    [Fact]
    public void A_fixed_question_loads_if_the_working_takes_it()
    {
        Assert.Equal("volume(cylinder, diameter 6, height 8)", Topic.Fixed("""{ "a": 6, "b": 8, "c": 1 }""", "\"226.08\"").Prompt);
        // The third number says that the length is the radius (PR 165 review).
        Assert.Equal("cyl.correct", Topic.Judge(Topic.Fixed("""{ "a": 5, "b": 8, "c": 2 }""", "\"628\""), "628").Code);
        Assert.Contains("a fixed question on the volume of a cylinder needs", Assert.Throws<ContentLoadException>(() => Topic.Fixed("""{ "a": 4, "b": 4, "c": 2 }""", "\"200.96\"")).Message, StringComparison.Ordinal);
    }
}
