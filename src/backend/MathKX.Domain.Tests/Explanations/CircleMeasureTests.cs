using System.Globalization;
using MathKX.Content;
using MathKX.Domain.Explanations;
using MathKX.Domain.Generators;
using MathKX.Domain.Instances;
using MathKX.Domain.Results;
using MathKX.Domain.Validators;

namespace MathKX.Domain.Tests.Explanations;

/// <summary>
/// A circle's diameter or radius from its circumference (specs/078): the generator, judging an answer, the circle in the working,
/// and when a lesson shows the answer. The question gives <c>a</c> hundredths of a centimetre around, and asks for the diameter
/// when <c>b</c> is 1 and the radius when it is 2.
/// </summary>
public sealed class CircleMeasureTests
{
    private static readonly TopicHarness Topic = new("geometry.circle-diameter", "circle-diameter", QuestionForms.CircleDiameter, "circle-measure", SignedGenerator.CircleDiameter());

    private static Instance Question(int a, int b) => Topic.Question(a, b);

    // The generator (FR-001, FR-002).

    [Theory]
    [InlineData(0, 10, 1)]
    [InlineData(1, 18, 1)]
    [InlineData(2, 13, 2)]
    public void Each_family_has_its_questions(int family, int size, int asked)
    {
        var questions = Topic.Pool(Topic.Families[family]);
        Assert.Equal((size, size), (questions.Count, questions.Select(q => q.Prompt).Distinct().Count()));
        Assert.All(questions, q => Assert.Equal((true, asked), (CircleMeasure.Supports(q.A, q.B), q.B)));
    }

    [Theory]
    [InlineData(942, 1, true)]
    [InlineData(9420, 1, true)]
    [InlineData(1884, 2, true)]
    [InlineData(628, 1, false)]
    [InlineData(9734, 1, false)]
    [InlineData(1000, 1, false)] // no whole diameter
    [InlineData(2198, 2, false)] // no whole radius
    [InlineData(1256, 2, false)]
    [InlineData(3140, 0, false)]
    [InlineData(3140, 3, false)]
    [InlineData(0, 1, false)]
    [InlineData(-3140, 1, false)]
    [InlineData(int.MinValue, 1, false)]
    [InlineData(int.MaxValue, 2, false)]
    public void Only_whole_diameters_and_radii_are_asked_for(int a, int b, bool supported) => Assert.Equal(supported, CircleMeasure.Supports(a, b));

    [Fact]
    public void The_prompt_says_which_length_is_asked_for() =>
        Assert.Equal(("diameter(circle, circumference 31.4)", "radius(circle, circumference 25.12)"), (Question(3140, 1).Prompt, Question(2512, 2).Prompt));

    // Judging (FR-001).

    [Theory]
    [InlineData(3140, 1, "10", "cdiam.correct")]
    [InlineData(3140, 1, "10,0 cm", "cdiam.correct")]
    [InlineData(3140, 1, "5", "cdiam.other")]
    [InlineData(3140, 1, "98,596", "cdiam.multiplied")]
    [InlineData(3140, 1, "10,47", "cdiam.three")]
    [InlineData(3140, 1, "10,5", "cdiam.three")]
    [InlineData(3140, 1, "10,4", "cdiam.three")] // cut off
    [InlineData(3140, 1, "10,4667", "cdiam.three")]
    [InlineData(3140, 1, "10,42", "cdiam.generic")] // not the quotient at any length (PR 161 review)
    [InlineData(2512, 2, "8,37", "cdiam.three")]
    [InlineData(3140, 1, "28,26", "cdiam.subtracted")]
    [InlineData(3140, 1, "100", "cdiam.point")]
    [InlineData(3140, 1, "9,99", "cdiam.near")]
    [InlineData(3140, 1, "3", "cdiam.generic")]
    [InlineData(3140, 1, "-10", "cdiam.generic")]
    [InlineData(2512, 2, "4", "cdiam.correct")]
    [InlineData(2512, 2, "8", "cdiam.other")]
    [InlineData(2512, 2, "78,8768", "cdiam.multiplied")]
    [InlineData(2512, 2, "39,4384", "cdiam.multiplied")]
    [InlineData(2512, 2, "4,19", "cdiam.three")]
    [InlineData(2512, 2, "21,98", "cdiam.subtracted")]
    [InlineData(2512, 2, "0,4", "cdiam.point")]
    public void An_answer_is_named(int a, int b, string text, string code)
    {
        var result = Topic.Judge(Question(a, b), text);
        Assert.Equal(code, result.Code);
        Assert.Equal(code == "cdiam.correct", result.Values.ContainsKey("x"));
    }

    private static IEnumerable<(decimal Value, string Code)> Slips(Instance q)
    {
        var around = q.A / 100m;
        decimal answer = CircleMeasure.Answer(q.A, q.B);
        return
        [
            (q.B == 2 ? answer * 2 : answer / 2, "other"), (around * 3.14m, "multiplied"), (Math.Round(around / 3 / q.B, 2), "three"), (around - 3.14m, "subtracted"),
            (answer * 10, "point"), (answer / 10, "point"), (Math.Round(around / 3.1416m / q.B, 4), "near"), (0.123m, "generic"),
        ];
    }

    [Fact]
    public void Every_slip_gets_its_own_code_in_every_question()
    {
        Assert.All(Topic.Everything, q => Assert.All(Slips(q), slip => Assert.Equal($"cdiam.{slip.Code}", Topic.Judge(q, slip.Value.ToString(CultureInfo.InvariantCulture)).Code)));
        Topic.AssertDeclaredCodes(q => Slips(q).Select(slip => $"cdiam.{slip.Code}"));
        Assert.Equal(FeedbackCodes.CircleMeasureMisconceptions, TopicHarness.Catalog.Validators["circle-diameter-answer@1"].Emits);
    }

    // The working (FR-003).

    [Fact]
    public void The_circumference_is_divided_and_for_a_radius_the_diameter_halved()
    {
        var steps = Topic.Steps(Question(2512, 2));
        Assert.Equal(["explain.circleMeasure.start", "explain.circleMeasure.times", "explain.circleMeasure.diameter", "explain.circleMeasure.radius"], steps.Select(s => s.Text.Code));
        Assert.Equal(["around"], steps[0].Visual.Keys);
        Assert.Equal(("25.12", "3.14", 8, 4), ((string)steps[3].Visual["around"], (string)steps[3].Visual["times"], (int)steps[3].Visual["diameter"], (int)steps[3].Visual["x"]));
        Assert.Equal(["explain.circleMeasure.start", "explain.circleMeasure.times", "explain.circleMeasure.solved"], Topic.Steps(Question(3140, 1)).Select(s => s.Text.Code));
    }

    [Fact]
    public void Every_question_has_help_whose_last_step_alone_is_right() => Topic.AssertHelpNamesTheAnswerLast();

    [Fact]
    public void A_circumference_the_working_does_not_take_is_refused() => Assert.Throws<UnsupportedStepsException>(() => Topic.Steps(Question(3000, 1)));

    // Lessons (FR-004).

    [Theory]
    [InlineData(QuestionForms.CircleDiameter, 2512, 1, true)]
    [InlineData(QuestionForms.CircleDiameter, 2512, 2, true)]
    [InlineData(QuestionForms.CircleDiameter, 3140, 2, false)]
    [InlineData(QuestionForms.CircleCircumference, 4, 2, true)]
    [InlineData(QuestionForms.CircleCircumference, 4, 1, false)]
    [InlineData(QuestionForms.CircleArea, 8, 1, false)] // half the circumference
    public void A_visual_of_the_same_circle_shows_the_answer(string type, int a, int b, bool discloses)
    {
        Assert.Equal(discloses, TopicHarness.Shown(Question(2512, 1), type, a, b));
        Assert.Equal(discloses, TopicHarness.Shown(Question(2512, 2), type, a, b));
    }

    [Theory]
    [InlineData(QuestionForms.CircleCircumference, 10, 1, 3140, 1, true)]
    [InlineData(QuestionForms.CircleCircumference, 4, 2, 2512, 2, true)]
    [InlineData(QuestionForms.CircleCircumference, 5, 1, 2512, 2, false)]
    [InlineData(QuestionForms.Quotient, 8, 2, 2512, 2, true)] // the diameter halved
    [InlineData(QuestionForms.Quotient, 8, 2, 2512, 1, false)]
    public void Its_visual_shows_what_else_it_works_out(string form, int a, int b, int around, int asked, bool discloses) =>
        Assert.Equal(discloses, TopicHarness.Shown(Topic.Asked(form, a, b), QuestionForms.CircleDiameter, around, asked));

    [Theory]
    [InlineData("25,12 : 3,14 = 8", true)]
    [InlineData("25.12 ÷ 3.14 = 8", true)]
    [InlineData("25,12 / 3,14 = 8", true)]
    [InlineData("\\frac{25,12}{3,14} = 8", true)]
    [InlineData("25,12 : \\pi \\approx 8", true)]
    [InlineData("3,14 \\cdot 8 = 25,12", true)]
    [InlineData("2 \\cdot 3,14 \\cdot 4 = 25,12", true)]
    [InlineData("25,12 : 8 = 3,14", true)]
    [InlineData("25.12 ÷ 3.14 = 8.0", true)]
    [InlineData("25,12 : 6,28 = 4", true)]
    [InlineData("25,12 : (2 \\cdot 3,14) = 4", true)]
    [InlineData("25,12 : 3,14 : 2 = 4", true)]
    [InlineData("(25,12 : 3,14) : 2 = 4,0", true)]
    [InlineData("6,28 \\cdot 4 = 25,12", true)]
    [InlineData("25,12 : 4 = 6,28", true)]
    [InlineData("12,56 : 3,14 = 4", false)] // another circle's
    [InlineData("31,4 : 3,14 = 10", false)]
    [InlineData("25,12 : 3,14", false)]
    [InlineData("25,12 : 2 = 12,56", false)]
    [InlineData("8 : 2 = 4", false)]
    public void The_division_and_its_value_written_equal_show_it(string written, bool discloses)
    {
        Assert.Equal(discloses, TopicHarness.Written(Question(2512, 1), written));
        Assert.Equal(discloses, TopicHarness.Written(Question(2512, 2), written));
    }

    [Fact]
    public void The_check_asks_nothing_the_lesson_has_answered() => Topic.AssertLesson(
        worked: [Question(3140, 1), Question(2512, 2), Question(1570, 1)],
        stepped: [Question(3140, 1), Question(2512, 2)],
        left: [Question(2198, 1), Question(4710, 1), Question(3768, 2)]);

    // The loader (FR-002).

    [Fact]
    public void A_fixed_question_loads_if_the_working_takes_it()
    {
        Assert.Equal("radius(circle, circumference 25.12)", Topic.Fixed("""{ "a": 2512, "b": 2 }""", "\"4\"").Prompt);
        Assert.Contains("needs a circumference a", Assert.Throws<ContentLoadException>(() => Topic.Fixed("""{ "a": 3000, "b": 1 }""", "\"9.55\"")).Message, StringComparison.Ordinal);
    }
}
