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
/// Units of volume (specs/030): the generator, how a question is written, judging an answer, the ladder of the working,
/// and when a lesson shows the answer. A question is the volume <c>a</c> in the unit <c>b</c>, written in the unit
/// <c>c</c>, units in millilitres.
/// </summary>
public sealed class VolumeUnitsTests
{
    private const int Ml = 1, Cl = 10, Dl = 100, L = 1000;

    private static readonly ContentCatalog Catalog = ContentLoader.Load(RepositoryContent.Root);
    private static readonly InstanceResolver Resolver = new(Catalog, GeneratorRegistry.Default(), ValidatorRegistry.Default());

    private static Instance Question(int a, int b, int c) => new(
        new InstanceIdentity("geometry.test", 1, null),
        "geometry.volume-units",
        a,
        b,
        new RepresentationRoles(["volume-ladder"], ["volume-ladder"]),
        null,
        new NamedVersion("volume-unit-answer", 1),
        QuestionForms.VolumeUnit,
        c);

    private static ValidationResult Judge(Instance question, string text)
    {
        var validator = ValidatorRegistry.Default().Get(question.Validator);
        return validator.Validate(question, validator.Read(text));
    }

    private static IReadOnlyList<StepModel> Steps(Instance question) => StepModels.For(question, "volume-ladder", StepKind.Help);

    private static int Int(object value) => Convert.ToInt32(value, System.Globalization.CultureInfo.InvariantCulture);

    // The generator (FR-001, FR-002, FR-006).

    [Theory]
    [InlineData("geometry.volume-units.volume-to-smaller", 114)]
    [InlineData("geometry.volume-units.volume-to-larger", 114)]
    [InlineData("geometry.volume-units.volume-both-ways", 588)]
    public void Each_family_has_its_pool(string id, int size)
    {
        Assert.Equal(size, QuestionPool.For(Catalog.Definitions[$"{id}@1"], GeneratorRegistry.Default()).Questions.Count);
    }

    [Fact]
    public void The_generator_gives_both_units()
    {
        var down = SignedGenerator.VolumeUnit().EnumerateOperands(Catalog.Definitions["geometry.volume-units.volume-to-smaller@1"]);
        Assert.Equal([new Operands(2, Cl, Ml), new Operands(3, Cl, Ml)], down.Take(2));
        Assert.All(down, q => Assert.True(q.B > q.C!.Value && q.B <= L));
        var up = SignedGenerator.VolumeUnit().EnumerateOperands(Catalog.Definitions["geometry.volume-units.volume-to-larger@1"]);
        Assert.Equal([new Operands(20, Ml, Cl), new Operands(30, Ml, Cl)], up.Take(2));
        Assert.All(up, q => Assert.True(q.B < q.C!.Value && q.A % (q.C!.Value / q.B) == 0));
        Assert.Contains(new Operands(20_000, Ml, L), up);
    }

    [Theory]
    [InlineData(3, L, Dl, true)]
    [InlineData(400, Cl, L, true)]
    [InlineData(1000, L, Ml, true)]
    [InlineData(1001, L, Ml, false)] // more than 1000 in the larger unit
    [InlineData(450, Cl, L, false)] // not a whole number of litres
    [InlineData(3, 1_000_000, L, false)] // no such unit of volume
    [InlineData(3, L, L, false)]
    [InlineData(1, L, Dl, false)] // 1 l is 10 dl, the fact the ladder states
    [InlineData(int.MinValue, L, Dl, false)]
    public void Supports_only_the_questions_it_asks(int a, int b, int c, bool supported)
    {
        Assert.Equal(supported, VolumeUnits.Supports(a, b, c));
    }

    [Theory]
    [InlineData(3, L, Dl, 30)]
    [InlineData(4, Dl, Ml, 400)]
    [InlineData(30, Cl, Dl, 3)]
    [InlineData(5000, Ml, L, 5)]
    public void Down_the_ladder_multiplies_and_up_divides(int a, int b, int c, int x)
    {
        Assert.Equal(x, VolumeUnits.Answer(a, b, c));
        Assert.Equal($"volume({a}, {b}, {c})", Question(a, b, c).Prompt);
    }

    // Judging (FR-004).

    [Theory]
    [InlineData(3, L, Dl, "30", "volume.correct")]
    [InlineData(3, L, Dl, "3", "volume.same")]
    [InlineData(30, L, Dl, "3", "volume.wrongWay")]
    [InlineData(3, L, Dl, "300", "volume.factor")]
    [InlineData(5000, Ml, L, "50", "volume.factor")]
    [InlineData(5000, Ml, L, "5000000", "volume.wrongWay")]
    [InlineData(5000, Ml, L, "7", "volume.generic")]
    public void A_wrong_answer_gets_one_code(int a, int b, int c, string text, string code)
    {
        var result = Judge(Question(a, b, c), text);
        Assert.Equal(code, result.Code);
        Assert.Equal(code.EndsWith(".correct", StringComparison.Ordinal), result.Values.ContainsKey("x"));
    }

    [Fact]
    public void The_codes_are_the_registered_ones_and_each_can_be_reached()
    {
        var emitted = Catalog.Validators["volume-unit-answer@1"].Emits.ToList();
        Assert.Equal(FeedbackCodes.VolumeMisconceptions, emitted);
        var given = new HashSet<string>(StringComparer.Ordinal);
        foreach (var id in new[] { "volume-to-smaller", "volume-to-larger", "volume-both-ways" }.Select(n => $"geometry.volume-units.{n}"))
        {
            var definition = Catalog.Definitions[$"{id}@1"];
            var validator = ValidatorRegistry.Default().Get(definition.Validator);
            foreach (var question in QuestionPool.For(definition, GeneratorRegistry.Default()).Questions.Take(200).Select(q => Resolver.Resolve(new InstanceIdentity(id, 1, q.Seed))))
            {
                var (a, b, c) = (question.A, question.B, question.C!.Value);
                var factor = VolumeUnits.Factor(b, c);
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
        var steps = Steps(Question(3, L, Dl));
        Assert.Equal(["explain.unitLadder.find", "explain.unitLadder.down", "explain.unitLadder.times"], steps.Select(s => s.Text.Code));
        Assert.Equal([false, false, true], steps.Select(s => s.Reveals));
        Assert.Equal([L, Dl, Cl, Ml], (int[])steps[0].Visual["units"]);
        Assert.Equal([10, 10, 10], (int[])steps[0].Visual["edges"]);
        Assert.Equal(("l", "dl"), ((string)steps[0].Text.Values["from"], (string)steps[0].Text.Values["to"]));
        Assert.False(steps[0].Visual.ContainsKey("factor"));
        Assert.Equal(10, Int(steps[1].Visual["factor"]));
        Assert.Equal(30, Int(steps[2].Visual["x"]));
        Assert.All(steps.Take(2), s => Assert.False(s.Visual.ContainsKey("x") || s.Text.Values.ContainsKey("x")));

        var up = Steps(Question(5000, Ml, L));
        Assert.Equal(["explain.unitLadder.find", "explain.unitLadder.up", "explain.unitLadder.divided"], up.Select(s => s.Text.Code));
        Assert.Equal((1000, 5), (Int(up[1].Visual["factor"]), Int(up[2].Visual["x"])));
    }

    [Fact]
    public void Questions_the_working_cannot_show_are_refused()
    {
        Assert.Throws<UnsupportedStepsException>(() => Steps(Question(450, Cl, L)));
        Assert.Throws<UnsupportedStepsException>(() => StepModels.ForValues(3, L, "volume-ladder", StepKind.Help, null, null, QuestionForms.VolumeUnit));
        Assert.Throws<UnsupportedStepsException>(() => StepModels.ForValues(3, 1_000_000, "volume-ladder", StepKind.Help, L, null, QuestionForms.VolumeUnit));
    }

    // Lessons (FR-005).

    [Theory]
    [InlineData(2, L, Dl, true)] // the visual
    [InlineData(20, Dl, L, true)] // the same two volumes the other way round
    [InlineData(2, L, Cl, false)]
    public void A_visual_of_the_same_two_volumes_shows_the_answer(int a, int b, int c, bool discloses)
    {
        var visual = new LessonVisual(QuestionForms.VolumeUnit, new Dictionary<string, int> { ["a"] = 2, ["b"] = L, ["c"] = Dl });
        var facts = new LessonFacts([], [visual]);
        Assert.Equal(discloses, LessonDisclosure.For(facts, Question(a, b, c)).Discloses);
    }

    [Fact]
    public void A_fixed_question_keeps_its_unit()
    {
        var definition = Catalog.Definitions["geometry.volume-units.volume-to-smaller@1"] with
        {
            Source = "fixed",
            Generator = null,
            Instance = new InstanceSpec(new Dictionary<string, int> { ["a"] = 3, ["b"] = L, ["c"] = Dl }, new Dictionary<string, System.Text.Json.JsonElement> { ["answer"] = System.Text.Json.JsonDocument.Parse("30").RootElement }),
        };
        Assert.Equal(Dl, QuestionPool.For(definition, GeneratorRegistry.Default()).Questions.Single().C);
        Assert.Equal(Dl, QuestionForms.ThirdNumber(QuestionForms.VolumeUnit, definition.Instance!.Prompt));
    }

    [Fact]
    public void The_check_asks_nothing_the_lesson_has_answered()
    {
        foreach (var lang in new[] { "nb", "en" })
        {
            var facts = Catalog.Translation("volume-units", lang).Facts;
            Assert.Empty(Catalog.Checks["geometry.volume-units.check@1"].Questions
                .Select(q => Resolver.Resolve(new InstanceIdentity(q.Definition, q.Version, Seed.Parse(q.Seed!))))
                .Where(question => LessonDisclosure.For(facts, question).Discloses)
                .Select(question => question.Prompt));
            Assert.True(LessonDisclosure.For(facts, Question(2, L, Dl)).Discloses);
            Assert.True(LessonDisclosure.For(facts, Question(300, Ml, Dl)).Discloses);
        }
    }
}
