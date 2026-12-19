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
/// Angles (specs/032): the generator, how a question is written, judging an answer, the figure of the working, and when
/// a lesson shows the answer. A question gives the angles <c>a</c> and <c>b</c> of the figure <c>c</c>, a line, a
/// triangle, or a point, and asks for the missing one.
/// </summary>
public sealed class AnglesTests
{
    private const int Line = Angles.Line, Triangle = Angles.Triangle, Point = Angles.Point;

    private static readonly ContentCatalog Catalog = ContentLoader.Load(RepositoryContent.Root);
    private static readonly InstanceResolver Resolver = new(Catalog, GeneratorRegistry.Default(), ValidatorRegistry.Default());

    private static Instance Question(int a, int b, int c) => new(
        new InstanceIdentity("geometry.test", 1, null),
        "geometry.angles",
        a,
        b,
        new RepresentationRoles(["angle-figure"], ["angle-figure"]),
        null,
        new NamedVersion("missing-angle-answer", 1),
        QuestionForms.MissingAngle,
        c);

    private static ValidationResult Judge(Instance question, string text)
    {
        var validator = ValidatorRegistry.Default().Get(question.Validator);
        return validator.Validate(question, validator.Read(text));
    }

    private static IReadOnlyList<StepModel> Steps(Instance question) => StepModels.For(question, "angle-figure", StepKind.Help);

    private static int Int(object value) => Convert.ToInt32(value, System.Globalization.CultureInfo.InvariantCulture);

    // The generator (FR-001, FR-002, FR-006).

    [Theory]
    [InlineData("geometry.angles.angle-line", 25)]
    [InlineData("geometry.angles.angle-triangle", 190)]
    [InlineData("geometry.angles.angle-all", 1755)]
    public void Each_family_has_its_pool(string id, int size)
    {
        Assert.Equal(size, QuestionPool.For(Catalog.Definitions[$"{id}@1"], GeneratorRegistry.Default()).Questions.Count);
    }

    [Fact]
    public void A_question_two_steps_give_comes_once()
    {
        // PR 113 review: steps 1 and 2 both give 30° on a line.
        var definition = Catalog.Definitions["geometry.angles.angle-line@1"];
        definition = definition with
        {
            Generator = definition.Generator! with
            {
                Parameters = new Dictionary<string, Bounds>(definition.Generator.Parameters) { ["step"] = new Bounds(1, 2), ["first"] = new Bounds(30, 30) },
            },
        };
        Assert.Equal([new Operands(30, 0, Line)], SignedGenerator.MissingAngle().EnumerateOperands(definition));
        Assert.Single(QuestionPool.For(definition, GeneratorRegistry.Default()).Questions);
    }

    [Fact]
    public void The_generator_gives_the_angles_and_the_figure()
    {
        var line = SignedGenerator.MissingAngle().EnumerateOperands(Catalog.Definitions["geometry.angles.angle-line@1"]);
        Assert.Equal([new Operands(30, 0, Line), new Operands(35, 0, Line)], line.Take(2));
        Assert.All(line, q => Assert.True(q.B == 0 && q.A % 5 == 0 && q.A <= 150));
        var triangle = SignedGenerator.MissingAngle().EnumerateOperands(Catalog.Definitions["geometry.angles.angle-triangle@1"]);
        Assert.Equal([new Operands(30, 30, Triangle), new Operands(30, 35, Triangle)], triangle.Take(2));
        Assert.All(triangle, q => Assert.True(q.C == Triangle && 180 - q.A - q.B >= 30));
        var all = SignedGenerator.MissingAngle().EnumerateOperands(Catalog.Definitions["geometry.angles.angle-all@1"]);
        Assert.Equal([Line, Triangle, Point], all.Select(q => q.C!.Value).Distinct());
        Assert.Contains(new Operands(140, 95, Point), all);
        Assert.DoesNotContain(all, q => q.C == Line && q.B != 0);
    }

    [Theory]
    [InlineData(130, 0, Line, true)]
    [InlineData(150, 0, Line, true)]
    [InlineData(155, 0, Line, false)] // the missing angle would be 25°, too narrow to write its size in
    [InlineData(130, 20, Line, false)] // a line gives one angle
    [InlineData(60, 70, Triangle, true)]
    [InlineData(60, 0, Triangle, false)] // a triangle gives two
    [InlineData(100, 75, Triangle, false)]
    [InlineData(25, 70, Triangle, false)]
    [InlineData(150, 120, Point, true)]
    [InlineData(200, 155, Point, false)]
    [InlineData(29, 0, Line, false)]
    [InlineData(60, 70, 3, false)] // no such figure
    [InlineData(int.MaxValue, int.MaxValue, Point, false)]
    public void Supports_only_the_questions_it_asks(int a, int b, int c, bool supported)
    {
        Assert.Equal(supported, Angles.Supports(a, b, c));
    }

    [Theory]
    [InlineData(130, 0, Line, 50)]
    [InlineData(60, 70, Triangle, 50)]
    [InlineData(150, 120, Point, 90)]
    public void The_missing_angle_is_the_total_less_the_angles_given(int a, int b, int c, int x)
    {
        Assert.Equal(x, Angles.Answer(a, b, c));
        Assert.Equal($"angle({a}, {b}, {c})", Question(a, b, c).Prompt);
    }

    // Judging (FR-001).

    [Theory]
    [InlineData(60, 70, Triangle, "50", "angle.correct")]
    [InlineData(60, 70, Triangle, "230", "angle.total")] // 360 − 60 − 70
    [InlineData(130, 0, Line, "230", "angle.total")]
    [InlineData(150, 120, Point, "-90", "angle.generic")] // 180 − 270 is no angle
    [InlineData(60, 70, Triangle, "120", "angle.one")] // 180 − 60
    [InlineData(60, 70, Triangle, "110", "angle.one")] // 180 − 70
    [InlineData(60, 70, Triangle, "130", "angle.added")]
    [InlineData(150, 120, Point, "270", "angle.added")]
    [InlineData(60, 70, Triangle, "60", "angle.same")]
    [InlineData(130, 0, Line, "130", "angle.same")]
    [InlineData(130, 0, Line, "40", "angle.generic")]
    public void A_wrong_answer_gets_one_code(int a, int b, int c, string text, string code)
    {
        var result = Judge(Question(a, b, c), text);
        Assert.Equal(code, result.Code);
        Assert.Equal(code.EndsWith(".correct", StringComparison.Ordinal), result.Values.ContainsKey("x"));
    }

    [Fact]
    public void The_codes_are_the_registered_ones_and_each_can_be_reached()
    {
        var emitted = Catalog.Validators["missing-angle-answer@1"].Emits.ToList();
        Assert.Equal(FeedbackCodes.AngleMisconceptions, emitted);
        var given = new HashSet<string>(StringComparer.Ordinal);
        foreach (var id in new[] { "angle-line", "angle-triangle", "angle-all" }.Select(n => $"geometry.angles.{n}"))
        {
            var definition = Catalog.Definitions[$"{id}@1"];
            var validator = ValidatorRegistry.Default().Get(definition.Validator);
            foreach (var question in QuestionPool.For(definition, GeneratorRegistry.Default()).Questions.Take(300).Select(q => Resolver.Resolve(new InstanceIdentity(id, 1, q.Seed))))
            {
                var (a, b, c) = (question.A, question.B, question.C!.Value);
                var other = c == Point ? 180 : 360;
                foreach (var v in new[] { other - a - b, Angles.Total(c) - a, a + b, a, 7 })
                {
                    given.Add(validator.Validate(question, validator.Read(v.ToString(System.Globalization.CultureInfo.InvariantCulture))).Code);
                }
            }
        }

        Assert.Subset(given, emitted.ToHashSet());
    }

    // The working (FR-003).

    [Fact]
    public void The_figure_gives_the_total_then_the_sum_then_the_answer()
    {
        var steps = Steps(Question(60, 70, Triangle));
        Assert.Equal(["explain.angleFigure.triangle", "explain.angleFigure.sum", "explain.angleFigure.solved"], steps.Select(s => s.Text.Code));
        Assert.Equal([false, false, true], steps.Select(s => s.Reveals));
        Assert.Equal([60, 70], (int[])steps[0].Visual["angles"]);
        Assert.Equal((Triangle, 180), (Int(steps[0].Visual["kind"]), Int(steps[0].Visual["full"])));
        Assert.False(steps[0].Visual.ContainsKey("sum"));
        Assert.Equal(130, Int(steps[1].Visual["sum"]));
        Assert.Equal(50, Int(steps[2].Visual["x"]));
        Assert.All(steps.Take(2), s => Assert.False(s.Visual.ContainsKey("x") || s.Text.Values.ContainsKey("x")));

        var line = Steps(Question(130, 0, Line));
        Assert.Equal(["explain.angleFigure.line", "explain.angleFigure.solved"], line.Select(s => s.Text.Code));
        Assert.Equal([130], (int[])line[0].Visual["angles"]);
        Assert.Equal((130, 50), (Int(line[1].Text.Values["s"]), Int(line[1].Visual["x"])));

        var point = Steps(Question(150, 120, Point));
        Assert.Equal("explain.angleFigure.point", point[0].Text.Code);
        Assert.Equal(360, Int(point[0].Text.Values["total"]));
        Assert.Equal(90, Int(point[2].Visual["x"]));
    }

    [Fact]
    public void Questions_the_working_cannot_show_are_refused()
    {
        Assert.Throws<UnsupportedStepsException>(() => Steps(Question(100, 75, Triangle)));
        Assert.Throws<UnsupportedStepsException>(() => StepModels.ForValues(60, 70, "angle-figure", StepKind.Help, null, null, QuestionForms.MissingAngle));
        Assert.Throws<UnsupportedStepsException>(() => StepModels.ForValues(60, 70, "angle-figure", StepKind.Help, 3, null, QuestionForms.MissingAngle));
    }

    // Lessons (FR-005).

    [Theory]
    [InlineData(60, 70, Triangle, true)] // the visual
    [InlineData(70, 50, Triangle, true)] // the same triangle, asking for another angle
    [InlineData(60, 50, Point, false)] // the same angles, another figure
    [InlineData(60, 60, Triangle, false)]
    public void A_visual_of_the_same_figure_shows_the_answer(int a, int b, int c, bool discloses)
    {
        var visual = new LessonVisual(QuestionForms.MissingAngle, new Dictionary<string, int> { ["a"] = 60, ["b"] = 70, ["c"] = Triangle });
        var facts = new LessonFacts([], [visual]);
        Assert.Equal(discloses, LessonDisclosure.For(facts, Question(a, b, c)).Discloses);
    }

    [Fact]
    public void A_fixed_question_keeps_its_figure()
    {
        var definition = Catalog.Definitions["geometry.angles.angle-triangle@1"] with
        {
            Source = "fixed",
            Generator = null,
            Instance = new InstanceSpec(new Dictionary<string, int> { ["a"] = 60, ["b"] = 70, ["c"] = Triangle }, new Dictionary<string, System.Text.Json.JsonElement> { ["answer"] = System.Text.Json.JsonDocument.Parse("50").RootElement }),
        };
        Assert.Equal(Triangle, QuestionPool.For(definition, GeneratorRegistry.Default()).Questions.Single().C);
        Assert.Equal(Triangle, QuestionForms.ThirdNumber(QuestionForms.MissingAngle, definition.Instance!.Prompt));
    }

    [Fact]
    public void The_check_asks_nothing_the_lesson_has_answered()
    {
        foreach (var lang in new[] { "nb", "en" })
        {
            var facts = Catalog.Translation("angles", lang).Facts;
            Assert.Empty(Catalog.Checks["geometry.angles.check@1"].Questions
                .Select(q => Resolver.Resolve(new InstanceIdentity(q.Definition, q.Version, Seed.Parse(q.Seed!))))
                .Where(question => LessonDisclosure.For(facts, question).Discloses)
                .Select(question => question.Prompt));
            Assert.True(LessonDisclosure.For(facts, Question(130, 0, Line)).Discloses);
            Assert.True(LessonDisclosure.For(facts, Question(60, 70, Triangle)).Discloses);
            Assert.True(LessonDisclosure.For(facts, Question(150, 120, Point)).Discloses);
        }
    }
}
