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
/// Units of length (specs/028): the generator, how a question is written, judging an answer, the ladder of the working,
/// and when a lesson shows the answer. A question is the length <c>a</c> in the unit <c>b</c>, written in the unit
/// <c>c</c>, units in millimetres.
/// </summary>
public sealed class LengthUnitsTests
{
    private const int Mm = 1, Cm = 10, Dm = 100, M = 1000, Km = 1_000_000;

    private static readonly ContentCatalog Catalog = ContentLoader.Load(RepositoryContent.Root);
    private static readonly InstanceResolver Resolver = new(Catalog, GeneratorRegistry.Default(), ValidatorRegistry.Default());

    private static Instance Question(int a, int b, int c) => new(
        new InstanceIdentity("geometry.test", 1, null),
        "geometry.length-units",
        a,
        b,
        new RepresentationRoles(["unit-ladder"], ["unit-ladder"]),
        null,
        new NamedVersion("length-unit-answer", 1),
        QuestionForms.LengthUnit,
        c);

    private static ValidationResult Judge(Instance question, string text)
    {
        var validator = ValidatorRegistry.Default().Get(question.Validator);
        return validator.Validate(question, validator.Read(text));
    }

    private static IReadOnlyList<StepModel> Steps(Instance question) => StepModels.For(question, "unit-ladder", StepKind.Help);

    private static int Int(object value) => Convert.ToInt32(value, System.Globalization.CultureInfo.InvariantCulture);

    // The generator (FR-001, FR-002, FR-006).

    [Theory]
    [InlineData("geometry.length-units.length-to-smaller", 114)]
    [InlineData("geometry.length-units.length-to-larger", 114)]
    [InlineData("geometry.length-units.length-both-ways", 406)]
    public void Each_family_has_its_pool(string id, int size)
    {
        Assert.Equal(size, QuestionPool.For(Catalog.Definitions[$"{id}@1"], GeneratorRegistry.Default()).Questions.Count);
    }

    [Fact]
    public void The_generator_gives_both_units()
    {
        var down = SignedGenerator.LengthUnit().EnumerateOperands(Catalog.Definitions["geometry.length-units.length-to-smaller@1"]);
        Assert.Equal([new Operands(2, Cm, Mm), new Operands(3, Cm, Mm)], down.Take(2));
        Assert.All(down, q => Assert.True(q.B > q.C!.Value));
        var up = SignedGenerator.LengthUnit().EnumerateOperands(Catalog.Definitions["geometry.length-units.length-to-larger@1"]);
        Assert.Equal([new Operands(20, Mm, Cm), new Operands(30, Mm, Cm)], up.Take(2));
        Assert.All(up, q => Assert.True(q.B < q.C!.Value && q.A % (q.C!.Value / q.B) == 0));
        var both = SignedGenerator.LengthUnit().EnumerateOperands(Catalog.Definitions["geometry.length-units.length-both-ways@1"]);
        Assert.Contains(new Operands(7, Km, M), both);
        Assert.Contains(new Operands(7000, M, Km), both);
        Assert.DoesNotContain(both, q => q.B == Km && q.C != M || q.C == Km && q.B != M); // km goes to m only
    }

    [Theory]
    [InlineData(3, M, Cm, true)]
    [InlineData(400, Cm, M, true)]
    [InlineData(7, Km, M, true)]
    [InlineData(1000, M, Mm, true)]
    [InlineData(1001, M, Mm, false)] // more than 1000 in the larger unit
    [InlineData(450, Cm, M, false)] // not a whole number of metres
    [InlineData(3, Km, Cm, false)] // 100 000 apart
    [InlineData(3, M, M, false)]
    [InlineData(3, M, 5, false)] // no such unit
    [InlineData(0, M, Cm, false)]
    [InlineData(1, M, Cm, false)] // 1 m is 100 cm, the fact the help states (PR 109 review)
    [InlineData(100, Cm, M, false)]
    [InlineData(1, Km, M, false)]
    [InlineData(int.MinValue, M, Cm, false)]
    public void Supports_only_the_questions_it_asks(int a, int b, int c, bool supported)
    {
        Assert.Equal(supported, LengthUnits.Supports(a, b, c));
    }

    [Theory]
    [InlineData(3, M, Cm, 300)]
    [InlineData(6, Dm, Cm, 60)]
    [InlineData(400, Cm, M, 4)]
    [InlineData(4000, Mm, M, 4)]
    [InlineData(7, Km, M, 7000)]
    [InlineData(9000, M, Km, 9)]
    public void Down_the_ladder_multiplies_and_up_divides(int a, int b, int c, int x)
    {
        Assert.Equal(x, LengthUnits.Answer(a, b, c));
        Assert.Equal($"length({a}, {b}, {c})", Question(a, b, c).Prompt);
    }

    // Judging (FR-004).

    [Theory]
    [InlineData(3, M, Cm, "300", "length.correct")]
    [InlineData(3, M, Cm, "3", "length.same")]
    [InlineData(30, M, Cm, "3", "length.wrongWay")]
    [InlineData(3, M, Cm, "30", "length.factor")]
    [InlineData(3, M, Cm, "3000", "length.factor")]
    [InlineData(400, Cm, M, "40000", "length.wrongWay")]
    [InlineData(400, Cm, M, "40", "length.factor")]
    [InlineData(400, Cm, M, "400", "length.same")]
    [InlineData(400, Cm, M, "7", "length.generic")]
    public void A_wrong_answer_gets_one_code(int a, int b, int c, string text, string code)
    {
        var result = Judge(Question(a, b, c), text);
        Assert.Equal(code, result.Code);
        Assert.Equal(code.EndsWith(".correct", StringComparison.Ordinal), result.Values.ContainsKey("x"));
    }

    [Fact]
    public void The_codes_are_the_registered_ones_and_each_can_be_reached()
    {
        var emitted = Catalog.Validators["length-unit-answer@1"].Emits.ToList();
        Assert.Equal(FeedbackCodes.LengthMisconceptions, emitted);
        var given = new HashSet<string>(StringComparer.Ordinal);
        foreach (var id in new[] { "length-to-smaller", "length-to-larger", "length-both-ways" }.Select(n => $"geometry.length-units.{n}"))
        {
            var definition = Catalog.Definitions[$"{id}@1"];
            var validator = ValidatorRegistry.Default().Get(definition.Validator);
            foreach (var question in QuestionPool.For(definition, GeneratorRegistry.Default()).Questions.Take(200).Select(q => Resolver.Resolve(new InstanceIdentity(id, 1, q.Seed))))
            {
                var (a, b, c) = (question.A, question.B, question.C!.Value);
                var factor = LengthUnits.Factor(b, c);
                var reversed = b > c ? (a % factor == 0 ? a / factor : -1) : (long)a * factor;
                foreach (var v in new[] { a, reversed, b > c ? (long)a * factor * 10 : a / factor * 10, 7 })
                {
                    given.Add(validator.Validate(question, validator.Read(v.ToString(System.Globalization.CultureInfo.InvariantCulture))).Code);
                }
            }
        }

        Assert.Subset(given, emitted.ToHashSet());
    }

    // The working (FR-003).

    [Fact]
    public void The_ladder_marks_the_units_then_the_factor_then_the_answer()
    {
        var steps = Steps(Question(3, M, Cm));
        Assert.Equal(["explain.unitLadder.find", "explain.unitLadder.down", "explain.unitLadder.times"], steps.Select(s => s.Text.Code));
        Assert.Equal([false, false, true], steps.Select(s => s.Reveals));
        Assert.Equal([Km, M, Dm, Cm, Mm], (int[])steps[0].Visual["units"]);
        Assert.Equal([1000, 10, 10, 10], (int[])steps[0].Visual["edges"]);
        Assert.Equal((M, Cm), (Int(steps[0].Visual["from"]), Int(steps[0].Visual["to"])));
        Assert.Equal(("m", "cm"), ((string)steps[0].Text.Values["from"], (string)steps[0].Text.Values["to"]));
        Assert.False(steps[0].Visual.ContainsKey("factor"));
        Assert.Equal(100, Int(steps[1].Visual["factor"]));
        Assert.Equal(300, Int(steps[2].Visual["x"]));
        Assert.All(steps.Take(2), s => Assert.False(s.Visual.ContainsKey("x") || s.Text.Values.ContainsKey("x")));

        var up = Steps(Question(9000, M, Km));
        Assert.Equal(["explain.unitLadder.find", "explain.unitLadder.up", "explain.unitLadder.divided"], up.Select(s => s.Text.Code));
        Assert.Equal((1000, 9), (Int(up[1].Visual["factor"]), Int(up[2].Visual["x"])));
    }

    [Fact]
    public void Questions_the_working_cannot_show_are_refused()
    {
        Assert.Throws<UnsupportedStepsException>(() => Steps(Question(450, Cm, M)));
        Assert.Throws<UnsupportedStepsException>(() => StepModels.ForValues(3, M, "unit-ladder", StepKind.Help, null, null, QuestionForms.LengthUnit)); // no unit asked for
        Assert.Throws<UnsupportedStepsException>(() => StepModels.ForValues(3, Km, "unit-ladder", StepKind.Help, Cm, null, QuestionForms.LengthUnit));
    }

    // Lessons (FR-005).

    [Theory]
    [InlineData(3, M, Cm, true)] // the visual
    [InlineData(300, Cm, M, true)] // the same two lengths the other way round
    [InlineData(3, M, Mm, false)]
    [InlineData(30, Dm, Cm, false)] // the same answer from another length
    public void A_visual_of_the_same_two_lengths_shows_the_answer(int a, int b, int c, bool discloses)
    {
        var visual = new LessonVisual(QuestionForms.LengthUnit, new Dictionary<string, int> { ["a"] = 3, ["b"] = M, ["c"] = Cm });
        var facts = new LessonFacts([], [visual]);
        Assert.Equal(discloses, LessonDisclosure.For(facts, Question(a, b, c)).Discloses);
    }

    [Fact]
    public void A_fixed_question_keeps_its_unit()
    {
        var definition = Catalog.Definitions["geometry.length-units.length-to-smaller@1"] with
        {
            Source = "fixed",
            Generator = null,
            Instance = new InstanceSpec(new Dictionary<string, int> { ["a"] = 3, ["b"] = M, ["c"] = Cm }, new Dictionary<string, System.Text.Json.JsonElement> { ["answer"] = System.Text.Json.JsonDocument.Parse("300").RootElement }),
        };
        Assert.Equal(Cm, QuestionPool.For(definition, GeneratorRegistry.Default()).Questions.Single().C);
        Assert.Equal(Cm, QuestionForms.ThirdNumber(QuestionForms.LengthUnit, definition.Instance!.Prompt));
    }

    [Fact]
    public void The_check_asks_nothing_the_lesson_has_answered()
    {
        foreach (var lang in new[] { "nb", "en" })
        {
            var facts = Catalog.Translation("length-units", lang).Facts;
            Assert.Empty(Catalog.Checks["geometry.length-units.check@1"].Questions
                .Select(q => Resolver.Resolve(new InstanceIdentity(q.Definition, q.Version, Seed.Parse(q.Seed!))))
                .Where(question => LessonDisclosure.For(facts, question).Discloses)
                .Select(question => question.Prompt));
            Assert.True(LessonDisclosure.For(facts, Question(3, M, Cm)).Discloses);
            Assert.True(LessonDisclosure.For(facts, Question(4, M, Mm)).Discloses);
        }
    }
}
