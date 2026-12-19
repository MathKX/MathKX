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
/// A side from the area (specs/041): the generator, how a question is written, judging an answer, the squares in the
/// working, and when a lesson shows the answer. A question gives a rectangle's area <c>a</c> and one side <c>b</c>,
/// and asks for the other side.
/// </summary>
public sealed class AreaSideTests
{
    private static readonly ContentCatalog Catalog = ContentLoader.Load(RepositoryContent.Root);
    private static readonly InstanceResolver Resolver = new(Catalog, GeneratorRegistry.Default(), ValidatorRegistry.Default());

    private static Instance Question(int a, int b) => new(
        new InstanceIdentity("geometry.test", 1, null),
        "geometry.area-side",
        a,
        b,
        new RepresentationRoles(["area-side-grid"], ["area-side-grid"]),
        null,
        new NamedVersion("area-side-answer", 1),
        QuestionForms.AreaSide);

    private static ValidationResult Judge(Instance question, string text)
    {
        var validator = ValidatorRegistry.Default().Get(question.Validator);
        return validator.Validate(question, validator.Read(text));
    }

    private static IReadOnlyList<StepModel> Steps(Instance question) => StepModels.For(question, "area-side-grid", StepKind.Help);

    private static int Int(object value) => Convert.ToInt32(value, System.Globalization.CultureInfo.InvariantCulture);

    // The generator (FR-001, FR-002, FR-006).

    [Theory]
    [InlineData("geometry.area-side.area-side-small", 12)]
    [InlineData("geometry.area-side.area-side-medium", 72)]
    [InlineData("geometry.area-side.area-side-large", 90)]
    public void Each_family_has_its_pool(string id, int size)
    {
        Assert.Equal(size, QuestionPool.For(Catalog.Definitions[$"{id}@1"], GeneratorRegistry.Default()).Questions.Count);
    }

    [Fact]
    public void The_generator_gives_the_area_and_the_side_given()
    {
        var small = SignedGenerator.AreaSide().EnumerateOperands(Catalog.Definitions["geometry.area-side.area-side-small@1"]);
        Assert.Equal([new Operands(6, 2), new Operands(8, 2)], small.Take(2));
        Assert.All(small, q => Assert.True(AreaSide.Supports(q.A, q.B)));
    }

    [Theory]
    [InlineData(24, 6, 4)]
    [InlineData(35, 5, 7)]
    [InlineData(132, 11, 12)]
    public void The_other_side_is_the_area_divided_by_the_side(int a, int b, int x)
    {
        Assert.Equal(x, AreaSide.Answer(a, b));
        Assert.Equal($"width({a}, {b})", Question(a, b).Prompt);
    }

    [Theory]
    [InlineData(36, 6)] // a square
    [InlineData(25, 6)] // not a whole side
    [InlineData(26, 2)] // another side of 13
    [InlineData(26, 13)]
    [InlineData(20, 0)]
    [InlineData(0, 4)]
    public void It_asks_only_rectangles_it_can_draw(int a, int b)
    {
        Assert.False(AreaSide.Supports(a, b));
    }

    // Judging (FR-001).

    [Theory]
    [InlineData(24, 6, "4", "width.correct")]
    [InlineData(24, 6, "4 cm", "width.correct")]
    [InlineData(24, 6, "18", "width.minus")]
    [InlineData(24, 6, "6", "width.perimeter")] // 24 : 2 − 6, and the side given too: the earlier code wins
    [InlineData(24, 6, "144", "width.times")]
    [InlineData(35, 5, "5", "width.given")]
    [InlineData(24, 6, "5", "width.generic")]
    [InlineData(24, 6, "4 cm²", "invalid.notAnInteger")]
    public void A_wrong_answer_gets_one_code(int a, int b, string text, string code)
    {
        var result = Judge(Question(a, b), text);
        Assert.Equal(code, result.Code);
        Assert.Equal(code.EndsWith(".correct", StringComparison.Ordinal), result.Values.ContainsKey("x"));
    }

    [Fact]
    public void The_codes_are_the_registered_ones_and_each_can_be_reached()
    {
        var emitted = Catalog.Validators["area-side-answer@1"].Emits.ToList();
        Assert.Equal(FeedbackCodes.AreaSideMisconceptions, emitted);
        var given = new HashSet<string>(StringComparer.Ordinal);
        foreach (var id in new[] { "area-side-small", "area-side-medium", "area-side-large" }.Select(n => $"geometry.area-side.{n}"))
        {
            var definition = Catalog.Definitions[$"{id}@1"];
            var validator = ValidatorRegistry.Default().Get(definition.Validator);
            foreach (var question in QuestionPool.For(definition, GeneratorRegistry.Default()).Questions.Select(q => Resolver.Resolve(new InstanceIdentity(id, 1, q.Seed))))
            {
                var (a, b) = (question.A, question.B);
                foreach (var v in new[] { a - b, a / 2 - b, a * b, b, -1 })
                {
                    given.Add(validator.Validate(question, validator.Read(v.ToString(System.Globalization.CultureInfo.InvariantCulture))).Code);
                }
            }
        }

        Assert.Subset(given, emitted.ToHashSet());
    }

    // The working (FR-003).

    [Fact]
    public void The_working_lays_one_row_and_names_the_other_side_last()
    {
        var steps = Steps(Question(24, 6));
        Assert.Equal(["explain.width.start", "explain.width.row", "explain.width.solved"], steps.Select(s => s.Text.Code));
        Assert.Equal([false, false, true], steps.Select(s => s.Reveals));
        Assert.All(steps, s => Assert.Equal((24, 6), (Int(s.Visual["area"]), Int(s.Visual["side"]))));
        Assert.False(steps[0].Visual.ContainsKey("row"));
        Assert.Equal(6, Int(steps[1].Visual["row"]));
        Assert.Equal(4, Int(steps[2].Visual["x"]));
        Assert.All(steps.Take(2), s => Assert.DoesNotContain(s.Text.Values.Values.Concat(s.Visual.Values), v => Equals(v, 4)));
    }

    [Fact]
    public void Questions_the_working_cannot_show_are_refused()
    {
        Assert.Throws<UnsupportedStepsException>(() => Steps(Question(36, 6)));
        Assert.Throws<UnsupportedStepsException>(() => StepModels.ForValues(25, 6, "area-side-grid", StepKind.Help, null, null, QuestionForms.AreaSide));
        // It reads a and b only, so a third number would be ignored.
        Assert.Throws<UnsupportedStepsException>(() => StepModels.ForValues(24, 6, "area-side-grid", StepKind.Help, 3, null, QuestionForms.AreaSide));
    }

    // Lessons (FR-005).

    [Theory]
    [InlineData(24, 6, true)] // the visual
    [InlineData(24, 4, true)] // the same rectangle, asked the other way round
    [InlineData(24, 3, false)]
    [InlineData(30, 6, false)]
    public void A_visual_of_the_same_rectangle_shows_the_answer(int a, int b, bool discloses)
    {
        var visual = new LessonVisual(QuestionForms.AreaSide, new Dictionary<string, int> { ["a"] = 24, ["b"] = 6 });
        Assert.Equal(discloses, LessonDisclosure.For(new LessonFacts([], [visual]), Question(a, b)).Discloses);
    }

    [Theory]
    [InlineData("side-area", 6, 4, 6, true)]
    [InlineData("side-area", 4, 6, 6, true)] // the sides swapped
    [InlineData("grid-area", 6, 4, 4, true)] // and asked the other way round
    [InlineData("side-area", 6, 5, 6, false)]
    [InlineData("side-area", 8, 3, 6, false)] // the same area, another rectangle
    public void An_area_visual_of_the_same_rectangle_shows_it(string type, int width, int height, int b, bool discloses)
    {
        var visual = new LessonVisual(type, new Dictionary<string, int> { ["a"] = width, ["b"] = height });
        Assert.Equal(discloses, LessonDisclosure.For(new LessonFacts([], [visual]), Question(24, b)).Discloses);
    }

    [Theory]
    [InlineData(new[] { "6 · 4 = 24" }, 6, true)] // both sides multiplied out
    [InlineData(new[] { "24 : 6 = 4" }, 6, true)]
    [InlineData(new[] { "24 ÷ 6 = 4" }, 6, true)]
    [InlineData(new[] { "\\frac{24}{6} = 4" }, 6, true)]
    [InlineData(new[] { "24 : 6 = 4" }, 4, true)] // the other way round
    [InlineData(new[] { "24 : 6" }, 6, false)]
    [InlineData(new[] { "24 : 8 = 3" }, 6, false)]
    public void The_area_divided_by_a_side_written_out_shows_it(string[] written, int b, bool discloses)
    {
        var facts = new LessonFacts([.. written.Select(w => new LessonExpression(w))], []);
        Assert.Equal(discloses, LessonDisclosure.For(facts, Question(24, b)).Discloses);
    }

    [Fact]
    public void The_check_asks_nothing_the_lesson_has_answered()
    {
        foreach (var lang in new[] { "nb", "en" })
        {
            var facts = Catalog.Translation("area-side", lang).Facts;
            Assert.Empty(Catalog.Checks["geometry.area-side.check@1"].Questions
                .Select(q => Resolver.Resolve(new InstanceIdentity(q.Definition, q.Version, Seed.Parse(q.Seed!))))
                .Where(question => LessonDisclosure.For(facts, question).Discloses)
                .Select(question => question.Prompt));
            Assert.True(LessonDisclosure.For(facts, Question(24, 6)).Discloses);
            Assert.True(LessonDisclosure.For(facts, Question(35, 7)).Discloses);
        }
    }
}
