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
/// The surface area of a box (specs/035): the generator, how a question is written, judging an answer, the pairs of
/// faces in the working, and when a lesson shows the answer. A question gives a box <c>a</c> long, <c>b</c> wide, and
/// <c>c</c> high.
/// </summary>
public sealed class CuboidSurfaceTests
{
    private static readonly ContentCatalog Catalog = ContentLoader.Load(RepositoryContent.Root);
    private static readonly InstanceResolver Resolver = new(Catalog, GeneratorRegistry.Default(), ValidatorRegistry.Default());

    private static Instance Question(int a, int b, int c) => new(
        new InstanceIdentity("geometry.test", 1, null),
        "geometry.cuboid-surface-area",
        a,
        b,
        new RepresentationRoles(["cuboid-faces"], ["cuboid-faces"]),
        null,
        new NamedVersion("cuboid-surface-answer", 1),
        QuestionForms.CuboidSurface,
        c);

    private static ValidationResult Judge(Instance question, string text)
    {
        var validator = ValidatorRegistry.Default().Get(question.Validator);
        return validator.Validate(question, validator.Read(text));
    }

    private static IReadOnlyList<StepModel> Steps(Instance question) => StepModels.For(question, "cuboid-faces", StepKind.Help);

    private static int Int(object value) => Convert.ToInt32(value, System.Globalization.CultureInfo.InvariantCulture);

    // The generator (FR-001, FR-002, FR-006).

    [Theory]
    [InlineData("geometry.cuboid-surface-area.surface-small", 63)]
    [InlineData("geometry.cuboid-surface-area.surface-medium", 125)]
    [InlineData("geometry.cuboid-surface-area.surface-large", 729)]
    public void Each_family_has_its_pool(string id, int size)
    {
        Assert.Equal(size, QuestionPool.For(Catalog.Definitions[$"{id}@1"], GeneratorRegistry.Default()).Questions.Count);
    }

    [Fact]
    public void The_generator_gives_length_width_and_height_in_that_order()
    {
        var small = SignedGenerator.CuboidSurface().EnumerateOperands(Catalog.Definitions["geometry.cuboid-surface-area.surface-small@1"]);
        Assert.Equal([new Operands(1, 1, 2), new Operands(1, 1, 3)], small.Take(2));
        Assert.DoesNotContain(new Operands(1, 1, 1), small);
    }

    [Theory]
    [InlineData(3, 2, 2, 32)]
    [InlineData(5, 2, 3, 62)]
    [InlineData(3, 3, 3, 54)]
    [InlineData(10, 10, 10, 600)]
    public void The_surface_area_is_the_three_pairs_of_faces(int a, int b, int c, int x)
    {
        Assert.Equal(x, CuboidSurface.Answer(a, b, c));
        Assert.Equal($"surface({a}, {b}, {c})", Question(a, b, c).Prompt);
    }

    [Theory]
    [InlineData(1, 1, 1)]
    [InlineData(0, 3, 4)]
    [InlineData(11, 2, 2)]
    public void It_asks_about_the_same_boxes_as_the_volume(int a, int b, int c)
    {
        Assert.False(CuboidSurface.Supports(a, b, c));
        Assert.Equal(Cuboid.Supports(a, b, c), CuboidSurface.Supports(a, b, c));
    }

    // Judging (FR-001).

    [Theory]
    [InlineData(5, 2, 3, "62", "surface.correct")]
    [InlineData(5, 2, 3, "31", "surface.half")] // 10 + 15 + 6
    [InlineData(5, 2, 3, "30", "surface.volume")] // and 2 · 15 too: the volume comes first
    [InlineData(5, 2, 3, "10", "surface.face")] // the top
    [InlineData(5, 2, 3, "15", "surface.face")] // the front
    [InlineData(5, 2, 3, "6", "surface.face")] // an end
    [InlineData(5, 2, 3, "20", "surface.pair")] // the top and the bottom
    [InlineData(5, 2, 3, "12", "surface.pair")] // the two ends
    [InlineData(3, 3, 3, "27", "surface.half")] // and the volume too: half comes first
    [InlineData(5, 2, 3, "61", "surface.generic")]
    [InlineData(5, 2, 3, "62 cm²", "surface.correct")] // the unit the field asks for (PR 116 review)
    [InlineData(5, 2, 3, "62cm^2", "surface.correct")]
    [InlineData(5, 2, 3, "62 cm2", "surface.correct")]
    [InlineData(5, 2, 3, "62 cm³", "invalid.notAnInteger")] // a volume's unit
    public void A_wrong_answer_gets_one_code(int a, int b, int c, string text, string code)
    {
        var result = Judge(Question(a, b, c), text);
        Assert.Equal(code, result.Code);
        Assert.Equal(code.EndsWith(".correct", StringComparison.Ordinal), result.Values.ContainsKey("x"));
    }

    [Fact]
    public void The_codes_are_the_registered_ones_and_each_can_be_reached()
    {
        var emitted = Catalog.Validators["cuboid-surface-answer@1"].Emits.ToList();
        Assert.Equal(FeedbackCodes.SurfaceMisconceptions, emitted);
        var given = new HashSet<string>(StringComparer.Ordinal);
        foreach (var id in new[] { "surface-small", "surface-medium", "surface-large" }.Select(n => $"geometry.cuboid-surface-area.{n}"))
        {
            var definition = Catalog.Definitions[$"{id}@1"];
            var validator = ValidatorRegistry.Default().Get(definition.Validator);
            foreach (var question in QuestionPool.For(definition, GeneratorRegistry.Default()).Questions.Take(300).Select(q => Resolver.Resolve(new InstanceIdentity(id, 1, q.Seed))))
            {
                var (a, b, c) = (question.A, question.B, question.C!.Value);
                foreach (var v in new[] { (a * b) + (a * c) + (b * c), a * b * c, a * b, 2 * a * b, -1 })
                {
                    given.Add(validator.Validate(question, validator.Read(v.ToString(System.Globalization.CultureInfo.InvariantCulture))).Code);
                }
            }
        }

        Assert.Subset(given, emitted.ToHashSet());
    }

    // The working (FR-003).

    [Fact]
    public void The_working_takes_each_pair_of_faces_and_names_the_surface_area_last()
    {
        var steps = Steps(Question(5, 2, 3));
        Assert.Equal(["explain.surface.start", "explain.surface.top", "explain.surface.front", "explain.surface.side", "explain.surface.solved"], steps.Select(s => s.Text.Code));
        Assert.Equal([false, false, false, false, true], steps.Select(s => s.Reveals));
        Assert.All(steps, s => Assert.Equal((5, 2, 3), (Int(s.Visual["length"]), Int(s.Visual["width"]), Int(s.Visual["height"]))));
        Assert.Equal([null, "top", "front", "side", null], steps.Select(s => s.Visual.TryGetValue("face", out var f) ? (string)f : null));
        Assert.Equal((10, 20), (Int(steps[1].Visual["top"]), Int(steps[1].Text.Values["pair"])));
        Assert.Equal((15, 30), (Int(steps[2].Visual["front"]), Int(steps[2].Text.Values["pair"])));
        Assert.Equal((6, 12), (Int(steps[3].Visual["side"]), Int(steps[3].Text.Values["pair"])));
        Assert.Equal(62, Int(steps[4].Visual["x"]));
        Assert.All(steps.Take(4), s => Assert.False(s.Visual.ContainsKey("x") || s.Text.Values.ContainsKey("x")));
        Assert.All(steps.Take(4), s => Assert.DoesNotContain(s.Text.Values.Values.Concat(s.Visual.Values), v => Equals(v, 62)));
    }

    [Fact]
    public void Questions_the_working_cannot_show_are_refused()
    {
        Assert.Throws<UnsupportedStepsException>(() => Steps(Question(1, 1, 1)));
        Assert.Throws<UnsupportedStepsException>(() => StepModels.ForValues(3, 2, "cuboid-faces", StepKind.Help, null, null, QuestionForms.CuboidSurface));
        Assert.Throws<UnsupportedStepsException>(() => StepModels.ForValues(3, 2, "cuboid-layers", StepKind.Help, 2, null, QuestionForms.CuboidSurface));
    }

    // Lessons (FR-005).

    [Theory]
    [InlineData(3, 2, 2, true)] // the visual
    [InlineData(2, 2, 3, true)] // the same box standing another way
    [InlineData(3, 2, 3, false)]
    public void A_visual_of_the_same_box_shows_the_answer(int a, int b, int c, bool discloses)
    {
        var visual = new LessonVisual(QuestionForms.CuboidSurface, new Dictionary<string, int> { ["a"] = 3, ["b"] = 2, ["c"] = 2 });
        Assert.Equal(discloses, LessonDisclosure.For(new LessonFacts([], [visual]), Question(a, b, c)).Discloses);
    }

    [Fact]
    public void A_visual_of_the_same_box_s_volume_does_not_show_its_surface_area()
    {
        var visual = new LessonVisual(QuestionForms.CuboidVolume, new Dictionary<string, int> { ["a"] = 3, ["b"] = 2, ["c"] = 2 });
        Assert.False(LessonDisclosure.For(new LessonFacts([], [visual]), Question(3, 2, 2)).Discloses);
    }

    [Fact]
    public void A_fixed_question_keeps_its_height()
    {
        var definition = Catalog.Definitions["geometry.cuboid-surface-area.surface-small@1"] with
        {
            Source = "fixed",
            Generator = null,
            Instance = new InstanceSpec(new Dictionary<string, int> { ["a"] = 3, ["b"] = 2, ["c"] = 4 }, new Dictionary<string, System.Text.Json.JsonElement> { ["answer"] = System.Text.Json.JsonDocument.Parse("52").RootElement }),
        };
        Assert.Equal(4, QuestionPool.For(definition, GeneratorRegistry.Default()).Questions.Single().C);
        Assert.Equal(4, QuestionForms.ThirdNumber(QuestionForms.CuboidSurface, definition.Instance!.Prompt));
    }

    [Fact]
    public void The_check_asks_nothing_the_lesson_has_answered()
    {
        foreach (var lang in new[] { "nb", "en" })
        {
            var facts = Catalog.Translation("cuboid-surface-area", lang).Facts;
            Assert.Empty(Catalog.Checks["geometry.cuboid-surface-area.check@1"].Questions
                .Select(q => Resolver.Resolve(new InstanceIdentity(q.Definition, q.Version, Seed.Parse(q.Seed!))))
                .Where(question => LessonDisclosure.For(facts, question).Discloses)
                .Select(question => question.Prompt));
            Assert.True(LessonDisclosure.For(facts, Question(3, 2, 2)).Discloses);
            Assert.True(LessonDisclosure.For(facts, Question(5, 2, 3)).Discloses);
        }
    }
}
