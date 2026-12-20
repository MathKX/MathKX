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
/// A price cut by a percent (specs/039): the generator, how a question is written, judging an answer, the bar in the
/// working, and when a lesson shows the answer. A question cuts a price of <c>a</c> kr by <c>b</c> % and asks for the
/// new price.
/// </summary>
public sealed class DiscountTests
{
    private static readonly ContentCatalog Catalog = ContentLoader.Load(RepositoryContent.Root);
    private static readonly InstanceResolver Resolver = new(Catalog, GeneratorRegistry.Default(), ValidatorRegistry.Default());

    private static Instance Question(int a, int b) => new(
        new InstanceIdentity("numbers.test", 1, null),
        "numbers.discount",
        a,
        b,
        new RepresentationRoles(["discount-bar"], ["discount-bar"]),
        null,
        new NamedVersion("discount-answer", 1),
        QuestionForms.Discount);

    private static ValidationResult Judge(Instance question, string text)
    {
        var validator = ValidatorRegistry.Default().Get(question.Validator);
        return validator.Validate(question, validator.Read(text));
    }

    private static IReadOnlyList<StepModel> Steps(Instance question) => StepModels.For(question, "discount-bar", StepKind.Help);

    private static int Int(object value) => Convert.ToInt32(value, System.Globalization.CultureInfo.InvariantCulture);

    // The generator (FR-001, FR-002, FR-006).

    [Theory]
    [InlineData("numbers.discount.discount-small", 108)]
    [InlineData("numbers.discount.discount-medium", 492)]
    [InlineData("numbers.discount.discount-large", 901)]
    public void Each_family_has_its_pool(string id, int size)
    {
        Assert.Equal(size, QuestionPool.For(Catalog.Definitions[$"{id}@1"], GeneratorRegistry.Default()).Questions.Count);
    }

    [Fact]
    public void The_generator_gives_a_price_and_a_percent()
    {
        var small = SignedGenerator.Discount().EnumerateOperands(Catalog.Definitions["numbers.discount.discount-small@1"]);
        Assert.Equal([new Operands(10, 10), new Operands(10, 20)], small.Take(2));
        Assert.All(small, q => Assert.True(Discount.Supports(q.A, q.B)));
    }

    [Theory]
    [InlineData(400, 25, 100, 300)]
    [InlineData(80, 50, 40, 40)]
    [InlineData(120, 10, 12, 108)]
    [InlineData(800, 90, 720, 80)]
    public void The_new_price_is_the_price_less_the_cut(int a, int b, int cut, int x)
    {
        Assert.Equal(cut, Discount.Cut(a, b));
        Assert.Equal(x, Discount.Answer(a, b));
        Assert.Equal($"discount({a}, {b})", Question(a, b).Prompt);
    }

    [Theory]
    [InlineData(400, 15)] // not a percent it asks
    [InlineData(400, 100)]
    [InlineData(400, 5)]
    [InlineData(125, 20)] // not tens of kroner
    [InlineData(30, 25)] // 7.50 kr
    [InlineData(1010, 10)]
    [InlineData(100, 50)] // the new price is the percent, which the working writes
    [InlineData(900, 90)]
    [InlineData(1000, 90)] // the new price is 100, which the working writes as 100 %
    [InlineData(200, 50)]
    [InlineData(400, 75)]
    public void It_asks_only_whole_kroner_and_a_price_unlike_the_percent_and_100(int a, int b)
    {
        Assert.False(Discount.Supports(a, b));
    }

    // Judging (FR-001).

    [Theory]
    [InlineData(400, 25, "300", "discount.correct")]
    [InlineData(400, 25, "100", "discount.cut")]
    [InlineData(400, 25, "500", "discount.raised")]
    [InlineData(400, 25, "375", "discount.minus")]
    [InlineData(80, 50, "40", "discount.correct")] // the cut, and the answer
    [InlineData(400, 25, "301", "discount.generic")]
    [InlineData(400, 25, "300 kr", "discount.correct")]
    [InlineData(400, 25, "300 %", "invalid.notAnInteger")]
    public void A_wrong_answer_gets_one_code(int a, int b, string text, string code)
    {
        var result = Judge(Question(a, b), text);
        Assert.Equal(code, result.Code);
        Assert.Equal(code.EndsWith(".correct", StringComparison.Ordinal), result.Values.ContainsKey("x"));
    }

    [Fact]
    public void The_codes_are_the_registered_ones_and_each_can_be_reached()
    {
        var emitted = Catalog.Validators["discount-answer@1"].Emits.ToList();
        Assert.Equal(FeedbackCodes.DiscountMisconceptions, emitted);
        var given = new HashSet<string>(StringComparer.Ordinal);
        foreach (var id in new[] { "discount-small", "discount-medium", "discount-large" }.Select(n => $"numbers.discount.{n}"))
        {
            var definition = Catalog.Definitions[$"{id}@1"];
            var validator = ValidatorRegistry.Default().Get(definition.Validator);
            foreach (var question in QuestionPool.For(definition, GeneratorRegistry.Default()).Questions.Take(300).Select(q => Resolver.Resolve(new InstanceIdentity(id, 1, q.Seed))))
            {
                var (a, b) = (question.A, question.B);
                foreach (var v in new[] { a * b / 100, a + a * b / 100, a - b, -1 })
                {
                    given.Add(validator.Validate(question, validator.Read(v.ToString(System.Globalization.CultureInfo.InvariantCulture))).Code);
                }
            }
        }

        Assert.Subset(given, emitted.ToHashSet());
    }

    // The working (FR-003).

    [Fact]
    public void The_working_finds_the_cut_and_names_the_new_price_last()
    {
        var steps = Steps(Question(400, 25));
        Assert.Equal(["explain.discount.start", "explain.discount.cut", "explain.discount.solved"], steps.Select(s => s.Text.Code));
        Assert.Equal([false, false, true], steps.Select(s => s.Reveals));
        Assert.All(steps, s => Assert.Equal((400, 25), (Int(s.Visual["price"]), Int(s.Visual["percent"]))));
        Assert.False(steps[0].Visual.ContainsKey("cut"));
        Assert.Equal(100, Int(steps[1].Visual["cut"]));
        Assert.Equal(300, Int(steps[2].Visual["x"]));
        Assert.All(steps.Take(2), s => Assert.DoesNotContain(s.Text.Values.Values.Concat(s.Visual.Values), v => Equals(v, 300)));
    }

    [Fact]
    public void At_half_price_the_cut_comes_on_the_last_step()
    {
        var steps = Steps(Question(80, 50));
        Assert.Equal(["explain.discount.start", "explain.discount.half"], steps.Select(s => s.Text.Code));
        Assert.Equal([false, true], steps.Select(s => s.Reveals));
        Assert.False(steps[0].Visual.ContainsKey("cut"));
        Assert.Equal((40, 40), (Int(steps[1].Visual["cut"]), Int(steps[1].Visual["x"])));
    }

    [Fact]
    public void Questions_the_working_cannot_show_are_refused()
    {
        Assert.Throws<UnsupportedStepsException>(() => Steps(Question(400, 15)));
        Assert.Throws<UnsupportedStepsException>(() => StepModels.ForValues(400, 15, "discount-bar", StepKind.Help, null, null, QuestionForms.Discount));
        // It reads a and b only, so a third number would be ignored.
        Assert.Throws<UnsupportedStepsException>(() => StepModels.ForValues(400, 25, "discount-bar", StepKind.Help, 3, null, QuestionForms.Discount));
    }

    // Lessons (FR-005).

    [Theory]
    [InlineData(400, 25, true)] // the visual
    [InlineData(400, 20, false)]
    [InlineData(300, 25, false)]
    public void A_visual_of_the_same_question_shows_the_answer(int a, int b, bool discloses)
    {
        var visual = new LessonVisual(QuestionForms.Discount, new Dictionary<string, int> { ["a"] = 400, ["b"] = 25 });
        Assert.Equal(discloses, LessonDisclosure.For(new LessonFacts([], [visual]), Question(a, b)).Discloses);
    }

    [Theory]
    [InlineData(new[] { "400 \\cdot 25 : 100 = 100", "400 - 100 = 300" }, true)]
    [InlineData(new[] { "400 \\cdot 25 ÷ 100 = 100", "400 − 100 = 300" }, true)]
    [InlineData(new[] { "400 \\cdot 75 : 100 = 300" }, true)] // the part kept
    [InlineData(new[] { "75 % \\cdot 400 = 300" }, true)]
    [InlineData(new[] { "400 \\cdot 75 \\% = 300" }, true)]
    [InlineData(new[] { "25 % \\cdot 400 = 100", "400 - 100 = 300" }, true)]
    [InlineData(new[] { "400 \\cdot 25 : 100 = 100" }, false)] // the cut only
    [InlineData(new[] { "400 - 100 = 300" }, false)]
    public void The_cut_and_then_the_new_price_written_out_show_it(string[] written, bool discloses)
    {
        var facts = new LessonFacts([.. written.Select(w => new LessonExpression(w))], []);
        Assert.Equal(discloses, LessonDisclosure.For(facts, Question(400, 25)).Discloses);
    }

    [Fact]
    public void At_half_price_the_cut_written_out_shows_it()
    {
        var facts = new LessonFacts([new LessonExpression("80 \\cdot 50 : 100 = 40")], []);
        Assert.True(LessonDisclosure.For(facts, Question(80, 50)).Discloses);
    }

    [Fact]
    public void The_check_asks_nothing_the_lesson_has_answered()
    {
        foreach (var lang in new[] { "nb", "en" })
        {
            var facts = Catalog.Translation("discount", lang).Facts;
            Assert.Empty(Catalog.Checks["numbers.discount.check@1"].Questions
                .Select(q => Resolver.Resolve(new InstanceIdentity(q.Definition, q.Version, Seed.Parse(q.Seed!))))
                .Where(question => LessonDisclosure.For(facts, question).Discloses)
                .Select(question => question.Prompt));
            Assert.True(LessonDisclosure.For(facts, Question(400, 25)).Discloses);
            Assert.True(LessonDisclosure.For(facts, Question(80, 50)).Discloses);
        }
    }
}
