using MathKX.Content;
using MathKX.Domain.Content;
using MathKX.Domain.Explanations;
using MathKX.Domain.Generators;
using MathKX.Domain.Instances;
using MathKX.Domain.Lessons;
using MathKX.Domain.Random;
using MathKX.Domain.Results;
using MathKX.Domain.Tests.Content;
using MathKX.Domain.Validators;

namespace MathKX.Domain.Tests.Explanations;

/// <summary>
/// The area of a triangle (specs/036): the generator, how a question is written, judging an answer, the rectangle and
/// its halves in the working, and when a lesson shows the answer. A question gives a base <c>a</c> and a height <c>b</c>.
/// </summary>
public sealed class TriangleAreaTests
{
    private static readonly ContentCatalog Catalog = ContentLoader.Load(RepositoryContent.Root);
    private static readonly InstanceResolver Resolver = new(Catalog, GeneratorRegistry.Default(), ValidatorRegistry.Default());

    private static Instance Question(int g, int h) => new(
        new InstanceIdentity("geometry.test", 1, null),
        "geometry.triangle-area",
        g,
        h,
        new RepresentationRoles(["triangle-half"], ["triangle-half"]),
        null,
        new NamedVersion("triangle-area-answer", 1),
        QuestionForms.TriangleArea);

    private static ValidationResult Judge(Instance question, string text)
    {
        var validator = ValidatorRegistry.Default().Get(question.Validator);
        return validator.Validate(question, validator.Read(text));
    }

    private static IReadOnlyList<StepModel> Steps(Instance question) => StepModels.For(question, "triangle-half", StepKind.Help);

    private static int Int(object value) => Convert.ToInt32(value, System.Globalization.CultureInfo.InvariantCulture);

    // The generator (FR-001, FR-002, FR-006).

    [Theory]
    [InlineData("geometry.triangle-area.triangle-small", 21)]
    [InlineData("geometry.triangle-area.triangle-medium", 65)]
    [InlineData("geometry.triangle-area.triangle-large", 40)]
    public void Each_family_has_its_pool(string id, int size)
    {
        Assert.Equal(size, QuestionPool.For(Catalog.Definitions[$"{id}@1"], GeneratorRegistry.Default()).Questions.Count);
    }

    [Fact]
    public void The_generator_gives_base_then_height_with_an_even_product()
    {
        var small = SignedGenerator.TriangleArea().EnumerateOperands(Catalog.Definitions["geometry.triangle-area.triangle-small@1"]);
        Assert.Equal([new Operands(2, 2), new Operands(2, 3), new Operands(2, 4)], small.Take(3));
        Assert.DoesNotContain(new Operands(3, 3), small);
        Assert.All(small, q => Assert.Equal(0, q.A * q.B % 2));
    }

    [Theory]
    [InlineData(6, 4, 12)]
    [InlineData(5, 6, 15)]
    [InlineData(2, 2, 2)]
    [InlineData(12, 10, 60)]
    [InlineData(11, 2, 11)]
    public void The_area_is_half_the_rectangle_around_it(int g, int h, int x)
    {
        Assert.Equal(x, TriangleArea.Answer(g, h));
        Assert.Equal(2 * x, TriangleArea.Rectangle(g, h));
        Assert.Equal($"triangle({g}, {h})", Question(g, h).Prompt);
    }

    [Theory]
    [InlineData(3, 3)] // an odd product: half a square centimetre
    [InlineData(1, 4)]
    [InlineData(4, 1)]
    [InlineData(13, 2)]
    [InlineData(2, 11)]
    public void It_asks_only_about_whole_areas_it_can_draw(int g, int h)
    {
        Assert.False(TriangleArea.Supports(g, h));
    }

    [Theory]
    [InlineData(2, 1)]
    [InlineData(3, 1)]
    [InlineData(5, 1)]
    [InlineData(6, 2)]
    [InlineData(12, 4)]
    public void The_top_corner_stands_a_third_of_the_way_along_and_inside_the_base(int g, int apex)
    {
        Assert.Equal(apex, TriangleArea.Apex(g));
        Assert.InRange(TriangleArea.Apex(g), 1, g - 1);
    }

    // Judging (FR-001).

    [Theory]
    [InlineData(6, 4, "12", "triangle.correct")]
    [InlineData(6, 4, "24", "triangle.whole")] // the rectangle
    [InlineData(6, 4, "10", "triangle.sum")]
    [InlineData(4, 4, "8", "triangle.correct")] // 4 + 4 is the area too: a right answer comes first
    [InlineData(6, 4, "11", "triangle.generic")]
    [InlineData(6, 4, "12 cm²", "triangle.correct")] // the unit the field asks for
    [InlineData(6, 4, "12cm^2", "triangle.correct")]
    [InlineData(6, 4, "12 cm2", "triangle.correct")]
    [InlineData(6, 4, "12 cm³", "invalid.notAnInteger")] // a volume's unit
    public void A_wrong_answer_gets_one_code(int g, int h, string text, string code)
    {
        var result = Judge(Question(g, h), text);
        Assert.Equal(code, result.Code);
        Assert.Equal(code.EndsWith(".correct", StringComparison.Ordinal), result.Values.ContainsKey("x"));
    }

    [Fact]
    public void The_codes_are_the_registered_ones_and_each_can_be_reached()
    {
        var emitted = Catalog.Validators["triangle-area-answer@1"].Emits.ToList();
        Assert.Equal(FeedbackCodes.TriangleMisconceptions, emitted);
        var given = new HashSet<string>(StringComparer.Ordinal);
        foreach (var id in new[] { "triangle-small", "triangle-medium", "triangle-large" }.Select(n => $"geometry.triangle-area.{n}"))
        {
            var definition = Catalog.Definitions[$"{id}@1"];
            var validator = ValidatorRegistry.Default().Get(definition.Validator);
            foreach (var question in QuestionPool.For(definition, GeneratorRegistry.Default()).Questions.Select(q => Resolver.Resolve(new InstanceIdentity(id, 1, q.Seed))))
            {
                foreach (var v in new[] { question.A * question.B, question.A + question.B, -1 })
                {
                    given.Add(validator.Validate(question, validator.Read(v.ToString(System.Globalization.CultureInfo.InvariantCulture))).Code);
                }
            }
        }

        Assert.Subset(given, emitted.ToHashSet());
    }

    // The working (FR-003).

    [Fact]
    public void The_working_draws_the_rectangle_halves_it_and_names_the_area_last()
    {
        var steps = Steps(Question(6, 4));
        Assert.Equal(["explain.triangle.start", "explain.triangle.rectangle", "explain.triangle.halves", "explain.triangle.solved"], steps.Select(s => s.Text.Code));
        Assert.Equal([false, false, false, true], steps.Select(s => s.Reveals));
        Assert.All(steps, s => Assert.Equal((6, 4, 2), (Int(s.Visual["base"]), Int(s.Visual["height"]), Int(s.Visual["apex"]))));
        Assert.False(steps[0].Visual.ContainsKey("rectangle"));
        Assert.All(steps.Skip(1), s => Assert.Equal(24, Int(s.Visual["rectangle"])));
        Assert.Equal([null, null, "halves", null], steps.Select(s => s.Visual.TryGetValue("mark", out var m) ? (string)m : null));
        Assert.Equal(12, Int(steps[3].Visual["x"]));
        Assert.Equal((24, 12), (Int(steps[3].Text.Values["r"]), Int(steps[3].Text.Values["x"])));
        Assert.All(steps.Take(3), s => Assert.False(s.Visual.ContainsKey("x") || s.Text.Values.ContainsKey("x")));
        Assert.All(steps.Take(3), s => Assert.DoesNotContain(s.Text.Values.Values.Concat(s.Visual.Values), v => Equals(v, 12)));
    }

    [Theory]
    [InlineData(2, 2)] // the area 2 is also the base and the height
    [InlineData(4, 2)] // the area 4 is also the base
    [InlineData(6, 4)] // the area 12 is no number the working gives before the last step
    public void No_step_before_the_last_names_the_area_except_as_a_side(int g, int h)
    {
        var x = TriangleArea.Answer(g, h);
        var steps = Steps(Question(g, h));
        Assert.All(steps.Take(3), s => Assert.DoesNotContain(s.Text.Values.Concat(s.Visual).Where(p => p.Key is not ("g" or "h" or "base" or "height" or "apex")), p => Equals(p.Value, x)));
    }

    [Fact]
    public void Questions_the_working_cannot_show_are_refused()
    {
        Assert.Throws<UnsupportedStepsException>(() => Steps(Question(3, 3)));
        Assert.Throws<UnsupportedStepsException>(() => StepModels.ForValues(13, 2, "triangle-half", StepKind.Help, null, null, QuestionForms.TriangleArea));
        Assert.Throws<UnsupportedStepsException>(() => StepModels.ForValues(6, 4, "cuboid-faces", StepKind.Help, null, null, QuestionForms.TriangleArea));
    }

    // Lessons (FR-005).

    [Theory]
    [InlineData(6, 4, true)] // the visual
    [InlineData(4, 6, true)] // the same calculation either way round
    [InlineData(8, 3, false)] // the same rectangle, another triangle
    public void A_visual_of_the_same_triangle_shows_the_answer(int g, int h, bool discloses)
    {
        var visual = new LessonVisual(QuestionForms.TriangleArea, new Dictionary<string, int> { ["a"] = 6, ["b"] = 4 });
        Assert.Equal(discloses, LessonDisclosure.For(new LessonFacts([], [visual]), Question(g, h)).Discloses);
    }

    [Theory]
    [InlineData("6 \\cdot 4 : 2 = 12", true)]
    [InlineData("4 \\cdot 6 : 2 = 12", true)]
    [InlineData("12 = 6 \\cdot 4 : 2", true)]
    [InlineData("\\frac{6 \\cdot 4}{2} = 12", true)]
    [InlineData("{6 \\cdot 4}/2 = 12", true)] // a grouped numerator over a slash (PR 117 review)
    [InlineData("6 \\cdot 4 ÷ 2 = 12", true)] // the English division sign
    [InlineData("24 : 2 = 12", true)] // the rectangle halved
    [InlineData("6 \\cdot 4 = 24", false)] // the rectangle alone
    [InlineData("6 \\cdot 4 : 2", false)] // no result
    public void A_calculation_with_its_result_shows_the_answer(string written, bool discloses)
    {
        var facts = new LessonFacts([new LessonExpression(written)], []);
        Assert.Equal(discloses, LessonDisclosure.For(facts, Question(6, 4)).Discloses);
    }

    [Fact]
    public void The_check_asks_nothing_the_lesson_has_answered()
    {
        foreach (var lang in new[] { "nb", "en" })
        {
            var facts = Catalog.Translation("triangle-area", lang).Facts;
            Assert.Empty(Catalog.Checks["geometry.triangle-area.check@1"].Questions
                .Select(q => Resolver.Resolve(new InstanceIdentity(q.Definition, q.Version, Seed.Parse(q.Seed!))))
                .Where(question => LessonDisclosure.For(facts, question).Discloses)
                .Select(question => question.Prompt));
            Assert.True(LessonDisclosure.For(facts, Question(6, 4)).Discloses);
            Assert.True(LessonDisclosure.For(facts, Question(5, 6)).Discloses);
        }
    }
}
