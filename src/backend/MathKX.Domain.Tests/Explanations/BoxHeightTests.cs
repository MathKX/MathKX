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
/// The height of a box from its volume (specs/042): the generator, how a question is written, judging an answer, the
/// layers in the working, and when a lesson shows the answer. A question gives a box's volume <c>a</c> and its bottom,
/// <c>b</c> by <c>c</c>, and asks for its height.
/// </summary>
public sealed class BoxHeightTests
{
    private static readonly ContentCatalog Catalog = ContentLoader.Load(RepositoryContent.Root);
    private static readonly InstanceResolver Resolver = new(Catalog, GeneratorRegistry.Default(), ValidatorRegistry.Default());

    private static Instance Question(int a, int b, int c) => new(
        new InstanceIdentity("geometry.test", 1, null),
        "geometry.box-height",
        a,
        b,
        new RepresentationRoles(["box-height-layers"], ["box-height-layers"]),
        null,
        new NamedVersion("box-height-answer", 1),
        QuestionForms.BoxHeight,
        c);

    private static ValidationResult Judge(Instance question, string text)
    {
        var validator = ValidatorRegistry.Default().Get(question.Validator);
        return validator.Validate(question, validator.Read(text));
    }

    private static IReadOnlyList<StepModel> Steps(Instance question) => StepModels.For(question, "box-height-layers", StepKind.Help);

    private static int Int(object value) => Convert.ToInt32(value, System.Globalization.CultureInfo.InvariantCulture);

    // The generator (FR-001, FR-002, FR-006).

    [Theory]
    [InlineData("geometry.box-height.box-height-small", 23)]
    [InlineData("geometry.box-height.box-height-medium", 48)]
    [InlineData("geometry.box-height.box-height-large", 319)]
    public void Each_family_has_its_pool(string id, int size)
    {
        Assert.Equal(size, QuestionPool.For(Catalog.Definitions[$"{id}@1"], GeneratorRegistry.Default()).Questions.Count);
    }

    [Fact]
    public void The_generator_gives_the_volume_and_the_bottom_with_its_length_first()
    {
        var small = SignedGenerator.BoxHeight().EnumerateOperands(Catalog.Definitions["geometry.box-height.box-height-small@1"]);
        Assert.Equal([new Operands(12, 2, 2), new Operands(20, 2, 2)], small.Take(2));
        Assert.All(small, q => Assert.True(BoxHeight.Supports(q.A, q.B, q.C!.Value) && q.B >= q.C));
    }

    [Theory]
    [InlineData(60, 5, 3, 4)]
    [InlineData(72, 4, 3, 6)]
    [InlineData(504, 9, 7, 8)]
    public void The_height_is_the_volume_divided_by_one_layer(int a, int b, int c, int x)
    {
        Assert.Equal(x, BoxHeight.Answer(a, b, c));
        Assert.Equal($"height({a}, {b}, {c})", Question(a, b, c).Prompt);
    }

    [Theory]
    [InlineData(45, 5, 3)] // a height of 3, the width
    [InlineData(16, 2, 2)] // a height of 4, the cubes in a layer
    [InlineData(61, 5, 3)] // not a whole height
    [InlineData(15, 5, 3)] // a height of 1
    [InlineData(165, 5, 3)] // a height of 11
    [InlineData(5, 1, 1)]
    public void It_asks_only_boxes_it_can_draw_without_showing_the_answer_early(int a, int b, int c)
    {
        Assert.False(BoxHeight.Supports(a, b, c));
    }

    // Judging (FR-001).

    [Theory]
    [InlineData(60, 5, 3, "4", "height.correct")]
    [InlineData(60, 5, 3, "4 cm", "height.correct")]
    [InlineData(60, 5, 3, "15", "height.base")]
    [InlineData(60, 5, 3, "12", "height.oneSide")]
    [InlineData(60, 5, 3, "20", "height.oneSide")]
    [InlineData(60, 5, 3, "45", "height.minus")]
    [InlineData(60, 5, 3, "3", "height.given")]
    [InlineData(60, 5, 3, "6", "height.generic")]
    [InlineData(60, 5, 3, "4 cm³", "invalid.notAnInteger")]
    public void A_wrong_answer_gets_one_code(int a, int b, int c, string text, string code)
    {
        var result = Judge(Question(a, b, c), text);
        Assert.Equal(code, result.Code);
        Assert.Equal(code.EndsWith(".correct", StringComparison.Ordinal), result.Values.ContainsKey("x"));
    }

    [Fact]
    public void The_codes_are_the_registered_ones_and_each_can_be_reached()
    {
        var emitted = Catalog.Validators["box-height-answer@1"].Emits.ToList();
        Assert.Equal(FeedbackCodes.BoxHeightMisconceptions, emitted);
        var given = new HashSet<string>(StringComparer.Ordinal);
        foreach (var id in new[] { "box-height-small", "box-height-medium", "box-height-large" }.Select(n => $"geometry.box-height.{n}"))
        {
            var definition = Catalog.Definitions[$"{id}@1"];
            var validator = ValidatorRegistry.Default().Get(definition.Validator);
            foreach (var question in QuestionPool.For(definition, GeneratorRegistry.Default()).Questions.Select(q => Resolver.Resolve(new InstanceIdentity(id, 1, q.Seed))))
            {
                var (a, b, c) = (question.A, question.B, question.C!.Value);
                foreach (var v in new[] { b * c, a / b, a - b * c, b, -1 })
                {
                    given.Add(validator.Validate(question, validator.Read(v.ToString(System.Globalization.CultureInfo.InvariantCulture))).Code);
                }
            }
        }

        Assert.Subset(given, emitted.ToHashSet());
    }

    // The working (FR-003).

    [Fact]
    public void The_working_counts_one_layer_and_names_the_height_last()
    {
        var steps = Steps(Question(60, 5, 3));
        Assert.Equal(["explain.height.start", "explain.height.base", "explain.height.solved"], steps.Select(s => s.Text.Code));
        Assert.Equal([false, false, true], steps.Select(s => s.Reveals));
        Assert.All(steps, s => Assert.Equal((60, 5, 3), (Int(s.Visual["volume"]), Int(s.Visual["length"]), Int(s.Visual["width"]))));
        Assert.False(steps[0].Visual.ContainsKey("base"));
        Assert.Equal(15, Int(steps[1].Visual["base"]));
        Assert.Equal(4, Int(steps[2].Visual["x"]));
        Assert.All(steps.Take(2), s => Assert.DoesNotContain(s.Text.Values.Values.Concat(s.Visual.Values), v => Equals(v, 4)));
    }

    [Fact]
    public void Questions_the_working_cannot_show_are_refused()
    {
        Assert.Throws<UnsupportedStepsException>(() => Steps(Question(45, 5, 3)));
        Assert.Throws<UnsupportedStepsException>(() => StepModels.ForValues(60, 5, "box-height-layers", StepKind.Help, null, null, QuestionForms.BoxHeight));
        Assert.Throws<UnsupportedStepsException>(() => StepModels.ForValues(60, 5, "box-height-layers", StepKind.Help, 3, 1, QuestionForms.BoxHeight));
    }

    // Lessons (FR-005).

    [Theory]
    [InlineData("box-height", 60, 5, 3, true)] // the visual
    [InlineData("box-height", 60, 3, 5, true)] // its bottom turned
    [InlineData("box-height", 60, 5, 4, true)] // the same box standing on another face
    [InlineData("cuboid-volume", 3, 4, 5, true)] // the same box, its volume worked out
    [InlineData("box-height", 72, 4, 3, false)]
    [InlineData("cuboid-volume", 5, 3, 3, false)]
    public void A_visual_of_the_same_box_shows_the_height(string type, int a, int b, int c, bool discloses)
    {
        var visual = new LessonVisual(type, new Dictionary<string, int> { ["a"] = a, ["b"] = b, ["c"] = c });
        Assert.Equal(discloses, LessonDisclosure.For(new LessonFacts([], [visual]), Question(60, 5, 3)).Discloses);
    }

    [Theory]
    [InlineData(new[] { "60 : 15 = 4" }, true)]
    [InlineData(new[] { "60 ÷ 15 = 4" }, true)]
    [InlineData(new[] { "\\frac{60}{15} = 4" }, true)]
    [InlineData(new[] { "60 : (5 · 3) = 4" }, true)] // the layer as its sides multiplied (PR 123 review)
    [InlineData(new[] { "60 ÷ (3 \\cdot 5) = 4" }, true)]
    [InlineData(new[] { "\\frac{60}{5 \\cdot 3} = 4" }, true)]
    [InlineData(new[] { "60 : (5 · 3)" }, false)]
    [InlineData(new[] { "60 : 15" }, false)]
    [InlineData(new[] { "60 : 12 = 5" }, false)]
    public void The_volume_divided_by_a_layer_written_out_shows_it(string[] written, bool discloses)
    {
        var facts = new LessonFacts([.. written.Select(w => new LessonExpression(w))], []);
        Assert.Equal(discloses, LessonDisclosure.For(facts, Question(60, 5, 3)).Discloses);
    }

    [Fact]
    public void The_check_asks_nothing_the_lesson_has_answered()
    {
        foreach (var lang in new[] { "nb", "en" })
        {
            var facts = Catalog.Translation("box-height", lang).Facts;
            Assert.Empty(Catalog.Checks["geometry.box-height.check@1"].Questions
                .Select(q => Resolver.Resolve(new InstanceIdentity(q.Definition, q.Version, Seed.Parse(q.Seed!))))
                .Where(question => LessonDisclosure.For(facts, question).Discloses)
                .Select(question => question.Prompt));
            Assert.True(LessonDisclosure.For(facts, Question(60, 5, 3)).Discloses);
            Assert.True(LessonDisclosure.For(facts, Question(72, 4, 3)).Discloses);
        }
    }
}
