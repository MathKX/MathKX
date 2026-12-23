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
/// The distance from a speed and a time (specs/052): the generator, how a question is written, judging an answer, the
/// road in the working, and when a lesson shows the answer. A question has a car drive at <c>a</c> km/h for <c>b</c>
/// hours and asks how far it goes.
/// </summary>
public sealed class DistanceTests
{
    private static readonly ContentCatalog Catalog = ContentLoader.Load(RepositoryContent.Root);
    private static readonly InstanceResolver Resolver = new(Catalog, GeneratorRegistry.Default(), ValidatorRegistry.Default());

    private static Instance Question(int a, int b) => new(
        new InstanceIdentity("numbers.test", 1, null),
        "numbers.speed-distance",
        a,
        b,
        new RepresentationRoles(["distance-bar"], ["distance-bar"]),
        null,
        new NamedVersion("distance-answer", 1),
        QuestionForms.Distance);

    private static ValidationResult Judge(Instance question, string text)
    {
        var validator = ValidatorRegistry.Default().Get(question.Validator);
        return validator.Validate(question, validator.Read(text));
    }

    private static IReadOnlyList<StepModel> Steps(Instance question) => StepModels.For(question, "distance-bar", StepKind.Help);

    private static int Int(object value) => Convert.ToInt32(value, System.Globalization.CultureInfo.InvariantCulture);

    // The generator (FR-001, FR-002, FR-006).

    [Theory]
    [InlineData("numbers.speed-distance.distance-small", 27)]
    [InlineData("numbers.speed-distance.distance-medium", 75)]
    [InlineData("numbers.speed-distance.distance-large", 60)]
    public void Each_family_has_its_pool(string id, int size)
    {
        Assert.Equal(size, QuestionPool.For(Catalog.Definitions[$"{id}@1"], GeneratorRegistry.Default()).Questions.Count);
    }

    [Fact]
    public void The_generator_gives_a_speed_and_hours()
    {
        var small = SignedGenerator.Distance().EnumerateOperands(Catalog.Definitions["numbers.speed-distance.distance-small@1"]);
        Assert.Equal([new Operands(20, 2), new Operands(20, 3)], small.Take(2));
        Assert.All(small, q => Assert.True(Distance.Supports(q.A, q.B)));
    }

    [Theory]
    [InlineData(60, 3, 180)]
    [InlineData(45, 2, 90)]
    [InlineData(20, 2, 40)]
    [InlineData(120, 6, 720)]
    public void The_distance_is_the_speed_times_the_hours(int a, int b, int x)
    {
        Assert.Equal(x, Distance.Answer(a, b));
        Assert.Equal($"distance({a}, {b})", Question(a, b).Prompt);
    }

    [Theory]
    [InlineData(62, 3)] // not fives of km/h
    [InlineData(15, 3)] // slower than 20 km/h
    [InlineData(125, 3)] // faster than 120 km/h
    [InlineData(60, 1)] // one hour: the distance is the speed
    [InlineData(60, 0)]
    [InlineData(60, 7)] // more than 6 hours: the parts would not keep their kilometres apart on a phone
    public void It_asks_only_fives_of_km_h_and_two_to_six_hours(int a, int b)
    {
        Assert.False(Distance.Supports(a, b));
    }

    [Fact]
    public void No_number_the_working_shows_before_its_last_step_is_the_answer()
    {
        // The working shows the speed, the hours, and the marks 0 to b; the distance is larger than all of them.
        for (var a = Distance.MinSpeed; a <= Distance.MaxSpeed; a++)
        {
            for (var b = 0; b <= 10; b++)
            {
                if (Distance.Supports(a, b))
                {
                    Assert.True(Distance.Answer(a, b) > Math.Max(a, b));
                }
            }
        }
    }

    // Judging (FR-001).

    [Theory]
    [InlineData(60, 3, "180", "distance.correct")]
    [InlineData(60, 3, "63", "distance.added")]
    [InlineData(60, 3, "60", "distance.speed")]
    [InlineData(60, 3, "20", "distance.divided")]
    [InlineData(60, 3, "181", "distance.generic")]
    [InlineData(45, 2, "22", "distance.generic")] // 45 is not shared by 2 in whole kilometres
    [InlineData(60, 3, "180 km", "distance.correct")]
    [InlineData(60, 3, "180 km.", "distance.correct")]
    [InlineData(60, 3, "180 kilometer", "distance.correct")]
    [InlineData(60, 3, "180 kilometres", "distance.correct")]
    [InlineData(60, 3, "180 kr", "invalid.notAnInteger")]
    public void A_wrong_answer_gets_one_code(int a, int b, string text, string code)
    {
        var result = Judge(Question(a, b), text);
        Assert.Equal(code, result.Code);
        Assert.Equal(code.EndsWith(".correct", StringComparison.Ordinal), result.Values.ContainsKey("x"));
    }

    [Fact]
    public void The_codes_are_the_registered_ones_and_each_can_be_reached()
    {
        var emitted = Catalog.Validators["distance-answer@1"].Emits.ToList();
        Assert.Equal(FeedbackCodes.DistanceMisconceptions, emitted);
        var given = new HashSet<string>(StringComparer.Ordinal);
        foreach (var id in new[] { "distance-small", "distance-medium", "distance-large" }.Select(n => $"numbers.speed-distance.{n}"))
        {
            var definition = Catalog.Definitions[$"{id}@1"];
            var validator = ValidatorRegistry.Default().Get(definition.Validator);
            foreach (var question in QuestionPool.For(definition, GeneratorRegistry.Default()).Questions.Select(q => Resolver.Resolve(new InstanceIdentity(id, 1, q.Seed))))
            {
                var (a, b) = (question.A, question.B);
                foreach (var v in new[] { a + b, a, a / b, -1 })
                {
                    given.Add(validator.Validate(question, validator.Read(v.ToString(System.Globalization.CultureInfo.InvariantCulture))).Code);
                }
            }
        }

        Assert.Subset(given, emitted.ToHashSet());
    }

    // The working (FR-003).

    [Fact]
    public void The_working_cuts_the_road_into_hours_and_names_the_distance_last()
    {
        var steps = Steps(Question(60, 3));
        Assert.Equal(["explain.distance.start", "explain.distance.each", "explain.distance.solved"], steps.Select(s => s.Text.Code));
        Assert.Equal([false, false, true], steps.Select(s => s.Reveals));
        Assert.All(steps, s => Assert.Equal((60, 3), (Int(s.Visual["speed"]), Int(s.Visual["hours"]))));
        Assert.False(steps[0].Visual.ContainsKey("km"));
        Assert.Equal(60, Int(steps[1].Visual["km"]));
        Assert.Equal(180, Int(steps[2].Visual["x"]));
        Assert.All(steps.Take(2), s => Assert.DoesNotContain(s.Text.Values.Values.Concat(s.Visual.Values), v => Equals(v, 180)));
    }

    [Fact]
    public void Questions_the_working_cannot_show_are_refused()
    {
        Assert.Throws<UnsupportedStepsException>(() => Steps(Question(62, 3)));
        Assert.Throws<UnsupportedStepsException>(() => StepModels.ForValues(60, 1, "distance-bar", StepKind.Help, null, null, QuestionForms.Distance));
        // It reads a and b only, so a third number would be ignored.
        Assert.Throws<UnsupportedStepsException>(() => StepModels.ForValues(60, 3, "distance-bar", StepKind.Help, 3, null, QuestionForms.Distance));
    }

    // Lessons (FR-005).

    [Theory]
    [InlineData(60, 3, true)] // the visual
    [InlineData(60, 4, false)]
    [InlineData(45, 3, false)]
    public void A_visual_of_the_same_question_shows_the_answer(int a, int b, bool discloses)
    {
        var visual = new LessonVisual(QuestionForms.Distance, new Dictionary<string, int> { ["a"] = 60, ["b"] = 3 });
        Assert.Equal(discloses, LessonDisclosure.For(new LessonFacts([], [visual]), Question(a, b)).Discloses);
    }

    [Fact]
    public void A_visual_of_another_form_with_the_same_numbers_does_not()
    {
        var visual = new LessonVisual("groups-of", new Dictionary<string, int> { ["a"] = 60, ["b"] = 3 });
        Assert.False(LessonDisclosure.For(new LessonFacts([], [visual]), Question(60, 3)).Discloses);
    }

    [Theory]
    [InlineData(new[] { "60 \\cdot 3 = 180" }, true)]
    [InlineData(new[] { "3 \\cdot 60 = 180" }, true)]
    [InlineData(new[] { "60 \\times 3 = 180" }, true)]
    [InlineData(new[] { "60 × 3 = 180" }, true)]
    [InlineData(new[] { "60 + 60 + 60 = 180" }, true)]
    [InlineData(new[] { "60 \\cdot 3" }, false)] // without the result
    [InlineData(new[] { "60 + 60 = 120" }, false)] // two hours, not three
    [InlineData(new[] { "180 ÷ 3 = 60" }, true)] // the same drive, with its distance (specs/080)
    public void The_distance_written_with_its_result_shows_it(string[] written, bool discloses)
    {
        var facts = new LessonFacts([.. written.Select(w => new LessonExpression(w))], []);
        Assert.Equal(discloses, LessonDisclosure.For(facts, Question(60, 3)).Discloses);
    }

    [Fact]
    public void The_check_asks_nothing_the_lesson_has_answered()
    {
        foreach (var lang in new[] { "nb", "en" })
        {
            var facts = Catalog.Translation("distance", lang).Facts;
            Assert.Empty(Catalog.Checks["numbers.speed-distance.check@1"].Questions
                .Select(q => Resolver.Resolve(new InstanceIdentity(q.Definition, q.Version, Seed.Parse(q.Seed!))))
                .Where(question => LessonDisclosure.For(facts, question).Discloses)
                .Select(question => question.Prompt));
            Assert.True(LessonDisclosure.For(facts, Question(60, 3)).Discloses);
            Assert.True(LessonDisclosure.For(facts, Question(45, 2)).Discloses);
        }
    }
}
