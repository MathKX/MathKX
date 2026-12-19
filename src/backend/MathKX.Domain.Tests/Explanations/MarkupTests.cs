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
/// A price raised by a percent (specs/044): the generator, how a question is written, judging an answer, the bar in
/// the working, and when a lesson shows the answer. A question raises a price of <c>a</c> kr by <c>b</c> % and asks
/// for the new price.
/// </summary>
public sealed class MarkupTests
{
    private static readonly ContentCatalog Catalog = ContentLoader.Load(RepositoryContent.Root);
    private static readonly InstanceResolver Resolver = new(Catalog, GeneratorRegistry.Default(), ValidatorRegistry.Default());

    private static Instance Question(int a, int b) => new(
        new InstanceIdentity("numbers.test", 1, null),
        "numbers.markup",
        a,
        b,
        new RepresentationRoles(["markup-bar"], ["markup-bar"]),
        null,
        new NamedVersion("markup-answer", 1),
        QuestionForms.Markup);

    private static ValidationResult Judge(Instance question, string text)
    {
        var validator = ValidatorRegistry.Default().Get(question.Validator);
        return validator.Validate(question, validator.Read(text));
    }

    private static IReadOnlyList<StepModel> Steps(Instance question) => StepModels.For(question, "markup-bar", StepKind.Help);

    private static int Int(object value) => Convert.ToInt32(value, System.Globalization.CultureInfo.InvariantCulture);

    // The generator (FR-001, FR-002, FR-006).

    [Theory]
    [InlineData("numbers.markup.markup-small", 108)]
    [InlineData("numbers.markup.markup-medium", 547)]
    [InlineData("numbers.markup.markup-large", 1002)]
    public void Each_family_has_its_pool(string id, int size)
    {
        Assert.Equal(size, QuestionPool.For(Catalog.Definitions[$"{id}@1"], GeneratorRegistry.Default()).Questions.Count);
    }

    [Fact]
    public void The_generator_gives_a_price_and_a_percent()
    {
        var small = SignedGenerator.Markup().EnumerateOperands(Catalog.Definitions["numbers.markup.markup-small@1"]);
        Assert.Equal([new Operands(10, 10), new Operands(10, 20)], small.Take(2));
        Assert.All(small, q => Assert.True(Markup.Supports(q.A, q.B)));
    }

    [Theory]
    [InlineData(400, 25, 100, 500)]
    [InlineData(60, 100, 60, 120)]
    [InlineData(120, 10, 12, 132)]
    [InlineData(1000, 90, 900, 1900)]
    public void The_new_price_is_the_price_with_the_rise_added(int a, int b, int rise, int x)
    {
        Assert.Equal(rise, Markup.Rise(a, b));
        Assert.Equal(x, Markup.Answer(a, b));
        Assert.Equal($"markup({a}, {b})", Question(a, b).Prompt);
    }

    [Theory]
    [InlineData(400, 15)] // not a percent it asks
    [InlineData(400, 110)]
    [InlineData(400, 5)]
    [InlineData(125, 20)] // not tens of kroner
    [InlineData(30, 25)] // 7.50 kr
    [InlineData(1010, 10)]
    [InlineData(50, 100)] // the new price is the percent
    [InlineData(20, 25)]
    [InlineData(80, 25)] // the new price is 100, which the working writes (PR 125 review)
    public void It_asks_only_whole_kroner_and_a_price_unlike_the_percent(int a, int b)
    {
        Assert.False(Markup.Supports(a, b));
    }

    // Judging (FR-001).

    [Theory]
    [InlineData(400, 25, "500", "markup.correct")]
    [InlineData(400, 25, "100", "markup.rise")]
    [InlineData(400, 25, "300", "markup.lowered")]
    [InlineData(400, 25, "425", "markup.plus")]
    [InlineData(400, 25, "501", "markup.generic")]
    [InlineData(400, 25, "500 kr", "markup.correct")]
    [InlineData(400, 25, "500 %", "invalid.notAnInteger")]
    public void A_wrong_answer_gets_one_code(int a, int b, string text, string code)
    {
        var result = Judge(Question(a, b), text);
        Assert.Equal(code, result.Code);
        Assert.Equal(code.EndsWith(".correct", StringComparison.Ordinal), result.Values.ContainsKey("x"));
    }

    [Fact]
    public void The_codes_are_the_registered_ones_and_each_can_be_reached()
    {
        var emitted = Catalog.Validators["markup-answer@1"].Emits.ToList();
        Assert.Equal(FeedbackCodes.MarkupMisconceptions, emitted);
        var given = new HashSet<string>(StringComparer.Ordinal);
        foreach (var id in new[] { "markup-small", "markup-medium", "markup-large" }.Select(n => $"numbers.markup.{n}"))
        {
            var definition = Catalog.Definitions[$"{id}@1"];
            var validator = ValidatorRegistry.Default().Get(definition.Validator);
            foreach (var question in QuestionPool.For(definition, GeneratorRegistry.Default()).Questions.Take(300).Select(q => Resolver.Resolve(new InstanceIdentity(id, 1, q.Seed))))
            {
                var (a, b) = (question.A, question.B);
                foreach (var v in new[] { a * b / 100, a - a * b / 100, a + b, -1 })
                {
                    given.Add(validator.Validate(question, validator.Read(v.ToString(System.Globalization.CultureInfo.InvariantCulture))).Code);
                }
            }
        }

        Assert.Subset(given, emitted.ToHashSet());
    }

    // The working (FR-003).

    [Fact]
    public void The_working_finds_the_rise_and_names_the_new_price_last()
    {
        var steps = Steps(Question(400, 25));
        Assert.Equal(["explain.markup.start", "explain.markup.rise", "explain.markup.solved"], steps.Select(s => s.Text.Code));
        Assert.Equal([false, false, true], steps.Select(s => s.Reveals));
        Assert.All(steps, s => Assert.Equal((400, 25), (Int(s.Visual["price"]), Int(s.Visual["percent"]))));
        Assert.False(steps[0].Visual.ContainsKey("rise"));
        Assert.Equal(100, Int(steps[1].Visual["rise"]));
        Assert.Equal(500, Int(steps[2].Visual["x"]));
        Assert.All(steps.Take(2), s => Assert.DoesNotContain(s.Text.Values.Values.Concat(s.Visual.Values), v => Equals(v, 500)));
    }

    [Fact]
    public void Questions_the_working_cannot_show_are_refused()
    {
        Assert.Throws<UnsupportedStepsException>(() => Steps(Question(400, 15)));
        Assert.Throws<UnsupportedStepsException>(() => StepModels.ForValues(50, 100, "markup-bar", StepKind.Help, null, null, QuestionForms.Markup));
        // It reads a and b only, so a third number would be ignored.
        Assert.Throws<UnsupportedStepsException>(() => StepModels.ForValues(400, 25, "markup-bar", StepKind.Help, 3, null, QuestionForms.Markup));
    }

    // Lessons (FR-005).

    [Theory]
    [InlineData(400, 25, true)] // the visual
    [InlineData(400, 20, false)]
    [InlineData(300, 25, false)]
    public void A_visual_of_the_same_question_shows_the_answer(int a, int b, bool discloses)
    {
        var visual = new LessonVisual(QuestionForms.Markup, new Dictionary<string, int> { ["a"] = 400, ["b"] = 25 });
        Assert.Equal(discloses, LessonDisclosure.For(new LessonFacts([], [visual]), Question(a, b)).Discloses);
    }

    [Fact]
    public void A_discount_visual_of_the_same_numbers_does_not()
    {
        var visual = new LessonVisual(QuestionForms.Discount, new Dictionary<string, int> { ["a"] = 400, ["b"] = 25 });
        Assert.False(LessonDisclosure.For(new LessonFacts([], [visual]), Question(400, 25)).Discloses);
    }

    [Theory]
    [InlineData(new[] { "400 \\cdot 25 : 100 = 100", "400 + 100 = 500" }, true)]
    [InlineData(new[] { "400 \\cdot 25 ÷ 100 = 100", "100 + 400 = 500" }, true)]
    [InlineData(new[] { "400 \\cdot 125 : 100 = 500" }, true)] // the whole new share
    [InlineData(new[] { "125 % \\cdot 400 = 500" }, true)]
    [InlineData(new[] { "400 \\cdot 125 \\% = 500" }, true)]
    [InlineData(new[] { "\\frac{125}{100} \\cdot 400 = 500" }, true)] // the share as a fraction first (PR 125 review)
    [InlineData(new[] { "400 \\cdot \\frac{125}{100} = 500" }, true)]
    [InlineData(new[] { "25 % \\cdot 400 = 100", "400 + 100 = 500" }, true)]
    [InlineData(new[] { "400 \\cdot 25 : 100 = 100" }, false)] // the rise only
    [InlineData(new[] { "400 + 100 = 500" }, false)]
    [InlineData(new[] { "400 \\cdot 25 : 100 = 100", "400 - 100 = 300" }, false)] // the cut, not the rise
    public void The_rise_and_then_the_new_price_written_out_show_it(string[] written, bool discloses)
    {
        var facts = new LessonFacts([.. written.Select(w => new LessonExpression(w))], []);
        Assert.Equal(discloses, LessonDisclosure.For(facts, Question(400, 25)).Discloses);
    }

    [Fact]
    public void The_check_asks_nothing_the_lesson_has_answered()
    {
        foreach (var lang in new[] { "nb", "en" })
        {
            var facts = Catalog.Translation("markup", lang).Facts;
            Assert.Empty(Catalog.Checks["numbers.markup.check@1"].Questions
                .Select(q => Resolver.Resolve(new InstanceIdentity(q.Definition, q.Version, Seed.Parse(q.Seed!))))
                .Where(question => LessonDisclosure.For(facts, question).Discloses)
                .Select(question => question.Prompt));
            Assert.True(LessonDisclosure.For(facts, Question(400, 25)).Discloses);
            Assert.True(LessonDisclosure.For(facts, Question(60, 100)).Discloses);
        }
    }
}
