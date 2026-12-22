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
/// A decimal taken from a decimal (specs/062): the generator, judging an answer, the columns in the working, and when
/// a lesson shows the answer. The question is <c>a − b</c>, both in hundredths.
/// </summary>
public sealed class DecimalDifferenceTests
{
    private static readonly ContentCatalog Catalog = ContentLoader.Load(RepositoryContent.Root);
    private static readonly InstanceResolver Resolver = new(Catalog, GeneratorRegistry.Default(), ValidatorRegistry.Default());
    private static readonly string[] Families = ["numbers.subtracting-decimals.decimal-difference-small", "numbers.subtracting-decimals.decimal-difference-medium", "numbers.subtracting-decimals.decimal-difference-large"];

    private static Instance Question(int a, int b) => new(
        new InstanceIdentity("numbers.test", 1, null),
        "numbers.subtracting-decimals",
        a,
        b,
        new RepresentationRoles(["decimal-columns"], ["decimal-columns"]),
        null,
        new NamedVersion("decimal-difference-answer", 1),
        QuestionForms.DecimalDifference);

    private static ValidationResult Judge(Instance question, string text)
    {
        var validator = ValidatorRegistry.Default().Get(question.Validator);
        return validator.Validate(question, validator.Read(text));
    }

    private static IReadOnlyList<StepModel> Steps(Instance question) => StepModels.For(question, "decimal-columns", StepKind.Help);

    private static List<(int A, int B)> Pool(string id) =>
        SignedGenerator.DecimalDifference().EnumerateOperands(Catalog.Definitions[$"{id}@1"]).Select(q => (q.A, q.B)).ToList();

    // The generator (FR-001, FR-002, FR-006).

    [Theory]
    [InlineData("numbers.subtracting-decimals.decimal-difference-small", 109, 1, 1)]
    [InlineData("numbers.subtracting-decimals.decimal-difference-medium", 1197, 1, 2)]
    [InlineData("numbers.subtracting-decimals.decimal-difference-large", 2430, 2, 1)]
    public void Each_family_has_its_questions(string id, int size, int first, int second)
    {
        var questions = Pool(id);
        Assert.Equal(size, questions.Distinct().Count());
        Assert.All(questions, q => Assert.True(DecimalDifference.Supports(q.A, q.B)));
        Assert.All(questions, q => Assert.Equal((first, second), (DecimalSum.Places(q.A), DecimalSum.Places(q.B))));
    }

    [Theory]
    [InlineData(50, 23, true)]
    [InlineData(998, 1, true)]
    [InlineData(150, 50, true)] // 1
    [InlineData(999, 1, false)]
    [InlineData(50, 25, false)] // 0.25, which the question shows
    [InlineData(50, 50, false)]
    [InlineData(23, 50, false)]
    [InlineData(200, 25, false)] // a whole number
    [InlineData(225, 100, false)]
    [InlineData(50, 0, false)]
    [InlineData(50, -23, false)]
    [InlineData(int.MaxValue, int.MinValue, false)]
    public void Only_a_greater_decimal_less_a_smaller_one_is_asked(int a, int b, bool supported) => Assert.Equal(supported, DecimalDifference.Supports(a, b));

    [Fact]
    public void The_prompt_writes_both_decimals() => Assert.Equal("1.2 − 0.57", Question(120, 57).Prompt);

    // Judging (FR-001).

    [Theory]
    [InlineData(120, 50, "0,7", "decdiff.correct")]
    [InlineData(120, 50, "0.70", "decdiff.correct")]
    [InlineData(150, 50, "1", "decdiff.correct")]
    [InlineData(120, 50, "1,7", "decdiff.added")] // also what a forgotten exchange gives; the sum is looked for first
    [InlineData(120, 50, "1,3", "decdiff.turned")]
    [InlineData(120, 50, "7", "decdiff.point")]
    [InlineData(120, 50, "0,00007", "decdiff.point")] // (PR 146 review)
    [InlineData(120, 50, "0,07", "decdiff.point")]
    [InlineData(120, 50, "0,8", "decdiff.generic")]
    [InlineData(120, 50, "-0,7", "decdiff.generic")]
    [InlineData(50, 23, "0,27", "decdiff.correct")]
    [InlineData(50, 23, "0,73", "decdiff.added")]
    [InlineData(50, 23, "0,33", "decdiff.turned")]
    [InlineData(50, 23, "0,18", "decdiff.lined")]
    [InlineData(50, 23, "0,37", "decdiff.exchange")]
    [InlineData(75, 30, "0,72", "decdiff.lined")]
    [InlineData(325, 170, "1,55", "decdiff.correct")]
    [InlineData(325, 170, "2,18", "decdiff.lined")]
    [InlineData(325, 170, "3,08", "decdiff.lined")]
    [InlineData(345, 180, "2,45", "decdiff.turned")]
    [InlineData(345, 180, "2,65", "decdiff.exchange")]
    [InlineData(325, 170, "2,55", "decdiff.turned")] // 7 − 2 and 12 − 7 are both 5, so a forgotten exchange looks the same
    [InlineData(150, 73, "0,32", "decdiff.lined")] // 1.05 − 0.73 (PR 145 review)
    [InlineData(150, 73, "1,68", "decdiff.lined")]
    [InlineData(120, 57, "0,63", "decdiff.correct")]
    [InlineData(120, 57, "1,63", "decdiff.exchange")] // only the ones were left as they were
    [InlineData(120, 57, "0,73", "decdiff.exchange")] // only the tenths
    [InlineData(120, 57, "1,73", "decdiff.exchange")] // both
    [InlineData(103, 25, "0,88", "decdiff.exchange")] // an exchange through a 0
    [InlineData(120, 50, "999999999999,999999", "decdiff.generic")]
    public void An_answer_is_named_by_its_value(int a, int b, string text, string code)
    {
        var result = Judge(Question(a, b), text);
        Assert.Equal(code, result.Code);
        Assert.Equal(code == "decdiff.correct", result.Values.ContainsKey("x"));
    }

    [Fact]
    public void Anything_but_a_number_is_input_guidance() => Assert.Equal("invalid.notADecimal", Judge(Question(120, 50), "null komma sju").Code);

    [Fact]
    public void Every_registered_code_is_given()
    {
        var emitted = Catalog.Validators["decimal-difference-answer@1"].Emits.ToList();
        Assert.Equal(FeedbackCodes.DecimalDifferenceMisconceptions, emitted);
        Assert.Equal(emitted, new[] { "0,73", "0,33", "0,18", "0,37", "2,7", "9" }.Select(text => Judge(Question(50, 23), text).Code));
    }

    [Fact]
    public void The_answer_is_given_in_hundredths()
    {
        var validator = ValidatorRegistry.Default().Get(new NamedVersion("decimal-difference-answer", 1));
        Assert.Equal((ResponseArtifact.Decimal, 70, 100), (validator.AnswerKind, validator.ExpectedAnswer(Question(120, 50)), validator.ExpectedDenominator(Question(120, 50))));
    }

    // The working (FR-003).

    private static string Row(object digits) => string.Join(' ', ((int?[])digits).Select(n => n is int digit ? $"{digit}" : "-"));

    [Theory]
    [InlineData(120, 50, "1 2", "0 5", "same", "1 2", "0 5", "0 12", "0 7", "solvedExchange", "0.7", null)]
    [InlineData(50, 23, "0 5 -", "0 2 3", "fill", "0 5 0", "0 2 3", "- 4 10", "0 2 7", "solvedExchange", "0.27", null)]
    [InlineData(120, 57, "1 2 -", "0 5 7", "fill", "1 2 0", "0 5 7", "0 11 10", "0 6 3", "solvedExchange", "0.63", null)]
    [InlineData(345, 180, "3 4 5", "1 8 -", "fill", "3 4 5", "1 8 0", "2 14 -", "1 6 5", "solvedExchange", "1.65", null)]
    [InlineData(103, 25, "1 0 3", "0 2 5", "same", "1 0 3", "0 2 5", "0 9 13", "0 7 8", "solvedExchange", "0.78", null)]
    [InlineData(90, 40, "0 9", "0 4", "same", "0 9", "0 4", null, "0 5", "solved", "0.5", null)]
    [InlineData(150, 50, "1 5", "0 5", "same", "1 5", "0 5", null, "1 0", "solvedShort", "1.0", "1")]
    [InlineData(143, 63, "1 4 3", "0 6 3", "same", "1 4 3", "0 6 3", "0 14 -", "0 8 0", "solvedExchangeShort", "0.80", "0.8")]
    public void The_working_lines_up_the_points_and_subtracts_last(int a, int b, string first, string second, string middle, string filledFirst, string filledSecond, string? exchanged, string difference, string closing, string x, string? shorter)
    {
        var steps = Steps(Question(a, b));
        Assert.Equal(["explain.decimalColumns.line", $"explain.decimalColumns.{middle}", $"explain.decimalDifference.{closing}"], steps.Select(s => s.Text.Code));
        Assert.Equal([false, false, true], steps.Select(s => s.Reveals));
        Assert.Equal((first, second), (Row(steps[0].Visual["first"]), Row(steps[0].Visual["second"])));
        Assert.All(steps.Skip(1), s => Assert.Equal((filledFirst, filledSecond), (Row(s.Visual["first"]), Row(s.Visual["second"]))));
        Assert.All(steps.Take(2), s => Assert.Equal(["first", "second"], s.Visual.Keys.Order()));
        Assert.Equal(exchanged, steps[2].Visual.TryGetValue("exchanged", out var digits) ? Row(digits) : null);
        Assert.Equal((difference, (object)x), (Row(steps[2].Visual["difference"]), steps[2].Visual["x"]));
        Assert.Equal(shorter, steps[2].Visual.TryGetValue("shorter", out var y) ? y : null);
        Assert.False(steps[2].Visual.ContainsKey("carried") || steps[2].Visual.ContainsKey("sum"));
    }

    [Fact]
    public void Every_question_has_help_whose_last_step_is_right()
    {
        foreach (var (a, b) in Families.SelectMany(Pool))
        {
            var question = Question(a, b);
            var steps = Steps(question);
            Assert.All(steps, s => Assert.Contains(s.Text.Code, StepModels.TextCodes));
            Assert.Equal("decdiff.correct", Judge(question, (string)steps[^1].Visual["x"]).Code);
            Assert.All(steps.Take(2).SelectMany(s => s.Text.Values.Values), value => Assert.NotEqual("decdiff.correct", Judge(question, (string)value).Code));
            // After the exchanges every digit is large enough, and the first number is still the same.
            var (x, y, exchanged, left) = (DecimalSum.Digits(a), DecimalSum.Digits(b), DecimalDifference.Exchanged(a, b), DecimalSum.Digits(a - b));
            var now = x.Select((digit, i) => exchanged[i] ?? digit).ToArray();
            Assert.Equal(a, (now[0] * 100) + (now[1] * 10) + now[2]);
            Assert.All(Enumerable.Range(0, 3), i => Assert.Equal(left[i], now[i] - y[i]));
        }
    }

    [Fact]
    public void Numbers_the_working_cannot_show_are_refused()
    {
        Assert.Throws<UnsupportedStepsException>(() => Steps(Question(50, 25)));
        Assert.Throws<UnsupportedStepsException>(() => Steps(Question(23, 50)));
    }

    // Lessons (FR-005).

    [Theory]
    [InlineData(50, 23, true)]
    [InlineData(50, 24, false)]
    public void A_visual_of_the_same_numbers_shows_the_answer(int a, int b, bool discloses)
    {
        var numbers = new Dictionary<string, int> { ["a"] = 50, ["b"] = 23 };
        Assert.Equal(discloses, LessonDisclosure.For(new LessonFacts([], [new LessonVisual(QuestionForms.DecimalDifference, numbers)]), Question(a, b)).Discloses);
        Assert.False(LessonDisclosure.For(new LessonFacts([], [new LessonVisual(QuestionForms.DecimalSum, numbers)]), Question(a, b)).Discloses);
    }

    [Theory]
    [InlineData("0,5 - 0,23 = 0,27", true)]
    [InlineData("0.5 − 0.23 = 0.27", true)]
    [InlineData("0{,}50 - 0{,}23 = 0{,}27", true)]
    [InlineData("0,27 = 0,5 - 0,23", true)]
    [InlineData("(0,5 - 0,23) = 0,27", true)]
    [InlineData("\\frac{5}{10} - \\frac{23}{100} = \\frac{27}{100}", true)]
    [InlineData("0,5 - 0,23", false)] // no result
    [InlineData("0,5 - 0,23 = 0,50 - 0,23", false)]
    [InlineData("0,5 - 0,23 = 0,33", false)] // a slip
    [InlineData("0,23 - 0,5 = -0,27", false)]
    [InlineData("0,5 + 0,23 = 0,73", false)]
    public void The_difference_written_out_shows_it(string written, bool discloses) =>
        Assert.Equal(discloses, LessonDisclosure.For(new LessonFacts([new LessonExpression(written)], []), Question(50, 23)).Discloses);

    [Theory]
    [InlineData("3.45 - 1.2 = 2\\frac{1}{4}", true)] // a mixed number (PR 145 review)
    [InlineData("3,45 - 1,2 = 2 \\frac{25}{100}", true)]
    [InlineData("3\\frac{45}{100} - 1\\frac{2}{10} = 2,25", true)]
    [InlineData("3,45 - 1,2 = \\frac{9}{4}", true)]
    [InlineData("3,45 - 1,2 = 2\\frac{1}{5}", false)]
    [InlineData("3,45 - 1,2 = \\frac{21}{4}", false)]
    public void A_mixed_number_is_read_as_one_number(string written, bool discloses) =>
        Assert.Equal(discloses, LessonDisclosure.For(new LessonFacts([new LessonExpression(written)], []), Question(345, 120)).Discloses);

    [Fact]
    public void The_check_asks_nothing_the_lesson_has_answered()
    {
        foreach (var lang in new[] { "nb", "en" })
        {
            var facts = Catalog.Translation("subtracting-decimals", lang).Facts;
            Assert.Empty(Catalog.Checks["numbers.subtracting-decimals.check@1"].Questions
                .Select(q => Resolver.Resolve(new InstanceIdentity(q.Definition, q.Version, Seed.Parse(q.Seed!))))
                .Where(question => LessonDisclosure.For(facts, question).Discloses)
                .Select(question => question.Prompt));
            Assert.All(new[] { (130, 60), (80, 35), (345, 180) }, q =>
            {
                Assert.Equal(DisclosureSource.Expression, LessonDisclosure.For(facts, Question(q.Item1, q.Item2)).Where);
                Assert.True(LessonDisclosure.For(facts with { Expressions = [] }, Question(q.Item1, q.Item2)).Discloses);
            });
            // What it leaves to try stays unanswered, and each could be asked.
            Assert.All(new[] { (140, 90), (60, 27), (418, 150) }, q =>
            {
                Assert.True(DecimalDifference.Supports(q.Item1, q.Item2));
                Assert.False(LessonDisclosure.For(facts, Question(q.Item1, q.Item2)).Discloses);
            });
        }
    }

    // The loader (FR-002).

    private static ContentCatalog LoadFixed(int a, int b, string answer)
    {
        using var temp = new TempContent();
        temp.CopyRepositoryContent();
        temp.Rewrite("exercises/numbers/decimal-difference-small.json", text =>
        {
            var definition = System.Text.Json.Nodes.JsonNode.Parse(text)!.AsObject();
            definition.Remove("generator");
            definition["source"] = "fixed";
            definition["instance"] = System.Text.Json.Nodes.JsonNode.Parse($$"""{ "prompt": { "a": {{a}}, "b": {{b}} }, "validation": { "answer": "{{answer}}" } }""");
            return definition.ToJsonString();
        });
        // The check asks this family by seed, and a fixed question has none.
        temp.Rewrite("checks/numbers/subtracting-decimals.json", text =>
        {
            var check = System.Text.Json.Nodes.JsonNode.Parse(text)!.AsObject();
            check["questions"]!.AsArray().Single(q => (string?)q!["definition"] == Families[0])!.AsObject().Remove("seed");
            return check.ToJsonString();
        });
        return ContentLoader.Load(temp.Root);
    }

    [Fact]
    public void A_fixed_question_loads_and_resolves()
    {
        var question = new InstanceResolver(LoadFixed(50, 23, "0.27"), GeneratorRegistry.Default(), ValidatorRegistry.Default()).Resolve(new InstanceIdentity(Families[0], 1, null));
        Assert.Equal("0.5 − 0.23", question.Prompt);
        Assert.Equal("decdiff.correct", Judge(question, "0,27").Code);
    }

    [Theory]
    [InlineData(50, 25, "0.25")]
    [InlineData(23, 50, "0.27")]
    public void A_fixed_question_the_working_cannot_show_fails_fast(int a, int b, string answer) =>
        Assert.Contains("a fixed question on subtracting decimals needs", Assert.Throws<ContentLoadException>(() => LoadFixed(a, b, answer)).Message, StringComparison.Ordinal);
}
