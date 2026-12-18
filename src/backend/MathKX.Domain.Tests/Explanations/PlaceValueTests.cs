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
/// Place value (specs/027): the generator, how a question is written, judging an answer, the table of the working, and
/// when a lesson shows the answer. A question is what the digit <c>c</c> is worth in <c>a</c>, standing in the place <c>b</c>.
/// </summary>
public sealed class PlaceValueTests
{
    private static readonly ContentCatalog Catalog = ContentLoader.Load(RepositoryContent.Root);
    private static readonly InstanceResolver Resolver = new(Catalog, GeneratorRegistry.Default(), ValidatorRegistry.Default());

    private static Instance Question(int a, int b) => new(
        new InstanceIdentity("numbers.test", 1, null),
        "numbers.place-value",
        a,
        b,
        new RepresentationRoles(["place-table"], ["place-table"]),
        null,
        new NamedVersion("place-value-answer", 1),
        QuestionForms.PlaceValue,
        PlaceValue.Digit(a, b));

    private static ValidationResult Judge(Instance question, string text)
    {
        var validator = ValidatorRegistry.Default().Get(question.Validator);
        return validator.Validate(question, validator.Read(text));
    }

    private static IReadOnlyList<StepModel> Steps(Instance question) => StepModels.For(question, "place-table", StepKind.Help);

    private static int Int(object value) => Convert.ToInt32(value, System.Globalization.CultureInfo.InvariantCulture);

    // The generator (FR-001, FR-002, FR-006).

    [Theory]
    [InlineData("numbers.place-value.place-two-digit", 81)]
    [InlineData("numbers.place-value.place-three-digit", 1377)]
    [InlineData("numbers.place-value.place-four-digit", 2025)]
    public void Each_family_has_its_pool(string id, int size)
    {
        Assert.Equal(size, QuestionPool.For(Catalog.Definitions[$"{id}@1"], GeneratorRegistry.Default()).Questions.Count);
    }

    [Fact]
    public void The_generator_gives_the_digit_as_c()
    {
        var questions = SignedGenerator.PlaceValue().EnumerateOperands(Catalog.Definitions["numbers.place-value.place-two-digit@1"]);
        Assert.Equal([new Operands(10, 10, 1), new Operands(12, 10, 1)], questions.Take(2));
        Assert.DoesNotContain(new Operands(11, 10, 1), questions); // 1 stands twice
    }

    [Theory]
    [InlineData(347, 10, true)]
    [InlineData(347, 100, true)]
    [InlineData(1462, 1000, true)]
    [InlineData(347, 1, false)] // the ones are not asked
    [InlineData(347, 1000, false)] // no such place
    [InlineData(307, 10, false)] // the digit is 0
    [InlineData(344, 10, false)] // 4 stands twice
    [InlineData(10347, 10, false)]
    [InlineData(int.MinValue, 10, false)]
    public void Supports_only_the_questions_it_asks(int a, int b, bool supported)
    {
        Assert.Equal(supported, PlaceValue.Supports(a, b));
    }

    [Theory]
    [InlineData(347, 10, 40)]
    [InlineData(347, 100, 300)]
    [InlineData(1462, 1000, 1000)]
    [InlineData(906, 100, 900)]
    public void The_answer_is_the_digit_times_its_place(int a, int b, int x)
    {
        Assert.Equal(x, PlaceValue.Answer(a, b));
        Assert.Equal($"place({PlaceValue.Digit(a, b)}, {a}, {b})", Question(a, b).Prompt);
    }

    // Judging (FR-004).

    [Theory]
    [InlineData(347, 10, "40", "place.correct")]
    [InlineData(347, 10, "4", "place.digit")]
    [InlineData(347, 10, "400", "place.shifted")]
    [InlineData(347, 100, "30", "place.shifted")]
    [InlineData(347, 10, "47", "place.tail")]
    [InlineData(1462, 100, "462", "place.tail")]
    [InlineData(347, 10, "347", "place.generic")]
    public void A_wrong_answer_gets_one_code(int a, int b, string text, string code)
    {
        var result = Judge(Question(a, b), text);
        Assert.Equal(code, result.Code);
        Assert.Equal(code.EndsWith(".correct", StringComparison.Ordinal), result.Values.ContainsKey("x"));
    }

    [Fact]
    public void The_codes_are_the_registered_ones_and_each_can_be_reached()
    {
        var emitted = Catalog.Validators["place-value-answer@1"].Emits.ToList();
        Assert.Equal(FeedbackCodes.PlaceMisconceptions, emitted);
        var given = new HashSet<string>(StringComparer.Ordinal);
        foreach (var id in new[] { "place-two-digit", "place-three-digit", "place-four-digit" }.Select(n => $"numbers.place-value.{n}"))
        {
            var definition = Catalog.Definitions[$"{id}@1"];
            var validator = ValidatorRegistry.Default().Get(definition.Validator);
            foreach (var question in QuestionPool.For(definition, GeneratorRegistry.Default()).Questions.Take(200).Select(q => Resolver.Resolve(new InstanceIdentity(id, 1, q.Seed))))
            {
                var (a, b, c) = (question.A, question.B, question.C!.Value);
                foreach (var v in new[] { c, c * b * 10, a % (b * 10), 0 })
                {
                    given.Add(validator.Validate(question, validator.Read(v.ToString(System.Globalization.CultureInfo.InvariantCulture))).Code);
                }
            }
        }

        Assert.Subset(given, emitted.ToHashSet());
    }

    // The working (FR-003).

    [Fact]
    public void The_table_shows_the_digits_then_the_column_then_the_answer()
    {
        var steps = Steps(Question(1462, 100));
        Assert.Equal(["explain.placeTable.columns", "explain.placeTable.column", "explain.placeTable.worth"], steps.Select(s => s.Text.Code));
        Assert.Equal([false, false, true], steps.Select(s => s.Reveals));
        Assert.Equal([1000, 100, 10, 1], (int[])steps[0].Visual["places"]);
        Assert.Equal([1, 4, 6, 2], (int[])steps[0].Visual["digits"]);
        Assert.False(steps[0].Visual.ContainsKey("place"));
        Assert.Equal(100, Int(steps[1].Visual["place"]));
        Assert.Equal(400, Int(steps[2].Visual["x"]));
        Assert.All(steps.Take(2), s => Assert.False(s.Visual.ContainsKey("x") || s.Text.Values.ContainsKey("x")));
    }

    [Fact]
    public void Questions_the_working_cannot_show_are_refused()
    {
        Assert.Throws<UnsupportedStepsException>(() => Steps(Question(307, 10)));
        Assert.Throws<UnsupportedStepsException>(() => StepModels.ForValues(347, 1000, "place-table", StepKind.Help, null, null, QuestionForms.PlaceValue));
        Assert.Throws<UnsupportedStepsException>(() => StepModels.ForValues(347, 10, "place-table", StepKind.Help, 3, null, QuestionForms.PlaceValue)); // c is not the digit
    }

    // Lessons (FR-005).

    [Theory]
    [InlineData(new string[0], 347, 10, true)] // the visual
    [InlineData(new string[0], 347, 100, false)] // another place
    [InlineData(new[] { "347 = 300 + 40 + 7" }, 347, 100, true)] // the number taken apart
    [InlineData(new[] { "348 = 300 + 40 + 8" }, 347, 100, false)]
    [InlineData(new[] { "300 + 40 + 7" }, 347, 100, false)]
    [InlineData(new[] { "300 + 40 + 7 = 347" }, 347, 100, true)] // either way round (PR 108 review)
    [InlineData(new[] { "300 = 150 + 150" }, 347, 100, false)]
    [InlineData(new[] { "1300 = 1000 + 300" }, 1300, 1000, true)]
    [InlineData(new[] { "1300 = 650 + 650" }, 1300, 1000, false)] // the number itself is no term of the sum
    public void A_visual_or_the_number_taken_apart_shows_the_answer(string[] expressions, int a, int b, bool discloses)
    {
        var visual = new LessonVisual(QuestionForms.PlaceValue, new Dictionary<string, int> { ["a"] = 347, ["b"] = 10 });
        var facts = new LessonFacts([.. expressions.Select(e => new LessonExpression(e))], [visual]);
        Assert.Equal(discloses, LessonDisclosure.For(facts, Question(a, b)).Discloses);
    }

    [Fact]
    public void A_fixed_question_keeps_its_digit()
    {
        // PR 108 review: c is part of a fixed prompt, in the instance and in its pool.
        var definition = Catalog.Definitions["numbers.place-value.place-three-digit@1"] with
        {
            Source = "fixed",
            Generator = null,
            Instance = new InstanceSpec(new Dictionary<string, int> { ["a"] = 347, ["b"] = 10, ["c"] = 4 }, new Dictionary<string, System.Text.Json.JsonElement> { ["answer"] = System.Text.Json.JsonDocument.Parse("40").RootElement }),
        };
        Assert.Equal(4, QuestionPool.For(definition, GeneratorRegistry.Default()).Questions.Single().C);
        Assert.Equal(4, QuestionForms.ThirdNumber(QuestionForms.PlaceValue, definition.Instance!.Prompt));
    }

    [Fact]
    public void The_check_asks_nothing_the_lesson_has_answered()
    {
        foreach (var lang in new[] { "nb", "en" })
        {
            var facts = Catalog.Translation("place-value", lang).Facts;
            Assert.Empty(Catalog.Checks["numbers.place-value.check@1"].Questions
                .Select(q => Resolver.Resolve(new InstanceIdentity(q.Definition, q.Version, Seed.Parse(q.Seed!))))
                .Where(question => LessonDisclosure.For(facts, question).Discloses)
                .Select(question => question.Prompt));
            Assert.True(LessonDisclosure.For(facts, Question(347, 100)).Discloses);
            Assert.True(LessonDisclosure.For(facts, Question(1253, 100)).Discloses);
        }
    }
}
