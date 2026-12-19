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
/// Sharing in a ratio (specs/038): the generator, how a question is written, judging an answer, the bar in the working,
/// and when a lesson shows the answer. A question shares <c>c</c> kr in the ratio <c>a : b</c> and asks for the first
/// share.
/// </summary>
public sealed class RatioShareTests
{
    private static readonly ContentCatalog Catalog = ContentLoader.Load(RepositoryContent.Root);
    private static readonly InstanceResolver Resolver = new(Catalog, GeneratorRegistry.Default(), ValidatorRegistry.Default());

    private static Instance Question(int a, int b, int c) => new(
        new InstanceIdentity("numbers.test", 1, null),
        "numbers.ratio",
        a,
        b,
        new RepresentationRoles(["ratio-bar"], ["ratio-bar"]),
        null,
        new NamedVersion("ratio-share-answer", 1),
        QuestionForms.RatioShare,
        c);

    private static ValidationResult Judge(Instance question, string text)
    {
        var validator = ValidatorRegistry.Default().Get(question.Validator);
        return validator.Validate(question, validator.Read(text));
    }

    private static IReadOnlyList<StepModel> Steps(Instance question) => StepModels.For(question, "ratio-bar", StepKind.Help);

    private static int Int(object value) => Convert.ToInt32(value, System.Globalization.CultureInfo.InvariantCulture);

    // The generator (FR-001, FR-002, FR-006).

    [Theory]
    [InlineData("numbers.ratio.ratio-small", 60)]
    [InlineData("numbers.ratio.ratio-medium", 342)]
    [InlineData("numbers.ratio.ratio-large", 1564)]
    public void Each_family_has_its_pool(string id, int size)
    {
        Assert.Equal(size, QuestionPool.For(Catalog.Definitions[$"{id}@1"], GeneratorRegistry.Default()).Questions.Count);
    }

    [Fact]
    public void The_generator_gives_the_ratio_and_the_whole()
    {
        var small = SignedGenerator.RatioShare().EnumerateOperands(Catalog.Definitions["numbers.ratio.ratio-small@1"]);
        Assert.Equal([new Operands(1, 2, 3), new Operands(1, 2, 6)], small.Take(2));
        Assert.DoesNotContain(small, q => q.A == q.B);
        Assert.All(small, q => Assert.Equal(0, q.C!.Value % (q.A + q.B)));
    }

    [Theory]
    [InlineData(2, 3, 30, 6, 12)]
    [InlineData(3, 1, 20, 5, 15)]
    [InlineData(1, 4, 25, 5, 5)] // one part is the answer
    [InlineData(6, 7, 650, 50, 300)]
    public void The_answer_goes_through_one_part(int a, int b, int c, int part, int x)
    {
        Assert.Equal(part, RatioShare.Part(a, b, c));
        Assert.Equal(x, RatioShare.Answer(a, b, c));
        Assert.Equal($"ratio({a}, {b}, {c})", Question(a, b, c).Prompt);
    }

    [Theory]
    [InlineData(2, 2, 20)] // the same share
    [InlineData(2, 4, 30)] // not in its simplest form
    [InlineData(2, 3, 31)] // no whole part
    [InlineData(0, 3, 30)]
    [InlineData(8, 3, 33)]
    [InlineData(2, 3, 255)] // 51 kr a part
    public void It_asks_only_ratios_in_simplest_form_with_whole_parts(int a, int b, int c)
    {
        Assert.False(RatioShare.Supports(a, b, c));
    }

    // Judging (FR-001).

    [Theory]
    [InlineData(2, 3, 30, "12", "ratio.correct")]
    [InlineData(2, 3, 30, "18", "ratio.other")]
    [InlineData(2, 3, 30, "6", "ratio.part")]
    [InlineData(2, 3, 30, "15", "ratio.half")]
    [InlineData(1, 4, 25, "5", "ratio.correct")] // one part, and the answer
    [InlineData(2, 3, 30, "10", "ratio.generic")]
    [InlineData(2, 3, 30, "12 kr", "ratio.correct")]
    [InlineData(2, 3, 30, "12 kroner", "ratio.correct")]
    [InlineData(2, 3, 30, "12 cm", "invalid.notAnInteger")]
    public void A_wrong_answer_gets_one_code(int a, int b, int c, string text, string code)
    {
        var result = Judge(Question(a, b, c), text);
        Assert.Equal(code, result.Code);
        Assert.Equal(code.EndsWith(".correct", StringComparison.Ordinal), result.Values.ContainsKey("x"));
    }

    [Fact]
    public void The_codes_are_the_registered_ones_and_each_can_be_reached()
    {
        var emitted = Catalog.Validators["ratio-share-answer@1"].Emits.ToList();
        Assert.Equal(FeedbackCodes.RatioMisconceptions, emitted);
        var given = new HashSet<string>(StringComparer.Ordinal);
        foreach (var id in new[] { "ratio-small", "ratio-medium", "ratio-large" }.Select(n => $"numbers.ratio.{n}"))
        {
            var definition = Catalog.Definitions[$"{id}@1"];
            var validator = ValidatorRegistry.Default().Get(definition.Validator);
            foreach (var question in QuestionPool.For(definition, GeneratorRegistry.Default()).Questions.Take(300).Select(q => Resolver.Resolve(new InstanceIdentity(id, 1, q.Seed))))
            {
                var (a, b, c) = (question.A, question.B, question.C!.Value);
                var part = c / (a + b);
                foreach (var v in new[] { b * part, part, c / 2, -1 })
                {
                    given.Add(validator.Validate(question, validator.Read(v.ToString(System.Globalization.CultureInfo.InvariantCulture))).Code);
                }
            }
        }

        Assert.Subset(given, emitted.ToHashSet());
    }

    // The working (FR-003).

    [Fact]
    public void The_working_finds_one_part_and_names_the_share_last()
    {
        var steps = Steps(Question(2, 3, 30));
        Assert.Equal(["explain.ratio.start", "explain.ratio.part", "explain.ratio.solved"], steps.Select(s => s.Text.Code));
        Assert.Equal([false, false, true], steps.Select(s => s.Reveals));
        Assert.All(steps, s => Assert.Equal((2, 3, 30), (Int(s.Visual["first"]), Int(s.Visual["second"]), Int(s.Visual["whole"]))));
        Assert.Equal(5, Int(steps[0].Text.Values["n"]));
        Assert.False(steps[0].Visual.ContainsKey("part"));
        Assert.Equal(6, Int(steps[1].Visual["part"]));
        Assert.Equal(12, Int(steps[2].Visual["x"]));
        Assert.All(steps.Take(2), s => Assert.DoesNotContain(s.Text.Values.Values.Concat(s.Visual.Values), v => Equals(v, 12)));
    }

    [Fact]
    public void When_Ada_has_one_part_the_part_comes_on_the_last_step()
    {
        var steps = Steps(Question(1, 4, 25));
        Assert.Equal(["explain.ratio.start", "explain.ratio.single"], steps.Select(s => s.Text.Code));
        Assert.Equal([false, true], steps.Select(s => s.Reveals));
        Assert.False(steps[0].Visual.ContainsKey("part"));
        Assert.Equal((5, 5), (Int(steps[1].Visual["part"]), Int(steps[1].Visual["x"])));
    }

    [Fact]
    public void Questions_the_working_cannot_show_are_refused()
    {
        Assert.Throws<UnsupportedStepsException>(() => Steps(Question(2, 4, 30)));
        Assert.Throws<UnsupportedStepsException>(() => StepModels.ForValues(2, 3, "ratio-bar", StepKind.Help, null, null, QuestionForms.RatioShare));
    }

    // Lessons (FR-005).

    [Theory]
    [InlineData(2, 3, 30, true)] // the visual
    [InlineData(3, 2, 30, false)] // the other way round: Ben's share
    [InlineData(2, 3, 35, false)]
    public void A_visual_of_the_same_question_shows_the_answer(int a, int b, int c, bool discloses)
    {
        var visual = new LessonVisual(QuestionForms.RatioShare, new Dictionary<string, int> { ["a"] = 2, ["b"] = 3, ["c"] = 30 });
        Assert.Equal(discloses, LessonDisclosure.For(new LessonFacts([], [visual]), Question(a, b, c)).Discloses);
    }

    [Theory]
    [InlineData(new[] { "30 : 5 = 6", "2 \\cdot 6 = 12" }, true)]
    [InlineData(new[] { "\\frac{30}{5} = 6", "6 \\cdot 2 = 12" }, true)]
    [InlineData(new[] { "30 ÷ (2 + 3) = 6", "2 \\cdot 6 = 12" }, true)]
    [InlineData(new[] { "30 : 5 = 6" }, false)] // one part only
    [InlineData(new[] { "2 \\cdot 6 = 12" }, false)]
    public void One_part_and_then_the_share_written_out_show_it(string[] written, bool discloses)
    {
        var facts = new LessonFacts([.. written.Select(w => new LessonExpression(w))], []);
        Assert.Equal(discloses, LessonDisclosure.For(facts, Question(2, 3, 30)).Discloses);
    }

    [Fact]
    public void When_the_first_has_one_part_that_part_is_the_share()
    {
        var facts = new LessonFacts([new LessonExpression("25 : 5 = 5")], []);
        Assert.True(LessonDisclosure.For(facts, Question(1, 4, 25)).Discloses);
    }

    [Fact]
    public void The_check_asks_nothing_the_lesson_has_answered()
    {
        foreach (var lang in new[] { "nb", "en" })
        {
            var facts = Catalog.Translation("ratio", lang).Facts;
            Assert.Empty(Catalog.Checks["numbers.ratio.check@1"].Questions
                .Select(q => Resolver.Resolve(new InstanceIdentity(q.Definition, q.Version, Seed.Parse(q.Seed!))))
                .Where(question => LessonDisclosure.For(facts, question).Discloses)
                .Select(question => question.Prompt));
            Assert.True(LessonDisclosure.For(facts, Question(2, 3, 30)).Discloses);
            Assert.True(LessonDisclosure.For(facts, Question(3, 1, 20)).Discloses);
        }
    }
}
