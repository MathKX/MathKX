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
/// A decimal times a whole number or a decimal (specs/063): the generator, judging an answer, the area in the working, and when
/// a lesson shows the answer. The question is <c>a · b</c>, both in hundredths.
/// </summary>
public sealed class DecimalProductTests
{
    private static readonly ContentCatalog Catalog = ContentLoader.Load(RepositoryContent.Root);
    private static readonly InstanceResolver Resolver = new(Catalog, GeneratorRegistry.Default(), ValidatorRegistry.Default());
    private static readonly string[] Families = ["numbers.multiplying-decimals.decimal-product-small", "numbers.multiplying-decimals.decimal-product-medium", "numbers.multiplying-decimals.decimal-product-large"];

    private static Instance Question(int a, int b) => new(
        new InstanceIdentity("numbers.test", 1, null),
        "numbers.multiplying-decimals",
        a,
        b,
        new RepresentationRoles(["decimal-area"], ["decimal-area"]),
        null,
        new NamedVersion("decimal-product-answer", 1),
        QuestionForms.DecimalProduct);

    private static ValidationResult Judge(Instance question, string text)
    {
        var validator = ValidatorRegistry.Default().Get(question.Validator);
        return validator.Validate(question, validator.Read(text));
    }

    private static IReadOnlyList<StepModel> Steps(Instance question) => StepModels.For(question, "decimal-area", StepKind.Help);

    private static List<(int A, int B)> Pool(string id) =>
        SignedGenerator.DecimalProduct().EnumerateOperands(Catalog.Definitions[$"{id}@1"]).Select(q => (q.A, q.B)).ToList();

    // The generator (FR-001, FR-002, FR-006).

    [Theory]
    [InlineData("numbers.multiplying-decimals.decimal-product-small", 67, true)]
    [InlineData("numbers.multiplying-decimals.decimal-product-medium", 64, false)]
    [InlineData("numbers.multiplying-decimals.decimal-product-large", 288, false)]
    public void Each_family_has_its_questions(string id, int size, bool whole)
    {
        var questions = Pool(id);
        Assert.Equal(size, questions.Distinct().Count());
        Assert.All(questions, q => Assert.True(DecimalProduct.Supports(q.A, q.B)));
        Assert.All(questions, q => Assert.Equal(whole, DecimalProduct.IsWhole(q.B)));
    }

    [Theory]
    [InlineData(30, 40, true)]
    [InlineData(40, 300, true)]
    [InlineData(490, 500, true)]
    [InlineData(20, 500, true)] // 1
    [InlineData(150, 300, false)] // 1.5 + 3 is 4.5 too
    [InlineData(140, 350, false)]
    [InlineData(300, 40, false)] // the whole number comes second
    [InlineData(40, 100, false)] // the answer would be 0.4
    [InlineData(25, 40, false)] // hundredths
    [InlineData(40, 25, false)]
    [InlineData(10, 40, false)]
    [InlineData(40, 510, false)]
    [InlineData(-30, 40, false)]
    [InlineData(int.MaxValue, int.MinValue, false)]
    public void Only_tenths_times_a_whole_number_or_tenths_is_asked(int a, int b, bool supported) => Assert.Equal(supported, DecimalProduct.Supports(a, b));

    [Fact]
    public void The_prompt_writes_both_numbers()
    {
        Assert.Equal("0.4 · 3", Question(40, 300).Prompt);
        Assert.Equal("1.2 · 0.7", Question(120, 70).Prompt);
    }

    // Judging (FR-001).

    [Theory]
    [InlineData(30, 40, "0,12", "decprod.correct")]
    [InlineData(30, 40, "0.120", "decprod.correct")]
    [InlineData(30, 40, "1,2", "decprod.tenths")]
    [InlineData(30, 40, "0,7", "decprod.added")]
    [InlineData(30, 40, "12", "decprod.point")]
    [InlineData(30, 40, "0,012", "decprod.point")]
    [InlineData(30, 40, "0,00012", "decprod.point")] // (PR 146 review)
    [InlineData(30, 40, "120000000000", "decprod.point")]
    [InlineData(30, 40, "0", "decprod.generic")]
    [InlineData(30, 40, "0,1", "decprod.generic")]
    [InlineData(20, 20, "0,4", "decprod.tenths")] // also the sum; the point is the likelier slip
    [InlineData(50, 40, "0,2", "decprod.correct")]
    [InlineData(50, 40, "0,20", "decprod.correct")]
    [InlineData(50, 40, "2", "decprod.tenths")]
    [InlineData(50, 40, "0,02", "decprod.point")]
    [InlineData(40, 300, "1,2", "decprod.correct")]
    [InlineData(40, 300, "0,12", "decprod.joined")]
    [InlineData(40, 300, "3,4", "decprod.added")]
    [InlineData(40, 300, "12", "decprod.point")]
    [InlineData(20, 500, "1", "decprod.correct")]
    [InlineData(20, 500, "0,10", "decprod.joined")]
    [InlineData(20, 300, "0,06", "decprod.point")] // 6 tenths need no exchange
    [InlineData(140, 300, "4,2", "decprod.correct")]
    [InlineData(140, 300, "3,12", "decprod.joined")]
    [InlineData(140, 300, "3,4", "decprod.parts")] // only the ones multiplied
    [InlineData(140, 300, "2,2", "decprod.parts")] // only the tenths
    [InlineData(140, 300, "42", "decprod.point")]
    [InlineData(120, 140, "1,68", "decprod.correct")]
    [InlineData(120, 140, "16,8", "decprod.tenths")]
    [InlineData(120, 140, "1,08", "decprod.parts")]
    [InlineData(120, 140, "1,8", "decprod.parts")]
    [InlineData(120, 140, "2,6", "decprod.added")]
    [InlineData(120, 140, "0,168", "decprod.point")]
    [InlineData(120, 140, "-1,68", "decprod.generic")]
    [InlineData(120, 40, "0,08", "decprod.parts")] // the 1 of 1.2 was left out
    [InlineData(120, 140, "999999999999,999999", "decprod.generic")]
    public void An_answer_is_named_by_its_value(int a, int b, string text, string code)
    {
        var result = Judge(Question(a, b), text);
        Assert.Equal(code, result.Code);
        Assert.Equal(code == "decprod.correct", result.Values.ContainsKey("x"));
    }

    [Fact]
    public void Anything_but_a_number_is_input_guidance() => Assert.Equal("invalid.notADecimal", Judge(Question(30, 40), "null komma tolv").Code);

    [Fact]
    public void Every_registered_code_is_given()
    {
        var emitted = Catalog.Validators["decimal-product-answer@1"].Emits.ToList();
        Assert.Equal(FeedbackCodes.DecimalProductMisconceptions, emitted);
        Assert.Equal(emitted, new[] { (120, 140, "16,8"), (140, 300, "3,12"), (120, 140, "2,6"), (120, 140, "1,08"), (120, 140, "168"), (120, 140, "9") }.Select(q => Judge(Question(q.Item1, q.Item2), q.Item3).Code));
    }

    [Fact]
    public void Adding_is_never_right()
    {
        foreach (var (a, b) in Families.SelectMany(Pool))
        {
            Assert.NotEqual("decprod.correct", Judge(Question(a, b), DecimalText.OfHundredths(a + b)).Code);
        }
    }

    [Fact]
    public void The_example_beside_the_answer_is_never_an_answer()
    {
        // The app shows how to write a decimal with 40,25 or 40.25 (FR-007, PR 146 review).
        var factors = Enumerable.Range(1, DecimalProduct.Max).ToList();
        Assert.Equal(2450, factors.SelectMany(a => factors.Where(b => DecimalProduct.Supports(a, b)).Select(b => DecimalProduct.Answer(a, b))).Max());
        Assert.True(DecimalSum.MaxSum < 4025);
    }

    [Fact]
    public void The_answer_is_given_in_hundredths()
    {
        var validator = ValidatorRegistry.Default().Get(new NamedVersion("decimal-product-answer", 1));
        Assert.Equal((ResponseArtifact.Decimal, 12, 100), (validator.AnswerKind, validator.ExpectedAnswer(Question(30, 40)), validator.ExpectedDenominator(Question(30, 40))));
        Assert.Equal(120, validator.ExpectedAnswer(Question(40, 300)));
    }

    // The working (FR-003).

    [Theory]
    [InlineData(30, 40, "", 3, 4, 12, "0.12", null)]
    [InlineData(50, 40, "", 5, 4, 20, "0.20", "0.2")]
    [InlineData(160, 250, "", 16, 25, 400, "4.00", "4")]
    [InlineData(120, 140, "", 12, 14, 168, "1.68", null)]
    [InlineData(40, 300, "Whole", 4, 3, 12, "1.2", null)]
    [InlineData(20, 500, "Whole", 2, 5, 10, "1.0", "1")]
    [InlineData(490, 500, "Whole", 49, 5, 245, "24.5", null)]
    public void The_working_draws_the_area_cuts_it_and_counts_last(int a, int b, string whole, int rows, int columns, int count, string x, string? shorter)
    {
        var steps = Steps(Question(a, b));
        Assert.Equal([$"explain.decimalProduct.sides{whole}", $"explain.decimalProduct.cut{whole}", $"explain.decimalProduct.solved{whole}{(shorter is null ? "" : "Short")}"], steps.Select(s => s.Text.Code));
        Assert.Equal([false, false, true], steps.Select(s => s.Reveals));
        Assert.Empty(steps[0].Visual);
        Assert.Equal(["columns", "rows"], steps[1].Visual.Keys.Order());
        Assert.All(steps.Skip(1), s => Assert.Equal((rows, columns), ((int)s.Visual["rows"], (int)s.Visual["columns"])));
        Assert.Equal((count, x), ((int)steps[2].Visual["count"], (string)steps[2].Visual["x"]));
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
            Assert.Equal("decprod.correct", Judge(question, (string)steps[^1].Visual["x"]).Code);
            Assert.All(steps.Take(2).SelectMany(s => s.Text.Values.Values.Concat(s.Visual.Values)), value => Assert.NotEqual("decprod.correct", Judge(question, $"{value}").Code));
        }
    }

    [Fact]
    public void Numbers_the_working_cannot_show_are_refused()
    {
        Assert.Throws<UnsupportedStepsException>(() => Steps(Question(150, 300)));
        Assert.Throws<UnsupportedStepsException>(() => Steps(Question(25, 40)));
    }

    // Lessons (FR-005).

    [Theory]
    [InlineData(30, 60, true)]
    [InlineData(60, 30, true)]
    [InlineData(30, 70, false)]
    public void A_visual_of_the_same_numbers_shows_the_answer(int a, int b, bool discloses)
    {
        var numbers = new Dictionary<string, int> { ["a"] = 30, ["b"] = 60 };
        Assert.Equal(discloses, LessonDisclosure.For(new LessonFacts([], [new LessonVisual(QuestionForms.DecimalProduct, numbers)]), Question(a, b)).Discloses);
        Assert.False(LessonDisclosure.For(new LessonFacts([], [new LessonVisual(QuestionForms.DecimalSum, numbers)]), Question(a, b)).Discloses);
    }

    [Theory]
    [InlineData("0,3 \\cdot 0,6 = 0,18", true)]
    [InlineData("0.6 \\times 0.3 = 0.18", true)]
    [InlineData("0{,}18 = (0{,}3) \\cdot (0{,}6)", true)]
    [InlineData("\\frac{3}{10} \\cdot \\frac{6}{10} = \\frac{18}{100}", true)]
    [InlineData("(0.3)(0.6) = 0.18", true)] // no sign (PR 146 review)
    [InlineData("\\left(0{,}3\\right)\\left(0{,}6\\right) = 0{,}18", true)]
    [InlineData("0,3(0,6) = 0,18", true)]
    [InlineData("(\\frac{3}{10})(\\frac{6}{10}) = \\frac{18}{100}", true)]
    [InlineData("(0,3)(0,6) = 1,8", false)]
    [InlineData("0,3 \\cdot 0,6", false)] // no result
    [InlineData("0,3 \\cdot 0,6 = 1,8", false)] // a slip
    [InlineData("3 \\cdot 6 = 18", false)]
    [InlineData("0,3 + 0,6 = 0,9", false)]
    public void The_product_written_out_shows_it(string written, bool discloses) =>
        Assert.Equal(discloses, LessonDisclosure.For(new LessonFacts([new LessonExpression(written)], []), Question(30, 60)).Discloses);

    [Theory]
    [InlineData("1,5 \\cdot 1,5 = 2\\frac{1}{4}", 150, 150)]
    [InlineData("3 \\cdot 0,4 = 1,2", 40, 300)]
    public void Mixed_and_whole_numbers_are_read_too(string written, int a, int b) =>
        Assert.True(LessonDisclosure.For(new LessonFacts([new LessonExpression(written)], []), Question(a, b)).Discloses);

    [Fact]
    public void The_check_asks_nothing_the_lesson_has_answered()
    {
        foreach (var lang in new[] { "nb", "en" })
        {
            var facts = Catalog.Translation("multiplying-decimals", lang).Facts;
            Assert.Empty(Catalog.Checks["numbers.multiplying-decimals.check@1"].Questions
                .Select(q => Resolver.Resolve(new InstanceIdentity(q.Definition, q.Version, Seed.Parse(q.Seed!))))
                .Where(question => LessonDisclosure.For(facts, question).Discloses)
                .Select(question => question.Prompt));
            Assert.All(new[] { (40, 300), (30, 60), (160, 120) }, q =>
            {
                Assert.Equal(DisclosureSource.Expression, LessonDisclosure.For(facts, Question(q.Item1, q.Item2)).Where);
                Assert.True(LessonDisclosure.For(facts with { Expressions = [] }, Question(q.Item1, q.Item2)).Discloses);
            });
            // What it leaves to try stays unanswered, and each could be asked.
            Assert.All(new[] { (70, 400), (60, 80), (130, 70) }, q =>
            {
                Assert.True(DecimalProduct.Supports(q.Item1, q.Item2));
                Assert.False(LessonDisclosure.For(facts, Question(q.Item1, q.Item2)).Discloses);
            });
        }
    }

    // The loader (FR-002).

    private static ContentCatalog LoadFixed(int a, int b, string answer)
    {
        using var temp = new TempContent();
        temp.CopyRepositoryContent();
        temp.Rewrite("exercises/numbers/decimal-product-small.json", text =>
        {
            var definition = System.Text.Json.Nodes.JsonNode.Parse(text)!.AsObject();
            definition.Remove("generator");
            definition["source"] = "fixed";
            definition["instance"] = System.Text.Json.Nodes.JsonNode.Parse($$"""{ "prompt": { "a": {{a}}, "b": {{b}} }, "validation": { "answer": "{{answer}}" } }""");
            return definition.ToJsonString();
        });
        // The check asks this family by seed, and a fixed question has none.
        temp.Rewrite("checks/numbers/multiplying-decimals.json", text =>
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
        var question = new InstanceResolver(LoadFixed(30, 40, "0.12"), GeneratorRegistry.Default(), ValidatorRegistry.Default()).Resolve(new InstanceIdentity(Families[0], 1, null));
        Assert.Equal("0.3 · 0.4", question.Prompt);
        Assert.Equal("decprod.correct", Judge(question, "0,12").Code);
    }

    [Theory]
    [InlineData(150, 300, "4.5")]
    [InlineData(25, 40, "0.1")]
    public void A_fixed_question_the_working_cannot_show_fails_fast(int a, int b, string answer) =>
        Assert.Contains("a fixed question on multiplying decimals needs", Assert.Throws<ContentLoadException>(() => LoadFixed(a, b, answer)).Message, StringComparison.Ordinal);
}
