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
/// The volume of a box (specs/034): the generator, how a question is written, judging an answer, the layers of the
/// working, and when a lesson shows the answer. A question gives a box <c>a</c> long, <c>b</c> wide, and <c>c</c> high.
/// </summary>
public sealed class CuboidTests
{
    private static readonly ContentCatalog Catalog = ContentLoader.Load(RepositoryContent.Root);
    private static readonly InstanceResolver Resolver = new(Catalog, GeneratorRegistry.Default(), ValidatorRegistry.Default());

    private static Instance Question(int a, int b, int c) => new(
        new InstanceIdentity("geometry.test", 1, null),
        "geometry.cuboid-volume",
        a,
        b,
        new RepresentationRoles(["cuboid-layers"], ["cuboid-layers"]),
        null,
        new NamedVersion("cuboid-volume-answer", 1),
        QuestionForms.CuboidVolume,
        c);

    private static ValidationResult Judge(Instance question, string text)
    {
        var validator = ValidatorRegistry.Default().Get(question.Validator);
        return validator.Validate(question, validator.Read(text));
    }

    private static IReadOnlyList<StepModel> Steps(Instance question) => StepModels.For(question, "cuboid-layers", StepKind.Help);

    private static int Int(object value) => Convert.ToInt32(value, System.Globalization.CultureInfo.InvariantCulture);

    // The generator (FR-001, FR-002, FR-006).

    [Theory]
    [InlineData("geometry.cuboid-volume.cuboid-small", 63)]
    [InlineData("geometry.cuboid-volume.cuboid-medium", 125)]
    [InlineData("geometry.cuboid-volume.cuboid-large", 729)]
    public void Each_family_has_its_pool(string id, int size)
    {
        Assert.Equal(size, QuestionPool.For(Catalog.Definitions[$"{id}@1"], GeneratorRegistry.Default()).Questions.Count);
    }

    [Fact]
    public void The_generator_gives_length_width_and_height_in_that_order()
    {
        var small = SignedGenerator.CuboidVolume().EnumerateOperands(Catalog.Definitions["geometry.cuboid-volume.cuboid-small@1"]);
        Assert.Equal([new Operands(1, 1, 2), new Operands(1, 1, 3)], small.Take(2));
        Assert.DoesNotContain(new Operands(1, 1, 1), small);
        var large = SignedGenerator.CuboidVolume().EnumerateOperands(Catalog.Definitions["geometry.cuboid-volume.cuboid-large@1"]);
        Assert.All(large, q => Assert.True(q.A is >= 2 and <= 10 && q.B is >= 2 and <= 10 && q.C is >= 2 and <= 10));
    }

    [Theory]
    [InlineData(3, 2, 2, true)]
    [InlineData(1, 1, 2, true)]
    [InlineData(1, 1, 1, false)] // a single cube
    [InlineData(0, 3, 4, false)]
    [InlineData(11, 2, 2, false)]
    [InlineData(int.MaxValue, int.MaxValue, int.MaxValue, false)]
    public void Supports_only_the_questions_it_asks(int a, int b, int c, bool supported)
    {
        Assert.Equal(supported, Cuboid.Supports(a, b, c));
    }

    [Theory]
    [InlineData(3, 2, 2, 12)]
    [InlineData(5, 2, 3, 30)]
    [InlineData(10, 10, 10, 1000)]
    public void The_volume_is_length_times_width_times_height(int a, int b, int c, int x)
    {
        Assert.Equal(x, Cuboid.Answer(a, b, c));
        Assert.Equal($"cuboid({a}, {b}, {c})", Question(a, b, c).Prompt);
    }

    // Judging (FR-001).

    [Theory]
    [InlineData(5, 2, 3, "30", "cuboid.correct")]
    [InlineData(5, 2, 3, "10", "cuboid.face")] // the bottom layer, and 5 + 2 + 3 too: the face comes first
    [InlineData(5, 2, 3, "15", "cuboid.face")] // the front
    [InlineData(5, 2, 3, "6", "cuboid.face")] // the side
    [InlineData(4, 2, 3, "9", "cuboid.added")]
    [InlineData(5, 2, 3, "62", "cuboid.surface")] // 2 · (10 + 6 + 15)
    [InlineData(5, 2, 3, "31", "cuboid.generic")]
    [InlineData(5, 2, 3, "30 cm³", "cuboid.correct")] // the unit the field asks for (PR 116 review)
    [InlineData(5, 2, 3, "30cm^3", "cuboid.correct")]
    [InlineData(5, 2, 3, "30 cm3", "cuboid.correct")]
    [InlineData(5, 2, 3, "30 cm²", "invalid.notAnInteger")] // an area's unit
    public void A_wrong_answer_gets_one_code(int a, int b, int c, string text, string code)
    {
        var result = Judge(Question(a, b, c), text);
        Assert.Equal(code, result.Code);
        Assert.Equal(code.EndsWith(".correct", StringComparison.Ordinal), result.Values.ContainsKey("x"));
    }

    [Fact]
    public void The_codes_are_the_registered_ones_and_each_can_be_reached()
    {
        var emitted = Catalog.Validators["cuboid-volume-answer@1"].Emits.ToList();
        Assert.Equal(FeedbackCodes.CuboidMisconceptions, emitted);
        var given = new HashSet<string>(StringComparer.Ordinal);
        foreach (var id in new[] { "cuboid-small", "cuboid-medium", "cuboid-large" }.Select(n => $"geometry.cuboid-volume.{n}"))
        {
            var definition = Catalog.Definitions[$"{id}@1"];
            var validator = ValidatorRegistry.Default().Get(definition.Validator);
            foreach (var question in QuestionPool.For(definition, GeneratorRegistry.Default()).Questions.Take(300).Select(q => Resolver.Resolve(new InstanceIdentity(id, 1, q.Seed))))
            {
                var (a, b, c) = (question.A, question.B, question.C!.Value);
                foreach (var v in new[] { a * b, a + b + c, 2 * ((a * b) + (b * c) + (a * c)), -1 })
                {
                    given.Add(validator.Validate(question, validator.Read(v.ToString(System.Globalization.CultureInfo.InvariantCulture))).Code);
                }
            }
        }

        Assert.Subset(given, emitted.ToHashSet());
    }

    // The working (FR-003).

    [Fact]
    public void The_layers_give_the_box_then_a_layer_then_the_volume()
    {
        var steps = Steps(Question(5, 2, 3));
        Assert.Equal(["explain.cuboid.start", "explain.cuboid.base", "explain.cuboid.solved"], steps.Select(s => s.Text.Code));
        Assert.Equal([false, false, true], steps.Select(s => s.Reveals));
        Assert.All(steps, s => Assert.Equal((5, 2, 3), (Int(s.Visual["length"]), Int(s.Visual["width"]), Int(s.Visual["height"]))));
        Assert.False(steps[0].Visual.ContainsKey("base"));
        Assert.Equal(10, Int(steps[1].Visual["base"]));
        Assert.Equal(30, Int(steps[2].Visual["x"]));
        Assert.Equal(3, Int(steps[2].Text.Values["c"]));
        Assert.All(steps.Take(2), s => Assert.False(s.Visual.ContainsKey("x") || s.Text.Values.ContainsKey("x")));
    }

    [Fact]
    public void A_box_one_layer_high_marks_its_layer_but_names_its_cubes_only_on_the_last_step()
    {
        // The cubes in its one layer are the answer (PR 115 review).
        var steps = Steps(Question(6, 5, 1));
        Assert.Equal(["explain.cuboid.start", "explain.cuboid.oneLayer", "explain.cuboid.solved"], steps.Select(s => s.Text.Code));
        Assert.Equal([false, false, true], steps.Select(s => s.Reveals));
        Assert.True((bool)steps[1].Visual["layer"]);
        Assert.False(steps[1].Visual.ContainsKey("base"));
        Assert.DoesNotContain(steps[1].Text.Values.Values, v => Equals(v, 30));
        Assert.Equal(30, Int(steps[2].Visual["x"]));
    }

    [Fact]
    public void Questions_the_working_cannot_show_are_refused()
    {
        Assert.Throws<UnsupportedStepsException>(() => Steps(Question(1, 1, 1)));
        Assert.Throws<UnsupportedStepsException>(() => StepModels.ForValues(3, 2, "cuboid-layers", StepKind.Help, null, null, QuestionForms.CuboidVolume));
    }

    // Lessons (FR-005).

    [Theory]
    [InlineData(3, 2, 2, true)] // the visual
    [InlineData(2, 2, 3, true)] // the same box standing another way
    [InlineData(3, 2, 3, false)]
    public void A_visual_of_the_same_box_shows_the_answer(int a, int b, int c, bool discloses)
    {
        var visual = new LessonVisual(QuestionForms.CuboidVolume, new Dictionary<string, int> { ["a"] = 3, ["b"] = 2, ["c"] = 2 });
        var facts = new LessonFacts([], [visual]);
        Assert.Equal(discloses, LessonDisclosure.For(facts, Question(a, b, c)).Discloses);
    }

    [Fact]
    public void A_fixed_question_keeps_its_height()
    {
        var definition = Catalog.Definitions["geometry.cuboid-volume.cuboid-small@1"] with
        {
            Source = "fixed",
            Generator = null,
            Instance = new InstanceSpec(new Dictionary<string, int> { ["a"] = 3, ["b"] = 2, ["c"] = 4 }, new Dictionary<string, System.Text.Json.JsonElement> { ["answer"] = System.Text.Json.JsonDocument.Parse("24").RootElement }),
        };
        Assert.Equal(4, QuestionPool.For(definition, GeneratorRegistry.Default()).Questions.Single().C);
        Assert.Equal(4, QuestionForms.ThirdNumber(QuestionForms.CuboidVolume, definition.Instance!.Prompt));
    }

    [Fact]
    public void The_check_asks_nothing_the_lesson_has_answered()
    {
        foreach (var lang in new[] { "nb", "en" })
        {
            var facts = Catalog.Translation("cuboid-volume", lang).Facts;
            Assert.Empty(Catalog.Checks["geometry.cuboid-volume.check@1"].Questions
                .Select(q => Resolver.Resolve(new InstanceIdentity(q.Definition, q.Version, Seed.Parse(q.Seed!))))
                .Where(question => LessonDisclosure.For(facts, question).Discloses)
                .Select(question => question.Prompt));
            Assert.True(LessonDisclosure.For(facts, Question(3, 2, 2)).Discloses);
            Assert.True(LessonDisclosure.For(facts, Question(5, 2, 3)).Discloses);
        }
    }
}
