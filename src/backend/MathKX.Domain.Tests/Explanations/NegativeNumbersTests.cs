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
/// <c>a + b</c> and <c>a − b</c> with numbers that may be negative (specs/015): the two generators, the two validators,
/// the number line's steps and explorer, and when a lesson shows the answer.
/// </summary>
public sealed class NegativeNumbersTests
{
    private static readonly ContentCatalog Catalog = ContentLoader.Load(RepositoryContent.Root);

    private static Instance Question(int a, char operation, int b)
    {
        var (name, form) = operation == '+' ? ("integer-sum", QuestionForms.IntegerSum) : ("integer-difference", QuestionForms.IntegerDifference);
        return new(
            new InstanceIdentity("numbers.test", 1, null),
            "numbers.negative-numbers",
            a,
            b,
            new RepresentationRoles(["number-line"], ["number-line"]),
            new NamedVersion(name, 1),
            new NamedVersion($"{name}-answer", 1),
            form);
    }

    private static ValidationResult Judge(int a, char operation, int b, string text) =>
        (operation == '+' ? IntegerPairAnswerValidator.Sum() : IntegerPairAnswerValidator.Difference()).Validate(Question(a, operation, b), ResponseArtifact.ReadInteger(text));

    private static IntegerPairGenerator GeneratorFor(ExerciseDefinition definition) =>
        definition.Generator!.Name == "integer-sum" ? IntegerPairGenerator.Sum() : IntegerPairGenerator.Difference();

    // Generators (FR-001).

    [Theory]
    [InlineData("numbers.negative-numbers.subtract-to-below-zero@1", 55)]
    [InlineData("numbers.negative-numbers.add-from-below-zero@1", 90)]
    [InlineData("numbers.negative-numbers.subtract-from-below-zero@1", 45)]
    [InlineData("numbers.adding-negative-numbers.add-a-negative@1", 129)]
    [InlineData("numbers.adding-negative-numbers.subtract-a-negative@1", 129)]
    public void Each_family_keeps_its_bounds_and_its_help_fits_the_line(string key, int size)
    {
        var definition = Catalog.Definitions[key];
        var pool = GeneratorFor(definition).Enumerate(definition);
        Assert.Equal(size, pool.Count);
        Assert.Equal(pool.OrderBy(q => q.A).ThenBy(q => q.B), pool);
        Assert.Equal(pool.Count, pool.Distinct().Count());
        var operation = definition.Generator!.Name == "integer-sum" ? '+' : '-';
        Assert.All(pool, q =>
        {
            Assert.NotEqual(0, q.B);
            Assert.Equal(3, StepModels.For(Question(q.A, operation, q.B), "number-line", StepKind.Help).Count);
        });
    }

    [Fact]
    public void Lists_the_first_number_ascending_then_the_second_without_zero()
    {
        var template = Catalog.Definitions["numbers.adding-negative-numbers.add-a-negative@1"];
        var definition = template with { Generator = new GeneratorSpec("integer-sum", 1, new Dictionary<string, Bounds> { ["first"] = new(-1, 1), ["second"] = new(-1, 1), ["result"] = new(-1, 1) }, null) };
        Assert.Equal([(-1, 1), (0, -1), (0, 1), (1, -1)], IntegerPairGenerator.Sum().Enumerate(definition));
        Assert.Throws<ArgumentException>(() => IntegerPairGenerator.Difference().Enumerate(definition));
    }

    [Theory]
    [InlineData("numbers.negative-numbers.subtract-to-below-zero@1", 1, 2, 4)]
    [InlineData("numbers.negative-numbers.add-from-below-zero@1", 10, -5, 7)]
    [InlineData("numbers.negative-numbers.subtract-from-below-zero@1", 15, -5, 2)]
    [InlineData("numbers.adding-negative-numbers.add-a-negative@1", 1, 7, -4)]
    [InlineData("numbers.adding-negative-numbers.subtract-a-negative@1", 23, -4, -2)]
    public void Golden_seeds_give_the_pinned_questions(string key, ulong seed, int a, int b)
    {
        var definition = Catalog.Definitions[key];
        Assert.Equal((a, b), GeneratorFor(definition).Generate(definition, new Seed(seed)));
    }

    [Theory]
    [InlineData(3, '-', 5, "3 − 5")]
    [InlineData(-4, '+', 6, "−4 + 6")]
    [InlineData(5, '+', -3, "5 + (−3)")]
    [InlineData(-4, '-', -2, "−4 − (−2)")]
    public void A_negative_number_after_an_operator_is_in_brackets(int a, char operation, int b, string prompt)
    {
        Assert.Equal(prompt, Question(a, operation, b).Prompt);
    }

    // Validators (FR-001).

    [Theory]
    [InlineData(3, '-', 5, "-2", "diff.correct")]
    [InlineData(3, '-', 5, "−2", "diff.correct")]
    [InlineData(3, '-', 5, "2", "diff.sign")]
    [InlineData(3, '-', 5, "8", "diff.direction")]
    [InlineData(3, '-', 5, "-1", "diff.offByOne")]
    [InlineData(3, '-', 5, "-3", "diff.offByOne")]
    [InlineData(3, '-', 5, "0", "diff.generic")]
    [InlineData(0, '-', 5, "5", "diff.sign")] // also the wrong direction: the sign comes first
    [InlineData(4, '-', -2, "6", "diff.correct")]
    [InlineData(4, '-', -2, "2", "diff.direction")] // also worked out without the minus sign
    [InlineData(-3, '-', 2, "-1", "diff.direction")]
    [InlineData(-3, '-', 2, "1", "diff.droppedSign")]
    [InlineData(-3, '-', 2, "5", "diff.sign")]
    [InlineData(-4, '+', 6, "2", "sum.correct")]
    [InlineData(-4, '+', 6, "-2", "sum.sign")]
    [InlineData(-4, '+', 6, "-10", "sum.direction")]
    [InlineData(-4, '+', 6, "10", "sum.droppedSign")]
    [InlineData(-4, '+', 6, "3", "sum.offByOne")]
    [InlineData(-4, '+', 6, "7", "sum.generic")]
    [InlineData(-4, '+', 4, "0", "sum.correct")]
    [InlineData(5, '+', -3, "8", "sum.direction")]
    [InlineData(5, '+', -3, "2147483647", "sum.generic")] // no overflow
    [InlineData(5, '+', -3, "-2147483648", "sum.generic")]
    public void Chooses_one_code_in_precedence_order(int a, char operation, int b, string text, string code)
    {
        var result = Judge(a, operation, b, text);
        Assert.Equal(code, result.Code);
        Assert.Equal(code.EndsWith(".correct", StringComparison.Ordinal) ? ValidationStatus.Correct : ValidationStatus.Incorrect, result.Status);
        Assert.Equal(result.Status == ValidationStatus.Correct, result.Values.ContainsKey("x"));
    }

    [Theory]
    [InlineData("", FeedbackCodes.InvalidEmpty)]
    [InlineData("minus to", FeedbackCodes.InvalidNotAnInteger)]
    public void Unreadable_input_is_guidance(string text, string code)
    {
        var result = Judge(3, '-', 5, text);
        Assert.Equal(ValidationStatus.InvalidResponse, result.Status);
        Assert.Equal(code, result.Code);
    }

    [Fact]
    public void The_registry_entries_emit_the_validators_codes()
    {
        Assert.Equal(FeedbackCodes.SumMisconceptions, Catalog.Validators["integer-sum-answer@1"].Emits);
        Assert.Equal(FeedbackCodes.DifferenceMisconceptions, Catalog.Validators["integer-difference-answer@1"].Emits);
        Assert.Equal(QuestionForms.IntegerSum, Catalog.Validators["integer-sum-answer@1"].Form);
        Assert.Equal(QuestionForms.IntegerDifference, Catalog.Validators["integer-difference-answer@1"].Form);
    }

    // The number line (FR-002, FR-003).

    [Theory]
    [InlineData(3, '-', 5, "explain.numberLine.minus", "left", 5, -2)]
    [InlineData(-4, '+', 6, "explain.numberLine.plus", "right", 6, 2)]
    [InlineData(5, '+', -3, "explain.numberLine.plusNegative", "left", 3, 2)]
    [InlineData(4, '-', -2, "explain.numberLine.minusNegative", "right", 2, 6)]
    public void The_line_shows_the_start_then_the_steps_and_only_the_last_step_names_the_answer(int a, char operation, int b, string walk, string direction, int n, int x)
    {
        var steps = StepModels.For(Question(a, operation, b), "number-line", StepKind.Explanation);

        Assert.Equal(["explain.numberLine.show", walk, operation == '+' ? "explain.numberLine.solvedSum" : "explain.numberLine.solvedDifference"], steps.Select(s => s.Text.Code));
        Assert.Equal([false, false, true], steps.Select(s => s.Reveals));
        Assert.Equal([a], (int[])steps[0].Visual["stops"]);
        var stops = (int[])steps[1].Visual["stops"];
        Assert.Equal(n + 1, stops.Length);
        Assert.Equal((a, x), (stops[0], stops[^1]));
        Assert.All(stops.Zip(stops.Skip(1)), pair => Assert.Equal(direction == "left" ? -1 : 1, pair.Second - pair.First));
        Assert.Equal(direction, steps[1].Visual["direction"]);
        Assert.Equal(n, steps[1].Text.Values["n"]);
        Assert.All(steps.Take(2), s => Assert.False(s.Visual.ContainsKey("x") || s.Text.Values.ContainsKey("x")));
        Assert.Equal(x, steps[2].Visual["x"]);
        Assert.Equal(x, steps[2].Text.Values["x"]);
    }

    [Theory]
    [InlineData(11, '-', 5)]
    [InlineData(5, '+', 6)]
    [InlineData(5, '+', 0)]
    public void The_line_refuses_what_it_cannot_draw(int a, char operation, int b)
    {
        Assert.Throws<UnsupportedStepsException>(() => StepModels.For(Question(a, operation, b), "number-line", StepKind.Help));
    }

    [Fact]
    public void The_explorer_has_every_place_with_its_distance_from_the_start()
    {
        var states = NumberLineExplorer.States(3);
        Assert.Equal(Enumerable.Range(-10, 21), states.Select(s => s.Position));
        Assert.Equal(new NumberLineState(-2, 5, true), states.Single(s => s.Position == -2));
        Assert.Equal(new NumberLineState(3, 0, false), states.Single(s => s.Position == 3));
        Assert.Equal(new NumberLineState(10, 7, false), states[^1]);
        Assert.Throws<ArgumentOutOfRangeException>(() => NumberLineExplorer.States(11));
    }

    // Disclosure (FR-004).

    [Theory]
    [InlineData("3 − 5 = −2", 3, '-', 5, true)]
    [InlineData("3 - 5 = -2", 3, '-', 5, true)]
    [InlineData("3 − 5", 3, '-', 5, false)] // the question alone
    [InlineData("3 − 5 = −2", 5, '-', 3, false)]
    [InlineData("5 + (−3) = 5 − 3 = 2", 5, '+', -3, true)]
    [InlineData("5 + (−3) = 5 − 3 = 2", 5, '-', 3, true)]
    [InlineData("5 + (−3) = 5 − 3 = 2", -3, '+', 5, true)] // a sum in the other order
    [InlineData("5 + (−3) = 5 − 3", 5, '+', -3, false)] // never reaches the result
    [InlineData("4 − (−2) = 4 + 2 = 6", 4, '-', -2, true)]
    [InlineData("4 − (−2) = 4 + 2 = 6", 4, '+', -2, false)]
    public void An_expression_shows_the_answer_when_it_goes_from_the_question_to_its_result(string expression, int a, char operation, int b, bool discloses)
    {
        var facts = new LessonFacts([new LessonExpression(expression)], []);
        Assert.Equal(discloses, LessonDisclosure.For(facts, Question(a, operation, b)).Discloses);
    }

    [Theory]
    [InlineData("number-line-difference", 4, '-', -2, true)]
    [InlineData("number-line-difference", 4, '+', -2, false)]
    [InlineData("number-line-sum", 4, '+', -2, true)]
    [InlineData("number-line-sum", -2, '+', 4, true)]
    [InlineData("number-line-sum", 4, '+', 2, false)]
    public void A_number_line_visual_shows_its_own_question(string type, int a, char operation, int b, bool discloses)
    {
        var facts = new LessonFacts([], [new LessonVisual(type, new Dictionary<string, int> { ["a"] = 4, ["b"] = -2 })]);
        Assert.Equal(discloses, LessonDisclosure.For(facts, Question(a, operation, b)).Discloses);
    }

    [Theory]
    [InlineData(3, '-', 5, true)]
    [InlineData(3, '+', 2, true)]
    [InlineData(3, '+', -5, false)] // the explorer writes 3 − 5, never 3 + (−5)
    [InlineData(3, '-', 20, false)] // beyond the line
    [InlineData(4, '-', 5, false)]
    public void An_explorer_shows_every_question_that_walks_from_its_start(int a, char operation, int b, bool discloses)
    {
        var facts = new LessonFacts([], [new LessonVisual("number-line-explorer", new Dictionary<string, int> { ["start"] = 3 })]);
        Assert.Equal(discloses, LessonDisclosure.For(facts, Question(a, operation, b)).Discloses);
    }

    [Fact]
    public void The_lessons_show_their_own_examples_in_both_languages_and_not_the_check_questions()
    {
        foreach (var lang in new[] { "nb", "en" })
        {
            var walk = Catalog.Translation("negative-numbers", lang).Facts;
            Assert.True(LessonDisclosure.For(walk, Question(-4, '+', 6)).Discloses);
            Assert.True(LessonDisclosure.For(walk, Question(-3, '-', 2)).Discloses, "the visual's a is negative and must not be dropped");
            Assert.False(LessonDisclosure.For(walk, Question(1, '-', 4)).Discloses, "the lesson asks this one");

            var signs = Catalog.Translation("adding-negative-numbers", lang).Facts;
            Assert.True(LessonDisclosure.For(signs, Question(-2, '-', -5)).Discloses);
            Assert.False(LessonDisclosure.For(signs, Question(6, '+', -2)).Discloses, "the lesson asks this one");
        }
    }

    [Theory]
    [InlineData("numbers.negative-numbers.check@1", "negative-numbers")]
    [InlineData("numbers.adding-negative-numbers.check@1", "adding-negative-numbers")]
    public void A_check_asks_nothing_its_lesson_has_answered(string check, string lesson)
    {
        var resolver = new InstanceResolver(Catalog, GeneratorRegistry.Default(), ValidatorRegistry.Default());
        foreach (var lang in new[] { "nb", "en" })
        {
            var facts = Catalog.Translation(lesson, lang).Facts;
            Assert.Empty(Catalog.Checks[check].Questions
                .Select(q => resolver.Resolve(new InstanceIdentity(q.Definition, q.Version, Seed.Parse(q.Seed!))))
                .Where(question => LessonDisclosure.For(facts, question).Discloses)
                .Select(question => question.Prompt));
        }
    }

    [Theory]
    [InlineData(int.MinValue, '-', int.MinValue, 0)]
    [InlineData(int.MinValue, '+', int.MaxValue, -1)]
    [InlineData(0, '+', int.MinValue, int.MinValue)]
    [InlineData(-1, '-', int.MaxValue, int.MinValue)]
    public void Judges_every_answer_also_at_the_ends_of_the_integers(int a, char operation, int b, int expected)
    {
        var family = operation == '+' ? "sum" : "diff";
        Assert.Equal($"{family}.correct", Judge(a, operation, b, $"{expected}").Code);
        foreach (var wrong in new[] { int.MinValue, -7, 1, int.MaxValue }.Where(v => v != expected))
        {
            Assert.Equal(ValidationStatus.Incorrect, Judge(a, operation, b, $"{wrong}").Status);
        }
    }
}
