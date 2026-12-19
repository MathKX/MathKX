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
/// The missing number from the mean (specs/043): the generator, how a question is written, judging an answer, the
/// working, and when a lesson shows the answer. A question gives the mean <c>a</c> of three numbers and two of them,
/// <c>b</c> and <c>c</c>, and asks for the third.
/// </summary>
public sealed class MeanMissingTests
{
    private static readonly ContentCatalog Catalog = ContentLoader.Load(RepositoryContent.Root);
    private static readonly InstanceResolver Resolver = new(Catalog, GeneratorRegistry.Default(), ValidatorRegistry.Default());

    private static Instance Question(int a, int b, int c) => new(
        new InstanceIdentity("statistics.test", 1, null),
        "statistics.mean-missing",
        a,
        b,
        new RepresentationRoles(["mean-missing-bars"], ["mean-missing-bars"]),
        null,
        new NamedVersion("mean-missing-answer", 1),
        QuestionForms.MeanMissing,
        c);

    private static ValidationResult Judge(Instance question, string text)
    {
        var validator = ValidatorRegistry.Default().Get(question.Validator);
        return validator.Validate(question, validator.Read(text));
    }

    private static IReadOnlyList<StepModel> Steps(Instance question) => StepModels.For(question, "mean-missing-bars", StepKind.Help);

    private static int Int(object value) => Convert.ToInt32(value, System.Globalization.CultureInfo.InvariantCulture);

    // The generator (FR-001, FR-002, FR-006).

    [Theory]
    [InlineData("statistics.mean-missing.mean-missing-small", 122)]
    [InlineData("statistics.mean-missing.mean-missing-medium", 1146)]
    [InlineData("statistics.mean-missing.mean-missing-large", 978)]
    public void Each_family_has_its_pool(string id, int size)
    {
        Assert.Equal(size, QuestionPool.For(Catalog.Definitions[$"{id}@1"], GeneratorRegistry.Default()).Questions.Count);
    }

    [Fact]
    public void The_generator_gives_the_mean_and_the_two_numbers_smaller_first()
    {
        var small = SignedGenerator.MeanMissing().EnumerateOperands(Catalog.Definitions["statistics.mean-missing.mean-missing-small@1"]);
        Assert.Equal([new Operands(2, 1, 1), new Operands(3, 1, 1)], small.Take(2));
        Assert.All(small, q => Assert.True(MeanMissing.Supports(q.A, q.B, q.C!.Value) && q.B <= q.C));
        var large = SignedGenerator.MeanMissing().EnumerateOperands(Catalog.Definitions["statistics.mean-missing.mean-missing-large@1"]);
        Assert.All(large, q => Assert.True(q.B % 5 == 0 && q.C % 5 == 0 && MeanMissing.Answer(q.A, q.B, q.C!.Value) % 5 == 0));
    }

    [Theory]
    [InlineData(6, 3, 5, 10)]
    [InlineData(10, 7, 9, 14)]
    [InlineData(40, 20, 35, 65)]
    public void The_third_is_the_total_less_the_two_given(int a, int b, int c, int x)
    {
        Assert.Equal(x, MeanMissing.Answer(a, b, c));
        Assert.Equal($"mean({b}, {c}, ?) = {a}", Question(a, b, c).Prompt);
    }

    [Theory]
    [InlineData(6, 4, 5)] // a third of 9, the sum of the two given
    [InlineData(6, 4, 8)] // a third of 6, the mean
    [InlineData(6, 4, 7)] // a third of 7, a number given
    [InlineData(3, 5, 6)] // a third below 1
    [InlineData(60, 20, 30)] // a third above 100
    [InlineData(0, 1, 1)]
    public void It_asks_only_questions_whose_working_keeps_the_answer_to_the_end(int a, int b, int c)
    {
        Assert.False(MeanMissing.Supports(a, b, c));
    }

    // Judging (FR-001).

    [Theory]
    [InlineData(6, 3, 5, "10", "missing.correct")]
    [InlineData(6, 3, 5, "18", "missing.total")]
    [InlineData(6, 3, 5, "8", "missing.known")]
    [InlineData(6, 3, 5, "6", "missing.mean")]
    [InlineData(6, 3, 5, "4", "missing.pair")]
    [InlineData(6, 3, 5, "5", "missing.given")]
    [InlineData(6, 3, 5, "-2", "missing.generic")]
    [InlineData(6, 3, 5, "11", "missing.generic")]
    [InlineData(6, 3, 5, "ti", "invalid.notAnInteger")]
    public void A_wrong_answer_gets_one_code(int a, int b, int c, string text, string code)
    {
        var result = Judge(Question(a, b, c), text);
        Assert.Equal(code, result.Code);
        Assert.Equal(code.EndsWith(".correct", StringComparison.Ordinal), result.Values.ContainsKey("x"));
    }

    [Fact]
    public void The_codes_are_the_registered_ones_and_each_can_be_reached()
    {
        var emitted = Catalog.Validators["mean-missing-answer@1"].Emits.ToList();
        Assert.Equal(FeedbackCodes.MeanMissingMisconceptions, emitted);
        var given = new HashSet<string>(StringComparer.Ordinal);
        foreach (var id in new[] { "mean-missing-small", "mean-missing-medium", "mean-missing-large" }.Select(n => $"statistics.mean-missing.{n}"))
        {
            var definition = Catalog.Definitions[$"{id}@1"];
            var validator = ValidatorRegistry.Default().Get(definition.Validator);
            foreach (var question in QuestionPool.For(definition, GeneratorRegistry.Default()).Questions.Select(q => Resolver.Resolve(new InstanceIdentity(id, 1, q.Seed))))
            {
                var (a, b, c) = (question.A, question.B, question.C!.Value);
                foreach (var v in new[] { 3 * a, b + c, a, (b + c) / 2, b, -1000 })
                {
                    given.Add(validator.Validate(question, validator.Read(v.ToString(System.Globalization.CultureInfo.InvariantCulture))).Code);
                }
            }
        }

        Assert.Subset(given, emitted.ToHashSet());
    }

    // The working (FR-003).

    [Fact]
    public void The_working_finds_the_total_and_names_the_third_last()
    {
        var steps = Steps(Question(6, 3, 5));
        Assert.Equal(["explain.missing.start", "explain.missing.total", "explain.missing.solved"], steps.Select(s => s.Text.Code));
        Assert.Equal([false, false, true], steps.Select(s => s.Reveals));
        Assert.All(steps, s => Assert.Equal(6, Int(s.Visual["mean"])));
        Assert.False(steps[0].Visual.ContainsKey("together"));
        Assert.Equal((18, 8), (Int(steps[1].Visual["together"]), Int(steps[1].Visual["known"])));
        Assert.Equal(10, Int(steps[2].Visual["x"]));
        Assert.All(steps.Take(2), s => Assert.DoesNotContain(s.Text.Values.Values.Concat(s.Visual.Values), v => Equals(v, 10)));
    }

    [Fact]
    public void Questions_the_working_cannot_show_are_refused()
    {
        Assert.Throws<UnsupportedStepsException>(() => Steps(Question(6, 4, 5)));
        Assert.Throws<UnsupportedStepsException>(() => StepModels.ForValues(6, 3, "mean-missing-bars", StepKind.Help, null, null, QuestionForms.MeanMissing));
        Assert.Throws<UnsupportedStepsException>(() => StepModels.ForValues(6, 3, "mean-missing-bars", StepKind.Help, 5, 1, QuestionForms.MeanMissing));
    }

    // Lessons (FR-005).

    [Theory]
    [InlineData("mean-missing", 6, 3, 5, true)] // the visual
    [InlineData("mean-missing", 6, 5, 3, true)] // the two given the other way round
    [InlineData("mean-missing", 6, 5, 10, true)] // the same three numbers, another left out (PR 124 review)
    [InlineData("mean-missing", 6, 3, 10, true)]
    [InlineData("mean", 10, 3, 5, true)] // the mean of the same three numbers
    [InlineData("mean", 5, 10, 3, true)]
    [InlineData("mean-missing", 7, 3, 5, false)]
    [InlineData("mean", 3, 5, 7, false)]
    public void A_visual_of_the_same_numbers_shows_the_third(string type, int a, int b, int c, bool discloses)
    {
        var visual = new LessonVisual(type, new Dictionary<string, int> { ["a"] = a, ["b"] = b, ["c"] = c });
        Assert.Equal(discloses, LessonDisclosure.For(new LessonFacts([], [visual]), Question(6, 3, 5)).Discloses);
    }

    [Theory]
    [InlineData(new[] { "18 − 3 − 5 = 10" }, true)]
    [InlineData(new[] { "18 - 5 - 3 = 10" }, true)]
    [InlineData(new[] { "18 − 8 = 10" }, true)]
    [InlineData(new[] { "18 − (3 + 5) = 10" }, true)]
    [InlineData(new[] { "3 \\cdot 6 - 8 = 10" }, true)]
    [InlineData(new[] { "3 · 6 − (3 + 5) = 10" }, true)] // the total multiplied, the two in brackets (PR 124 review)
    [InlineData(new[] { "3 \\cdot 6 - (5 + 3) = 10" }, true)]
    [InlineData(new[] { "10 = 18 − 8" }, true)]
    [InlineData(new[] { "18 − 8" }, false)]
    [InlineData(new[] { "6 − 3 − 5 = -2" }, false)]
    [InlineData(new[] { "18 − 9 = 9" }, false)]
    public void The_total_less_the_two_given_written_out_shows_it(string[] written, bool discloses)
    {
        var facts = new LessonFacts([.. written.Select(w => new LessonExpression(w))], []);
        Assert.Equal(discloses, LessonDisclosure.For(facts, Question(6, 3, 5)).Discloses);
    }

    [Fact]
    public void The_check_asks_nothing_the_lesson_has_answered()
    {
        foreach (var lang in new[] { "nb", "en" })
        {
            var facts = Catalog.Translation("mean-missing", lang).Facts;
            Assert.Empty(Catalog.Checks["statistics.mean-missing.check@1"].Questions
                .Select(q => Resolver.Resolve(new InstanceIdentity(q.Definition, q.Version, Seed.Parse(q.Seed!))))
                .Where(question => LessonDisclosure.For(facts, question).Discloses)
                .Select(question => question.Prompt));
            Assert.True(LessonDisclosure.For(facts, Question(6, 3, 5)).Discloses);
            Assert.True(LessonDisclosure.For(facts, Question(10, 7, 9)).Discloses);
        }
    }
}
