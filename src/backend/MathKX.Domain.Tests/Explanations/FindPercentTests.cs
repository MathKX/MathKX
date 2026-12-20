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
/// Finding the percent (specs/045): the generator, how a question is written, judging an answer, the strip in the
/// working, and when a lesson shows the answer. A question says that of <c>b</c> pupils, <c>a</c> cycle to school,
/// and asks what percentage of the pupils cycle.
/// </summary>
public sealed class FindPercentTests
{
    private static readonly ContentCatalog Catalog = ContentLoader.Load(RepositoryContent.Root);
    private static readonly InstanceResolver Resolver = new(Catalog, GeneratorRegistry.Default(), ValidatorRegistry.Default());

    private static Instance Question(int a, int b) => new(
        new InstanceIdentity("numbers.test", 1, null),
        "numbers.find-the-percent",
        a,
        b,
        new RepresentationRoles(["find-percent-bar"], ["find-percent-bar"]),
        null,
        new NamedVersion("find-percent-answer", 1),
        QuestionForms.FindPercent);

    private static ValidationResult Judge(Instance question, string text)
    {
        var validator = ValidatorRegistry.Default().Get(question.Validator);
        return validator.Validate(question, validator.Read(text));
    }

    private static IReadOnlyList<StepModel> Steps(Instance question) => StepModels.For(question, "find-percent-bar", StepKind.Help);

    private static int Int(object value) => Convert.ToInt32(value, System.Globalization.CultureInfo.InvariantCulture);

    // The generator (FR-001, FR-002, FR-006).

    [Theory]
    [InlineData("numbers.find-the-percent.find-percent-small", 45)]
    [InlineData("numbers.find-the-percent.find-percent-medium", 250)]
    [InlineData("numbers.find-the-percent.find-percent-large", 990)]
    public void Each_family_has_its_pool(string id, int size)
    {
        Assert.Equal(size, QuestionPool.For(Catalog.Definitions[$"{id}@1"], GeneratorRegistry.Default()).Questions.Count);
    }

    [Fact]
    public void The_generator_gives_a_part_and_a_whole()
    {
        var small = SignedGenerator.FindPercent().EnumerateOperands(Catalog.Definitions["numbers.find-the-percent.find-percent-small@1"]);
        Assert.Equal([new Operands(2, 4), new Operands(3, 4)], small.Take(2));
        Assert.All(small, q => Assert.True(FindPercent.Supports(q.A, q.B)));
    }

    [Theory]
    [InlineData(15, 60, 1, 4, 25)]
    [InlineData(9, 12, 3, 4, 75)]
    [InlineData(3, 10, 3, 10, 30)]
    [InlineData(72, 180, 2, 5, 40)]
    public void The_percentage_is_the_fraction_in_hundredths(int a, int b, int p, int q, int x)
    {
        Assert.Equal((p, q), (FindPercent.Top(a, b), FindPercent.Bottom(a, b)));
        Assert.Equal(x, FindPercent.Answer(a, b));
        Assert.Equal($"find-percent({a}, {b})", Question(a, b).Prompt);
    }

    [Theory]
    [InlineData(2, 3)] // not a whole percent
    [InlineData(1, 4)] // one pupil, which the words cannot say
    [InlineData(1, 50)] // 50 parts are too many to draw
    [InlineData(10, 10)] // the part is the whole
    [InlineData(0, 10)]
    [InlineData(10, 500)] // too many pupils
    [InlineData(25, 100)] // the percent is the number of pupils who cycle
    [InlineData(4, 20)] // the percent is the number of pupils
    [InlineData(1, 10)] // the percent is the number of parts, which the working shows first
    public void It_asks_only_whole_percents_the_working_does_not_show_early(int a, int b)
    {
        Assert.False(FindPercent.Supports(a, b));
    }

    // Judging (FR-001).

    [Theory]
    [InlineData(15, 60, "25", "portion.correct")]
    [InlineData(15, 60, "15", "portion.count")]
    [InlineData(15, 60, "75", "portion.other")]
    [InlineData(15, 60, "4", "portion.flipped")]
    [InlineData(15, 60, "26", "portion.generic")]
    [InlineData(15, 60, "25 %", "portion.correct")]
    [InlineData(15, 60, "25%", "portion.correct")]
    [InlineData(15, 60, "25 prosent", "portion.correct")]
    [InlineData(15, 60, "25 kr", "invalid.notAnInteger")]
    [InlineData(9, 12, "1", "portion.generic")] // 12 : 9 is no whole number
    public void A_wrong_answer_gets_one_code(int a, int b, string text, string code)
    {
        var result = Judge(Question(a, b), text);
        Assert.Equal(code, result.Code);
        Assert.Equal(code.EndsWith(".correct", StringComparison.Ordinal), result.Values.ContainsKey("x"));
    }

    [Fact]
    public void The_codes_are_the_registered_ones_and_each_can_be_reached()
    {
        var emitted = Catalog.Validators["find-percent-answer@1"].Emits.ToList();
        Assert.Equal(FeedbackCodes.FindPercentMisconceptions, emitted);
        var given = new HashSet<string>(StringComparer.Ordinal);
        foreach (var id in new[] { "find-percent-small", "find-percent-medium", "find-percent-large" }.Select(n => $"numbers.find-the-percent.{n}"))
        {
            var definition = Catalog.Definitions[$"{id}@1"];
            var validator = ValidatorRegistry.Default().Get(definition.Validator);
            foreach (var question in QuestionPool.For(definition, GeneratorRegistry.Default()).Questions.Take(300).Select(q => Resolver.Resolve(new InstanceIdentity(id, 1, q.Seed))))
            {
                var (a, b) = (question.A, question.B);
                foreach (var v in new[] { a, 100 - (a * 100 / b), b / a, -1 })
                {
                    given.Add(validator.Validate(question, validator.Read(v.ToString(System.Globalization.CultureInfo.InvariantCulture))).Code);
                }
            }
        }

        Assert.Subset(given, emitted.ToHashSet());
    }

    // The working (FR-003).

    [Theory]
    [InlineData(9, 12, "explain.findPercent.simplify", "explain.findPercent.solved")]
    [InlineData(15, 60, "explain.findPercent.simplify", "explain.findPercent.solvedOne")]
    [InlineData(3, 10, "explain.findPercent.parts", "explain.findPercent.solved")]
    public void The_working_cuts_the_strip_into_parts_and_names_the_percent_last(int a, int b, string cut, string solved)
    {
        var steps = Steps(Question(a, b));
        var x = FindPercent.Answer(a, b);
        Assert.Equal(["explain.findPercent.start", cut, solved], steps.Select(s => s.Text.Code));
        Assert.Equal([false, false, true], steps.Select(s => s.Reveals));
        Assert.All(steps, s => Assert.Equal((a, b), (Int(s.Visual["part"]), Int(s.Visual["whole"]))));
        Assert.False(steps[0].Visual.ContainsKey("bottom"));
        Assert.Equal((FindPercent.Top(a, b), FindPercent.Bottom(a, b)), (Int(steps[1].Visual["top"]), Int(steps[1].Visual["bottom"])));
        Assert.False(steps[1].Visual.ContainsKey("each"));
        Assert.Equal((FindPercent.Each(a, b), x), (Int(steps[2].Visual["each"]), Int(steps[2].Visual["x"])));
        Assert.All(steps.Take(2), s => Assert.DoesNotContain(s.Text.Values.Values.Concat(s.Visual.Values), v => Equals(v, x)));
    }

    [Fact]
    public void No_question_shows_its_answer_before_the_last_step()
    {
        foreach (var id in new[] { "find-percent-small", "find-percent-medium", "find-percent-large" }.Select(n => $"numbers.find-the-percent.{n}@1"))
        {
            foreach (var (a, b) in SignedGenerator.FindPercent().EnumerateOperands(Catalog.Definitions[id]).Select(q => (q.A, q.B)))
            {
                var x = FindPercent.Answer(a, b);
                Assert.All(Steps(Question(a, b)).Take(2), s => Assert.DoesNotContain(s.Text.Values.Values.Concat(s.Visual.Values), v => Equals(v, x)));
            }
        }
    }

    [Fact]
    public void Questions_the_working_cannot_show_are_refused()
    {
        Assert.Throws<UnsupportedStepsException>(() => Steps(Question(1, 3)));
        Assert.Throws<UnsupportedStepsException>(() => StepModels.ForValues(25, 100, "find-percent-bar", StepKind.Help, null, null, QuestionForms.FindPercent));
        // It reads a and b only, so a third number would be ignored.
        Assert.Throws<UnsupportedStepsException>(() => StepModels.ForValues(15, 60, "find-percent-bar", StepKind.Help, 3, null, QuestionForms.FindPercent));
    }

    // Lessons (FR-005).

    [Theory]
    [InlineData(15, 60, true)] // the visual
    [InlineData(3, 12, false)] // the same fraction, another question
    [InlineData(20, 80, false)]
    public void A_visual_of_the_same_question_shows_the_answer(int a, int b, bool discloses)
    {
        var visual = new LessonVisual(QuestionForms.FindPercent, new Dictionary<string, int> { ["a"] = 15, ["b"] = 60 });
        Assert.Equal(discloses, LessonDisclosure.For(new LessonFacts([], [visual]), Question(a, b)).Discloses);
    }

    [Theory]
    [InlineData(new[] { "\\frac{15}{60} = 25 %" }, true)] // the fraction and its percentage
    [InlineData(new[] { "\\frac{15}{60} = \\frac{25}{100}" }, true)]
    [InlineData(new[] { "\\frac{1}{4} = 25 \\%" }, true)] // in lowest terms
    [InlineData(new[] { "100 : 4 = 25" }, true)] // one part of four
    [InlineData(new[] { "15 \\cdot 100 : 60 = 25" }, true)] // the whole calculation
    [InlineData(new[] { "\\frac{15 \\cdot 100}{60} = 25" }, true)]
    [InlineData(new[] { "15 : 60 \\cdot 100 = 25" }, true)]
    [InlineData(new[] { "\\frac{15}{60} = \\frac{1}{4}" }, false)] // the fraction only
    [InlineData(new[] { "60 : 15 = 4" }, false)]
    [InlineData(new[] { "15 + 60 = 75" }, false)]
    public void The_percentage_written_out_shows_it(string[] written, bool discloses)
    {
        var facts = new LessonFacts([.. written.Select(w => new LessonExpression(w))], []);
        Assert.Equal(discloses, LessonDisclosure.For(facts, Question(15, 60)).Discloses);
    }

    [Theory]
    [InlineData("Det er $\\frac{15}{60} = 25$ % av elevene.", true)] // the sign after the mathematics (PR 127 review)
    [InlineData("Det er $\\frac{15}{60} = 25$\u00a0%.", true)]
    [InlineData("Det er $\\frac{15}{60} = 25 %$.", true)]
    [InlineData("Det er $\\frac{15}{60} = 25$ elever.", false)]
    public void A_percent_sign_after_the_mathematics_belongs_to_it(string paragraph, bool discloses)
    {
        var facts = LessonFactsReader.Read("---\ntitle: T\nobjective: O\n---\n\n" + paragraph + "\n");
        Assert.Equal(discloses, LessonDisclosure.For(facts, Question(15, 60)).Discloses);
    }

    [Fact]
    public void Three_parts_of_four_need_both_calculations()
    {
        var once = new LessonFacts([new LessonExpression("100 : 4 = 25")], []);
        var twice = new LessonFacts([new LessonExpression("100 : 4 = 25"), new LessonExpression("3 \\cdot 25 = 75")], []);
        Assert.False(LessonDisclosure.For(once, Question(9, 12)).Discloses);
        Assert.True(LessonDisclosure.For(twice, Question(9, 12)).Discloses);
    }

    [Fact]
    public void The_check_asks_nothing_the_lesson_has_answered()
    {
        foreach (var lang in new[] { "nb", "en" })
        {
            var facts = Catalog.Translation("find-the-percent", lang).Facts;
            Assert.Empty(Catalog.Checks["numbers.find-the-percent.check@1"].Questions
                .Select(q => Resolver.Resolve(new InstanceIdentity(q.Definition, q.Version, Seed.Parse(q.Seed!))))
                .Where(question => LessonDisclosure.For(facts, question).Discloses)
                .Select(question => question.Prompt));
            Assert.True(LessonDisclosure.For(facts, Question(15, 60)).Discloses);
            Assert.True(LessonDisclosure.For(facts, Question(3, 10)).Discloses);
        }
    }
}
