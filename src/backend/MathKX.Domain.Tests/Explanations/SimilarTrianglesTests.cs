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
/// Sides of similar triangles (specs/099): the generator, judging the answer, the working, and when a lesson shows the answer. The first
/// triangle has the sides <c>a</c> and <c>b</c>, and <c>c</c> matches <c>a</c>.
/// </summary>
public sealed class SimilarTrianglesTests
{
    private static readonly TopicHarness Topic = new("geometry.similar-triangles", "similar-triangles", QuestionForms.SimilarTriangles, "similar-pair", SignedGenerator.SimilarTriangles());

    private static Instance Question(int a, int b, int c) => Topic.Question(a, b, c);

    private static int Side(Instance q) => q.B * q.C!.Value / q.A;

    // The generator (FR-001, FR-002).

    [Theory]
    [InlineData(0, 418)]
    [InlineData(1, 380)]
    [InlineData(2, 84)]
    public void Each_family_has_its_questions(int family, int size)
    {
        var questions = Topic.Pool(Topic.Families[family]);
        Assert.Equal((size, size), (questions.Count, questions.Select(q => q.Prompt).Distinct().Count()));
        Assert.All(questions, q => Assert.True(SimilarTriangles.Supports(q.A, q.B, q.C!.Value)));
        Assert.All(questions, q => Assert.Equal(family, q.C < q.A ? 1 : q.C % q.A == 0 ? 0 : 2));
        Assert.All(questions, q => Assert.DoesNotContain(Side(q), new[] { q.A, q.B, q.C!.Value }));
    }

    [Theory]
    [InlineData(4, 6, 12, true)]
    [InlineData(20, 12, 5, true)]
    [InlineData(8, 10, 12, true)]
    [InlineData(4, 4, 12, false)] // two sides alike
    [InlineData(4, 6, 4, false)] // the same size
    [InlineData(2, 4, 4, false)] // two sides of 4 cm that do not match
    [InlineData(4, 6, 10, false)] // 2.5 times
    [InlineData(4, 5, 6, false)] // 7.5 cm
    [InlineData(12, 8, 8, false)] // one and a half times smaller
    [InlineData(6, 2, 18, false)] // the answer is a given side
    [InlineData(25, 10, 5, true)] // the smallest side there is
    [InlineData(20, 16, 5, false)] // the answer is the number of times
    [InlineData(12, 20, 60, false)] // over 60 cm
    [InlineData(1, 2, 3, false)]
    [InlineData(0, 6, 12, false)]
    [InlineData(4, 6, int.MinValue, false)]
    [InlineData(int.MaxValue, int.MaxValue, int.MaxValue, false)]
    public void The_sides_are_whole_and_the_answer_is_new(int a, int b, int c, bool supported) => Assert.Equal(supported, SimilarTriangles.Supports(a, b, c));

    // Judging (FR-001).

    [Theory]
    [InlineData(4, 6, 12, "18", "similar.correct")]
    [InlineData(4, 6, 12, "18 cm", "similar.correct")]
    [InlineData(4, 6, 12, "14", "similar.added")]
    [InlineData(4, 6, 12, "3", "similar.factor")]
    [InlineData(4, 6, 12, "2", "similar.direction")]
    [InlineData(4, 6, 12, "4", "similar.given")]
    [InlineData(4, 6, 12, "6", "similar.given")]
    [InlineData(4, 6, 12, "12", "similar.given")]
    [InlineData(4, 6, 12, "72", "similar.product")]
    [InlineData(4, 6, 12, "20", "similar.generic")]
    [InlineData(20, 12, 5, "3", "similar.correct")]
    [InlineData(20, 12, 5, "48", "similar.direction")]
    [InlineData(20, 12, 5, "-3", "similar.added")]
    [InlineData(20, 12, 5, "4", "similar.factor")]
    [InlineData(4, 6, 12, "?", "invalid.notAnInteger")]
    public void An_answer_is_named(int a, int b, int c, string text, string code)
    {
        var result = Topic.Judge(Question(a, b, c), text);
        Assert.Equal(code, result.Code);
        Assert.Equal(code == "similar.correct", result.Values.ContainsKey("x"));
    }

    private static IEnumerable<(int Value, string Code)> Slips(Instance q)
    {
        var (a, b, c) = (q.A, q.B, q.C!.Value);
        var (added, times) = (b + c - a, Math.Max(a, c) / Math.Min(a, c));
        yield return (added, "added");
        if (Math.Max(a, c) % Math.Min(a, c) == 0 && times != added)
        {
            yield return (times, "factor");
        }

        if (b * a % c == 0 && b * a / c != added && b * a / c != times)
        {
            yield return (b * a / c, "direction");
        }

        if (b * c * c != b * a) // the side c may also be the number of times
        {
            yield return (b * c, "product");
        }

        yield return (99999, "generic");
    }

    [Fact]
    public void Every_slip_gets_its_own_code_and_none_is_the_answer()
    {
        Assert.All(Topic.Everything, q => Assert.All(Slips(q), slip => Assert.Equal((q.Prompt, slip.Value, $"similar.{slip.Code}"), (q.Prompt, slip.Value, Topic.Judge(q, slip.Value.ToString(CultureInfo.InvariantCulture)).Code))));
        Topic.AssertDeclaredCodes(q => [.. Slips(q).Select(slip => $"similar.{slip.Code}"), "similar.given"]);
        Assert.Equal(FeedbackCodes.SimilarTrianglesMisconceptions, TopicHarness.Catalog.Validators["similar-triangles-answer@1"].Emits);
    }

    // The working (FR-003).

    [Theory]
    [InlineData(4, 6, 12, "Up", "3", 18)]
    [InlineData(20, 12, 5, "Down", "4", 3)]
    [InlineData(8, 10, 12, "Up", "1.5", 15)]
    public void The_pair_gives_the_number_of_times_and_that_the_side(int a, int b, int c, string way, string times, int x)
    {
        var steps = Topic.Steps(Question(a, b, c));
        Assert.Equal(["explain.similar.pair", $"explain.similar.times{way}", $"explain.similar.solved{way}"], steps.Select(s => s.Text.Code));
        Assert.Equal((a, b, c), ((int)steps[0].Visual["a"], (int)steps[0].Visual["b"], (int)steps[0].Visual["c"]));
        Assert.Equal((false, times, times), (steps[0].Visual.ContainsKey("times"), (string)steps[1].Visual["times"], (string)steps[1].Text.Values["k"]));
        Assert.Equal((x, x), ((int)steps[2].Visual["x"], (int)steps[2].Text.Values["x"]));
    }

    [Fact]
    public void Only_the_last_step_says_the_answer() => Assert.All(Topic.Everything, q =>
    {
        var steps = Topic.Steps(q);
        Assert.Equal([false, false, true], steps.Select(s => s.Reveals));
        Assert.All(steps, s => Assert.Equal((s.Reveals, s.Reveals), (s.Visual.ContainsKey("x"), s.Text.Values.ContainsKey("x"))));
        Assert.Equal(Side(q), (int)steps[^1].Visual["x"]);
        Assert.All(steps, s => Assert.Contains(s.Text.Code, StepModels.TextCodes));
    });

    [Fact]
    public void Numbers_the_working_does_not_take_are_refused() => Assert.Throws<UnsupportedStepsException>(() => Topic.Steps(Question(4, 6, 10)));

    // Lessons (FR-004).

    private static bool Reads(Instance question, string expression) => LessonDisclosure.For(new LessonFacts([new LessonExpression(expression)], []), question).Discloses;

    [Theory]
    [InlineData(4, 6, 12, "6 \\cdot 3 = 18", true)]
    [InlineData(4, 6, 12, "3 \\cdot 6 = 18", true)]
    [InlineData(4, 6, 12, "\\frac{18}{6} = \\frac{12}{4}", true)]
    [InlineData(4, 6, 12, "12 : 4 = 18 : 6", true)]
    [InlineData(4, 6, 12, "\\frac{6}{18} = \\frac{4}{12}", true)]
    [InlineData(4, 6, 12, "\\frac{18}{12} = \\frac{6}{4}", true)]
    [InlineData(4, 6, 12, "\\frac{x}{6} = \\frac{12}{4}", false)]
    [InlineData(4, 6, 12, "12 : 4 = 3", false)]
    [InlineData(4, 6, 12, "6 \\cdot 3", false)]
    [InlineData(4, 6, 12, "6 + 12 = 18", false)]
    [InlineData(20, 12, 5, "12 : 4 = 3", true)]
    [InlineData(20, 12, 5, "20 : 5 = 4", false)]
    [InlineData(8, 10, 12, "10 \\cdot 1,5 = 15", true)]
    [InlineData(8, 10, 12, "10 \\cdot 1.5 = 15", true)]
    [InlineData(8, 10, 12, "10 \\cdot 1{,}5 = 15", true)]
    [InlineData(8, 10, 12, "\\frac{3}{2} \\cdot 10 = 15", true)]
    [InlineData(20, 12, 5, "\\frac{12}{4} = 3", true)]
    [InlineData(8, 10, 12, "12 : 8 = 1,5", false)]
    public void The_last_calculation_or_equal_ratios_show_the_answer(int a, int b, int c, string expression, bool discloses) => Assert.Equal(discloses, Reads(Question(a, b, c), expression));

    [Fact]
    public void Visuals_show_the_calculations_of_other_topics()
    {
        Assert.True(TopicHarness.Shown(Question(4, 6, 12), QuestionForms.SimilarTriangles, 4, 6, 12));
        Assert.True(TopicHarness.Shown(Question(4, 6, 12), QuestionForms.Times, 6, 3));
        Assert.True(TopicHarness.Shown(Question(20, 12, 5), QuestionForms.Quotient, 12, 4));
        Assert.False(TopicHarness.Shown(Question(4, 6, 12), QuestionForms.SimilarTriangles, 4, 8, 12));
        Assert.False(TopicHarness.Shown(Question(8, 10, 12), QuestionForms.Times, 10, 2));
        Assert.True(TopicHarness.Shown(Question(4, 10, 6), QuestionForms.SimilarTriangles, 8, 10, 12));
        Assert.True(TopicHarness.Shown(Question(8, 10, 12), QuestionForms.SimilarTriangles, 10, 8, 15));
        Assert.False(TopicHarness.Shown(Question(8, 10, 12), QuestionForms.SimilarTriangles, 5, 10, 15)); // three times
        Assert.True(TopicHarness.Shown(Question(8, 4, 12), QuestionForms.DecimalProduct, 150, 400));
        Assert.False(TopicHarness.Shown(Question(8, 4, 12), QuestionForms.DecimalProduct, 250, 400));
        Assert.True(TopicHarness.Shown(Topic.Asked(QuestionForms.Times, 6, 3), QuestionForms.SimilarTriangles, 4, 6, 12));
        Assert.True(TopicHarness.Shown(Topic.Asked(QuestionForms.Quotient, 12, 4), QuestionForms.SimilarTriangles, 4, 6, 12));
        Assert.True(TopicHarness.Shown(Topic.Asked(QuestionForms.Quotient, 20, 5), QuestionForms.SimilarTriangles, 20, 12, 5));
        Assert.True(TopicHarness.Shown(Topic.Asked(QuestionForms.Quotient, 12, 4), QuestionForms.SimilarTriangles, 20, 12, 5));
        Assert.False(TopicHarness.Shown(Topic.Asked(QuestionForms.Times, 8, 1), QuestionForms.SimilarTriangles, 8, 10, 12));
        Assert.False(TopicHarness.Shown(Topic.Asked(QuestionForms.Times, 6, 3), QuestionForms.SimilarTriangles, 4, 6, 10)); // one that cannot be shown
    }

    [Fact]
    public void The_check_asks_nothing_the_lesson_has_answered() => Topic.AssertLesson(
        worked: [],
        stepped: [Question(4, 6, 12), Question(20, 12, 5), Question(8, 10, 12)],
        left: [Question(5, 7, 10), Question(18, 15, 6), Question(6, 14, 9)]);

    // The loader (FR-002).

    [Fact]
    public void A_fixed_question_loads_if_the_working_takes_it()
    {
        var question = Topic.Fixed("""{ "a": 4, "b": 6, "c": 12 }""", "18");
        Assert.Equal(("similar(4, 6, 12)", 18), (question.Prompt, (int)Topic.Steps(question)[^1].Visual["x"]));
        Assert.Contains("needs sides a and b of one triangle", Assert.Throws<ContentLoadException>(() => Topic.Fixed("""{ "a": 4, "b": 6, "c": 10 }""", "15")).Message, StringComparison.Ordinal);
    }
}
