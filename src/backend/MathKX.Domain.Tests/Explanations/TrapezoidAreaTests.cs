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
/// The area of a trapezoid (specs/050): the generator, how a question is written, judging an answer, the copy the
/// working puts beside it to make a parallelogram, and when a lesson shows the answer. A question gives the bottom
/// <c>a</c>, the top <c>b</c>, and the height <c>c</c>.
/// </summary>
public sealed class TrapezoidAreaTests
{
    private static readonly ContentCatalog Catalog = ContentLoader.Load(RepositoryContent.Root);
    private static readonly InstanceResolver Resolver = new(Catalog, GeneratorRegistry.Default(), ValidatorRegistry.Default());

    private static Instance Question(int a, int b, int c) => new(
        new InstanceIdentity("geometry.test", 1, null),
        "geometry.trapezoid-area",
        a,
        b,
        new RepresentationRoles(["trapezoid-double"], ["trapezoid-double"]),
        null,
        new NamedVersion("trapezoid-area-answer", 1),
        QuestionForms.TrapezoidArea,
        c);

    private static ValidationResult Judge(Instance question, string text)
    {
        var validator = ValidatorRegistry.Default().Get(question.Validator);
        return validator.Validate(question, validator.Read(text));
    }

    private static IReadOnlyList<StepModel> Steps(Instance question) => StepModels.For(question, "trapezoid-double", StepKind.Help);

    private static int Int(object value) => Convert.ToInt32(value, System.Globalization.CultureInfo.InvariantCulture);

    private static IEnumerable<(int A, int B, int C)> All() =>
        from a in Enumerable.Range(3, 10)
        from b in Enumerable.Range(1, a - 1)
        from c in Enumerable.Range(2, 9)
        where TrapezoidArea.Supports(a, b, c)
        select (a, b, c);

    // The generator (FR-001, FR-002, FR-006).

    [Theory]
    [InlineData("geometry.trapezoid-area.trapezoid-small", 40)]
    [InlineData("geometry.trapezoid-area.trapezoid-medium", 183)]
    [InlineData("geometry.trapezoid-area.trapezoid-large", 265)]
    public void Each_family_has_its_pool(string id, int size)
    {
        Assert.Equal(size, QuestionPool.For(Catalog.Definitions[$"{id}@1"], GeneratorRegistry.Default()).Questions.Count);
    }

    [Fact]
    public void The_generator_gives_bottom_top_then_height()
    {
        var small = SignedGenerator.TrapezoidArea().EnumerateOperands(Catalog.Definitions["geometry.trapezoid-area.trapezoid-small@1"]);
        Assert.Equal([new Operands(3, 1, 3), new Operands(3, 1, 4), new Operands(3, 1, 5)], small.Take(3));
    }

    [Theory]
    [InlineData(6, 2, 4, 16)]
    [InlineData(7, 3, 4, 20)]
    [InlineData(12, 5, 6, 51)] // an odd area
    [InlineData(3, 1, 3, 6)]
    public void The_area_is_the_sides_added_times_the_height_halved(int a, int b, int c, int x)
    {
        Assert.True(TrapezoidArea.Supports(a, b, c));
        Assert.Equal(x, TrapezoidArea.Answer(a, b, c));
        Assert.Equal($"trapezoid({a}, {b}, {c})", Question(a, b, c).Prompt);
    }

    [Theory]
    [InlineData(5, 2, 3)] // half a square centimetre
    [InlineData(4, 6, 2)] // the top longer than the bottom
    [InlineData(4, 4, 2)] // two equal parallel sides: a parallelogram
    [InlineData(2, 1, 4)]
    [InlineData(13, 1, 2)]
    [InlineData(6, 2, 1)]
    [InlineData(6, 2, 11)]
    [InlineData(4, 2, 2)] // the area 6 is the two sides added
    [InlineData(5, 1, 2)] // the area 6 is the two sides added
    [InlineData(4, 1, 2)] // the area 5 is the two sides added
    [InlineData(3, 1, 2)] // the area 4 is the two sides added
    public void It_asks_only_about_figures_it_can_draw_without_naming_the_area(int a, int b, int c)
    {
        Assert.False(TrapezoidArea.Supports(a, b, c));
    }

    [Theory]
    [InlineData(6, 2, 2)]
    [InlineData(7, 3, 2)]
    [InlineData(12, 5, 3)]
    [InlineData(4, 3, 1)] // the right side upright, so the height never lies on the left side
    [InlineData(12, 11, 1)]
    public void The_top_starts_half_the_difference_in(int a, int b, int shift)
    {
        Assert.Equal(shift, TrapezoidArea.Shift(a, b));
    }

    // Judging (FR-001).

    [Theory]
    [InlineData(6, 2, 4, "16", "trap.correct")]
    [InlineData(6, 2, 4, "32", "trap.whole")]
    [InlineData(6, 2, 4, "24", "trap.side")]
    [InlineData(6, 2, 4, "8", "trap.side")]
    [InlineData(6, 2, 4, "4", "trap.height")]
    [InlineData(12, 5, 6, "8", "trap.generic")] // 12 + 5 is odd: no mean to name
    [InlineData(6, 2, 4, "15", "trap.generic")]
    [InlineData(6, 2, 4, "16 cm²", "trap.correct")] // the unit the field asks for
    [InlineData(6, 2, 4, "16cm^2", "trap.correct")]
    [InlineData(6, 2, 4, "16 cm³", "invalid.notAnInteger")] // a volume's unit
    public void A_wrong_answer_gets_one_code(int a, int b, int c, string text, string code)
    {
        var result = Judge(Question(a, b, c), text);
        Assert.Equal(code, result.Code);
        Assert.Equal(code.EndsWith(".correct", StringComparison.Ordinal), result.Values.ContainsKey("x"));
    }

    [Fact]
    public void A_fixed_question_keeps_its_height()
    {
        Assert.Equal(4, QuestionForms.ThirdNumber(QuestionForms.TrapezoidArea, new Dictionary<string, int> { ["a"] = 6, ["b"] = 2, ["c"] = 4 }));
    }

    [Fact]
    public void A_question_without_its_height_is_not_judged()
    {
        var question = Question(6, 2, 4) with { C = null };
        Assert.Throws<UnsupportedStepsException>(() => Steps(question));
    }

    [Fact]
    public void The_codes_are_the_registered_ones_and_each_can_be_reached()
    {
        var emitted = Catalog.Validators["trapezoid-area-answer@1"].Emits.ToList();
        Assert.Equal(FeedbackCodes.TrapezoidMisconceptions, emitted);
        var given = new HashSet<string>(StringComparer.Ordinal);
        foreach (var id in new[] { "trapezoid-small", "trapezoid-medium", "trapezoid-large" }.Select(n => $"geometry.trapezoid-area.{n}"))
        {
            var definition = Catalog.Definitions[$"{id}@1"];
            var validator = ValidatorRegistry.Default().Get(definition.Validator);
            foreach (var question in QuestionPool.For(definition, GeneratorRegistry.Default()).Questions.Select(q => Resolver.Resolve(new InstanceIdentity(id, 1, q.Seed))))
            {
                var c = question.C!.Value;
                foreach (var v in new[] { TrapezoidArea.Answer(question.A, question.B, c), (question.A + question.B) * c, question.A * c, (question.A + question.B) / 2, -1 })
                {
                    given.Add(validator.Validate(question, validator.Read(v.ToString(System.Globalization.CultureInfo.InvariantCulture))).Code);
                }
            }
        }

        Assert.Equal(new HashSet<string>(["trap.correct", .. emitted], StringComparer.Ordinal), given);
    }

    // The working (FR-003).

    [Fact]
    public void The_working_adds_a_copy_gives_the_parallelogram_and_names_the_area_last()
    {
        var steps = Steps(Question(6, 2, 4));
        Assert.Equal(["explain.trapezoid.start", "explain.trapezoid.copy", "explain.trapezoid.whole", "explain.trapezoid.solved"], steps.Select(s => s.Text.Code));
        Assert.Equal([false, false, false, true], steps.Select(s => s.Reveals));
        Assert.All(steps, s => Assert.Equal((6, 2, 4, 2), (Int(s.Visual["bottom"]), Int(s.Visual["top"]), Int(s.Visual["height"]), Int(s.Visual["shift"]))));
        Assert.Equal([null, "copy", "copy", null], steps.Select(s => s.Visual.TryGetValue("mark", out var m) ? (string)m : null));
        Assert.Equal(8, Int(steps[1].Visual["sum"]));
        Assert.Equal(32, Int(steps[2].Visual["whole"]));
        Assert.Equal(16, Int(steps[3].Visual["x"]));
        Assert.Equal(16, Int(steps[3].Text.Values["x"]));
        Assert.All(steps.Take(3), s => Assert.False(s.Visual.ContainsKey("x") || s.Text.Values.ContainsKey("x")));
    }

    [Fact]
    public void No_step_before_the_last_names_the_area()
    {
        foreach (var (a, b, c) in All())
        {
            var x = TrapezoidArea.Answer(a, b, c);
            var steps = Steps(Question(a, b, c));
            Assert.All(steps.Take(3), s => Assert.DoesNotContain(s.Text.Values.Values.Concat(s.Visual.Values), v => v is int n && n == x));
        }
    }

    [Fact]
    public void Questions_the_working_cannot_show_are_refused()
    {
        Assert.Throws<UnsupportedStepsException>(() => Steps(Question(5, 2, 3)));
        Assert.Throws<UnsupportedStepsException>(() => StepModels.ForValues(13, 1, "trapezoid-double", StepKind.Help, 2, null, QuestionForms.TrapezoidArea));
        Assert.Throws<UnsupportedStepsException>(() => StepModels.ForValues(6, 2, "trapezoid-double", StepKind.Help, null, null, QuestionForms.TrapezoidArea));
        Assert.Throws<UnsupportedStepsException>(() => StepModels.ForValues(6, 2, "parallelogram-move", StepKind.Help, 4, null, QuestionForms.TrapezoidArea));
    }

    // Lessons (FR-005).

    [Theory]
    [InlineData(6, 2, 4, true)] // the visual
    [InlineData(2, 6, 4, false)] // not a question the help can draw, and another figure
    [InlineData(7, 1, 4, false)] // the same area, another trapezoid
    public void A_visual_of_the_same_trapezoid_shows_the_answer(int a, int b, int c, bool discloses)
    {
        var visual = new LessonVisual(QuestionForms.TrapezoidArea, new Dictionary<string, int> { ["a"] = 6, ["b"] = 2, ["c"] = 4 });
        Assert.Equal(discloses, LessonDisclosure.For(new LessonFacts([], [visual]), Question(a, b, c)).Discloses);
    }

    [Theory]
    [InlineData("(6 + 2) \\cdot 4 : 2 = 16", true)]
    [InlineData("(2 + 6) \\cdot 4 : 2 = 16", true)]
    [InlineData("4 \\cdot (6 + 2) : 2 = 16", true)]
    [InlineData("16 = (6 + 2) \\cdot 4 : 2", true)]
    [InlineData("\\frac{(6 + 2) \\cdot 4}{2} = 16", true)]
    [InlineData("{(6 + 2) \\cdot 4}/2 = 16", true)]
    [InlineData("\\frac{6 + 2}{2} \\cdot 4 = 16", true)]
    [InlineData("4 \\cdot {6 + 2}/2 = 16", true)] // shown as 4 · \\frac{6 + 2}{2}
    [InlineData("4 \\cdot \\frac{6 + 2}{2} = 16", true)]
    [InlineData("(6 + 2) : 2 \\cdot 4 = 16", true)]
    [InlineData("32 : 2 = 16", true)]
    [InlineData("32 ÷ 2 = 16", true)]
    [InlineData("(6 + 2) \\cdot 4 : 2", false)] // no result
    [InlineData("8 \\cdot 4 = 32", false)] // the parallelogram, not the trapezoid
    [InlineData("6 + 2 = 8", false)]
    public void A_calculation_with_its_result_shows_the_answer(string written, bool discloses)
    {
        var facts = new LessonFacts([new LessonExpression(written)], []);
        Assert.Equal(discloses, LessonDisclosure.For(facts, Question(6, 2, 4)).Discloses);
    }

    [Fact]
    public void The_check_asks_nothing_the_lesson_has_answered()
    {
        foreach (var lang in new[] { "nb", "en" })
        {
            var facts = Catalog.Translation("trapezoid-area", lang).Facts;
            Assert.Empty(Catalog.Checks["geometry.trapezoid-area.check@1"].Questions
                .Select(q => Resolver.Resolve(new InstanceIdentity(q.Definition, q.Version, Seed.Parse(q.Seed!))))
                .Where(question => LessonDisclosure.For(facts, question).Discloses)
                .Select(question => question.Prompt));
            Assert.True(LessonDisclosure.For(facts, Question(6, 2, 4)).Discloses);
            Assert.True(LessonDisclosure.For(facts, Question(7, 3, 4)).Discloses);
        }
    }
}
