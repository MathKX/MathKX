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
/// A decimal divided by a whole number or a decimal (specs/064): the generator, judging an answer, the bar in the working, and
/// when a lesson shows the answer. The question is <c>a : b</c>, both in hundredths.
/// </summary>
public sealed class DecimalQuotientTests
{
    private static readonly ContentCatalog Catalog = ContentLoader.Load(RepositoryContent.Root);
    private static readonly InstanceResolver Resolver = new(Catalog, GeneratorRegistry.Default(), ValidatorRegistry.Default());
    private static readonly string[] Families = ["numbers.dividing-decimals.decimal-quotient-small", "numbers.dividing-decimals.decimal-quotient-medium", "numbers.dividing-decimals.decimal-quotient-large"];

    private static Instance Question(int a, int b) => new(
        new InstanceIdentity("numbers.test", 1, null),
        "numbers.dividing-decimals",
        a,
        b,
        new RepresentationRoles(["decimal-bar"], ["decimal-bar"]),
        null,
        new NamedVersion("decimal-quotient-answer", 1),
        QuestionForms.DecimalQuotient);

    private static ValidationResult Judge(Instance question, string text)
    {
        var validator = ValidatorRegistry.Default().Get(question.Validator);
        return validator.Validate(question, validator.Read(text));
    }

    private static IReadOnlyList<StepModel> Steps(Instance question) => StepModels.For(question, "decimal-bar", StepKind.Help);

    private static List<(int A, int B)> Pool(string id) =>
        SignedGenerator.DecimalQuotient().EnumerateOperands(Catalog.Definitions[$"{id}@1"]).Select(q => (q.A, q.B)).ToList();

    // The generator (FR-001, FR-002, FR-006).

    [Theory]
    [InlineData("numbers.dividing-decimals.decimal-quotient-small", 65, true)]
    [InlineData("numbers.dividing-decimals.decimal-quotient-medium", 58, false)]
    [InlineData("numbers.dividing-decimals.decimal-quotient-large", 61, false)]
    public void Each_family_has_its_questions(string id, int size, bool whole)
    {
        var questions = Pool(id);
        Assert.Equal(size, questions.Distinct().Count());
        Assert.All(questions, q => Assert.True(DecimalQuotient.Supports(q.A, q.B)));
        Assert.All(questions, q => Assert.Equal(whole, DecimalQuotient.IsWhole(q.B)));
    }

    [Theory]
    [InlineData(120, 300, true)]
    [InlineData(120, 30, true)]
    [InlineData(200, 40, true)] // a whole number by one with tenths
    [InlineData(480, 120, true)]
    [InlineData(160, 40, false)] // the answer is the number of tenths in 0.4
    [InlineData(450, 150, false)] // 4.5 - 1.5 is 3 too
    [InlineData(450, 300, false)] // 4.5 - 3 is 1.5 too
    [InlineData(720, 600, false)]
    [InlineData(600, 300, false)] // two whole numbers
    [InlineData(130, 300, false)] // not a whole number of tenths
    [InlineData(130, 30, false)]
    [InlineData(40, 400, false)] // only 1 tenth in each
    [InlineData(70, 70, false)]
    [InlineData(120, 100, false)]
    [InlineData(125, 500, false)] // hundredths
    [InlineData(120, 15, false)]
    [InlineData(1000, 40, false)]
    [InlineData(120, 0, false)]
    [InlineData(-120, 30, false)]
    [InlineData(int.MaxValue, int.MinValue, false)]
    public void Only_what_comes_out_even_in_tenths_is_asked(int a, int b, bool supported) => Assert.Equal(supported, DecimalQuotient.Supports(a, b));

    [Fact]
    public void The_prompt_writes_both_numbers()
    {
        Assert.Equal("1.2 : 3", Question(120, 300).Prompt);
        Assert.Equal("2 : 0.4", Question(200, 40).Prompt);
    }

    // Judging (FR-001).

    [Theory]
    [InlineData(120, 300, "0,4", "decquot.correct")]
    [InlineData(120, 300, "0.40", "decquot.correct")]
    [InlineData(120, 300, "4", "decquot.tenths")]
    [InlineData(120, 300, "2,5", "decquot.turned")]
    [InlineData(120, 300, "3,6", "decquot.multiplied")]
    [InlineData(120, 300, "-1,8", "decquot.subtracted")]
    [InlineData(120, 300, "0,04", "decquot.point")]
    [InlineData(120, 300, "40", "decquot.point")]
    [InlineData(120, 300, "0,5", "decquot.generic")]
    [InlineData(480, 300, "1,6", "decquot.correct")]
    [InlineData(480, 300, "16", "decquot.tenths")]
    [InlineData(480, 300, "1,8", "decquot.subtracted")]
    [InlineData(120, 30, "4", "decquot.correct")]
    [InlineData(120, 30, "4,0", "decquot.correct")]
    [InlineData(120, 30, "0,4", "decquot.kept")]
    [InlineData(120, 30, "0,25", "decquot.turned")]
    [InlineData(120, 30, "0,36", "decquot.multiplied")]
    [InlineData(120, 30, "0,9", "decquot.subtracted")]
    [InlineData(120, 30, "40", "decquot.point")]
    [InlineData(120, 30, "0,04", "decquot.point")]
    [InlineData(120, 30, "5", "decquot.generic")]
    [InlineData(120, 30, "-4", "decquot.generic")]
    [InlineData(120, 30, "0", "decquot.generic")]
    [InlineData(200, 20, "10", "decquot.correct")]
    [InlineData(200, 20, "1", "decquot.kept")]
    [InlineData(770, 110, "7", "decquot.correct")]
    [InlineData(770, 110, "8,47", "decquot.multiplied")]
    [InlineData(770, 110, "999999999999,999999", "decquot.generic")]
    public void An_answer_is_named_by_its_value(int a, int b, string text, string code)
    {
        var result = Judge(Question(a, b), text);
        Assert.Equal(code, result.Code);
        Assert.Equal(code == "decquot.correct", result.Values.ContainsKey("x"));
    }

    [Fact]
    public void Anything_but_a_number_is_input_guidance() => Assert.Equal("invalid.notADecimal", Judge(Question(120, 30), "fire").Code);

    [Fact]
    public void Every_registered_code_is_given()
    {
        var emitted = Catalog.Validators["decimal-quotient-answer@1"].Emits.ToList();
        Assert.Equal(FeedbackCodes.DecimalQuotientMisconceptions, emitted);
        Assert.Equal(emitted, new[] { (120, 300, "4"), (120, 30, "0,4"), (120, 300, "2,5"), (120, 30, "0,36"), (120, 30, "0,9"), (120, 30, "40"), (120, 30, "9") }.Select(q => Judge(Question(q.Item1, q.Item2), q.Item3).Code));
    }

    [Fact]
    public void Subtracting_is_never_right()
    {
        foreach (var (a, b) in Families.SelectMany(Pool))
        {
            Assert.NotEqual("decquot.correct", Judge(Question(a, b), DecimalText.OfHundredths(a - b)).Code);
        }
    }

    [Fact]
    public void The_example_beside_the_answer_is_never_an_answer()
    {
        // The app shows how to write a decimal with 40,25 or 40.25 (specs/063 FR-007).
        var quotients = from a in Enumerable.Range(1, DecimalQuotient.MaxFirst) from b in Enumerable.Range(1, DecimalQuotient.MaxSecond) where DecimalQuotient.Supports(a, b) select DecimalQuotient.Answer(a, b);
        Assert.DoesNotContain(4025, quotients);
    }

    [Fact]
    public void The_answer_is_given_in_hundredths()
    {
        var validator = ValidatorRegistry.Default().Get(new NamedVersion("decimal-quotient-answer", 1));
        Assert.Equal((ResponseArtifact.Decimal, 40, 100), (validator.AnswerKind, validator.ExpectedAnswer(Question(120, 300)), validator.ExpectedDenominator(Question(120, 300))));
        Assert.Equal(400, validator.ExpectedAnswer(Question(120, 30)));
    }

    // The working (FR-003).

    [Theory]
    [InlineData(120, 300, 12, 3, 4, "0.4")]
    [InlineData(480, 300, 48, 3, 16, "1.6")]
    public void Sharing_cuts_the_bar_into_equal_parts_and_sizes_them_last(int a, int b, int tenths, int parts, int size, string x)
    {
        var steps = Steps(Question(a, b));
        Assert.Equal(["explain.decimalQuotient.startWhole", "explain.decimalQuotient.cutWhole", "explain.decimalQuotient.solvedWhole"], steps.Select(s => s.Text.Code));
        Assert.Equal([false, false, true], steps.Select(s => s.Reveals));
        Assert.All(steps, s => Assert.Equal(tenths, (int)s.Visual["tenths"]));
        Assert.Equal(["tenths"], steps[0].Visual.Keys);
        Assert.Equal(["parts", "tenths"], steps[1].Visual.Keys.Order());
        Assert.Equal((parts, size, x), ((int)steps[2].Visual["parts"], (int)steps[2].Visual["size"], (string)steps[2].Visual["x"]));
    }

    [Theory]
    [InlineData(120, 30, 12, 3, 4, "4")]
    [InlineData(200, 20, 20, 2, 10, "10")]
    [InlineData(480, 120, 48, 12, 4, "4")]
    public void Measuring_cuts_the_bar_into_pieces_and_counts_them_last(int a, int b, int tenths, int size, int parts, string x)
    {
        var steps = Steps(Question(a, b));
        Assert.Equal(["explain.decimalQuotient.start", "explain.decimalQuotient.cut", "explain.decimalQuotient.solved"], steps.Select(s => s.Text.Code));
        Assert.Equal([false, false, true], steps.Select(s => s.Reveals));
        Assert.Equal(["size", "tenths"], steps[1].Visual.Keys.Order());
        Assert.Equal((tenths, size, parts, x), ((int)steps[2].Visual["tenths"], (int)steps[2].Visual["size"], (int)steps[2].Visual["parts"], (string)steps[2].Visual["x"]));
    }

    [Fact]
    public void Every_question_has_help_whose_last_step_is_right()
    {
        foreach (var (a, b) in Families.SelectMany(Pool))
        {
            var question = Question(a, b);
            var steps = Steps(question);
            Assert.All(steps, s => Assert.Contains(s.Text.Code, StepModels.TextCodes));
            Assert.Equal("decquot.correct", Judge(question, (string)steps[^1].Visual["x"]).Code);
            Assert.All(steps.Take(2).SelectMany(s => s.Text.Values.Values.Concat(s.Visual.Values)), value => Assert.NotEqual("decquot.correct", Judge(question, $"{value}").Code));
        }
    }

    [Fact]
    public void Numbers_the_working_cannot_show_are_refused()
    {
        Assert.Throws<UnsupportedStepsException>(() => Steps(Question(450, 150)));
        Assert.Throws<UnsupportedStepsException>(() => Steps(Question(130, 30)));
    }

    // Lessons (FR-005).

    [Theory]
    [InlineData(120, 30, true)]
    [InlineData(120, 300, false)]
    [InlineData(120, 60, false)]
    public void A_visual_of_the_same_numbers_shows_the_answer(int a, int b, bool discloses)
    {
        var numbers = new Dictionary<string, int> { ["a"] = 120, ["b"] = 30 };
        Assert.Equal(discloses, LessonDisclosure.For(new LessonFacts([], [new LessonVisual(QuestionForms.DecimalQuotient, numbers)]), Question(a, b)).Discloses);
        Assert.False(LessonDisclosure.For(new LessonFacts([], [new LessonVisual(QuestionForms.DecimalProduct, numbers)]), Question(a, b)).Discloses);
    }

    [Theory]
    [InlineData(120, 300, 40, 300, true)] // 0.4 · 3 (PR 147 review)
    [InlineData(120, 30, 30, 400, true)] // 0.3 · 4
    [InlineData(120, 300, 40, 200, false)]
    [InlineData(120, 300, 120, 300, false)]
    public void An_area_of_the_answer_times_the_second_number_shows_it(int a, int b, int first, int second, bool discloses) =>
        Assert.Equal(discloses, LessonDisclosure.For(new LessonFacts([], [new LessonVisual(QuestionForms.DecimalProduct, new Dictionary<string, int> { ["a"] = first, ["b"] = second })]), Question(a, b)).Discloses);

    [Theory]
    [InlineData("1,2 : 0,3 = 4", true)]
    [InlineData("1.2 ÷ 0.3 = 4.0", true)]
    [InlineData("4 = 1{,}2 \\div 0{,}3", true)]
    [InlineData("(1,2) : (0,3) = 4", true)]
    [InlineData("1,2 : 0,3 = 12 : 3 = 4", true)]
    [InlineData("\\frac{1{,}2}{0{,}3} = 4", true)]
    [InlineData("\\frac{1.2}{0.3} = 4", true)]
    [InlineData("1,2/0,3 = 4", true)]
    [InlineData("\\frac{12}{10} : \\frac{3}{10} = 4", true)]
    [InlineData("\\frac{\\frac{12}{10}}{\\frac{3}{10}} = 4", true)]
    [InlineData("(12/10)/(3/10) = 4", true)]
    [InlineData("\\left(1,2\\right)/\\left(0,3\\right) = 4", true)]
    [InlineData("1,2/(3/10) = 4", true)] // a bracket on one side only (PR 147 review)
    [InlineData("(12/10)/0,3 = 4", true)]
    [InlineData("1,2/\\left(\\frac{3}{10}\\right) = 4", true)]
    [InlineData("4 \\cdot 0,3 = 1,2", true)] // the check, as for whole numbers
    [InlineData("0,3 \\times 4 = 1,2", true)]
    [InlineData("1,2 : 0,3", false)] // no result
    [InlineData("1,2 : 0,3 = 0,4", false)] // a slip
    [InlineData("0,3 : 1,2 = 0,25", false)] // the other way round
    [InlineData("1,2 : 4 = 0,3", false)] // another question
    [InlineData("12 : 3 = 4", false)]
    [InlineData("1,2 \\cdot 0,3 = 0,36", false)]
    public void The_quotient_written_out_shows_it(string written, bool discloses) =>
        Assert.Equal(discloses, LessonDisclosure.For(new LessonFacts([new LessonExpression(written)], []), Question(120, 30)).Discloses);

    [Theory]
    [InlineData("2,4 : 4 = 0,6", 240, 400)]
    [InlineData("0,6 \\cdot 4 = 2,4", 240, 400)]
    [InlineData("4,8 : 3 = 1\\frac{3}{5}", 480, 300)]
    [InlineData("2 : 0,4 = 5", 200, 40)]
    [InlineData("2/(4/10) = 5", 200, 40)] // (PR 147 review)
    public void Whole_and_mixed_numbers_are_read_too(string written, int a, int b) =>
        Assert.True(LessonDisclosure.For(new LessonFacts([new LessonExpression(written)], []), Question(a, b)).Discloses);

    [Fact]
    public void The_check_asks_nothing_the_lesson_has_answered()
    {
        foreach (var lang in new[] { "nb", "en" })
        {
            var facts = Catalog.Translation("dividing-decimals", lang).Facts;
            Assert.Empty(Catalog.Checks["numbers.dividing-decimals.check@1"].Questions
                .Select(q => Resolver.Resolve(new InstanceIdentity(q.Definition, q.Version, Seed.Parse(q.Seed!))))
                .Where(question => LessonDisclosure.For(facts, question).Discloses)
                .Select(question => question.Prompt));
            Assert.All(new[] { (240, 400), (120, 20), (360, 120) }, q =>
            {
                Assert.Equal(DisclosureSource.Expression, LessonDisclosure.For(facts, Question(q.Item1, q.Item2)).Where);
                Assert.True(LessonDisclosure.For(facts with { Expressions = [] }, Question(q.Item1, q.Item2)).Discloses);
            });
            // What it leaves to try stays unanswered, and each could be asked.
            Assert.All(new[] { (350, 700), (200, 40), (520, 130) }, q =>
            {
                Assert.True(DecimalQuotient.Supports(q.Item1, q.Item2));
                Assert.False(LessonDisclosure.For(facts, Question(q.Item1, q.Item2)).Discloses);
            });
        }
    }

    // The loader (FR-002).

    private static ContentCatalog LoadFixed(int a, int b, string answer)
    {
        using var temp = new TempContent();
        temp.CopyRepositoryContent();
        temp.Rewrite("exercises/numbers/decimal-quotient-small.json", text =>
        {
            var definition = System.Text.Json.Nodes.JsonNode.Parse(text)!.AsObject();
            definition.Remove("generator");
            definition["source"] = "fixed";
            definition["instance"] = System.Text.Json.Nodes.JsonNode.Parse($$"""{ "prompt": { "a": {{a}}, "b": {{b}} }, "validation": { "answer": "{{answer}}" } }""");
            return definition.ToJsonString();
        });
        // The check asks this family by seed, and a fixed question has none.
        temp.Rewrite("checks/numbers/dividing-decimals.json", text =>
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
        var question = new InstanceResolver(LoadFixed(120, 300, "0.4"), GeneratorRegistry.Default(), ValidatorRegistry.Default()).Resolve(new InstanceIdentity(Families[0], 1, null));
        Assert.Equal("1.2 : 3", question.Prompt);
        Assert.Equal("decquot.correct", Judge(question, "0,4").Code);
    }

    [Theory]
    [InlineData(450, 150, "3")]
    [InlineData(600, 300, "2")]
    public void A_fixed_question_the_working_cannot_show_fails_fast(int a, int b, string answer) =>
        Assert.Contains("a fixed question on dividing decimals needs", Assert.Throws<ContentLoadException>(() => LoadFixed(a, b, answer)).Message, StringComparison.Ordinal);
}
