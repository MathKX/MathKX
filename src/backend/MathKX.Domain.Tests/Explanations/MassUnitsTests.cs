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
/// Units of mass (specs/031): the generator, how a question is written, judging an answer, the ladder of the working,
/// and when a lesson shows the answer. A question is the mass <c>a</c> in the unit <c>b</c>, written in the unit
/// <c>c</c>, units in grams.
/// </summary>
public sealed class MassUnitsTests
{
    private const int G = 1, Hg = 100, Kg = 1000, T = 1_000_000;

    private static readonly ContentCatalog Catalog = ContentLoader.Load(RepositoryContent.Root);
    private static readonly InstanceResolver Resolver = new(Catalog, GeneratorRegistry.Default(), ValidatorRegistry.Default());

    private static Instance Question(int a, int b, int c) => new(
        new InstanceIdentity("geometry.test", 1, null),
        "geometry.mass-units",
        a,
        b,
        new RepresentationRoles(["mass-ladder"], ["mass-ladder"]),
        null,
        new NamedVersion("mass-unit-answer", 1),
        QuestionForms.MassUnit,
        c);

    private static ValidationResult Judge(Instance question, string text)
    {
        var validator = ValidatorRegistry.Default().Get(question.Validator);
        return validator.Validate(question, validator.Read(text));
    }

    private static IReadOnlyList<StepModel> Steps(Instance question) => StepModels.For(question, "mass-ladder", StepKind.Help);

    private static int Int(object value) => Convert.ToInt32(value, System.Globalization.CultureInfo.InvariantCulture);

    // The generator (FR-001, FR-002, FR-006).

    [Theory]
    [InlineData("geometry.mass-units.mass-to-smaller", 57)]
    [InlineData("geometry.mass-units.mass-to-larger", 57)]
    [InlineData("geometry.mass-units.mass-both-ways", 232)]
    public void Each_family_has_its_pool(string id, int size)
    {
        Assert.Equal(size, QuestionPool.For(Catalog.Definitions[$"{id}@1"], GeneratorRegistry.Default()).Questions.Count);
    }

    [Fact]
    public void The_generator_gives_both_units()
    {
        var down = SignedGenerator.MassUnit().EnumerateOperands(Catalog.Definitions["geometry.mass-units.mass-to-smaller@1"]);
        Assert.Equal([new Operands(2, Hg, G), new Operands(3, Hg, G)], down.Take(2));
        Assert.All(down, q => Assert.True(q.B > q.C!.Value && q.B <= Kg));
        var up = SignedGenerator.MassUnit().EnumerateOperands(Catalog.Definitions["geometry.mass-units.mass-to-larger@1"]);
        Assert.Equal([new Operands(200, G, Hg), new Operands(300, G, Hg)], up.Take(2));
        Assert.All(up, q => Assert.True(q.B < q.C!.Value && q.A % (q.C!.Value / q.B) == 0));
        var both = SignedGenerator.MassUnit().EnumerateOperands(Catalog.Definitions["geometry.mass-units.mass-both-ways@1"]);
        Assert.Contains(new Operands(7, T, Kg), both);
        Assert.Contains(new Operands(7000, Kg, T), both);
        Assert.DoesNotContain(both, q => q.B == 10 || q.C == 10); // no step of 10 grams
        Assert.DoesNotContain(both, q => q.B == T && q.C != Kg || q.C == T && q.B != Kg); // a tonne goes to kilograms only
    }

    [Theory]
    [InlineData(3, Kg, Hg, true)]
    [InlineData(400, G, Hg, true)]
    [InlineData(5, T, Kg, true)]
    [InlineData(1000, Kg, G, true)]
    [InlineData(1001, Kg, G, false)] // more than 1000 in the larger unit
    [InlineData(455, Hg, Kg, false)] // not a whole number of kilograms
    [InlineData(3, Kg, 10, false)] // no unit of 10 grams here
    [InlineData(3, T, Hg, false)] // 10 000 apart
    [InlineData(1, Kg, Hg, false)] // 1 kg is 10 hg, the fact the ladder states
    [InlineData(int.MinValue, Kg, G, false)]
    public void Supports_only_the_questions_it_asks(int a, int b, int c, bool supported)
    {
        Assert.Equal(supported, MassUnits.Supports(a, b, c));
    }

    [Theory]
    [InlineData(3, Kg, Hg, 30)]
    [InlineData(4, Hg, G, 400)]
    [InlineData(70, Hg, Kg, 7)]
    [InlineData(5, T, Kg, 5000)]
    public void Down_the_ladder_multiplies_and_up_divides(int a, int b, int c, int x)
    {
        Assert.Equal(x, MassUnits.Answer(a, b, c));
        Assert.Equal($"mass({a}, {b}, {c})", Question(a, b, c).Prompt);
    }

    // Judging (FR-004).

    [Theory]
    [InlineData(3, Kg, Hg, "30", "mass.correct")]
    [InlineData(3, Kg, Hg, "3", "mass.same")]
    [InlineData(30, Kg, Hg, "3", "mass.wrongWay")]
    [InlineData(3, Kg, Hg, "300", "mass.factor")] // 100, as from hg to g
    [InlineData(3, Kg, Hg, "3000", "mass.factor")] // 1000, as from kg to g
    [InlineData(400, G, Hg, "40", "mass.factor")]
    [InlineData(400, G, Hg, "40000", "mass.wrongWay")]
    [InlineData(400, G, Hg, "7", "mass.generic")]
    public void A_wrong_answer_gets_one_code(int a, int b, int c, string text, string code)
    {
        var result = Judge(Question(a, b, c), text);
        Assert.Equal(code, result.Code);
        Assert.Equal(code.EndsWith(".correct", StringComparison.Ordinal), result.Values.ContainsKey("x"));
    }

    [Fact]
    public void The_codes_are_the_registered_ones_and_each_can_be_reached()
    {
        var emitted = Catalog.Validators["mass-unit-answer@1"].Emits.ToList();
        Assert.Equal(FeedbackCodes.MassMisconceptions, emitted);
        var given = new HashSet<string>(StringComparer.Ordinal);
        foreach (var id in new[] { "mass-to-smaller", "mass-to-larger", "mass-both-ways" }.Select(n => $"geometry.mass-units.{n}"))
        {
            var definition = Catalog.Definitions[$"{id}@1"];
            var validator = ValidatorRegistry.Default().Get(definition.Validator);
            foreach (var question in QuestionPool.For(definition, GeneratorRegistry.Default()).Questions.Take(200).Select(q => Resolver.Resolve(new InstanceIdentity(id, 1, q.Seed))))
            {
                var (a, b, c) = (question.A, question.B, question.C!.Value);
                var factor = MassUnits.Factor(b, c);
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
        var steps = Steps(Question(3, Kg, Hg));
        Assert.Equal(["explain.unitLadder.find", "explain.unitLadder.down", "explain.unitLadder.times"], steps.Select(s => s.Text.Code));
        Assert.Equal([false, false, true], steps.Select(s => s.Reveals));
        Assert.Equal([T, Kg, Hg, G], (int[])steps[0].Visual["units"]);
        Assert.Equal([1000, 10, 100], (int[])steps[0].Visual["edges"]);
        Assert.Equal(("kg", "hg"), ((string)steps[0].Text.Values["from"], (string)steps[0].Text.Values["to"]));
        Assert.False(steps[0].Visual.ContainsKey("factor"));
        Assert.Equal(10, Int(steps[1].Visual["factor"]));
        Assert.Equal(30, Int(steps[2].Visual["x"]));
        Assert.All(steps.Take(2), s => Assert.False(s.Visual.ContainsKey("x") || s.Text.Values.ContainsKey("x")));

        var up = Steps(Question(6000, G, Kg));
        Assert.Equal(["explain.unitLadder.find", "explain.unitLadder.up", "explain.unitLadder.divided"], up.Select(s => s.Text.Code));
        Assert.Equal((1000, 6), (Int(up[1].Visual["factor"]), Int(up[2].Visual["x"])));
    }

    [Fact]
    public void Questions_the_working_cannot_show_are_refused()
    {
        Assert.Throws<UnsupportedStepsException>(() => Steps(Question(455, Hg, Kg)));
        Assert.Throws<UnsupportedStepsException>(() => StepModels.ForValues(3, Kg, "mass-ladder", StepKind.Help, null, null, QuestionForms.MassUnit));
        Assert.Throws<UnsupportedStepsException>(() => StepModels.ForValues(3, Kg, "mass-ladder", StepKind.Help, 10, null, QuestionForms.MassUnit));
    }

    // Lessons (FR-005).

    [Theory]
    [InlineData(3, Kg, Hg, true)] // the visual
    [InlineData(30, Hg, Kg, true)] // the same two masses the other way round
    [InlineData(3, Kg, G, false)]
    public void A_visual_of_the_same_two_masses_shows_the_answer(int a, int b, int c, bool discloses)
    {
        var visual = new LessonVisual(QuestionForms.MassUnit, new Dictionary<string, int> { ["a"] = 3, ["b"] = Kg, ["c"] = Hg });
        var facts = new LessonFacts([], [visual]);
        Assert.Equal(discloses, LessonDisclosure.For(facts, Question(a, b, c)).Discloses);
    }

    [Fact]
    public void A_fixed_question_keeps_its_unit()
    {
        var definition = Catalog.Definitions["geometry.mass-units.mass-to-smaller@1"] with
        {
            Source = "fixed",
            Generator = null,
            Instance = new InstanceSpec(new Dictionary<string, int> { ["a"] = 3, ["b"] = Kg, ["c"] = Hg }, new Dictionary<string, System.Text.Json.JsonElement> { ["answer"] = System.Text.Json.JsonDocument.Parse("30").RootElement }),
        };
        Assert.Equal(Hg, QuestionPool.For(definition, GeneratorRegistry.Default()).Questions.Single().C);
        Assert.Equal(Hg, QuestionForms.ThirdNumber(QuestionForms.MassUnit, definition.Instance!.Prompt));
    }

    [Fact]
    public void The_check_asks_nothing_the_lesson_has_answered()
    {
        foreach (var lang in new[] { "nb", "en" })
        {
            var facts = Catalog.Translation("mass-units", lang).Facts;
            Assert.Empty(Catalog.Checks["geometry.mass-units.check@1"].Questions
                .Select(q => Resolver.Resolve(new InstanceIdentity(q.Definition, q.Version, Seed.Parse(q.Seed!))))
                .Where(question => LessonDisclosure.For(facts, question).Discloses)
                .Select(question => question.Prompt));
            Assert.True(LessonDisclosure.For(facts, Question(3, Kg, Hg)).Discloses);
            Assert.True(LessonDisclosure.For(facts, Question(500, G, Hg)).Discloses);
        }
    }
}
