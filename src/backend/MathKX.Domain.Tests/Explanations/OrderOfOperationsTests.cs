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
/// The order of operations (specs/024): the generators, how a question is written, judging an answer, the lines of the
/// working, and when a lesson shows the answer. A question is <c>a + b · c</c>, <c>a − b · c</c>, or <c>(a + b) · c</c>.
/// </summary>
public sealed class OrderOfOperationsTests
{
    private const string Plus = QuestionForms.PlusTimes;
    private const string Minus = QuestionForms.MinusTimes;
    private const string Brackets = QuestionForms.BracketsTimes;

    private static readonly ContentCatalog Catalog = ContentLoader.Load(RepositoryContent.Root);
    private static readonly InstanceResolver Resolver = new(Catalog, GeneratorRegistry.Default(), ValidatorRegistry.Default());

    private static Instance Question(string form, int a, int b, int c) => new(
        new InstanceIdentity("numbers.test", 1, null),
        "numbers.order-of-operations",
        a,
        b,
        new RepresentationRoles(["order-steps"], ["order-steps"]),
        null,
        new NamedVersion($"{form}-answer", 1),
        form,
        c);

    private static ValidationResult Judge(Instance question, string text)
    {
        var validator = ValidatorRegistry.Default().Get(question.Validator);
        return validator.Validate(question, validator.Read(text));
    }

    private static IReadOnlyList<StepModel> Steps(Instance question) => StepModels.For(question, "order-steps", StepKind.Help);

    private static int Int(object value) => Convert.ToInt32(value, System.Globalization.CultureInfo.InvariantCulture);

    // Generators (FR-001, FR-002, FR-006).

    [Theory]
    [InlineData("numbers.order-of-operations.plus-times", 1620)]
    [InlineData("numbers.order-of-operations.brackets-times", 405)]
    [InlineData("numbers.order-of-operations.minus-times", 1581)]
    public void Each_family_has_its_pool(string id, int size)
    {
        Assert.Equal(size, QuestionPool.For(Catalog.Definitions[$"{id}@1"], GeneratorRegistry.Default()).Questions.Count);
    }

    [Fact]
    public void The_generators_enumerate_a_then_b_then_c()
    {
        var questions = SignedGenerator.Order(Plus).EnumerateOperands(Catalog.Definitions["numbers.order-of-operations.plus-times@1"]);
        Assert.Equal([new Operands(1, 2, 2), new Operands(1, 2, 3), new Operands(1, 2, 4)], questions.Take(3));
        var minus = SignedGenerator.Order(Minus).EnumerateOperands(Catalog.Definitions["numbers.order-of-operations.minus-times@1"]);
        Assert.Equal(new Operands(4, 2, 2), minus[0]); // the first a with a − b · c not below 0
        Assert.All(minus, q => Assert.True(q.A >= q.B * q.C));
    }

    [Theory]
    [InlineData(Plus, 3, 4, 2, true)]
    [InlineData(Minus, 20, 4, 3, true)]
    [InlineData(Minus, 8, 4, 2, true)] // 0
    [InlineData(Minus, 7, 4, 2, false)] // below 0
    [InlineData(Brackets, 3, 4, 2, true)]
    [InlineData(Plus, 3, 4, 1, false)] // times 1: left to right gives the answer too
    [InlineData(Plus, 0, 4, 2, false)]
    [InlineData(Plus, 50, 10, 10, true)] // the largest: 150
    [InlineData(Plus, 51, 4, 2, false)] // a pool the service covers within its seeds (PR 105 review)
    [InlineData(Brackets, 5, 5, 10, true)] // the largest: 100
    [InlineData(Brackets, 9, 8, 7, false)] // 17 · 7 is beyond the times tables (PR 105 review)
    [InlineData(Plus, 3, 11, 2, false)]
    [InlineData(Plus, 3, 4, 11, false)]
    [InlineData(QuestionForms.Times, 3, 4, 2, false)]
    [InlineData(Plus, int.MinValue, 4, 2, false)]
    public void Supports_only_the_questions_it_asks(string form, int a, int b, int c, bool supported)
    {
        Assert.Equal(supported, OrderOfOperations.Supports(form, a, b, c));
    }

    [Theory]
    [InlineData(Plus, 3, 4, 2, "3 + 4 · 2")]
    [InlineData(Minus, 20, 4, 3, "20 − 4 · 3")]
    [InlineData(Brackets, 3, 4, 2, "(3 + 4) · 2")]
    public void A_question_is_written_as_mathematics_writes_it(string form, int a, int b, int c, string prompt)
    {
        Assert.Equal(prompt, Question(form, a, b, c).Prompt);
    }

    // Judging (FR-001).

    [Theory]
    [InlineData(Plus, 3, 4, 2, "11", "addtimes.correct")]
    [InlineData(Plus, 3, 4, 2, "14", "addtimes.leftToRight")]
    [InlineData(Plus, 3, 4, 2, "9", "addtimes.generic")]
    [InlineData(Minus, 20, 4, 3, "8", "subtimes.correct")]
    [InlineData(Minus, 20, 4, 3, "48", "subtimes.leftToRight")]
    [InlineData(Minus, 20, 4, 3, "−8", "subtimes.generic")]
    [InlineData(Brackets, 3, 4, 2, "14", "brackets.correct")]
    [InlineData(Brackets, 3, 4, 2, "11", "brackets.ignored")]
    [InlineData(Brackets, 3, 4, 2, "9", "brackets.generic")]
    public void A_wrong_answer_gets_one_code(string form, int a, int b, int c, string text, string code)
    {
        var result = Judge(Question(form, a, b, c), text);
        Assert.Equal(code, result.Code);
        Assert.Equal(code.EndsWith(".correct", StringComparison.Ordinal), result.Values.ContainsKey("x"));
        Assert.Equal(c, Int(result.Values["c"]));
    }

    [Fact]
    public void The_codes_are_the_registered_ones_and_each_can_be_reached()
    {
        var emitted = new[] { Plus, Minus, Brackets }.SelectMany(form => Catalog.Validators[$"{form}-answer@1"].Emits).ToList();
        Assert.Equal(FeedbackCodes.OrderMisconceptions, emitted);
        var given = new HashSet<string>(StringComparer.Ordinal);
        foreach (var id in new[] { "plus-times", "brackets-times", "minus-times" }.Select(n => $"numbers.order-of-operations.{n}"))
        {
            var definition = Catalog.Definitions[$"{id}@1"];
            var validator = ValidatorRegistry.Default().Get(definition.Validator);
            foreach (var question in QuestionPool.For(definition, GeneratorRegistry.Default()).Questions.Take(200).Select(q => Resolver.Resolve(new InstanceIdentity(id, 1, q.Seed))))
            {
                foreach (var v in new[] { 0, OrderOfOperations.Slip(question.Form, question.A, question.B, question.C!.Value) })
                {
                    given.Add(validator.Validate(question, validator.Read(v.ToString(System.Globalization.CultureInfo.InvariantCulture))).Code);
                }
            }
        }

        Assert.Subset(given, emitted.ToHashSet());
    }

    // The working (FR-003).

    [Theory]
    [InlineData(Plus, 3, 4, 2, "explain.orderSteps.timesFirst", "explain.orderSteps.solvedPlus", 8, 11)]
    [InlineData(Minus, 20, 4, 3, "explain.orderSteps.timesFirst", "explain.orderSteps.solvedMinus", 12, 8)]
    [InlineData(Brackets, 3, 4, 2, "explain.orderSteps.bracketsFirst", "explain.orderSteps.solvedTimes", 7, 14)]
    public void The_part_worked_first_comes_first_and_the_answer_last(string form, int a, int b, int c, string opening, string closing, int first, int x)
    {
        var steps = Steps(Question(form, a, b, c));
        Assert.Equal([opening, closing], steps.Select(s => s.Text.Code));
        Assert.Equal([false, true], steps.Select(s => s.Reveals));
        Assert.Equal(first, Int(steps[0].Visual["first"]));
        Assert.False(steps[0].Visual.ContainsKey("x"));
        Assert.False(steps[0].Text.Values.ContainsKey("x"));
        Assert.Equal(x, Int(steps[1].Visual["x"]));
    }

    [Fact]
    public void Questions_the_working_cannot_show_are_refused()
    {
        Assert.Throws<UnsupportedStepsException>(() => Steps(Question(Minus, 7, 4, 2)));
        Assert.Throws<UnsupportedStepsException>(() => StepModels.ForValues(3, 4, "order-steps", StepKind.Help, null, null, Plus));
    }

    // Lessons (FR-005).

    [Theory]
    [InlineData(new[] { "3 + 4 \\cdot 2 = 3 + 8 = 11" }, Plus, 3, 4, 2, true)]
    [InlineData(new[] { "11 = 3 + 4 · 2" }, Plus, 3, 4, 2, true)]
    [InlineData(new[] { "3 + 4 \\cdot 2" }, Plus, 3, 4, 2, false)] // asked, not answered
    [InlineData(new[] { "3 + 4 \\cdot 2 = 14" }, Brackets, 3, 4, 2, false)] // another question
    [InlineData(new[] { "(3 + 4) \\cdot 2 = 7 \\cdot 2 = 14" }, Brackets, 3, 4, 2, true)]
    [InlineData(new[] { "20 − 4 \\cdot 3 = 20 − 12 = 8" }, Minus, 20, 4, 3, true)]
    public void A_lesson_shows_the_question_with_its_value(string[] expressions, string form, int a, int b, int c, bool discloses)
    {
        var facts = new LessonFacts([.. expressions.Select(e => new LessonExpression(e))], []);
        Assert.Equal(discloses, LessonDisclosure.For(facts, Question(form, a, b, c)).Discloses);
    }

    [Theory]
    [InlineData(Plus, 3, 4, 2, true)]
    [InlineData(Brackets, 3, 4, 2, false)] // the visual is another form
    [InlineData(Plus, 3, 4, 3, false)]
    public void A_visual_shows_the_same_question(string form, int a, int b, int c, bool discloses)
    {
        var visual = new LessonVisual(Plus, new Dictionary<string, int> { ["a"] = 3, ["b"] = 4, ["c"] = 2 });
        Assert.Equal(discloses, LessonDisclosure.For(new LessonFacts([], [visual]), Question(form, a, b, c)).Discloses);
    }

    [Fact]
    public void The_check_asks_nothing_the_lesson_has_answered_and_the_lesson_shows_its_examples()
    {
        foreach (var lang in new[] { "nb", "en" })
        {
            var facts = Catalog.Translation("order-of-operations", lang).Facts;
            Assert.Empty(Catalog.Checks["numbers.order-of-operations.check@1"].Questions
                .Select(q => Resolver.Resolve(new InstanceIdentity(q.Definition, q.Version, Seed.Parse(q.Seed!))))
                .Where(question => LessonDisclosure.For(facts, question).Discloses)
                .Select(question => question.Prompt));
            Assert.True(LessonDisclosure.For(facts, Question(Plus, 3, 4, 2)).Discloses);
            Assert.True(LessonDisclosure.For(facts, Question(Minus, 20, 4, 3)).Discloses);
            Assert.True(LessonDisclosure.For(facts, Question(Brackets, 3, 4, 2)).Discloses);
            Assert.True(LessonDisclosure.For(facts, Question(Plus, 6, 5, 3)).Discloses); // the worked example
            Assert.True(LessonDisclosure.For(facts, Question(Brackets, 6, 5, 3)).Discloses);
            Assert.False(LessonDisclosure.For(facts, Question(Plus, 2, 6, 5)).Discloses); // "try it" asks, without the answer
            Assert.False(LessonDisclosure.For(facts, Question(Brackets, 8, 2, 4)).Discloses);
            Assert.False(LessonDisclosure.For(facts, Question(Minus, 30, 3, 7)).Discloses);
        }
    }
}
