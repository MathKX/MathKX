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
/// A decimal plus a decimal (specs/061): the generator, reading and judging an answer, the columns in the working, and when
/// a lesson shows the answer. The question is <c>a + b</c>, both in hundredths.
/// </summary>
public sealed class DecimalSumTests
{
    private static readonly ContentCatalog Catalog = ContentLoader.Load(RepositoryContent.Root);
    private static readonly InstanceResolver Resolver = new(Catalog, GeneratorRegistry.Default(), ValidatorRegistry.Default());
    private static readonly string[] Families = ["numbers.adding-decimals.decimal-sum-small", "numbers.adding-decimals.decimal-sum-medium", "numbers.adding-decimals.decimal-sum-large"];

    private static Instance Question(int a, int b) => new(
        new InstanceIdentity("numbers.test", 1, null),
        "numbers.adding-decimals",
        a,
        b,
        new RepresentationRoles(["decimal-columns"], ["decimal-columns"]),
        null,
        new NamedVersion("decimal-sum-answer", 1),
        QuestionForms.DecimalSum);

    private static ValidationResult Judge(Instance question, string text)
    {
        var validator = ValidatorRegistry.Default().Get(question.Validator);
        return validator.Validate(question, validator.Read(text));
    }

    private static IReadOnlyList<StepModel> Steps(Instance question) => StepModels.For(question, "decimal-columns", StepKind.Help);

    private static List<(int A, int B)> Pool(string id) =>
        SignedGenerator.DecimalSum().EnumerateOperands(Catalog.Definitions[$"{id}@1"]).Select(q => (q.A, q.B)).ToList();

    // The generator (FR-001, FR-002, FR-007).

    [Theory]
    [InlineData("numbers.adding-decimals.decimal-sum-small", 81, 1, 1)]
    [InlineData("numbers.adding-decimals.decimal-sum-medium", 810, 1, 2)]
    [InlineData("numbers.adding-decimals.decimal-sum-large", 3240, 2, 1)]
    public void Each_family_has_its_questions(string id, int size, int first, int second)
    {
        var questions = Pool(id);
        Assert.Equal(size, questions.Distinct().Count());
        Assert.All(questions, q => Assert.True(DecimalSum.Supports(q.A, q.B)));
        Assert.All(questions, q => Assert.Equal((first, second), (DecimalSum.Places(q.A), DecimalSum.Places(q.B))));
    }

    [Theory]
    [InlineData(30, 25, true)]
    [InlineData(1, 998, true)] // 9.99
    [InlineData(2, 998, false)] // 10
    [InlineData(100, 25, false)] // a whole number
    [InlineData(25, 200, false)]
    [InlineData(0, 25, false)]
    [InlineData(-30, 25, false)]
    [InlineData(int.MaxValue, int.MaxValue, false)]
    public void Only_decimals_with_a_sum_below_ten_are_asked(int a, int b, bool supported) => Assert.Equal(supported, DecimalSum.Supports(a, b));

    [Fact]
    public void Bounds_with_too_many_questions_are_refused()
    {
        using var temp = new TempContent();
        temp.CopyRepositoryContent();
        temp.Rewrite("exercises/numbers/decimal-sum-large.json", text => text.Replace("\"max\": 299", "\"max\": 599", StringComparison.Ordinal));
        var definition = ContentLoader.Load(temp.Root).Definitions["numbers.adding-decimals.decimal-sum-large@1"];
        Assert.Contains("4500", Assert.Throws<InvalidOperationException>(() => SignedGenerator.DecimalSum().EnumerateOperands(definition)).Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(30, 25, "0.3 + 0.25")]
    [InlineData(175, 260, "1.75 + 2.6")]
    [InlineData(5, 110, "0.05 + 1.1")]
    public void The_prompt_writes_both_decimals(int a, int b, string prompt) => Assert.Equal(prompt, Question(a, b).Prompt);

    // Reading (FR-003).

    [Theory]
    [InlineData("0,55", "0.55")]
    [InlineData(" 0.55 ", "0.55")]
    [InlineData("1,20", "1.20")]
    [InlineData("1", "1")]
    [InlineData("-0,5", "-0.5")]
    [InlineData("−1,25", "-1.25")]
    [InlineData("0,000001", "0.000001")]
    [InlineData("3000.000000", "3000.000000")] // as readable as 3000 (PR 144 review)
    [InlineData("999999999999,999999", "999999999999.999999")]
    public void Either_decimal_mark_is_read_and_every_decimal_kept(string text, string written)
    {
        var artifact = ResponseArtifact.ReadDecimal(text);
        Assert.Equal((ResponseArtifact.Decimal, text), (artifact.Kind, artifact.OriginalText));
        Assert.Equal(written, DecimalText.Written(artifact.Number!.Value));
    }

    [Theory]
    [InlineData("abc")]
    [InlineData("1,2,3")]
    [InlineData("1.")]
    [InlineData(",5")]
    [InlineData("1/2")]
    [InlineData("1 2")]
    [InlineData("0,0000001")]
    [InlineData("9999999999999,5")]
    public void Anything_else_is_input_guidance(string text)
    {
        var result = Judge(Question(30, 25), text);
        Assert.Equal((ValidationStatus.InvalidResponse, "invalid.notADecimal", (object)text), (result.Status, result.Code, result.Values["text"]));
    }

    [Fact]
    public void An_empty_answer_is_input_guidance() => Assert.Equal("invalid.empty", Judge(Question(30, 25), " ").Code);

    // Judging (FR-001).

    [Theory]
    [InlineData(70, 50, "1,2", "decsum.correct")]
    [InlineData(70, 50, "1.20", "decsum.correct")]
    [InlineData(70, 30, "1", "decsum.correct")]
    [InlineData(70, 30, "1,0", "decsum.correct")]
    [InlineData(70, 50, "0,12", "decsum.wholes")]
    [InlineData(275, 150, "3,80", "decsum.lined")] // 75 + 5
    [InlineData(170, 250, "3,12", "decsum.wholes")]
    [InlineData(70, 50, "0,2", "decsum.carry")]
    [InlineData(68, 75, "0,33", "decsum.carry")] // neither exchange
    [InlineData(68, 75, "0,43", "decsum.carry")] // only the one into the tenths (PR 144 review)
    [InlineData(68, 75, "1,33", "decsum.carry")] // only the one into the ones
    [InlineData(68, 75, "1,43", "decsum.correct")]
    [InlineData(70, 50, "12", "decsum.point")]
    [InlineData(70, 50, "0,00012", "decsum.point")] // (PR 146 review)
    [InlineData(70, 50, "120", "decsum.point")]
    [InlineData(30, 25, "0,55", "decsum.correct")]
    [InlineData(30, 25, "0,28", "decsum.lined")]
    [InlineData(30, 25, "2,8", "decsum.lined")]
    [InlineData(90, 95, "1,04", "decsum.lined")]
    [InlineData(90, 95, "0,104", "decsum.lined")]
    [InlineData(175, 260, "2,01", "decsum.lined")]
    [InlineData(175, 260, "3,35", "decsum.carry")]
    [InlineData(30, 25, "5,5", "decsum.point")]
    [InlineData(30, 25, "0,055", "decsum.point")]
    [InlineData(30, 25, "0,5", "decsum.generic")]
    [InlineData(30, 25, "-0,55", "decsum.generic")]
    [InlineData(30, 25, "2147483647", "decsum.generic")]
    [InlineData(30, 25, "3000.000000", "decsum.generic")]
    public void An_answer_is_named_by_its_value(int a, int b, string text, string code)
    {
        var result = Judge(Question(a, b), text);
        Assert.Equal(code, result.Code);
        Assert.Equal(code == "decsum.correct", result.Values.ContainsKey("x"));
    }

    [Fact]
    public void The_values_are_written_with_a_point_and_as_the_learner_wrote_them()
    {
        var values = Judge(Question(70, 50), "1,20").Values;
        Assert.Equal(("0.7", "0.5", "1.20", "1.20"), (values["a"], values["b"], values["v"], values["x"]));
    }

    [Fact]
    public void Every_registered_code_is_given()
    {
        var emitted = Catalog.Validators["decimal-sum-answer@1"].Emits.ToList();
        Assert.Equal(FeedbackCodes.DecimalSumMisconceptions, emitted);
        Assert.Equal(emitted, new[] { (70, "0,12"), (25, "0,75"), (70, "0,2"), (70, "12"), (70, "3") }.Select(q => Judge(Question(q.Item1, 50), q.Item2 == "0,75" ? "0,30" : q.Item2).Code));
    }

    [Fact]
    public void The_answer_is_given_in_hundredths()
    {
        var validator = ValidatorRegistry.Default().Get(new NamedVersion("decimal-sum-answer", 1));
        Assert.Equal((ResponseArtifact.Decimal, 120, 100), (validator.AnswerKind, validator.ExpectedAnswer(Question(70, 50)), validator.ExpectedDenominator(Question(70, 50))));
    }

    // The working (FR-004).

    [Theory]
    [InlineData(30, 25, "0 3 -", "0 2 5", "fill", "0 3 0", "0 0 0", "0 5 5", "solved", "0.55", null)]
    [InlineData(175, 260, "1 7 5", "2 6 -", "fill", "2 6 0", "1 0 0", "4 3 5", "solvedCarry", "4.35", null)]
    [InlineData(70, 50, "0 7", "0 5", "same", "0 5", "1 0", "1 2", "solvedCarry", "1.2", null)]
    [InlineData(20, 50, "0 2", "0 5", "same", "0 5", "0 0", "0 7", "solved", "0.7", null)]
    [InlineData(70, 30, "0 7", "0 3", "same", "0 3", "1 0", "1 0", "solvedCarryShort", "1.0", "1")]
    [InlineData(68, 75, "0 6 8", "0 7 5", "same", "0 7 5", "1 1 0", "1 4 3", "solvedCarry", "1.43", null)]
    [InlineData(25, 25, "0 2 5", "0 2 5", "same", "0 2 5", "0 1 0", "0 5 0", "solvedCarryShort", "0.50", "0.5")]
    public void The_working_lines_up_the_points_and_adds_last(int a, int b, string first, string second, string middle, string filled, string carried, string sum, string closing, string x, string? shorter)
    {
        static string Row(object digits) => string.Join(' ', digits is int[] all ? all.Select(n => $"{n}") : ((int?[])digits).Select(n => n is int digit ? $"{digit}" : "-"));
        var steps = Steps(Question(a, b));
        Assert.Equal(["explain.decimalColumns.line", $"explain.decimalColumns.{middle}", $"explain.decimalColumns.{closing}"], steps.Select(s => s.Text.Code));
        Assert.Equal([false, false, true], steps.Select(s => s.Reveals));
        Assert.Equal((first, second), (Row(steps[0].Visual["first"]), Row(steps[0].Visual["second"])));
        var changed = DecimalSum.Places(a) < DecimalSum.Places(b) ? "first" : "second";
        Assert.All(steps.Skip(1), s => Assert.Equal(filled, Row(s.Visual[changed])));
        Assert.All(steps.Take(2), s => Assert.Equal(["first", "second"], s.Visual.Keys.Order()));
        Assert.Equal((carried, sum, (object)x), (Row(steps[2].Visual["carried"]), Row(steps[2].Visual["sum"]), steps[2].Visual["x"]));
        Assert.Equal(shorter, steps[2].Visual.TryGetValue("shorter", out var y) ? y : null);
    }

    [Fact]
    public void Every_question_has_help_whose_last_step_is_right()
    {
        foreach (var (a, b) in Families.SelectMany(Pool))
        {
            var question = Question(a, b);
            var steps = Steps(question);
            Assert.All(steps, s => Assert.Contains(s.Text.Code, StepModels.TextCodes));
            Assert.Equal("decsum.correct", Judge(question, (string)steps[^1].Visual["x"]).Code);
            Assert.All(steps.Take(2).SelectMany(s => s.Text.Values.Values), value => Assert.NotEqual("decsum.correct", Judge(question, (string)value).Code));
            // Each column is what stands in it, with what was carried in, less what was carried on.
            var (x, y, carried, sum) = (DecimalSum.Digits(a), DecimalSum.Digits(b), DecimalSum.Carried(a, b), DecimalSum.Digits(a + b));
            Assert.All(Enumerable.Range(0, 3), i => Assert.Equal(x[i] + y[i] + carried[i], sum[i] + (i == 0 ? 0 : 10 * carried[i - 1])));
        }
    }

    [Fact]
    public void Numbers_the_working_cannot_show_are_refused() => Assert.Throws<UnsupportedStepsException>(() => Steps(Question(100, 25)));

    // Lessons (FR-006).

    [Theory]
    [InlineData(30, 25, true)]
    [InlineData(25, 30, true)] // the sum is the same either way
    [InlineData(30, 26, false)]
    public void A_visual_of_the_same_numbers_shows_the_answer(int a, int b, bool discloses)
    {
        var visual = new LessonVisual(QuestionForms.DecimalSum, new Dictionary<string, int> { ["a"] = 30, ["b"] = 25 });
        Assert.Equal(discloses, LessonDisclosure.For(new LessonFacts([], [visual]), Question(a, b)).Discloses);
    }

    [Theory]
    [InlineData("0,3 + 0,25 = 0,55", true)]
    [InlineData("0.3 + 0.25 = 0.55", true)]
    [InlineData("0{,}3 + 0{,}25 = 0{,}55", true)]
    [InlineData("0,25 + 0,3 = 0,55", true)]
    [InlineData("0,3 + 0,25 = 0,30 + 0,25 = 0,55", true)]
    [InlineData("0,55 = 0,30 + 0,25", true)]
    [InlineData("(0.3 + 0.25) = 0.55", true)] // in brackets (PR 144 review)
    [InlineData("(0,3) + (0,25) = (0,55)", true)]
    [InlineData("\\frac{3}{10} + \\frac{25}{100} = \\frac{55}{100}", true)]
    [InlineData("0,3 + 0,25 = \\frac{11}{20}", true)]
    [InlineData("0,3 + 0,25", false)] // no result
    [InlineData("0,3 + 0,25 = 0,30 + 0,25", false)]
    [InlineData("0,3 + 0,25 = 0,28", false)] // a slip
    [InlineData("0,3 + 0,2 = 0,5", false)]
    public void The_sum_written_out_shows_it(string written, bool discloses) =>
        Assert.Equal(discloses, LessonDisclosure.For(new LessonFacts([new LessonExpression(written)], []), Question(30, 25)).Discloses);

    [Fact]
    public void A_mixed_number_shows_the_sum() =>
        Assert.True(LessonDisclosure.For(new LessonFacts([new LessonExpression("1,5 + 0,75 = 2\\frac{1}{4}")], []), Question(150, 75)).Discloses);

    [Fact]
    public void The_check_asks_nothing_the_lesson_has_answered()
    {
        foreach (var lang in new[] { "nb", "en" })
        {
            var facts = Catalog.Translation("adding-decimals", lang).Facts;
            Assert.Empty(Catalog.Checks["numbers.adding-decimals.check@1"].Questions
                .Select(q => Resolver.Resolve(new InstanceIdentity(q.Definition, q.Version, Seed.Parse(q.Seed!))))
                .Where(question => LessonDisclosure.For(facts, question).Discloses)
                .Select(question => question.Prompt));
            Assert.All(new[] { (40, 23), (80, 60), (175, 260) }, q =>
            {
                Assert.Equal(DisclosureSource.Expression, LessonDisclosure.For(facts, Question(q.Item1, q.Item2)).Where); // both marks are read
                Assert.True(LessonDisclosure.For(facts with { Expressions = [] }, Question(q.Item1, q.Item2)).Discloses);
            });
            // What it leaves to try stays unanswered, and each could be asked.
            Assert.All(new[] { (90, 40), (60, 17), (138, 250) }, q =>
            {
                Assert.True(DecimalSum.Supports(q.Item1, q.Item2));
                Assert.False(LessonDisclosure.For(facts, Question(q.Item1, q.Item2)).Discloses);
            });
        }
    }

    // The loader (FR-002).

    private static ContentCatalog LoadFixed(int a, int b, string answer)
    {
        using var temp = new TempContent();
        temp.CopyRepositoryContent();
        temp.Rewrite("exercises/numbers/decimal-sum-small.json", text =>
        {
            var definition = System.Text.Json.Nodes.JsonNode.Parse(text)!.AsObject();
            definition.Remove("generator");
            definition["source"] = "fixed";
            definition["instance"] = System.Text.Json.Nodes.JsonNode.Parse($$"""{ "prompt": { "a": {{a}}, "b": {{b}} }, "validation": { "answer": "{{answer}}" } }""");
            return definition.ToJsonString();
        });
        // The check asks this family by seed, and a fixed question has none.
        temp.Rewrite("checks/numbers/adding-decimals.json", text =>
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
        var question = new InstanceResolver(LoadFixed(30, 25, "0.55"), GeneratorRegistry.Default(), ValidatorRegistry.Default()).Resolve(new InstanceIdentity(Families[0], 1, null));
        Assert.Equal("0.3 + 0.25", question.Prompt);
        Assert.Equal("decsum.correct", Judge(question, "0,55").Code);
    }

    [Theory]
    [InlineData(100, 25, "1.25")]
    [InlineData(550, 450, "10")]
    public void A_fixed_question_the_working_cannot_show_fails_fast(int a, int b, string answer) =>
        Assert.Contains("a fixed question on adding decimals needs", Assert.Throws<ContentLoadException>(() => LoadFixed(a, b, answer)).Message, StringComparison.Ordinal);
}
