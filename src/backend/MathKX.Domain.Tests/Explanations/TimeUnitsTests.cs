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
/// Units of time (specs/029): the generator, how a question is written, judging an answer, the ladder of the working,
/// and when a lesson shows the answer. A question is the time <c>a</c> in the unit <c>b</c>, written in the unit <c>c</c>,
/// units in seconds.
/// </summary>
public sealed class TimeUnitsTests
{
    private const int S = 1, Min = 60, H = 3600, D = 86_400;

    private static readonly ContentCatalog Catalog = ContentLoader.Load(RepositoryContent.Root);
    private static readonly InstanceResolver Resolver = new(Catalog, GeneratorRegistry.Default(), ValidatorRegistry.Default());

    private static Instance Question(int a, int b, int c) => new(
        new InstanceIdentity("geometry.test", 1, null),
        "geometry.time-units",
        a,
        b,
        new RepresentationRoles(["time-ladder"], ["time-ladder"]),
        null,
        new NamedVersion("time-unit-answer", 1),
        QuestionForms.TimeUnit,
        c);

    private static ValidationResult Judge(Instance question, string text)
    {
        var validator = ValidatorRegistry.Default().Get(question.Validator);
        return validator.Validate(question, validator.Read(text));
    }

    private static IReadOnlyList<StepModel> Steps(Instance question) => StepModels.For(question, "time-ladder", StepKind.Help);

    private static int Int(object value) => Convert.ToInt32(value, System.Globalization.CultureInfo.InvariantCulture);

    // The generator (FR-001, FR-002, FR-006).

    [Theory]
    [InlineData("geometry.time-units.time-to-smaller", 33)]
    [InlineData("geometry.time-units.time-to-larger", 33)]
    [InlineData("geometry.time-units.time-both-ways", 174)]
    public void Each_family_has_its_pool(string id, int size)
    {
        Assert.Equal(size, QuestionPool.For(Catalog.Definitions[$"{id}@1"], GeneratorRegistry.Default()).Questions.Count);
    }

    [Fact]
    public void The_generator_gives_both_units()
    {
        var down = SignedGenerator.TimeUnit().EnumerateOperands(Catalog.Definitions["geometry.time-units.time-to-smaller@1"]);
        Assert.Equal([new Operands(2, Min, S), new Operands(3, Min, S)], down.Take(2));
        Assert.Contains(new Operands(12, D, H), down);
        var up = SignedGenerator.TimeUnit().EnumerateOperands(Catalog.Definitions["geometry.time-units.time-to-larger@1"]);
        Assert.Equal([new Operands(120, S, Min), new Operands(180, S, Min)], up.Take(2));
        Assert.Contains(new Operands(48, H, D), up);
        Assert.All(up, q => Assert.True(q.B < q.C!.Value && q.A % (q.C!.Value / q.B) == 0));
    }

    [Theory]
    [InlineData(3, H, Min, true)]
    [InlineData(180, Min, H, true)]
    [InlineData(4, D, H, true)]
    [InlineData(48, H, D, true)]
    [InlineData(100, H, Min, true)]
    [InlineData(101, H, Min, false)] // more than 100 in the larger unit
    [InlineData(1, H, Min, false)] // 1 hour is 60 minutes, the fact the help states
    [InlineData(90, Min, H, false)] // not a whole number of hours
    [InlineData(3, H, S, false)] // not next to each other
    [InlineData(3, D, Min, false)]
    [InlineData(3, H, 100, false)]
    [InlineData(int.MinValue, H, Min, false)]
    public void Supports_only_the_questions_it_asks(int a, int b, int c, bool supported)
    {
        Assert.Equal(supported, TimeUnits.Supports(a, b, c));
    }

    [Theory]
    [InlineData(3, H, Min, 180)]
    [InlineData(5, Min, S, 300)]
    [InlineData(4, D, H, 96)]
    [InlineData(180, Min, H, 3)]
    [InlineData(240, S, Min, 4)]
    [InlineData(48, H, D, 2)]
    public void Down_the_ladder_multiplies_and_up_divides(int a, int b, int c, int x)
    {
        Assert.Equal(x, TimeUnits.Answer(a, b, c));
        Assert.Equal($"time({a}, {b}, {c})", Question(a, b, c).Prompt);
    }

    // Judging (FR-004).

    [Theory]
    [InlineData(3, H, Min, "180", "time.correct")]
    [InlineData(3, H, Min, "3", "time.same")]
    [InlineData(3, H, Min, "300", "time.decimal")]
    [InlineData(3, H, Min, "30", "time.decimal")]
    [InlineData(60, Min, S, "1", "time.wrongWay")]
    [InlineData(180, Min, H, "10800", "time.wrongWay")]
    [InlineData(180, Min, H, "18", "time.decimal")]
    [InlineData(180, Min, H, "180", "time.same")]
    [InlineData(180, Min, H, "5", "time.generic")]
    public void A_wrong_answer_gets_one_code(int a, int b, int c, string text, string code)
    {
        var result = Judge(Question(a, b, c), text);
        Assert.Equal(code, result.Code);
        Assert.Equal(code.EndsWith(".correct", StringComparison.Ordinal), result.Values.ContainsKey("x"));
    }

    [Fact]
    public void The_codes_are_the_registered_ones_and_each_can_be_reached()
    {
        var emitted = Catalog.Validators["time-unit-answer@1"].Emits.ToList();
        Assert.Equal(FeedbackCodes.TimeMisconceptions, emitted);
        var given = new HashSet<string>(StringComparer.Ordinal);
        foreach (var id in new[] { "time-to-smaller", "time-to-larger", "time-both-ways" }.Select(n => $"geometry.time-units.{n}"))
        {
            var definition = Catalog.Definitions[$"{id}@1"];
            var validator = ValidatorRegistry.Default().Get(definition.Validator);
            foreach (var question in QuestionPool.For(definition, GeneratorRegistry.Default()).Questions.Select(q => Resolver.Resolve(new InstanceIdentity(id, 1, q.Seed))))
            {
                var (a, b, c) = (question.A, question.B, question.C!.Value);
                var factor = TimeUnits.Factor(b, c);
                var reversed = b > c ? (a % factor == 0 ? a / factor : -1) : (long)a * factor;
                foreach (var v in new[] { a, reversed, b > c ? (long)a * 100 : a / 10, 7 })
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
        var steps = Steps(Question(3, H, Min));
        Assert.Equal(["explain.timeLadder.find", "explain.timeLadder.down", "explain.timeLadder.times"], steps.Select(s => s.Text.Code));
        Assert.Equal([false, false, true], steps.Select(s => s.Reveals));
        Assert.Equal([D, H, Min, S], (int[])steps[0].Visual["units"]);
        Assert.Equal([24, 60, 60], (int[])steps[0].Visual["edges"]);
        Assert.Equal((H, Min), (Int(steps[0].Visual["from"]), Int(steps[0].Visual["to"])));
        Assert.Equal(("h", "min"), ((string)steps[0].Text.Values["from"], (string)steps[0].Text.Values["to"]));
        Assert.False(steps[0].Visual.ContainsKey("factor"));
        Assert.Equal(60, Int(steps[1].Visual["factor"]));
        Assert.Equal(180, Int(steps[2].Visual["x"]));
        Assert.All(steps.Take(2), s => Assert.False(s.Visual.ContainsKey("x") || s.Text.Values.ContainsKey("x")));

        var up = Steps(Question(48, H, D));
        Assert.Equal(["explain.timeLadder.find", "explain.timeLadder.up", "explain.timeLadder.divided"], up.Select(s => s.Text.Code));
        Assert.Equal((24, 2), (Int(up[1].Visual["factor"]), Int(up[2].Visual["x"])));
    }

    [Fact]
    public void Questions_the_working_cannot_show_are_refused()
    {
        Assert.Throws<UnsupportedStepsException>(() => Steps(Question(90, Min, H)));
        Assert.Throws<UnsupportedStepsException>(() => StepModels.ForValues(3, H, "time-ladder", StepKind.Help, null, null, QuestionForms.TimeUnit));
        Assert.Throws<UnsupportedStepsException>(() => StepModels.ForValues(3, H, "time-ladder", StepKind.Help, S, null, QuestionForms.TimeUnit));
    }

    // Lessons (FR-005).

    [Theory]
    [InlineData(3, H, Min, true)] // the visual
    [InlineData(180, Min, H, true)] // the same two times the other way round
    [InlineData(3, Min, S, false)]
    public void A_visual_of_the_same_two_times_shows_the_answer(int a, int b, int c, bool discloses)
    {
        var visual = new LessonVisual(QuestionForms.TimeUnit, new Dictionary<string, int> { ["a"] = 3, ["b"] = H, ["c"] = Min });
        var facts = new LessonFacts([], [visual]);
        Assert.Equal(discloses, LessonDisclosure.For(facts, Question(a, b, c)).Discloses);
    }

    [Fact]
    public void A_fixed_question_keeps_its_unit()
    {
        var definition = Catalog.Definitions["geometry.time-units.time-to-smaller@1"] with
        {
            Source = "fixed",
            Generator = null,
            Instance = new InstanceSpec(new Dictionary<string, int> { ["a"] = 3, ["b"] = H, ["c"] = Min }, new Dictionary<string, System.Text.Json.JsonElement> { ["answer"] = System.Text.Json.JsonDocument.Parse("180").RootElement }),
        };
        Assert.Equal(Min, QuestionPool.For(definition, GeneratorRegistry.Default()).Questions.Single().C);
        Assert.Equal(Min, QuestionForms.ThirdNumber(QuestionForms.TimeUnit, definition.Instance!.Prompt));
    }

    [Fact]
    public void The_check_asks_nothing_the_lesson_has_answered()
    {
        foreach (var lang in new[] { "nb", "en" })
        {
            var facts = Catalog.Translation("time-units", lang).Facts;
            Assert.Empty(Catalog.Checks["geometry.time-units.check@1"].Questions
                .Select(q => Resolver.Resolve(new InstanceIdentity(q.Definition, q.Version, Seed.Parse(q.Seed!))))
                .Where(question => LessonDisclosure.For(facts, question).Discloses)
                .Select(question => question.Prompt));
            Assert.True(LessonDisclosure.For(facts, Question(3, H, Min)).Discloses);
            Assert.True(LessonDisclosure.For(facts, Question(2, D, H)).Discloses);
        }
    }
}
