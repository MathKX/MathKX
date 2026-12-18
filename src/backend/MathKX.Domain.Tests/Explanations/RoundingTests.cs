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
/// Rounding (specs/026): the generator, how a question is written, judging an answer, the number line of the working,
/// and when a lesson shows the answer. A question is <c>a</c> rounded to the nearest <c>b</c>, ten or hundred.
/// </summary>
public sealed class RoundingTests
{
    private static readonly ContentCatalog Catalog = ContentLoader.Load(RepositoryContent.Root);
    private static readonly InstanceResolver Resolver = new(Catalog, GeneratorRegistry.Default(), ValidatorRegistry.Default());

    private static Instance Question(int a, int b) => new(
        new InstanceIdentity("numbers.test", 1, null),
        "numbers.rounding",
        a,
        b,
        new RepresentationRoles(["rounding-line"], ["rounding-line"]),
        null,
        new NamedVersion("round-answer", 1),
        QuestionForms.Round);

    private static ValidationResult Judge(Instance question, string text)
    {
        var validator = ValidatorRegistry.Default().Get(question.Validator);
        return validator.Validate(question, validator.Read(text));
    }

    private static IReadOnlyList<StepModel> Steps(Instance question) => StepModels.For(question, "rounding-line", StepKind.Help);

    private static int Int(object value) => Convert.ToInt32(value, System.Globalization.CultureInfo.InvariantCulture);

    // The generator (FR-001, FR-002, FR-006).

    [Theory]
    [InlineData("numbers.rounding.round-to-ten-small", 81)]
    [InlineData("numbers.rounding.round-to-ten", 810)]
    [InlineData("numbers.rounding.round-to-hundred", 891)]
    public void Each_family_has_its_pool(string id, int size)
    {
        Assert.Equal(size, QuestionPool.For(Catalog.Definitions[$"{id}@1"], GeneratorRegistry.Default()).Questions.Count);
    }

    [Fact]
    public void The_generator_enumerates_the_place_then_the_number()
    {
        var questions = SignedGenerator.Round().EnumerateOperands(Catalog.Definitions["numbers.rounding.round-to-ten-small@1"]);
        Assert.Equal([new Operands(11, 10), new Operands(12, 10)], questions.Take(2));
        Assert.DoesNotContain(new Operands(20, 10), questions); // nothing to round
    }

    [Theory]
    [InlineData(347, 10, true)]
    [InlineData(347, 100, true)]
    [InlineData(999, 10, true)] // the largest: 1000
    [InlineData(340, 10, false)] // already a multiple of ten
    [InlineData(300, 100, false)]
    [InlineData(7, 10, false)] // below the place
    [InlineData(47, 100, false)]
    [InlineData(1001, 10, false)]
    [InlineData(347, 1000, false)]
    [InlineData(347, 5, false)]
    [InlineData(int.MinValue, 10, false)]
    public void Supports_only_the_questions_it_asks(int a, int b, bool supported)
    {
        Assert.Equal(supported, Rounding.Supports(a, b));
    }

    [Theory]
    [InlineData(347, 10, 350)]
    [InlineData(343, 10, 340)]
    [InlineData(345, 10, 350)] // halfway rounds up
    [InlineData(347, 100, 300)]
    [InlineData(350, 100, 400)]
    [InlineData(999, 10, 1000)]
    public void Halfway_rounds_up(int a, int b, int x)
    {
        Assert.Equal(x, Rounding.Round(a, b));
        Assert.Equal($"round({a}, {b})", Question(a, b).Prompt);
    }

    // Judging (FR-004).

    [Theory]
    [InlineData(347, 10, "350", "round.correct")]
    [InlineData(347, 10, "340", "round.wrongWay")]
    [InlineData(345, 10, "340", "round.half")]
    [InlineData(347, 10, "300", "round.place")]
    [InlineData(347, 100, "350", "round.place")]
    [InlineData(349, 100, "400", "round.chained")] // 349 to 350 to 400
    [InlineData(343, 100, "400", "round.wrongWay")]
    [InlineData(347, 10, "347", "round.generic")]
    public void A_wrong_answer_gets_one_code(int a, int b, string text, string code)
    {
        var result = Judge(Question(a, b), text);
        Assert.Equal(code, result.Code);
        Assert.Equal(code.EndsWith(".correct", StringComparison.Ordinal), result.Values.ContainsKey("x"));
    }

    [Fact]
    public void The_codes_are_the_registered_ones_and_each_can_be_reached()
    {
        var emitted = Catalog.Validators["round-answer@1"].Emits.ToList();
        Assert.Equal(FeedbackCodes.RoundMisconceptions, emitted);
        var given = new HashSet<string>(StringComparer.Ordinal);
        foreach (var id in new[] { "round-to-ten-small", "round-to-ten", "round-to-hundred" }.Select(n => $"numbers.rounding.{n}"))
        {
            var definition = Catalog.Definitions[$"{id}@1"];
            var validator = ValidatorRegistry.Default().Get(definition.Validator);
            foreach (var question in QuestionPool.For(definition, GeneratorRegistry.Default()).Questions.Select(q => Resolver.Resolve(new InstanceIdentity(id, 1, q.Seed))))
            {
                var (a, b) = (question.A, question.B);
                foreach (var v in new[] { 0, Rounding.Lower(a, b), Rounding.Upper(a, b), Rounding.Round(a, b == 10 ? 100 : 10), Rounding.Round(Rounding.Round(a, 10), 100) })
                {
                    given.Add(validator.Validate(question, validator.Read(v.ToString(System.Globalization.CultureInfo.InvariantCulture))).Code);
                }
            }
        }

        Assert.Subset(given, emitted.ToHashSet());
    }

    // The working (FR-003).

    [Theory]
    [InlineData(347, 10, 340, 350, 345, 350, "explain.roundingLine.up")]
    [InlineData(343, 10, 340, 350, 345, 340, "explain.roundingLine.down")]
    [InlineData(345, 10, 340, 350, 345, 350, "explain.roundingLine.halfUp")]
    [InlineData(347, 100, 300, 400, 350, 300, "explain.roundingLine.down")]
    public void The_line_shows_the_neighbours_then_halfway_then_the_answer(int a, int b, int lower, int upper, int half, int x, string closing)
    {
        var steps = Steps(Question(a, b));
        Assert.Equal(["explain.roundingLine.between", "explain.roundingLine.half", closing], steps.Select(s => s.Text.Code));
        Assert.Equal([false, false, true], steps.Select(s => s.Reveals));
        Assert.Equal((lower, upper), (Int(steps[0].Visual["lower"]), Int(steps[0].Visual["upper"])));
        Assert.Equal(half, Int(steps[1].Visual["half"]));
        Assert.Equal(x, Int(steps[2].Visual["x"]));
        Assert.All(steps.Take(2), s => Assert.False(s.Visual.ContainsKey("x") || s.Text.Values.ContainsKey("x")));
    }

    [Fact]
    public void Questions_the_working_cannot_show_are_refused()
    {
        Assert.Throws<UnsupportedStepsException>(() => Steps(Question(340, 10)));
        Assert.Throws<UnsupportedStepsException>(() => StepModels.ForValues(347, 1000, "rounding-line", StepKind.Help, null, null, QuestionForms.Round));
    }

    // Lessons (FR-005).

    [Theory]
    [InlineData(347, 10, true)]
    [InlineData(347, 100, false)] // another place
    [InlineData(348, 10, false)]
    public void A_visual_shows_the_same_question(int a, int b, bool discloses)
    {
        var visual = new LessonVisual(QuestionForms.Round, new Dictionary<string, int> { ["a"] = 347, ["b"] = 10 });
        Assert.Equal(discloses, LessonDisclosure.For(new LessonFacts([], [visual]), Question(a, b)).Discloses);
    }

    [Fact]
    public void The_check_asks_nothing_the_lesson_has_answered_and_the_lesson_shows_its_examples()
    {
        foreach (var lang in new[] { "nb", "en" })
        {
            var facts = Catalog.Translation("rounding", lang).Facts;
            Assert.Empty(Catalog.Checks["numbers.rounding.check@1"].Questions
                .Select(q => Resolver.Resolve(new InstanceIdentity(q.Definition, q.Version, Seed.Parse(q.Seed!))))
                .Where(question => LessonDisclosure.For(facts, question).Discloses)
                .Select(question => question.Prompt));
            Assert.True(LessonDisclosure.For(facts, Question(347, 10)).Discloses);
            Assert.True(LessonDisclosure.For(facts, Question(347, 100)).Discloses);
            Assert.True(LessonDisclosure.For(facts, Question(345, 10)).Discloses); // its worked examples have visuals too (PR 107 review)
            Assert.True(LessonDisclosure.For(facts, Question(349, 100)).Discloses);
        }

        // The lesson answers 347, 345, and 349, and nothing the check asks: 68, 452, 749, and 650.
        Assert.Equal(["round(68, 10)", "round(452, 10)", "round(749, 100)", "round(650, 100)"], Catalog.Checks["numbers.rounding.check@1"].Questions
            .Select(q => Resolver.Resolve(new InstanceIdentity(q.Definition, q.Version, Seed.Parse(q.Seed!))).Prompt));
    }
}
