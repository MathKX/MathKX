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
/// A side from the perimeter (specs/040): the generator, how a question is written, judging an answer, the sketch in
/// the working, and when a lesson shows the answer. A question gives a rectangle's perimeter <c>a</c> and one side
/// <c>b</c>, and asks for the other side.
/// </summary>
public sealed class PerimeterSideTests
{
    private static readonly ContentCatalog Catalog = ContentLoader.Load(RepositoryContent.Root);
    private static readonly InstanceResolver Resolver = new(Catalog, GeneratorRegistry.Default(), ValidatorRegistry.Default());

    private static Instance Question(int a, int b) => new(
        new InstanceIdentity("geometry.test", 1, null),
        "geometry.perimeter-side",
        a,
        b,
        new RepresentationRoles(["perimeter-side-figure"], ["perimeter-side-figure"]),
        null,
        new NamedVersion("perimeter-side-answer", 1),
        QuestionForms.PerimeterSide);

    private static ValidationResult Judge(Instance question, string text)
    {
        var validator = ValidatorRegistry.Default().Get(question.Validator);
        return validator.Validate(question, validator.Read(text));
    }

    private static IReadOnlyList<StepModel> Steps(Instance question) => StepModels.For(question, "perimeter-side-figure", StepKind.Help);

    private static int Int(object value) => Convert.ToInt32(value, System.Globalization.CultureInfo.InvariantCulture);

    // The generator (FR-001, FR-002, FR-006).

    [Theory]
    [InlineData("geometry.perimeter-side.perimeter-side-small", 30)]
    [InlineData("geometry.perimeter-side.perimeter-side-medium", 110)]
    [InlineData("geometry.perimeter-side.perimeter-side-large", 420)]
    public void Each_family_has_its_pool(string id, int size)
    {
        Assert.Equal(size, QuestionPool.For(Catalog.Definitions[$"{id}@1"], GeneratorRegistry.Default()).Questions.Count);
    }

    [Fact]
    public void The_generator_gives_the_perimeter_and_the_side_given()
    {
        var small = SignedGenerator.PerimeterSide().EnumerateOperands(Catalog.Definitions["geometry.perimeter-side.perimeter-side-small@1"]);
        Assert.Equal([new Operands(6, 1), new Operands(8, 1)], small.Take(2));
        Assert.All(small, q => Assert.True(PerimeterSide.Supports(q.A, q.B)));
    }

    [Theory]
    [InlineData(30, 6, 15, 9)]
    [InlineData(24, 8, 12, 4)]
    public void The_other_side_is_half_the_perimeter_less_the_side(int a, int b, int half, int x)
    {
        Assert.Equal(half, PerimeterSide.Half(a));
        Assert.Equal(x, PerimeterSide.Answer(a, b));
        Assert.Equal($"side({a}, {b})", Question(a, b).Prompt);
    }

    [Theory]
    [InlineData(24, 6)] // a square
    [InlineData(31, 6)] // an odd perimeter
    [InlineData(12, 6)] // no other side
    [InlineData(70, 5)] // another side of 30
    [InlineData(60, 26)]
    [InlineData(20, 0)]
    public void It_asks_only_rectangles_it_can_draw(int a, int b)
    {
        Assert.False(PerimeterSide.Supports(a, b));
    }

    // Judging (FR-001).

    [Theory]
    [InlineData(30, 6, "9", "side.correct")]
    [InlineData(30, 6, "9 cm", "side.correct")]
    [InlineData(30, 6, "24", "side.oneSide")]
    [InlineData(30, 6, "18", "side.notHalved")]
    [InlineData(30, 6, "15", "side.half")]
    [InlineData(30, 6, "6", "side.given")]
    [InlineData(30, 6, "10", "side.generic")]
    [InlineData(30, 6, "9 kr", "invalid.notAnInteger")]
    public void A_wrong_answer_gets_one_code(int a, int b, string text, string code)
    {
        var result = Judge(Question(a, b), text);
        Assert.Equal(code, result.Code);
        Assert.Equal(code.EndsWith(".correct", StringComparison.Ordinal), result.Values.ContainsKey("x"));
    }

    [Fact]
    public void The_codes_are_the_registered_ones_and_each_can_be_reached()
    {
        var emitted = Catalog.Validators["perimeter-side-answer@1"].Emits.ToList();
        Assert.Equal(FeedbackCodes.PerimeterSideMisconceptions, emitted);
        var given = new HashSet<string>(StringComparer.Ordinal);
        foreach (var id in new[] { "perimeter-side-small", "perimeter-side-medium", "perimeter-side-large" }.Select(n => $"geometry.perimeter-side.{n}"))
        {
            var definition = Catalog.Definitions[$"{id}@1"];
            var validator = ValidatorRegistry.Default().Get(definition.Validator);
            foreach (var question in QuestionPool.For(definition, GeneratorRegistry.Default()).Questions.Take(200).Select(q => Resolver.Resolve(new InstanceIdentity(id, 1, q.Seed))))
            {
                var (a, b) = (question.A, question.B);
                foreach (var v in new[] { a - b, a - 2 * b, a / 2, b, -1 })
                {
                    given.Add(validator.Validate(question, validator.Read(v.ToString(System.Globalization.CultureInfo.InvariantCulture))).Code);
                }
            }
        }

        Assert.Subset(given, emitted.ToHashSet());
    }

    // The working (FR-003).

    [Fact]
    public void The_working_halves_the_perimeter_and_names_the_other_side_last()
    {
        var steps = Steps(Question(30, 6));
        Assert.Equal(["explain.side.start", "explain.side.half", "explain.side.solved"], steps.Select(s => s.Text.Code));
        Assert.Equal([false, false, true], steps.Select(s => s.Reveals));
        Assert.All(steps, s => Assert.Equal((30, 6), (Int(s.Visual["perimeter"]), Int(s.Visual["side"]))));
        Assert.False(steps[0].Visual.ContainsKey("half"));
        Assert.Equal(15, Int(steps[1].Visual["half"]));
        Assert.Equal(9, Int(steps[2].Visual["x"]));
        Assert.All(steps.Take(2), s => Assert.DoesNotContain(s.Text.Values.Values.Concat(s.Visual.Values), v => Equals(v, 9)));
    }

    [Fact]
    public void Questions_the_working_cannot_show_are_refused()
    {
        Assert.Throws<UnsupportedStepsException>(() => Steps(Question(24, 6)));
        Assert.Throws<UnsupportedStepsException>(() => StepModels.ForValues(31, 6, "perimeter-side-figure", StepKind.Help, null, null, QuestionForms.PerimeterSide));
        // It reads a and b only, so a third number would be ignored.
        Assert.Throws<UnsupportedStepsException>(() => StepModels.ForValues(30, 6, "perimeter-side-figure", StepKind.Help, 3, null, QuestionForms.PerimeterSide));
    }

    // Lessons (FR-005).

    [Theory]
    [InlineData(30, 6, true)] // the visual
    [InlineData(30, 9, true)] // the same rectangle, asked the other way round
    [InlineData(30, 7, false)]
    [InlineData(32, 6, false)]
    public void A_visual_of_the_same_question_shows_the_answer(int a, int b, bool discloses)
    {
        var visual = new LessonVisual(QuestionForms.PerimeterSide, new Dictionary<string, int> { ["a"] = 30, ["b"] = 6 });
        Assert.Equal(discloses, LessonDisclosure.For(new LessonFacts([], [visual]), Question(a, b)).Discloses);
    }

    [Theory]
    [InlineData(new[] { "30 : 2 = 15", "15 - 6 = 9" }, true)]
    [InlineData(new[] { "30 ÷ 2 = 15", "15 − 6 = 9" }, true)]
    [InlineData(new[] { "(30 - 2 \\cdot 6) : 2 = 9" }, true)]
    [InlineData(new[] { "\\frac{30 - 2 \\cdot 6}{2} = 9" }, true)]
    [InlineData(new[] { "\\frac{30}{2} = 15", "15 - 6 = 9" }, true)]
    [InlineData(new[] { "30 : 2 = 15" }, false)] // half only
    [InlineData(new[] { "15 - 6 = 9" }, false)]
    public void Half_the_perimeter_and_then_the_side_written_out_show_it(string[] written, bool discloses)
    {
        var facts = new LessonFacts([.. written.Select(w => new LessonExpression(w))], []);
        Assert.Equal(discloses, LessonDisclosure.For(facts, Question(30, 6)).Discloses);
    }

    [Theory]
    [InlineData(new[] { "30 : 2 = 15", "15 - 6 = 9" }, 9, true)] // the same rectangle, the other way round
    [InlineData(new[] { "(30 - 2 \\cdot 6) : 2 = 9" }, 9, true)]
    [InlineData(new[] { "30 : 2 = 15", "15 - 6 = 9" }, 7, false)]
    public void A_rectangle_worked_the_other_way_round_shows_it(string[] written, int b, bool discloses)
    {
        var facts = new LessonFacts([.. written.Select(w => new LessonExpression(w))], []);
        Assert.Equal(discloses, LessonDisclosure.For(facts, Question(30, b)).Discloses);
    }

    [Fact]
    public void The_check_asks_nothing_the_lesson_has_answered()
    {
        foreach (var lang in new[] { "nb", "en" })
        {
            var facts = Catalog.Translation("perimeter-side", lang).Facts;
            Assert.Empty(Catalog.Checks["geometry.perimeter-side.check@1"].Questions
                .Select(q => Resolver.Resolve(new InstanceIdentity(q.Definition, q.Version, Seed.Parse(q.Seed!))))
                .Where(question => LessonDisclosure.For(facts, question).Discloses)
                .Select(question => question.Prompt));
            Assert.True(LessonDisclosure.For(facts, Question(30, 6)).Discloses);
            Assert.True(LessonDisclosure.For(facts, Question(24, 8)).Discloses);
        }
    }
}
