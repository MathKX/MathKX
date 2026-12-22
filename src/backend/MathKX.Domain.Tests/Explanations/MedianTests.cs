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
/// The median (specs/056): the generator, how a question is written, judging an answer, the number line in the working,
/// and when a lesson shows the answer. A question gives four numbers, <c>a</c>, <c>b</c>, <c>c</c>, and <c>d</c>, and
/// asks for their median, midway between the two in the middle.
/// </summary>
public sealed class MedianTests
{
    private static readonly ContentCatalog Catalog = ContentLoader.Load(RepositoryContent.Root);
    private static readonly InstanceResolver Resolver = new(Catalog, GeneratorRegistry.Default(), ValidatorRegistry.Default());

    private static Instance Question(int a, int b, int c, int d) => new(
        new InstanceIdentity("statistics.test", 1, null),
        "statistics.median",
        a,
        b,
        new RepresentationRoles(["median-line"], ["median-line"]),
        null,
        new NamedVersion("median-answer", 1),
        QuestionForms.Median,
        c,
        d);

    private static ValidationResult Judge(Instance question, string text)
    {
        var validator = ValidatorRegistry.Default().Get(question.Validator);
        return validator.Validate(question, validator.Read(text));
    }

    private static IReadOnlyList<StepModel> Steps(Instance question) => StepModels.For(question, "median-line", StepKind.Help);

    private static int Int(object value) => Convert.ToInt32(value, System.Globalization.CultureInfo.InvariantCulture);

    // The generator (FR-001, FR-002, FR-006).

    [Theory]
    [InlineData("statistics.median.median-small", 1440)]
    [InlineData("statistics.median.median-medium", 1440)]
    [InlineData("statistics.median.median-large", 2016)]
    public void Each_family_has_its_pool(string id, int size)
    {
        Assert.Equal(size, QuestionPool.For(Catalog.Definitions[$"{id}@1"], GeneratorRegistry.Default()).Questions.Count);
    }

    [Fact]
    public void The_generator_gives_four_different_numbers()
    {
        var small = SignedGenerator.Median().EnumerateOperands(Catalog.Definitions["statistics.median.median-small@1"]);
        Assert.Equal(new Operands(1, 2, 4, 6), small.First());
        Assert.All(small, q => Assert.True(Median.Supports(q.A, q.B, q.C!.Value, q.D!.Value)));
        var medium = SignedGenerator.Median().EnumerateOperands(Catalog.Definitions["statistics.median.median-medium@1"]);
        Assert.All(medium, q => Assert.All(new[] { q.A, q.B, q.C!.Value, q.D!.Value }, n => Assert.Equal(0, n % 5)));
        var large = SignedGenerator.Median().EnumerateOperands(Catalog.Definitions["statistics.median.median-large@1"]);
        Assert.Contains(large, q => Median.Answer(q.A, q.B, q.C!.Value, q.D!.Value) < 0);
    }

    [Fact]
    public void A_family_that_covers_too_many_questions_is_refused()
    {
        using var temp = new TempContent();
        temp.CopyRepositoryContent();
        temp.Rewrite(Path.Combine("exercises", "statistics", "median-small.json"), text => text.Replace("\"max\": 10", "\"max\": 30", StringComparison.Ordinal));
        var catalog = ContentLoader.Load(temp.Root);
        Assert.Throws<InvalidOperationException>(() => SignedGenerator.Median().EnumerateOperands(catalog.Definitions["statistics.median.median-small@1"]));
    }

    [Theory]
    [InlineData(9, 2, 5, 10, 5, 9, 7)]
    [InlineData(4, 8, 2, 9, 4, 8, 6)]
    [InlineData(15, 10, 25, 40, 15, 25, 20)]
    [InlineData(-4, 2, -6, 6, -4, 2, -1)]
    [InlineData(8, -8, -6, 2, -6, 2, -2)]
    public void The_median_lies_midway_between_the_two_in_the_middle(int a, int b, int c, int d, int low, int high, int x)
    {
        Assert.True(Median.Supports(a, b, c, d));
        Assert.Equal((low, high, x), (Median.Middle(a, b, c, d).Low, Median.Middle(a, b, c, d).High, Median.Answer(a, b, c, d)));
        Assert.Equal($"median({a}, {b}, {c}, {d})", Question(a, b, c, d).Prompt);
    }

    [Theory]
    [InlineData(1, 2, 5, 10)] // 2 and 5 in the middle: the median 3.5 is not whole
    [InlineData(3, 3, 5, 10)] // two the same
    [InlineData(-4, -2, 2, 6)] // the median 0, which the line names
    [InlineData(1, 3, 5, 7)] // the median 4 is the mean
    [InlineData(-22, 2, 6, -2)] // below -20
    [InlineData(4, 8, 2, 102)] // above 100
    public void It_asks_only_four_different_numbers_whose_median_is_whole_not_0_and_not_the_mean(int a, int b, int c, int d)
    {
        Assert.False(Median.Supports(a, b, c, d));
    }

    // Judging (FR-001).

    [Theory]
    [InlineData(4, 8, 2, 9, "6", "median.correct")]
    [InlineData(4, 8, 2, 9, "4", "median.middle")]
    [InlineData(4, 8, 2, 9, "8", "median.middle")]
    [InlineData(4, 8, 2, 9, "12", "median.sum")] // 4 + 8, not halved
    [InlineData(4, 8, 2, 9, "5", "median.unsorted")] // midway between 8 and 2, the two in the middle as they stand
    [InlineData(4, 8, 2, 9, "7", "median.generic")]
    [InlineData(6, 2, 16, 4, "5", "median.correct")]
    [InlineData(6, 2, 16, 4, "7", "median.mean")] // 28 : 4
    [InlineData(6, 2, 16, 4, "9", "median.unsorted")]
    [InlineData(6, 2, 16, 4, "10", "median.sum")]
    [InlineData(8, -8, -6, 2, "-2", "median.correct")]
    [InlineData(8, -8, -6, 2, "−2", "median.correct")]
    [InlineData(8, -8, -6, 2, "-6", "median.middle")]
    [InlineData(8, -8, -6, 2, "-4", "median.sum")]
    [InlineData(8, -8, -6, 2, "-7", "median.unsorted")]
    [InlineData(8, -8, -6, 2, "-1", "median.mean")]
    [InlineData(8, -8, -6, 2, "2", "median.middle")]
    [InlineData(8, -8, -6, 2, "3", "median.generic")]
    [InlineData(4, 8, 2, 9, "6 cm", "invalid.notAnInteger")]
    public void A_wrong_answer_gets_one_code(int a, int b, int c, int d, string text, string code)
    {
        var result = Judge(Question(a, b, c, d), text);
        Assert.Equal(code, result.Code);
        Assert.Equal(code.EndsWith(".correct", StringComparison.Ordinal), result.Values.ContainsKey("x"));
    }

    [Fact]
    public void The_codes_are_the_registered_ones_and_each_can_be_reached()
    {
        var emitted = Catalog.Validators["median-answer@1"].Emits.ToList();
        Assert.Equal(FeedbackCodes.MedianMisconceptions, emitted);
        var given = new HashSet<string>(StringComparer.Ordinal);
        foreach (var id in new[] { "median-small", "median-medium", "median-large" }.Select(n => $"statistics.median.{n}"))
        {
            var definition = Catalog.Definitions[$"{id}@1"];
            var validator = ValidatorRegistry.Default().Get(definition.Validator);
            foreach (var question in QuestionPool.For(definition, GeneratorRegistry.Default()).Questions.Take(300).Select(q => Resolver.Resolve(new InstanceIdentity(id, 1, q.Seed))))
            {
                var (a, b, c, d) = (question.A, question.B, question.C!.Value, question.D!.Value);
                var (low, high) = Median.Middle(a, b, c, d);
                foreach (var v in new[] { low, low + high, (b + c) / 2, (a + b + c + d) / 4, 999 })
                {
                    given.Add(validator.Validate(question, validator.Read(v.ToString(System.Globalization.CultureInfo.InvariantCulture))).Code);
                }
            }
        }

        Assert.Subset(given, emitted.ToHashSet());
    }

    // The working (FR-003).

    [Fact]
    public void The_working_puts_the_numbers_in_order_and_names_the_median_last()
    {
        var steps = Steps(Question(9, 2, 5, 10));
        Assert.Equal(["explain.median.start", "explain.median.middle", "explain.median.solved"], steps.Select(s => s.Text.Code));
        Assert.Equal([false, false, true], steps.Select(s => s.Reveals));
        Assert.All(steps, s => Assert.Equal((9, 2, 5, 10), (Int(s.Visual["a"]), Int(s.Visual["b"]), Int(s.Visual["c"]), Int(s.Visual["d"]))));
        Assert.False(steps[0].Visual.ContainsKey("low"));
        Assert.Equal((5, 9), (Int(steps[1].Visual["low"]), Int(steps[1].Visual["high"])));
        Assert.Equal((2, 5, 9, 10), (Int(steps[1].Text.Values["p"]), Int(steps[1].Text.Values["q"]), Int(steps[1].Text.Values["r"]), Int(steps[1].Text.Values["s"])));
        Assert.Equal((14, 7), (Int(steps[2].Visual["sum"]), Int(steps[2].Visual["x"])));
        Assert.Equal((5, 9, 14, 7), (Int(steps[2].Text.Values["low"]), Int(steps[2].Text.Values["high"]), Int(steps[2].Text.Values["sum"]), Int(steps[2].Text.Values["x"])));
        Assert.All(steps.Take(2), s => Assert.DoesNotContain(s.Text.Values.Values.Concat(s.Visual.Values), v => Equals(v, 7)));
    }

    [Fact]
    public void No_number_the_working_shows_before_its_last_step_is_the_answer()
    {
        foreach (var id in new[] { "median-small", "median-medium", "median-large" })
        {
            foreach (var q in SignedGenerator.Median().EnumerateOperands(Catalog.Definitions[$"statistics.median.{id}@1"]))
            {
                var (a, b, c, d) = (q.A, q.B, q.C!.Value, q.D!.Value);
                Assert.DoesNotContain(Median.Answer(a, b, c, d), new[] { a, b, c, d, 0 });
            }
        }
    }

    [Fact]
    public void Questions_the_working_cannot_show_are_refused()
    {
        Assert.Throws<UnsupportedStepsException>(() => Steps(Question(1, 2, 5, 10)));
        Assert.Throws<UnsupportedStepsException>(() => StepModels.ForValues(9, 2, "median-line", StepKind.Help, 5, null, QuestionForms.Median));
    }

    // Lessons (FR-005).

    [Theory]
    [InlineData(9, 2, 5, 10, true)] // the visual
    [InlineData(10, 5, 2, 9, false)] // the same numbers in another order
    [InlineData(9, 3, 5, 10, false)]
    public void A_visual_of_the_same_numbers_shows_the_answer(int a, int b, int c, int d, bool discloses)
    {
        var visual = new LessonVisual(QuestionForms.Median, new Dictionary<string, int> { ["a"] = 9, ["b"] = 2, ["c"] = 5, ["d"] = 10 });
        Assert.Equal(discloses, LessonDisclosure.For(new LessonFacts([], [visual]), Question(a, b, c, d)).Discloses);
    }

    [Fact]
    public void A_visual_of_another_form_with_the_same_numbers_does_not()
    {
        var visual = new LessonVisual(QuestionForms.DataRange, new Dictionary<string, int> { ["a"] = 9, ["b"] = 2, ["c"] = 5, ["d"] = 10 });
        Assert.False(LessonDisclosure.For(new LessonFacts([], [visual]), Question(9, 2, 5, 10)).Discloses);
    }

    [Theory]
    [InlineData(new[] { "(5 + 9) : 2 = 7" }, true)]
    [InlineData(new[] { "(9 + 5) : 2 = 7" }, true)]
    [InlineData(new[] { "(5 + 9)/2 = 7" }, true)]
    [InlineData(new[] { "\\frac{5 + 9}{2} = 7" }, true)]
    [InlineData(new[] { "14 : 2 = 7" }, true)]
    [InlineData(new[] { "\\frac{14}{2} = 7" }, true)]
    [InlineData(new[] { "(5 + 9) : 2" }, false)] // without the result
    [InlineData(new[] { "(4 + 10) : 2 = 7" }, false)] // other numbers with the same median
    [InlineData(new[] { "5 + 9 = 14" }, false)]
    public void The_median_written_with_its_result_shows_it(string[] written, bool discloses)
    {
        var facts = new LessonFacts([.. written.Select(w => new LessonExpression(w))], []);
        Assert.Equal(discloses, LessonDisclosure.For(facts, Question(9, 2, 5, 10)).Discloses);
    }

    [Theory]
    [InlineData("(-4 + 2) : 2 = -1", true)]
    [InlineData("(−4 + 2) : 2 = −1", true)]
    [InlineData("-2 : 2 = -1", true)]
    [InlineData("(-4 + 2) : 2 = -2 : 2 = -1", true)]
    [InlineData("(4 + 2) : 2 = 3", false)]
    public void A_negative_median_written_with_its_result_shows_it(string written, bool discloses)
    {
        var facts = new LessonFacts([new LessonExpression(written)], []);
        Assert.Equal(discloses, LessonDisclosure.For(facts, Question(-4, 2, -6, 6)).Discloses);
    }

    [Theory]
    [InlineData("(−6 + (−4)) : 2 = −5", true)] // as the help writes it (Codex review)
    [InlineData("(-4 + (-6)) : 2 = -5", true)]
    [InlineData("(-6 - 4) : 2 = -5", false)]
    [InlineData("\\frac{-6 + (-4)}{2} = -5", true)]
    [InlineData("(−6 + (−4)) ÷ 2 = −5", true)]
    public void Two_negative_numbers_in_the_middle_written_with_brackets_show_it(string written, bool discloses)
    {
        var facts = new LessonFacts([new LessonExpression(written)], []);
        Assert.Equal(discloses, LessonDisclosure.For(facts, Question(-8, -6, -4, 8)).Discloses);
    }

    [Fact]
    public void The_check_asks_nothing_the_lesson_has_answered()
    {
        foreach (var lang in new[] { "nb", "en" })
        {
            var facts = Catalog.Translation("median", lang).Facts;
            Assert.Empty(Catalog.Checks["statistics.median.check@1"].Questions
                .Select(q => Resolver.Resolve(new InstanceIdentity(q.Definition, q.Version, Seed.Parse(q.Seed!))))
                .Where(question => LessonDisclosure.For(facts, question).Discloses)
                .Select(question => question.Prompt));
            Assert.True(LessonDisclosure.For(facts, Question(9, 2, 5, 10)).Discloses);
            Assert.True(LessonDisclosure.For(facts, Question(-4, 2, -6, 6)).Discloses);
        }
    }

    [Fact]
    public void A_fixed_question_keeps_all_four_numbers()
    {
        // The last two numbers of a fixed question reach its instance and pool, so it can be judged and explained.
        using var temp = new TempContent();
        temp.CopyRepositoryContent();
        File.WriteAllText(Path.Combine(temp.Root, "exercises", "statistics", "median-fixed.json"), """
            {
              "$schema": "../../../schemas/exercise-definition.pilot.schema.json",
              "schemaVersion": "0.1-pilot",
              "id": "statistics.median.fixed",
              "version": 1,
              "skill": "statistics.median",
              "source": "fixed",
              "validator": { "name": "median-answer", "version": 1 },
              "instance": { "prompt": { "a": 4, "b": 8, "c": 2, "d": 9 }, "validation": { "answer": 6 } },
              "representations": { "help": ["median-line"], "explanation": ["median-line"] },
              "misconceptionCodes": ["median.middle", "median.sum", "median.unsorted", "median.mean", "median.generic"]
            }
            """);
        var catalog = ContentLoader.Load(temp.Root);
        var definition = catalog.Definitions["statistics.median.fixed@1"];

        var instance = new InstanceResolver(catalog, GeneratorRegistry.Default(), ValidatorRegistry.Default()).Resolve(new InstanceIdentity("statistics.median.fixed", 1, null));
        Assert.Equal((4, 8, 2, 9), (instance.A, instance.B, instance.C, instance.D));
        Assert.Equal(3, StepModels.For(instance, StepModels.RepresentationFor(instance, StepKind.Help)!, StepKind.Help).Count);
        var question = Assert.Single(QuestionPool.For(definition, GeneratorRegistry.Default(), ValidatorRegistry.Default()).Questions);
        Assert.Equal((2, 9), (question.C, question.D));
    }
}
