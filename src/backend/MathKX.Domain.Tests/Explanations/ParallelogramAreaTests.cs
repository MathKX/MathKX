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
/// The area of a parallelogram (specs/049): the generator, how a question is written, judging an answer, the triangle
/// the working moves to make a rectangle, and when a lesson shows the answer. A question gives a base <c>a</c> and a
/// height <c>b</c>.
/// </summary>
public sealed class ParallelogramAreaTests
{
    private static readonly ContentCatalog Catalog = ContentLoader.Load(RepositoryContent.Root);
    private static readonly InstanceResolver Resolver = new(Catalog, GeneratorRegistry.Default(), ValidatorRegistry.Default());

    private static Instance Question(int g, int h) => new(
        new InstanceIdentity("geometry.test", 1, null),
        "geometry.parallelogram-area",
        g,
        h,
        new RepresentationRoles(["parallelogram-move"], ["parallelogram-move"]),
        null,
        new NamedVersion("parallelogram-area-answer", 1),
        QuestionForms.ParallelogramArea);

    private static ValidationResult Judge(Instance question, string text)
    {
        var validator = ValidatorRegistry.Default().Get(question.Validator);
        return validator.Validate(question, validator.Read(text));
    }

    private static IReadOnlyList<StepModel> Steps(Instance question) => StepModels.For(question, "parallelogram-move", StepKind.Help);

    private static int Int(object value) => Convert.ToInt32(value, System.Globalization.CultureInfo.InvariantCulture);

    // The generator (FR-001, FR-002, FR-006).

    [Theory]
    [InlineData("geometry.parallelogram-area.parallelogram-small", 25)]
    [InlineData("geometry.parallelogram-area.parallelogram-medium", 81)]
    [InlineData("geometry.parallelogram-area.parallelogram-large", 49)]
    public void Each_family_has_its_pool(string id, int size)
    {
        Assert.Equal(size, QuestionPool.For(Catalog.Definitions[$"{id}@1"], GeneratorRegistry.Default()).Questions.Count);
    }

    [Fact]
    public void The_generator_gives_base_then_height()
    {
        var small = SignedGenerator.ParallelogramArea().EnumerateOperands(Catalog.Definitions["geometry.parallelogram-area.parallelogram-small@1"]);
        Assert.Equal([new Operands(2, 2), new Operands(2, 3), new Operands(2, 4)], small.Take(3));
        Assert.Contains(new Operands(3, 3), small); // an odd area, which a triangle's question cannot have
    }

    [Theory]
    [InlineData(6, 4, 24)]
    [InlineData(7, 3, 21)]
    [InlineData(2, 2, 4)]
    [InlineData(12, 10, 120)]
    [InlineData(3, 5, 15)]
    public void The_area_is_base_times_height(int g, int h, int x)
    {
        Assert.Equal(x, ParallelogramArea.Answer(g, h));
        Assert.Equal($"parallelogram({g}, {h})", Question(g, h).Prompt);
    }

    [Theory]
    [InlineData(1, 4)]
    [InlineData(4, 1)]
    [InlineData(13, 2)]
    [InlineData(2, 11)]
    public void It_asks_only_about_figures_it_can_draw(int g, int h)
    {
        Assert.False(ParallelogramArea.Supports(g, h));
    }

    [Theory]
    [InlineData(2, 1)]
    [InlineData(3, 1)]
    [InlineData(5, 1)]
    [InlineData(6, 2)]
    [InlineData(12, 4)]
    public void The_top_side_leans_a_third_of_the_base(int g, int shift)
    {
        Assert.Equal(shift, ParallelogramArea.Shift(g));
        Assert.InRange(ParallelogramArea.Shift(g), 1, g - 1);
    }

    // Judging (FR-001).

    [Theory]
    [InlineData(6, 4, "24", "para.correct")]
    [InlineData(6, 4, "12", "para.half")] // as for a triangle
    [InlineData(6, 4, "10", "para.sum")]
    [InlineData(2, 2, "4", "para.correct")] // 2 + 2 is the area too: a right answer comes first
    [InlineData(3, 5, "8", "para.sum")] // an odd area has no half
    [InlineData(6, 4, "23", "para.generic")]
    [InlineData(6, 4, "24 cm²", "para.correct")] // the unit the field asks for
    [InlineData(6, 4, "24cm^2", "para.correct")]
    [InlineData(6, 4, "24 cm2", "para.correct")]
    [InlineData(6, 4, "24 cm³", "invalid.notAnInteger")] // a volume's unit
    public void A_wrong_answer_gets_one_code(int g, int h, string text, string code)
    {
        var result = Judge(Question(g, h), text);
        Assert.Equal(code, result.Code);
        Assert.Equal(code.EndsWith(".correct", StringComparison.Ordinal), result.Values.ContainsKey("x"));
    }

    [Fact]
    public void The_codes_are_the_registered_ones_and_each_can_be_reached()
    {
        var emitted = Catalog.Validators["parallelogram-area-answer@1"].Emits.ToList();
        Assert.Equal(FeedbackCodes.ParallelogramMisconceptions, emitted);
        var given = new HashSet<string>(StringComparer.Ordinal);
        foreach (var id in new[] { "parallelogram-small", "parallelogram-medium", "parallelogram-large" }.Select(n => $"geometry.parallelogram-area.{n}"))
        {
            var definition = Catalog.Definitions[$"{id}@1"];
            var validator = ValidatorRegistry.Default().Get(definition.Validator);
            foreach (var question in QuestionPool.For(definition, GeneratorRegistry.Default()).Questions.Select(q => Resolver.Resolve(new InstanceIdentity(id, 1, q.Seed))))
            {
                foreach (var v in new[] { question.A * question.B, question.A * question.B / 2, question.A + question.B, -1 })
                {
                    given.Add(validator.Validate(question, validator.Read(v.ToString(System.Globalization.CultureInfo.InvariantCulture))).Code);
                }
            }
        }

        Assert.Equal(new HashSet<string>(["para.correct", .. emitted], StringComparer.Ordinal), given);
    }

    // The working (FR-003).

    [Fact]
    public void The_working_cuts_the_triangle_moves_it_and_names_the_area_last()
    {
        var steps = Steps(Question(6, 4));
        Assert.Equal(["explain.parallelogram.start", "explain.parallelogram.cut", "explain.parallelogram.moved", "explain.parallelogram.solved"], steps.Select(s => s.Text.Code));
        Assert.Equal([false, false, false, true], steps.Select(s => s.Reveals));
        Assert.All(steps, s => Assert.Equal((6, 4, 2), (Int(s.Visual["base"]), Int(s.Visual["height"]), Int(s.Visual["shift"]))));
        Assert.Equal([null, "cut", "moved", "moved"], steps.Select(s => s.Visual.TryGetValue("mark", out var m) ? (string)m : null));
        Assert.Equal(24, Int(steps[3].Visual["x"]));
        Assert.Equal(24, Int(steps[3].Text.Values["x"]));
        Assert.All(steps.Take(3), s => Assert.False(s.Visual.ContainsKey("x") || s.Text.Values.ContainsKey("x")));
    }

    [Fact]
    public void No_step_before_the_last_names_the_area()
    {
        foreach (var (g, h) in from g in Enumerable.Range(2, 11) from h in Enumerable.Range(2, 9) select (g, h))
        {
            var x = ParallelogramArea.Answer(g, h);
            var steps = Steps(Question(g, h));
            Assert.All(steps.Take(3), s => Assert.DoesNotContain(s.Text.Values.Values.Concat(s.Visual.Values), v => v is int n && n == x));
        }
    }

    [Fact]
    public void Questions_the_working_cannot_show_are_refused()
    {
        Assert.Throws<UnsupportedStepsException>(() => Steps(Question(1, 3)));
        Assert.Throws<UnsupportedStepsException>(() => StepModels.ForValues(13, 2, "parallelogram-move", StepKind.Help, null, null, QuestionForms.ParallelogramArea));
        Assert.Throws<UnsupportedStepsException>(() => StepModels.ForValues(6, 4, "triangle-half", StepKind.Help, null, null, QuestionForms.ParallelogramArea));
    }

    // Lessons (FR-005).

    [Theory]
    [InlineData(6, 4, true)] // the visual
    [InlineData(4, 6, true)] // the same calculation either way round
    [InlineData(8, 3, false)] // the same area, another parallelogram
    public void A_visual_of_the_same_parallelogram_shows_the_answer(int g, int h, bool discloses)
    {
        var visual = new LessonVisual(QuestionForms.ParallelogramArea, new Dictionary<string, int> { ["a"] = 6, ["b"] = 4 });
        Assert.Equal(discloses, LessonDisclosure.For(new LessonFacts([], [visual]), Question(g, h)).Discloses);
    }

    [Theory]
    [InlineData("6 \\cdot 4 = 24", true)]
    [InlineData("4 \\cdot 6 = 24", true)]
    [InlineData("24 = 6 \\cdot 4", true)]
    [InlineData("6 \\times 4 = 24", true)]
    [InlineData("6 · 4 = 24", true)]
    [InlineData("6 \\cdot 4", false)] // no result
    [InlineData("6 + 4 = 10", false)]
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
            var facts = Catalog.Translation("parallelogram-area", lang).Facts;
            Assert.Empty(Catalog.Checks["geometry.parallelogram-area.check@1"].Questions
                .Select(q => Resolver.Resolve(new InstanceIdentity(q.Definition, q.Version, Seed.Parse(q.Seed!))))
                .Where(question => LessonDisclosure.For(facts, question).Discloses)
                .Select(question => question.Prompt));
            Assert.True(LessonDisclosure.For(facts, Question(6, 4)).Discloses);
            Assert.True(LessonDisclosure.For(facts, Question(7, 3)).Discloses);
        }
    }
}
