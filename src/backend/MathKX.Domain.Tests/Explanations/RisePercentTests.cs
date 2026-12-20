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
/// The percentage a price is raised by (specs/048): the generator, how a question is written, judging an answer, the
/// strip in the working, and when a lesson shows the answer. A question says that a bike cost <c>a</c> kr and now costs
/// <c>b</c> kr, and asks by how many percent the price is raised.
/// </summary>
public sealed class RisePercentTests
{
    private static readonly ContentCatalog Catalog = ContentLoader.Load(RepositoryContent.Root);
    private static readonly InstanceResolver Resolver = new(Catalog, GeneratorRegistry.Default(), ValidatorRegistry.Default());
    private static readonly string[] Families = ["rise-percent-small", "rise-percent-medium", "rise-percent-large"];

    private static Instance Question(int a, int b) => new(
        new InstanceIdentity("numbers.test", 1, null),
        "numbers.rise-percent",
        a,
        b,
        new RepresentationRoles(["rise-percent-bar"], ["rise-percent-bar"]),
        null,
        new NamedVersion("rise-percent-answer", 1),
        QuestionForms.RisePercent);

    private static ValidationResult Judge(Instance question, string text)
    {
        var validator = ValidatorRegistry.Default().Get(question.Validator);
        return validator.Validate(question, validator.Read(text));
    }

    private static IReadOnlyList<StepModel> Steps(Instance question) => StepModels.For(question, "rise-percent-bar", StepKind.Help);

    private static int Int(object value) => Convert.ToInt32(value, System.Globalization.CultureInfo.InvariantCulture);

    // The generator (FR-001, FR-002, FR-006).

    [Theory]
    [InlineData("numbers.rise-percent.rise-percent-small", 42)]
    [InlineData("numbers.rise-percent.rise-percent-medium", 140)]
    [InlineData("numbers.rise-percent.rise-percent-large", 176)]
    public void Each_family_has_its_pool(string id, int size)
    {
        Assert.Equal(size, QuestionPool.For(Catalog.Definitions[$"{id}@1"], GeneratorRegistry.Default()).Questions.Count);
    }

    [Fact]
    public void The_generator_gives_an_old_and_a_new_price()
    {
        var small = SignedGenerator.RisePercent().EnumerateOperands(Catalog.Definitions["numbers.rise-percent.rise-percent-small@1"]);
        Assert.Equal([new Operands(20, 30), new Operands(40, 50)], small.Take(2));
        Assert.All(small, q => Assert.True(RisePercent.Supports(q.A, q.B)));
    }

    [Theory]
    [InlineData(400, 500, 100, 1, 4, 25, 25)]
    [InlineData(50, 80, 30, 3, 5, 20, 60)]
    [InlineData(160, 280, 120, 3, 4, 25, 75)]
    [InlineData(400, 680, 280, 7, 10, 10, 70)]
    public void The_rise_is_a_fraction_of_the_old_price(int a, int b, int d, int p, int q, int each, int x)
    {
        Assert.Equal((d, p, q, each), (RisePercent.Rise(a, b), RisePercent.Top(a, b), RisePercent.Bottom(a, b), RisePercent.Each(a, b)));
        Assert.Equal(x, RisePercent.Answer(a, b));
        Assert.Equal($"rise-percent({a}, {b})", Question(a, b).Prompt);
    }

    [Theory]
    [InlineData(300, 400)] // a third: not a whole percent
    [InlineData(100, 110)] // 10 %, which is the rise in kroner
    [InlineData(200, 240)] // supported: 1/5 is one part, so its percent, the answer, comes on the last step only
    [InlineData(500, 509)] // not multiples of 10
    [InlineData(600, 1010)] // over 1000 kr
    [InlineData(100, 100)] // no rise
    [InlineData(100, 200)] // a rise of 100 %
    [InlineData(300, 700)] // more than doubled
    [InlineData(500, 510)] // 1/50: too many parts
    [InlineData(20, 30)] // supported: 1/2, 50 %
    [InlineData(int.MaxValue, 10)]
    [InlineData(10, int.MaxValue)]
    public void It_asks_only_whole_percents_the_working_does_not_show_early(int a, int b)
    {
        Assert.Equal((a == 20 && b == 30) || (a == 200 && b == 240), RisePercent.Supports(a, b));
    }

    // Judging (FR-001).

    [Theory]
    [InlineData(200, 250, "25", "rise.correct")]
    [InlineData(200, 250, "25 %", "rise.correct")]
    [InlineData(200, 250, "25 prosent", "rise.correct")]
    [InlineData(200, 250, "50", "rise.amount")]
    [InlineData(200, 250, "125", "rise.total")]
    [InlineData(200, 250, "20", "rise.newBase")]
    [InlineData(200, 250, "26", "rise.generic")]
    [InlineData(160, 280, "43", "rise.generic")] // 120/280 is not a whole percent
    [InlineData(200, 250, "25 kr", "invalid.notAnInteger")]
    public void A_wrong_answer_gets_one_code(int a, int b, string text, string code)
    {
        var result = Judge(Question(a, b), text);
        Assert.Equal(code, result.Code);
        Assert.Equal(code.EndsWith(".correct", StringComparison.Ordinal), result.Values.ContainsKey("x"));
    }

    [Fact]
    public void The_codes_are_the_registered_ones_and_each_can_be_reached()
    {
        var emitted = Catalog.Validators["rise-percent-answer@1"].Emits.ToList();
        Assert.Equal(FeedbackCodes.RisePercentMisconceptions, emitted);
        var given = new HashSet<string>(StringComparer.Ordinal);
        foreach (var id in Families.Select(n => $"numbers.rise-percent.{n}"))
        {
            var definition = Catalog.Definitions[$"{id}@1"];
            var validator = ValidatorRegistry.Default().Get(definition.Validator);
            foreach (var question in QuestionPool.For(definition, GeneratorRegistry.Default()).Questions.Select(q => Resolver.Resolve(new InstanceIdentity(id, 1, q.Seed))))
            {
                var (a, b) = (question.A, question.B);
                var d = RisePercent.Rise(a, b);
                foreach (var v in new[] { d, 100 + RisePercent.Answer(a, b), d * 100 / b, -1 })
                {
                    given.Add(validator.Validate(question, validator.Read(v.ToString(System.Globalization.CultureInfo.InvariantCulture))).Code);
                }
            }
        }

        Assert.Subset(given, emitted.ToHashSet());
    }

    // The working (FR-003).

    [Theory]
    [InlineData(400, 500, "explain.risePercent.simplify", "explain.risePercent.solvedOne")]
    [InlineData(50, 80, "explain.risePercent.simplify", "explain.risePercent.solved")]
    [InlineData(20, 30, "explain.risePercent.simplify", "explain.risePercent.solvedOne")]
    public void The_working_finds_the_rise_and_names_the_percent_last(int a, int b, string rise, string solved)
    {
        var steps = Steps(Question(a, b));
        Assert.Equal(["explain.risePercent.start", rise, solved], steps.Select(s => s.Text.Code));
        Assert.Equal([false, false, true], steps.Select(s => s.Reveals));
        Assert.All(steps, s => Assert.Equal((a, b), (Int(s.Visual["price"]), Int(s.Visual["now"]))));
        Assert.False(steps[0].Visual.ContainsKey("rise"));
        Assert.Equal((RisePercent.Rise(a, b), RisePercent.Top(a, b), RisePercent.Bottom(a, b)), (Int(steps[1].Visual["rise"]), Int(steps[1].Visual["top"]), Int(steps[1].Visual["bottom"])));
        Assert.False(steps[1].Visual.ContainsKey("x"));
        Assert.Equal(RisePercent.Answer(a, b), Int(steps[2].Visual["x"]));
    }

    [Fact]
    public void A_rise_that_cannot_be_simplified_is_cut_into_as_many_parts_as_kroner()
    {
        var parts = new[] { 20, 30, 50, 60, 70, 90 }.SelectMany(a => Enumerable.Range(1, a / 10 - 1).Select(k => (a, b: a + k * 10)))
            .Where(q => RisePercent.Supports(q.a, q.b) && RisePercent.Top(q.a, q.b) == RisePercent.Rise(q.a, q.b));
        Assert.Empty(parts); // prices are multiples of 10, so the fraction always simplifies by 10
    }

    [Fact]
    public void No_question_shows_its_answer_before_the_last_step()
    {
        foreach (var id in Families.Select(n => $"numbers.rise-percent.{n}@1"))
        {
            foreach (var (a, b) in SignedGenerator.RisePercent().EnumerateOperands(Catalog.Definitions[id]).Select(q => (q.A, q.B)))
            {
                var x = RisePercent.Answer(a, b);
                Assert.All(Steps(Question(a, b)).Take(2), s => Assert.DoesNotContain(s.Text.Values.Values.Concat(s.Visual.Values), v => Equals(v, x)));
            }
        }
    }

    [Fact]
    public void Questions_the_working_cannot_show_are_refused()
    {
        Assert.Throws<UnsupportedStepsException>(() => Steps(Question(300, 400)));
        Assert.Throws<UnsupportedStepsException>(() => StepModels.ForValues(100, 110, "rise-percent-bar", StepKind.Help, null, null, QuestionForms.RisePercent));
        // It reads a and b only, so a third number would be ignored.
        Assert.Throws<UnsupportedStepsException>(() => StepModels.ForValues(400, 500, "rise-percent-bar", StepKind.Help, 3, null, QuestionForms.RisePercent));
    }

    // Lessons (FR-005).

    [Theory]
    [InlineData(400, 500, true)] // the visual
    [InlineData(400, 600, false)] // the same old price, another question
    [InlineData(300, 400, false)]
    public void A_visual_of_the_same_question_shows_the_answer(int a, int b, bool discloses)
    {
        var visual = new LessonVisual(QuestionForms.RisePercent, new Dictionary<string, int> { ["a"] = 400, ["b"] = 500 });
        Assert.Equal(discloses, LessonDisclosure.For(new LessonFacts([], [visual]), Question(a, b)).Discloses);
    }

    [Theory]
    [InlineData(new[] { "\\frac{100}{400} = 25 \\%" }, true)] // the rise as a fraction with its percentage
    [InlineData(new[] { "\\frac{1}{4} = \\frac{25}{100}" }, true)]
    [InlineData(new[] { "100 \\% : 4 = 25 \\%" }, true)] // one part of 100 %
    [InlineData(new[] { "100 \\cdot 100 : 400 = 25" }, true)] // the whole calculation
    [InlineData(new[] { "\\frac{100}{400} \\cdot 100 = 25" }, true)]
    [InlineData(new[] { "125 - 100 = 25" }, true)] // 100 taken from the new price's percent
    [InlineData(new[] { "(500 − 400) \\cdot 100 : 400 = 25" }, true)] // both prices directly
    [InlineData(new[] { "\\frac{(500 - 400) \\cdot 100}{400} = 25" }, true)]
    [InlineData(new[] { "\\frac{500 - 400}{400} \\cdot 100 = 25" }, true)]
    [InlineData(new[] { "{500 − 400}/400 \\cdot 100 = 25" }, true)] // the same fraction with a grouped slash (PR 130 review)
    [InlineData(new[] { "{(500 - 400) \\cdot 100}/400 = 25" }, true)]
    [InlineData(new[] { "{100 \\cdot 100}/400 = 25" }, true)]
    [InlineData(new[] { "500 - 400 = 100" }, false)] // the rise in kroner
    [InlineData(new[] { "\\frac{100}{400} = \\frac{1}{4}" }, false)]
    [InlineData(new[] { "400 + 100 = 500" }, false)] // the check of the answer
    public void The_rise_as_a_percentage_written_out_shows_it(string[] written, bool discloses)
    {
        var facts = new LessonFacts([.. written.Select(w => new LessonExpression(w))], []);
        Assert.Equal(discloses, LessonDisclosure.For(facts, Question(400, 500)).Discloses);
    }

    [Fact]
    public void The_check_asks_nothing_the_lesson_has_answered()
    {
        foreach (var lang in new[] { "nb", "en" })
        {
            var facts = Catalog.Translation("rise-percent", lang).Facts;
            Assert.Empty(Catalog.Checks["numbers.rise-percent.check@1"].Questions
                .Select(q => Resolver.Resolve(new InstanceIdentity(q.Definition, q.Version, Seed.Parse(q.Seed!))))
                .Where(question => LessonDisclosure.For(facts, question).Discloses)
                .Select(question => question.Prompt));
            Assert.True(LessonDisclosure.For(facts, Question(400, 500)).Discloses);
            Assert.True(LessonDisclosure.For(facts, Question(50, 80)).Discloses);
        }
    }
}
