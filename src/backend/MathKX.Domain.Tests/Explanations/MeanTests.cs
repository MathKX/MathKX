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
/// The mean (specs/033): the generator, how a question is written, judging an answer, the bars of the working, and when a
/// lesson shows the answer. A question gives three numbers, <c>a</c>, <c>b</c>, and <c>c</c>, and asks for their mean.
/// </summary>
public sealed class MeanTests
{
    private static readonly ContentCatalog Catalog = ContentLoader.Load(RepositoryContent.Root);
    private static readonly InstanceResolver Resolver = new(Catalog, GeneratorRegistry.Default(), ValidatorRegistry.Default());

    private static Instance Question(int a, int b, int c) => new(
        new InstanceIdentity("statistics.test", 1, null),
        "statistics.mean",
        a,
        b,
        new RepresentationRoles(["mean-bars"], ["mean-bars"]),
        null,
        new NamedVersion("mean-answer", 1),
        QuestionForms.Mean,
        c);

    private static ValidationResult Judge(Instance question, string text)
    {
        var validator = ValidatorRegistry.Default().Get(question.Validator);
        return validator.Validate(question, validator.Read(text));
    }

    private static IReadOnlyList<StepModel> Steps(Instance question) => StepModels.For(question, "mean-bars", StepKind.Help);

    private static int Int(object value) => Convert.ToInt32(value, System.Globalization.CultureInfo.InvariantCulture);

    // The generator (FR-001, FR-002, FR-006).

    [Theory]
    [InlineData("statistics.mean.mean-small", 324)]
    [InlineData("statistics.mean.mean-twenty", 2646)]
    [InlineData("statistics.mean.mean-large", 2268)]
    public void Each_family_has_its_pool(string id, int size)
    {
        Assert.Equal(size, QuestionPool.For(Catalog.Definitions[$"{id}@1"], GeneratorRegistry.Default()).Questions.Count);
    }

    [Fact]
    public void A_question_two_steps_give_comes_once()
    {
        var definition = Catalog.Definitions["statistics.mean.mean-small@1"];
        definition = definition with
        {
            Generator = definition.Generator! with
            {
                Parameters = new Dictionary<string, Bounds>(definition.Generator.Parameters)
                {
                    ["step"] = new Bounds(1, 2),
                    ["first"] = new Bounds(2, 2),
                    ["second"] = new Bounds(4, 4),
                    ["third"] = new Bounds(6, 6),
                },
            },
        };
        Assert.Equal([new Operands(2, 4, 6)], SignedGenerator.Mean().EnumerateOperands(definition));
        Assert.Single(QuestionPool.For(definition, GeneratorRegistry.Default()).Questions);
    }

    [Fact]
    public void A_family_past_the_limit_is_refused_before_it_is_built()
    {
        // PR 114 review: 1 to 1000 for each number would be over 333 million questions.
        var definition = Catalog.Definitions["statistics.mean.mean-small@1"];
        definition = definition with
        {
            Generator = definition.Generator! with
            {
                Parameters = new Dictionary<string, Bounds>(definition.Generator.Parameters)
                {
                    ["first"] = new Bounds(1, 1000),
                    ["second"] = new Bounds(1, 1000),
                    ["third"] = new Bounds(1, 1000),
                },
            },
        };
        var refused = Assert.Throws<InvalidOperationException>(() => SignedGenerator.Mean().EnumerateOperands(definition));
        Assert.Contains("statistics.mean.mean-small@1", refused.Message, StringComparison.Ordinal);
        Assert.Contains("4500", refused.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void The_generator_gives_three_numbers_with_a_whole_mean()
    {
        var small = SignedGenerator.Mean().EnumerateOperands(Catalog.Definitions["statistics.mean.mean-small@1"]);
        Assert.Equal([new Operands(1, 1, 4), new Operands(1, 1, 7)], small.Take(2));
        Assert.All(small, q => Assert.True((q.A + q.B + q.C!.Value) % 3 == 0 && !(q.A == q.B && q.B == q.C)));
        var large = SignedGenerator.Mean().EnumerateOperands(Catalog.Definitions["statistics.mean.mean-large@1"]);
        Assert.All(large, q => Assert.True(q.A % 5 == 0 && q.B % 5 == 0 && q.C % 5 == 0 && q.A >= 10 && q.C <= 100));
        Assert.Contains(new Operands(15, 90, 45), large);
    }

    [Theory]
    [InlineData(4, 8, 6, true)]
    [InlineData(4, 8, 7, false)] // a mean of 19/3
    [InlineData(5, 5, 5, false)] // all the same
    [InlineData(0, 3, 6, false)]
    [InlineData(1000, 1000, 1, true)]
    [InlineData(1001, 1, 1, false)]
    [InlineData(int.MaxValue, int.MaxValue, int.MaxValue, false)]
    public void Supports_only_the_questions_it_asks(int a, int b, int c, bool supported)
    {
        Assert.Equal(supported, Mean.Supports(a, b, c));
    }

    [Theory]
    [InlineData(4, 8, 6, 6)]
    [InlineData(2, 3, 10, 5)]
    [InlineData(15, 90, 45, 50)]
    public void The_mean_is_the_sum_shared_among_three(int a, int b, int c, int x)
    {
        Assert.Equal(x, Mean.Answer(a, b, c));
        Assert.Equal($"mean({a}, {b}, {c})", Question(a, b, c).Prompt);
    }

    // Judging (FR-001).

    [Theory]
    [InlineData(2, 3, 10, "5", "mean.correct")]
    [InlineData(2, 3, 10, "15", "mean.sum")]
    [InlineData(4, 8, 6, "9", "mean.half")] // 18 : 2
    [InlineData(2, 3, 10, "3", "mean.middle")]
    [InlineData(2, 3, 10, "8", "mean.range")] // 10 − 2
    [InlineData(2, 3, 10, "4", "mean.generic")]
    [InlineData(2, 3, 10, "-5", "mean.generic")]
    public void A_wrong_answer_gets_one_code(int a, int b, int c, string text, string code)
    {
        var result = Judge(Question(a, b, c), text);
        Assert.Equal(code, result.Code);
        Assert.Equal(code.EndsWith(".correct", StringComparison.Ordinal), result.Values.ContainsKey("x"));
    }

    [Fact]
    public void The_codes_are_the_registered_ones_and_each_can_be_reached()
    {
        var emitted = Catalog.Validators["mean-answer@1"].Emits.ToList();
        Assert.Equal(FeedbackCodes.MeanMisconceptions, emitted);
        var given = new HashSet<string>(StringComparer.Ordinal);
        foreach (var id in new[] { "mean-small", "mean-twenty", "mean-large" }.Select(n => $"statistics.mean.{n}"))
        {
            var definition = Catalog.Definitions[$"{id}@1"];
            var validator = ValidatorRegistry.Default().Get(definition.Validator);
            foreach (var question in QuestionPool.For(definition, GeneratorRegistry.Default()).Questions.Take(300).Select(q => Resolver.Resolve(new InstanceIdentity(id, 1, q.Seed))))
            {
                var (a, b, c) = (question.A, question.B, question.C!.Value);
                var sum = a + b + c;
                foreach (var v in new[] { sum, sum / 2, Mean.Middle(a, b, c), Math.Max(a, Math.Max(b, c)) - Math.Min(a, Math.Min(b, c)), -1 })
                {
                    given.Add(validator.Validate(question, validator.Read(v.ToString(System.Globalization.CultureInfo.InvariantCulture))).Code);
                }
            }
        }

        Assert.Subset(given, emitted.ToHashSet());
    }

    // The working (FR-003).

    [Fact]
    public void The_bars_give_the_numbers_then_the_sum_then_the_mean()
    {
        var steps = Steps(Question(2, 3, 10));
        Assert.Equal(["explain.meanBars.start", "explain.meanBars.sum", "explain.meanBars.solved"], steps.Select(s => s.Text.Code));
        Assert.Equal([false, false, true], steps.Select(s => s.Reveals));
        Assert.All(steps, s => Assert.Equal([2, 3, 10], (int[])s.Visual["values"]));
        Assert.False(steps[0].Visual.ContainsKey("sum"));
        Assert.Equal(15, Int(steps[1].Visual["sum"]));
        Assert.Equal(15, Int(steps[1].Text.Values["s"]));
        Assert.Equal(5, Int(steps[2].Visual["x"]));
        Assert.All(steps.Take(2), s => Assert.False(s.Visual.ContainsKey("x") || s.Text.Values.ContainsKey("x")));
    }

    [Fact]
    public void Questions_the_working_cannot_show_are_refused()
    {
        Assert.Throws<UnsupportedStepsException>(() => Steps(Question(4, 8, 7)));
        Assert.Throws<UnsupportedStepsException>(() => StepModels.ForValues(4, 8, "mean-bars", StepKind.Help, null, null, QuestionForms.Mean));
    }

    // Lessons (FR-005).

    [Theory]
    [InlineData(4, 8, 6, true)] // the visual
    [InlineData(8, 6, 4, true)] // the same numbers in another order
    [InlineData(4, 8, 9, false)]
    public void A_visual_of_the_same_numbers_shows_the_answer(int a, int b, int c, bool discloses)
    {
        var visual = new LessonVisual(QuestionForms.Mean, new Dictionary<string, int> { ["a"] = 4, ["b"] = 8, ["c"] = 6 });
        var facts = new LessonFacts([], [visual]);
        Assert.Equal(discloses, LessonDisclosure.For(facts, Question(a, b, c)).Discloses);
    }

    [Fact]
    public void A_fixed_question_keeps_its_third_number()
    {
        var definition = Catalog.Definitions["statistics.mean.mean-small@1"] with
        {
            Source = "fixed",
            Generator = null,
            Instance = new InstanceSpec(new Dictionary<string, int> { ["a"] = 2, ["b"] = 3, ["c"] = 10 }, new Dictionary<string, System.Text.Json.JsonElement> { ["answer"] = System.Text.Json.JsonDocument.Parse("5").RootElement }),
        };
        Assert.Equal(10, QuestionPool.For(definition, GeneratorRegistry.Default()).Questions.Single().C);
        Assert.Equal(10, QuestionForms.ThirdNumber(QuestionForms.Mean, definition.Instance!.Prompt));
    }

    [Fact]
    public void The_check_asks_nothing_the_lesson_has_answered()
    {
        foreach (var lang in new[] { "nb", "en" })
        {
            var facts = Catalog.Translation("mean", lang).Facts;
            Assert.Empty(Catalog.Checks["statistics.mean.check@1"].Questions
                .Select(q => Resolver.Resolve(new InstanceIdentity(q.Definition, q.Version, Seed.Parse(q.Seed!))))
                .Where(question => LessonDisclosure.For(facts, question).Discloses)
                .Select(question => question.Prompt));
            Assert.True(LessonDisclosure.For(facts, Question(4, 8, 6)).Discloses);
            Assert.True(LessonDisclosure.For(facts, Question(10, 2, 3)).Discloses);
        }
    }
}
