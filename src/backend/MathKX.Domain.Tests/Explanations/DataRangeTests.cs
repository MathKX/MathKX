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
/// The range (specs/054): the generator, how a question is written, judging an answer, the number line in the working,
/// and when a lesson shows the answer. A question gives four numbers, <c>a</c>, <c>b</c>, <c>c</c>, and <c>d</c>, and
/// asks for their range, the largest less the smallest.
/// </summary>
public sealed class DataRangeTests
{
    private static readonly ContentCatalog Catalog = ContentLoader.Load(RepositoryContent.Root);
    private static readonly InstanceResolver Resolver = new(Catalog, GeneratorRegistry.Default(), ValidatorRegistry.Default());

    private static Instance Question(int a, int b, int c, int d) => new(
        new InstanceIdentity("statistics.test", 1, null),
        "statistics.range",
        a,
        b,
        new RepresentationRoles(["range-line"], ["range-line"]),
        null,
        new NamedVersion("range-answer", 1),
        QuestionForms.DataRange,
        c,
        d);

    private static ValidationResult Judge(Instance question, string text)
    {
        var validator = ValidatorRegistry.Default().Get(question.Validator);
        return validator.Validate(question, validator.Read(text));
    }

    private static IReadOnlyList<StepModel> Steps(Instance question) => StepModels.For(question, "range-line", StepKind.Help);

    private static int Int(object value) => Convert.ToInt32(value, System.Globalization.CultureInfo.InvariantCulture);

    // The generator (FR-001, FR-002, FR-006).

    [Theory]
    [InlineData("statistics.range.range-small", 3120)]
    [InlineData("statistics.range.range-medium", 3120)]
    [InlineData("statistics.range.range-large", 2904)]
    public void Each_family_has_its_pool(string id, int size)
    {
        Assert.Equal(size, QuestionPool.For(Catalog.Definitions[$"{id}@1"], GeneratorRegistry.Default()).Questions.Count);
    }

    [Fact]
    public void The_generator_gives_four_different_numbers()
    {
        var small = SignedGenerator.DataRange().EnumerateOperands(Catalog.Definitions["statistics.range.range-small@1"]);
        Assert.Equal(new Operands(1, 2, 3, 5), small.First());
        Assert.All(small, q => Assert.True(DataRange.Supports(q.A, q.B, q.C!.Value, q.D!.Value)));
        var medium = SignedGenerator.DataRange().EnumerateOperands(Catalog.Definitions["statistics.range.range-medium@1"]);
        Assert.All(medium, q => Assert.All(new[] { q.A, q.B, q.C!.Value, q.D!.Value }, n => Assert.Equal(0, n % 5)));
        var large = SignedGenerator.DataRange().EnumerateOperands(Catalog.Definitions["statistics.range.range-large@1"]);
        // From -8 to 8, four even numbers without one below 0 always have their range among them.
        Assert.All(large, q => Assert.True(DataRange.Low(q.A, q.B, q.C!.Value, q.D!.Value) < 0));
    }

    [Fact]
    public void A_family_that_covers_too_many_questions_is_refused()
    {
        using var temp = new TempContent();
        temp.CopyRepositoryContent();
        temp.Rewrite(Path.Combine("exercises", "statistics", "range-small.json"), text => text.Replace("\"max\": 10", "\"max\": 30", StringComparison.Ordinal));
        var catalog = ContentLoader.Load(temp.Root);
        Assert.Throws<InvalidOperationException>(() => SignedGenerator.DataRange().EnumerateOperands(catalog.Definitions["statistics.range.range-small@1"]));
    }

    [Theory]
    [InlineData(3, 8, 5, 10, 3, 10, 7)]
    [InlineData(5, 2, 4, 9, 2, 9, 7)]
    [InlineData(50, 25, 20, 35, 20, 50, 30)]
    [InlineData(-4, 2, 6, -2, -4, 6, 10)]
    [InlineData(2, 0, 8, -4, -4, 8, 12)]
    public void The_range_is_the_largest_less_the_smallest(int a, int b, int c, int d, int low, int high, int x)
    {
        Assert.True(DataRange.Supports(a, b, c, d));
        Assert.Equal((low, high, x), (DataRange.Low(a, b, c, d), DataRange.High(a, b, c, d), DataRange.Answer(a, b, c, d)));
        Assert.Equal($"range({a}, {b}, {c}, {d})", Question(a, b, c, d).Prompt);
    }

    [Theory]
    [InlineData(7, 2, 9, 4)] // the range 7 is one of the numbers
    [InlineData(3, 3, 5, 10)] // two the same
    [InlineData(-21, 2, 6, -2)] // below -20
    [InlineData(3, 8, 5, 101)] // above 100
    public void It_asks_only_four_different_numbers_whose_range_is_none_of_them(int a, int b, int c, int d)
    {
        Assert.False(DataRange.Supports(a, b, c, d));
    }

    // Judging (FR-001).

    [Theory]
    [InlineData(5, 2, 4, 9, "7", "range.correct")]
    [InlineData(5, 2, 4, 9, "9", "range.largest")]
    [InlineData(5, 2, 4, 9, "11", "range.sum")]
    [InlineData(5, 2, 4, 9, "4", "range.ends")] // 9 - 5, the last less the first
    [InlineData(5, 2, 4, 9, "3", "range.generic")]
    [InlineData(2, 0, 8, -4, "12", "range.correct")]
    [InlineData(2, 0, 8, -4, "8", "range.largest")]
    [InlineData(2, 0, 8, -4, "4", "range.sign")] // 8 - 4, the minus of -4 lost
    [InlineData(2, 0, 8, -4, "-4", "range.sign")]
    [InlineData(2, 0, 8, -4, "-6", "range.ends")] // -4 - 2
    [InlineData(2, 0, 8, -4, "6", "range.generic")] // -4 - 2 without its sign is not what the learner did
    [InlineData(2, 0, 8, -4, "5", "range.generic")]
    [InlineData(5, 2, 4, 9, "7 cm", "invalid.notAnInteger")]
    public void A_wrong_answer_gets_one_code(int a, int b, int c, int d, string text, string code)
    {
        var result = Judge(Question(a, b, c, d), text);
        Assert.Equal(code, result.Code);
        Assert.Equal(code.EndsWith(".correct", StringComparison.Ordinal), result.Values.ContainsKey("x"));
    }

    [Fact]
    public void The_codes_are_the_registered_ones_and_each_can_be_reached()
    {
        var emitted = Catalog.Validators["range-answer@1"].Emits.ToList();
        Assert.Equal(FeedbackCodes.DataRangeMisconceptions, emitted);
        var given = new HashSet<string>(StringComparer.Ordinal);
        foreach (var id in new[] { "range-small", "range-medium", "range-large" }.Select(n => $"statistics.range.{n}"))
        {
            var definition = Catalog.Definitions[$"{id}@1"];
            var validator = ValidatorRegistry.Default().Get(definition.Validator);
            foreach (var question in QuestionPool.For(definition, GeneratorRegistry.Default()).Questions.Take(300).Select(q => Resolver.Resolve(new InstanceIdentity(id, 1, q.Seed))))
            {
                var (a, b, c, d) = (question.A, question.B, question.C!.Value, question.D!.Value);
                var (low, high) = (DataRange.Low(a, b, c, d), DataRange.High(a, b, c, d));
                foreach (var v in new[] { high, high + low, d - a, 999 })
                {
                    given.Add(validator.Validate(question, validator.Read(v.ToString(System.Globalization.CultureInfo.InvariantCulture))).Code);
                }
            }
        }

        Assert.Subset(given, emitted.ToHashSet());
    }

    // The working (FR-003).

    [Fact]
    public void The_working_marks_the_smallest_and_the_largest_and_names_the_range_last()
    {
        var steps = Steps(Question(5, 2, 4, 9));
        Assert.Equal(["explain.range.start", "explain.range.ends", "explain.range.solved"], steps.Select(s => s.Text.Code));
        Assert.Equal([false, false, true], steps.Select(s => s.Reveals));
        Assert.All(steps, s => Assert.Equal((5, 2, 4, 9), (Int(s.Visual["a"]), Int(s.Visual["b"]), Int(s.Visual["c"]), Int(s.Visual["d"]))));
        Assert.False(steps[0].Visual.ContainsKey("low"));
        Assert.Equal((2, 9), (Int(steps[1].Visual["low"]), Int(steps[1].Visual["high"])));
        Assert.Equal((2, 9), (Int(steps[1].Text.Values["low"]), Int(steps[1].Text.Values["high"])));
        Assert.Equal(7, Int(steps[2].Visual["x"]));
        Assert.All(steps.Take(2), s => Assert.DoesNotContain(s.Text.Values.Values.Concat(s.Visual.Values), v => Equals(v, 7)));
    }

    [Fact]
    public void No_number_the_working_shows_before_its_last_step_is_the_answer()
    {
        foreach (var id in new[] { "range-small", "range-medium", "range-large" })
        {
            foreach (var q in SignedGenerator.DataRange().EnumerateOperands(Catalog.Definitions[$"statistics.range.{id}@1"]))
            {
                var (a, b, c, d) = (q.A, q.B, q.C!.Value, q.D!.Value);
                Assert.DoesNotContain(DataRange.Answer(a, b, c, d), new[] { a, b, c, d, DataRange.Low(a, b, c, d), DataRange.High(a, b, c, d) });
            }
        }
    }

    [Fact]
    public void Questions_the_working_cannot_show_are_refused()
    {
        Assert.Throws<UnsupportedStepsException>(() => Steps(Question(7, 2, 9, 4)));
        Assert.Throws<UnsupportedStepsException>(() => StepModels.ForValues(5, 2, "range-line", StepKind.Help, 4, null, QuestionForms.DataRange));
    }

    // Lessons (FR-005).

    [Theory]
    [InlineData(3, 8, 5, 10, true)] // the visual
    [InlineData(10, 5, 8, 3, false)] // the same numbers in another order
    [InlineData(3, 9, 5, 10, false)]
    public void A_visual_of_the_same_numbers_shows_the_answer(int a, int b, int c, int d, bool discloses)
    {
        var visual = new LessonVisual(QuestionForms.DataRange, new Dictionary<string, int> { ["a"] = 3, ["b"] = 8, ["c"] = 5, ["d"] = 10 });
        Assert.Equal(discloses, LessonDisclosure.For(new LessonFacts([], [visual]), Question(a, b, c, d)).Discloses);
    }

    [Fact]
    public void A_visual_of_another_form_with_the_same_numbers_does_not()
    {
        var visual = new LessonVisual("l-area", new Dictionary<string, int> { ["a"] = 3, ["b"] = 8, ["c"] = 5, ["d"] = 10 });
        Assert.False(LessonDisclosure.For(new LessonFacts([], [visual]), Question(3, 8, 5, 10)).Discloses);
    }

    [Theory]
    [InlineData(new[] { "10 - 3 = 7" }, true)]
    [InlineData(new[] { "10 − 3 = 7" }, true)]
    [InlineData(new[] { "10 - 3" }, false)] // without the result
    [InlineData(new[] { "9 - 2 = 7" }, false)] // other numbers with the same range
    [InlineData(new[] { "8 - 5 = 3" }, false)]
    public void The_range_written_with_its_result_shows_it(string[] written, bool discloses)
    {
        var facts = new LessonFacts([.. written.Select(w => new LessonExpression(w))], []);
        Assert.Equal(discloses, LessonDisclosure.For(facts, Question(3, 8, 5, 10)).Discloses);
    }

    [Theory]
    [InlineData("6 - (-4) = 10", true)]
    [InlineData("6 − (−4) = 10", true)]
    [InlineData("6 + 4 = 10", true)]
    [InlineData("6 - 4 = 2", false)]
    public void A_negative_smallest_written_with_its_result_shows_it(string written, bool discloses)
    {
        var facts = new LessonFacts([new LessonExpression(written)], []);
        Assert.Equal(discloses, LessonDisclosure.For(facts, Question(-4, 2, 6, -2)).Discloses);
    }

    [Fact]
    public void The_check_asks_nothing_the_lesson_has_answered()
    {
        foreach (var lang in new[] { "nb", "en" })
        {
            var facts = Catalog.Translation("range", lang).Facts;
            Assert.Empty(Catalog.Checks["statistics.range.check@1"].Questions
                .Select(q => Resolver.Resolve(new InstanceIdentity(q.Definition, q.Version, Seed.Parse(q.Seed!))))
                .Where(question => LessonDisclosure.For(facts, question).Discloses)
                .Select(question => question.Prompt));
            Assert.True(LessonDisclosure.For(facts, Question(3, 8, 5, 10)).Discloses);
            Assert.True(LessonDisclosure.For(facts, Question(-4, 2, 6, -2)).Discloses);
        }
    }

    [Fact]
    public void A_fixed_question_keeps_all_four_numbers()
    {
        // The last two numbers of a fixed question reach its instance and pool, so it can be judged and explained.
        using var temp = new TempContent();
        temp.CopyRepositoryContent();
        File.WriteAllText(Path.Combine(temp.Root, "exercises", "statistics", "range-fixed.json"), """
            {
              "$schema": "../../../schemas/exercise-definition.pilot.schema.json",
              "schemaVersion": "0.1-pilot",
              "id": "statistics.range.fixed",
              "version": 1,
              "skill": "statistics.range",
              "source": "fixed",
              "validator": { "name": "range-answer", "version": 1 },
              "instance": { "prompt": { "a": 5, "b": 2, "c": 4, "d": 9 }, "validation": { "answer": 7 } },
              "representations": { "help": ["range-line"], "explanation": ["range-line"] },
              "misconceptionCodes": ["range.largest", "range.sign", "range.sum", "range.ends", "range.generic"]
            }
            """);
        var catalog = ContentLoader.Load(temp.Root);
        var definition = catalog.Definitions["statistics.range.fixed@1"];

        var instance = new InstanceResolver(catalog, GeneratorRegistry.Default(), ValidatorRegistry.Default()).Resolve(new InstanceIdentity("statistics.range.fixed", 1, null));
        Assert.Equal((5, 2, 4, 9), (instance.A, instance.B, instance.C, instance.D));
        Assert.Equal(3, StepModels.For(instance, StepModels.RepresentationFor(instance, StepKind.Help)!, StepKind.Help).Count);
        var question = Assert.Single(QuestionPool.For(definition, GeneratorRegistry.Default(), ValidatorRegistry.Default()).Questions);
        Assert.Equal((4, 9), (question.C, question.D));
    }
}
