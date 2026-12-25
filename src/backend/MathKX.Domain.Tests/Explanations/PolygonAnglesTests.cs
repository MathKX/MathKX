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
/// The angles of a polygon (specs/102): the generator, judging the answer, the working, and when a lesson shows the answer. The polygon
/// has <c>a</c> sides, and <c>b</c> is 0 for all the angles together, 1 for each of equal ones, or what all but the last make.
/// </summary>
public sealed class PolygonAnglesTests
{
    private static readonly TopicHarness Topic = new("geometry.polygon-angles", "polygon-angles", QuestionForms.PolygonAngles, "polygon-fan", SignedGenerator.PolygonAngles());

    private static Instance Question(int a, int b) => Topic.Question(a, b);

    private static int All(Instance q) => (q.A - 2) * 180;

    private static int Right(Instance q) => q.B switch { 0 => All(q), 1 => All(q) / q.A, _ => All(q) - q.B };

    // The generator (FR-001, FR-002).

    [Theory]
    [InlineData(0, 9)]
    [InlineData(1, 6)]
    [InlineData(2, 132)]
    public void Each_family_has_its_questions(int family, int size)
    {
        var questions = Topic.Pool(Topic.Families[family]);
        Assert.Equal((size, size), (questions.Count, questions.Select(q => q.Prompt).Distinct().Count()));
        Assert.All(questions, q => Assert.True(PolygonAngles.Supports(q.A, q.B)));
        Assert.All(questions, q => Assert.Equal(family, Math.Min(q.B, 2)));
        Assert.All(questions, q => Assert.True(q.B != 1 || Right(q) * q.A == All(q))); // a whole number of degrees each
    }

    [Theory]
    [InlineData(4, 0, true)]
    [InlineData(12, 0, true)]
    [InlineData(3, 0, false)]
    [InlineData(13, 0, false)]
    [InlineData(6, 1, true)]
    [InlineData(4, 1, false)] // a square
    [InlineData(7, 1, false)] // 128.6 degrees
    [InlineData(4, 290, true)]
    [InlineData(4, 190, true)] // 170 degrees
    [InlineData(4, 320, true)] // 40 degrees
    [InlineData(4, 325, false)]
    [InlineData(4, 185, false)]
    [InlineData(4, 270, false)] // 90 degrees, the mean of them all
    [InlineData(5, 432, false)]
    [InlineData(9, 1160, false)]
    [InlineData(5, 2, false)]
    [InlineData(5, -5, false)]
    [InlineData(5, int.MinValue, false)]
    [InlineData(int.MaxValue, 0, false)]
    [InlineData(int.MinValue, 1, false)]
    public void Polygons_have_4_to_12_sides_and_whole_angles(int a, int b, bool supported) => Assert.Equal(supported, PolygonAngles.Supports(a, b));

    // Judging (FR-001).

    [Theory]
    [InlineData(5, 0, "540", "polygon.correct")]
    [InlineData(5, 0, "540°", "polygon.correct")]
    [InlineData(5, 0, "540 grader", "polygon.correct")]
    [InlineData(5, 0, "540 degrees", "polygon.correct")]
    [InlineData(5, 0, "3", "polygon.triangles")]
    [InlineData(5, 0, "360", "polygon.turn")] // also one triangle too few
    [InlineData(5, 0, "900", "polygon.all")]
    [InlineData(5, 0, "720", "polygon.count")]
    [InlineData(8, 0, "900", "polygon.count")]
    [InlineData(5, 0, "108", "polygon.generic")]
    [InlineData(4, 0, "360", "polygon.correct")]
    [InlineData(6, 1, "120", "polygon.correct")]
    [InlineData(6, 1, "720", "polygon.sum")]
    [InlineData(6, 1, "60", "polygon.outside")]
    [InlineData(5, 1, "72", "polygon.outside")] // also one triangle too few
    [InlineData(6, 1, "180", "polygon.all")]
    [InlineData(6, 1, "150", "polygon.count")]
    [InlineData(6, 1, "90", "polygon.count")]
    [InlineData(6, 1, "4", "polygon.triangles")]
    [InlineData(4, 290, "70", "polygon.correct")]
    [InlineData(4, 290, "360", "polygon.sum")]
    [InlineData(4, 290, "290", "polygon.known")]
    [InlineData(4, 290, "430", "polygon.all")]
    [InlineData(4, 290, "250", "polygon.count")]
    [InlineData(4, 290, "-110", "polygon.count")]
    [InlineData(4, 290, "90", "polygon.even")]
    [InlineData(5, 450, "450", "polygon.known")] // also five triangles
    [InlineData(4, 290, "71", "polygon.generic")]
    [InlineData(4, 290, "?", "invalid.notAnInteger")]
    public void An_answer_is_named(int a, int b, string text, string code)
    {
        var result = Topic.Judge(Question(a, b), text);
        Assert.Equal(code, result.Code);
        Assert.Equal(code == "polygon.correct", result.Values.ContainsKey("x"));
    }

    private static IEnumerable<(int Value, string Code)> Slips(Instance q)
    {
        var (a, b, all) = (q.A, q.B, All(q));
        yield return (a - 2, "triangles");
        yield return (99999, "generic");
        if (b == 0)
        {
            yield return (180 * a, "all");
            yield return (all + 180, "count");
            if (a != 4)
            {
                yield return (360, "turn");
            }
        }
        else if (b == 1)
        {
            yield return (all, "sum");
            yield return (360 / a, "outside");
            yield return (180, "all");
            if ((all + 180) % a == 0)
            {
                yield return ((all + 180) / a, "count");
            }
        }
        else
        {
            yield return (all, "sum");
            yield return (b, "known");
            yield return (all + 180 - b, "count");
            if (180 * a - b != b)
            {
                yield return (180 * a - b, "all");
            }

            if (all % a == 0)
            {
                yield return (all / a, "even");
            }
        }
    }

    [Fact]
    public void Every_slip_gets_its_own_code_and_none_is_the_answer()
    {
        Assert.All(Topic.Everything, q => Assert.All(Slips(q), slip => Assert.Equal((q.Prompt, slip.Value, $"polygon.{slip.Code}"), (q.Prompt, slip.Value, Topic.Judge(q, slip.Value.ToString(CultureInfo.InvariantCulture)).Code))));
        Topic.AssertDeclaredCodes(q => Slips(q).Select(slip => $"polygon.{slip.Code}"));
        Assert.Equal(FeedbackCodes.PolygonAnglesMisconceptions, TopicHarness.Catalog.Validators["polygon-angles-answer@1"].Emits);
    }

    // The working (FR-003).

    [Theory]
    [InlineData(5, 0, "Sum", 540)]
    [InlineData(6, 1, "Each", 120)]
    [InlineData(4, 290, "Last", 70)]
    public void Triangles_then_the_sum_and_what_is_asked_for(int a, int b, string way, int x)
    {
        var steps = Topic.Steps(Question(a, b));
        var split = a == 4 ? "explain.poly.splitOne" : "explain.poly.split";
        string[] first = b == 0 ? [split] : [split, "explain.poly.sum"];
        Assert.Equal([.. first, $"explain.poly.solved{way}"], steps.Select(s => s.Text.Code));
        Assert.All(steps, s => Assert.Equal((a, a - 2), ((int)s.Visual["sides"], (int)s.Visual["triangles"])));
        Assert.Equal((x, x), ((int)steps[^1].Visual["x"], (int)steps[^1].Text.Values["x"]));
        Assert.Equal(b != 0, steps[^1].Visual.ContainsKey("altogether"));
    }

    [Fact]
    public void Only_the_last_step_says_the_answer() => Assert.All(Topic.Everything, q =>
    {
        var steps = Topic.Steps(q);
        Assert.Equal(q.B == 0 ? [false, true] : [false, false, true], steps.Select(s => s.Reveals));
        Assert.All(steps, s => Assert.Equal((s.Reveals, s.Reveals), (s.Visual.ContainsKey("x"), s.Text.Values.ContainsKey("x"))));
        Assert.All(steps.SkipLast(1), s => Assert.DoesNotContain(Right(q), s.Text.Values.Values.OfType<int>()));
        Assert.Equal(Right(q), (int)steps[^1].Visual["x"]);
        Assert.All(steps, s => Assert.Contains(s.Text.Code, StepModels.TextCodes));
    });

    [Fact]
    public void Numbers_the_working_does_not_take_are_refused() => Assert.Throws<UnsupportedStepsException>(() => Topic.Steps(Question(7, 1)));

    // Lessons (FR-004).

    private static bool Reads(Instance question, string expression) => LessonDisclosure.For(new LessonFacts([new LessonExpression(expression)], []), question).Discloses;

    [Theory]
    [InlineData(5, 0, "3 \\cdot 180 = 540", true)]
    [InlineData(5, 0, "(5 - 2) \\cdot 180 = 540", true)]
    [InlineData(5, 0, "180 + 180 + 180 = 540", true)]
    [InlineData(5, 0, "4 \\cdot 180 = 720", false)]
    [InlineData(6, 1, "720 : 6 = 120", true)]
    [InlineData(6, 1, "\\frac{720}{6} = 120", true)]
    [InlineData(6, 1, "\\frac{4 \\cdot 180}{6} = 120", true)]
    [InlineData(6, 1, "\\frac{(6 - 2) \\cdot 180}{6} = 120", true)]
    [InlineData(6, 1, "4 \\cdot 180 = 720", false)]
    [InlineData(6, 1, "180 : 3 \\cdot 2 = 120", false)]
    [InlineData(4, 290, "360 - 290 = 70", true)]
    [InlineData(4, 290, "360 − 290 = 70", true)]
    [InlineData(4, 290, "290 + 70 = 360", true)]
    [InlineData(4, 290, "2 \\cdot 180 - 290 = 70", true)]
    [InlineData(4, 290, "(4 - 2) \\cdot 180 - 290 = 70", true)]
    [InlineData(4, 290, "360 - 100 - 80 - 110 = 70", true)]
    [InlineData(4, 290, "360 - (100 + 80 + 110) = 70", true)]
    [InlineData(4, 290, "100 + 80 + 110 + 70 = 360", true)]
    [InlineData(4, 290, "360 - 100 - 80 - 110", false)]
    [InlineData(4, 290, "360 - 100 - 190 = 70", false)]
    [InlineData(4, 290, "100 + 80 + 110 = 290", false)]
    [InlineData(4, 290, "2 \\cdot 180 = 360", false)]
    public void The_last_calculation_shows_the_answer(int a, int b, string expression, bool discloses) => Assert.Equal(discloses, Reads(Question(a, b), expression));

    [Fact]
    public void Visuals_show_the_calculations_of_other_topics()
    {
        Assert.True(TopicHarness.Shown(Question(6, 1), QuestionForms.PolygonAngles, 6, 1));
        Assert.True(TopicHarness.Shown(Question(6, 0), QuestionForms.PolygonAngles, 6, 1)); // on the way
        Assert.True(TopicHarness.Shown(Question(4, 0), QuestionForms.PolygonAngles, 4, 290));
        Assert.False(TopicHarness.Shown(Question(6, 1), QuestionForms.PolygonAngles, 6, 0));
        Assert.False(TopicHarness.Shown(Question(4, 295), QuestionForms.PolygonAngles, 4, 290));
        Assert.True(TopicHarness.Shown(Question(4, 290), QuestionForms.MissingAngle, 150, 140, 2)); // 360 - 290 = 70
        Assert.True(TopicHarness.Shown(Topic.Asked(QuestionForms.MissingAngle, 150, 140, 2), QuestionForms.PolygonAngles, 4, 290));
        Assert.False(TopicHarness.Shown(Topic.Asked(QuestionForms.MissingAngle, 150, 130, 2), QuestionForms.PolygonAngles, 4, 290));
        Assert.False(TopicHarness.Shown(Question(7, 0), QuestionForms.PolygonAngles, 7, 1)); // one that cannot be shown
        Assert.True(TopicHarness.Shown(Topic.Asked(QuestionForms.Times, 3, 180), QuestionForms.PolygonAngles, 5, 0));
        Assert.True(TopicHarness.Shown(Topic.Asked(QuestionForms.Quotient, 720, 6), QuestionForms.PolygonAngles, 6, 1));
        Assert.False(TopicHarness.Shown(Topic.Asked(QuestionForms.Quotient, 720, 6), QuestionForms.PolygonAngles, 6, 0));
    }

    [Fact]
    public void The_check_asks_nothing_the_lesson_has_answered() => Topic.AssertLesson(
        worked: [],
        stepped: [Question(5, 0), Question(6, 1), Question(4, 290)],
        left: [Question(10, 0), Question(8, 1), Question(5, 430)]);

    // The loader (FR-002).

    [Fact]
    public void A_fixed_question_loads_if_the_working_takes_it()
    {
        var question = Topic.Fixed("""{ "a": 5, "b": 0 }""", "540");
        Assert.Equal(("polygon(5 sides, sum)", 540), (question.Prompt, (int)Topic.Steps(question)[^1].Visual["x"]));
        Assert.Contains("needs 4 to 12 sides a, with b 0", Assert.Throws<ContentLoadException>(() => Topic.Fixed("""{ "a": 13, "b": 0 }""", "1980")).Message, StringComparison.Ordinal);
    }
}
