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
/// Going through one (specs/037): the generator, how a question is written, judging an answer, the table in the
/// working, and when a lesson shows the answer. A question says that <c>a</c> things cost <c>b</c> kr and asks what
/// <c>c</c> of them cost.
/// </summary>
public sealed class UnitRateTests
{
    private static readonly ContentCatalog Catalog = ContentLoader.Load(RepositoryContent.Root);
    private static readonly InstanceResolver Resolver = new(Catalog, GeneratorRegistry.Default(), ValidatorRegistry.Default());

    private static Instance Question(int a, int b, int c) => new(
        new InstanceIdentity("numbers.test", 1, null),
        "numbers.unit-rate",
        a,
        b,
        new RepresentationRoles(["rate-table"], ["rate-table"]),
        null,
        new NamedVersion("unit-rate-answer", 1),
        QuestionForms.UnitRate,
        c);

    private static ValidationResult Judge(Instance question, string text)
    {
        var validator = ValidatorRegistry.Default().Get(question.Validator);
        return validator.Validate(question, validator.Read(text));
    }

    private static IReadOnlyList<StepModel> Steps(Instance question) => StepModels.For(question, "rate-table", StepKind.Help);

    private static int Int(object value) => Convert.ToInt32(value, System.Globalization.CultureInfo.InvariantCulture);

    // The generator (FR-001, FR-002, FR-006).

    [Theory]
    [InlineData("numbers.unit-rate.rate-small", 320)]
    [InlineData("numbers.unit-rate.rate-medium", 1710)]
    [InlineData("numbers.unit-rate.rate-large", 3690)]
    public void Each_family_has_its_pool(string id, int size)
    {
        Assert.Equal(size, QuestionPool.For(Catalog.Definitions[$"{id}@1"], GeneratorRegistry.Default()).Questions.Count);
    }

    [Fact]
    public void The_generator_gives_the_count_the_price_given_and_the_count_asked_about()
    {
        var small = SignedGenerator.UnitRate().EnumerateOperands(Catalog.Definitions["numbers.unit-rate.rate-small@1"]);
        Assert.Equal([new Operands(2, 2, 3), new Operands(2, 2, 4)], small.Take(2));
        Assert.DoesNotContain(small, q => q.C == q.A);
        Assert.All(small, q => Assert.Equal(0, q.B % q.A));
    }

    [Theory]
    [InlineData(3, 12, 5, 4, 20)]
    [InlineData(4, 36, 7, 9, 63)]
    [InlineData(6, 30, 4, 5, 20)] // fewer than given
    [InlineData(10, 500, 12, 50, 600)]
    public void The_answer_goes_through_the_price_of_one(int a, int b, int c, int one, int x)
    {
        Assert.Equal(one, UnitRate.One(a, b));
        Assert.Equal(x, UnitRate.Answer(a, b, c));
        Assert.Equal($"rate({a}, {b}, {c})", Question(a, b, c).Prompt);
    }

    [Theory]
    [InlineData(3, 12, 3)] // the price given
    [InlineData(3, 12, 1)] // the price of one
    [InlineData(3, 13, 5)] // no whole price of one
    [InlineData(1, 4, 5)]
    [InlineData(11, 22, 5)]
    [InlineData(2, 102, 5)] // 51 kr each
    [InlineData(3, 12, 13)]
    public void It_asks_only_what_it_can_work_out_in_whole_kroner(int a, int b, int c)
    {
        Assert.False(UnitRate.Supports(a, b, c));
    }

    // Judging (FR-001).

    [Theory]
    [InlineData(3, 12, 5, "20", "rate.correct")]
    [InlineData(3, 12, 5, "4", "rate.unit")]
    [InlineData(3, 12, 5, "60", "rate.times")]
    [InlineData(3, 12, 5, "14", "rate.added")]
    [InlineData(6, 30, 4, "28", "rate.added")] // two fewer, two kroner less
    [InlineData(3, 3, 5, "5", "rate.correct")] // 1 kr each: adding the difference is right too
    [InlineData(3, 12, 5, "21", "rate.generic")]
    [InlineData(3, 12, 5, "20 kr", "rate.correct")]
    [InlineData(3, 12, 5, "20kr.", "rate.correct")]
    [InlineData(3, 12, 5, "20 kroner", "rate.correct")]
    [InlineData(3, 12, 5, "20 cm", "invalid.notAnInteger")]
    public void A_wrong_answer_gets_one_code(int a, int b, int c, string text, string code)
    {
        var result = Judge(Question(a, b, c), text);
        Assert.Equal(code, result.Code);
        Assert.Equal(code.EndsWith(".correct", StringComparison.Ordinal), result.Values.ContainsKey("x"));
    }

    [Fact]
    public void The_codes_are_the_registered_ones_and_each_can_be_reached()
    {
        var emitted = Catalog.Validators["unit-rate-answer@1"].Emits.ToList();
        Assert.Equal(FeedbackCodes.RateMisconceptions, emitted);
        var given = new HashSet<string>(StringComparer.Ordinal);
        foreach (var id in new[] { "rate-small", "rate-medium", "rate-large" }.Select(n => $"numbers.unit-rate.{n}"))
        {
            var definition = Catalog.Definitions[$"{id}@1"];
            var validator = ValidatorRegistry.Default().Get(definition.Validator);
            foreach (var question in QuestionPool.For(definition, GeneratorRegistry.Default()).Questions.Take(300).Select(q => Resolver.Resolve(new InstanceIdentity(id, 1, q.Seed))))
            {
                var (a, b, c) = (question.A, question.B, question.C!.Value);
                foreach (var v in new[] { b / a, b * c, b + c - a, -1 })
                {
                    given.Add(validator.Validate(question, validator.Read(v.ToString(System.Globalization.CultureInfo.InvariantCulture))).Code);
                }
            }
        }

        Assert.Subset(given, emitted.ToHashSet());
    }

    // The working (FR-003).

    [Fact]
    public void The_working_finds_the_price_of_one_and_names_the_answer_last()
    {
        var steps = Steps(Question(3, 12, 5));
        Assert.Equal(["explain.rate.start", "explain.rate.one", "explain.rate.solved"], steps.Select(s => s.Text.Code));
        Assert.Equal([false, false, true], steps.Select(s => s.Reveals));
        Assert.All(steps, s => Assert.Equal((3, 12, 5), (Int(s.Visual["count"]), Int(s.Visual["price"]), Int(s.Visual["asked"]))));
        Assert.False(steps[0].Visual.ContainsKey("one"));
        Assert.Equal(4, Int(steps[1].Visual["one"]));
        Assert.Equal(4, Int(steps[1].Text.Values["u"]));
        Assert.Equal(20, Int(steps[2].Visual["x"]));
        Assert.All(steps.Take(2), s => Assert.False(s.Visual.ContainsKey("x") || s.Text.Values.ContainsKey("x")));
        Assert.All(steps.Take(2), s => Assert.DoesNotContain(s.Text.Values.Values.Concat(s.Visual.Values), v => Equals(v, 20)));
    }

    [Fact]
    public void Questions_the_working_cannot_show_are_refused()
    {
        Assert.Throws<UnsupportedStepsException>(() => Steps(Question(3, 13, 5)));
        Assert.Throws<UnsupportedStepsException>(() => StepModels.ForValues(3, 12, "rate-table", StepKind.Help, null, null, QuestionForms.UnitRate));
        Assert.Throws<UnsupportedStepsException>(() => StepModels.ForValues(3, 12, "triangle-half", StepKind.Help, 5, null, QuestionForms.UnitRate));
    }

    // Lessons (FR-005).

    [Theory]
    [InlineData(3, 12, 5, true)] // the visual
    [InlineData(3, 12, 7, false)]
    [InlineData(6, 24, 5, false)] // the same price of one
    public void A_visual_of_the_same_question_shows_the_answer(int a, int b, int c, bool discloses)
    {
        var visual = new LessonVisual(QuestionForms.UnitRate, new Dictionary<string, int> { ["a"] = 3, ["b"] = 12, ["c"] = 5 });
        Assert.Equal(discloses, LessonDisclosure.For(new LessonFacts([], [visual]), Question(a, b, c)).Discloses);
    }

    [Theory]
    [InlineData(new[] { "12 : 3 = 4", "5 \\cdot 4 = 20" }, true)]
    [InlineData(new[] { "12 ÷ 3 = 4", "4 \\cdot 5 = 20" }, true)]
    [InlineData(new[] { "\\frac{12}{3} = 4", "5 \\cdot 4 = 20" }, true)] // PR 118 review
    [InlineData(new[] { "12/3 = 4", "4 \\cdot 5 = 20" }, true)]
    [InlineData(new[] { "\\frac{12}{3} = 4" }, false)]
    [InlineData(new[] { "12 : 3 = 4" }, false)] // the price of one only
    [InlineData(new[] { "5 \\cdot 4 = 20" }, false)] // another question's working
    public void The_price_of_one_and_then_the_answer_written_out_show_it(string[] written, bool discloses)
    {
        var facts = new LessonFacts([.. written.Select(w => new LessonExpression(w))], []);
        Assert.Equal(discloses, LessonDisclosure.For(facts, Question(3, 12, 5)).Discloses);
    }

    [Fact]
    public void The_check_asks_nothing_the_lesson_has_answered()
    {
        foreach (var lang in new[] { "nb", "en" })
        {
            var facts = Catalog.Translation("unit-rate", lang).Facts;
            Assert.Empty(Catalog.Checks["numbers.unit-rate.check@1"].Questions
                .Select(q => Resolver.Resolve(new InstanceIdentity(q.Definition, q.Version, Seed.Parse(q.Seed!))))
                .Where(question => LessonDisclosure.For(facts, question).Discloses)
                .Select(question => question.Prompt));
            Assert.True(LessonDisclosure.For(facts, Question(3, 12, 5)).Discloses);
            Assert.True(LessonDisclosure.For(facts, Question(4, 36, 7)).Discloses);
        }
    }
}
