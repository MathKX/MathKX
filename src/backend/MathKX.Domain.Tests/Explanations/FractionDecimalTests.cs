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
/// A fraction as a decimal (specs/065): the generator, judging an answer, the squares in the working, and when a lesson shows
/// the answer. The question is <c>a/b</c>.
/// </summary>
public sealed class FractionDecimalTests
{
    private static readonly ContentCatalog Catalog = ContentLoader.Load(RepositoryContent.Root);
    private static readonly InstanceResolver Resolver = new(Catalog, GeneratorRegistry.Default(), ValidatorRegistry.Default());
    private static readonly string[] Families = ["numbers.fractions-as-decimals.fraction-decimal-small", "numbers.fractions-as-decimals.fraction-decimal-medium", "numbers.fractions-as-decimals.fraction-decimal-large"];

    private static Instance Question(int a, int b) => new(
        new InstanceIdentity("numbers.test", 1, null),
        "numbers.fractions-as-decimals",
        a,
        b,
        new RepresentationRoles(["decimal-square"], ["decimal-square"]),
        null,
        new NamedVersion("fraction-decimal-answer", 1),
        QuestionForms.FractionDecimal);

    private static ValidationResult Judge(Instance question, string text)
    {
        var validator = ValidatorRegistry.Default().Get(question.Validator);
        return validator.Validate(question, validator.Read(text));
    }

    private static IReadOnlyList<StepModel> Steps(Instance question) => StepModels.For(question, "decimal-square", StepKind.Help);

    private static List<(int A, int B)> Pool(string id) =>
        SignedGenerator.FractionDecimal().EnumerateOperands(Catalog.Definitions[$"{id}@1"]).Select(q => (q.A, q.B)).ToList();

    // The generator (FR-001, FR-002, FR-006).

    [Theory]
    [InlineData("numbers.fractions-as-decimals.fraction-decimal-small", 14, 1, 1, false)]
    [InlineData("numbers.fractions-as-decimals.fraction-decimal-medium", 95, 2, 2, false)]
    [InlineData("numbers.fractions-as-decimals.fraction-decimal-large", 120, 1, 2, true)]
    public void Each_family_has_its_questions(string id, int size, int fewest, int most, bool aboveOne)
    {
        var questions = Pool(id);
        Assert.Equal(size, questions.Distinct().Count());
        Assert.All(questions, q => Assert.True(FractionDecimal.Supports(q.A, q.B)));
        Assert.All(questions, q => Assert.InRange(FractionDecimal.Places(q.B), fewest, most));
        Assert.All(questions, q => Assert.Equal(aboveOne, q.A > q.B));
    }

    [Theory]
    [InlineData(3, 4, true)]
    [InlineData(1, 50, true)]
    [InlineData(149, 50, true)]
    [InlineData(2, 4, true)] // an equal fraction is asked too
    [InlineData(4, 4, false)] // a whole number
    [InlineData(8, 4, false)]
    [InlineData(13, 4, false)] // above 3
    [InlineData(1, 3, false)] // no exact decimal
    [InlineData(1, 8, false)] // thousandths
    [InlineData(1, 100, false)]
    [InlineData(1, 1, false)]
    [InlineData(1, 0, false)]
    [InlineData(0, 4, false)]
    [InlineData(-3, 4, false)]
    [InlineData(int.MinValue, 4, false)]
    [InlineData(int.MaxValue, 50, false)]
    public void Only_tenths_and_hundredths_below_three_are_asked(int a, int b, bool supported) => Assert.Equal(supported, FractionDecimal.Supports(a, b));

    [Fact]
    public void The_prompt_writes_the_fraction() => Assert.Equal("3/4 = ?", Question(3, 4).Prompt);

    // Judging (FR-001).

    [Theory]
    [InlineData(3, 4, "0,75", "fdec.correct")]
    [InlineData(3, 4, "0.750", "fdec.correct")]
    [InlineData(3, 4, "3,4", "fdec.digits")]
    [InlineData(3, 4, "0,34", "fdec.digits")]
    [InlineData(3, 4, "0,3", "fdec.rest")]
    [InlineData(3, 4, "0,25", "fdec.part")]
    [InlineData(3, 4, "75", "fdec.point")]
    [InlineData(3, 4, "7,5", "fdec.point")]
    [InlineData(3, 4, "0,075", "fdec.point")]
    [InlineData(3, 4, "1,33", "fdec.generic")] // 4 divided by 3, rounded
    [InlineData(3, 4, "0,5", "fdec.generic")]
    [InlineData(3, 4, "-0,75", "fdec.generic")]
    [InlineData(3, 4, "0", "fdec.generic")]
    [InlineData(4, 5, "0,8", "fdec.correct")]
    [InlineData(4, 5, "0,4", "fdec.rest")]
    [InlineData(4, 5, "0,2", "fdec.part")]
    [InlineData(4, 5, "1,25", "fdec.flipped")]
    [InlineData(1, 4, "0,4", "fdec.digits")]
    [InlineData(1, 4, "0,1", "fdec.rest")]
    [InlineData(1, 4, "4", "fdec.flipped")]
    [InlineData(1, 25, "0,25", "fdec.digits")]
    [InlineData(2, 4, "0,5", "fdec.correct")]
    [InlineData(2, 4, "0,50", "fdec.correct")]
    [InlineData(3, 10, "0,3", "fdec.correct")]
    [InlineData(3, 10, "3,10", "fdec.digits")]
    [InlineData(3, 10, "0,310", "fdec.digits")]
    [InlineData(3, 10, "3", "fdec.point")]
    [InlineData(13, 20, "0,65", "fdec.correct")]
    [InlineData(13, 20, "0,13", "fdec.rest")]
    [InlineData(13, 20, "13,2", "fdec.digits")]
    [InlineData(7, 4, "1,75", "fdec.correct")]
    [InlineData(7, 4, "1,3", "fdec.rest")]
    [InlineData(7, 4, "7,4", "fdec.digits")]
    [InlineData(7, 4, "0,25", "fdec.part")]
    [InlineData(149, 50, "2,98", "fdec.correct")]
    [InlineData(149, 50, "0,14950", "fdec.digits")]
    [InlineData(149, 50, "999999999999,999999", "fdec.generic")]
    public void An_answer_is_named_by_its_value(int a, int b, string text, string code)
    {
        var result = Judge(Question(a, b), text);
        Assert.Equal(code, result.Code);
        Assert.Equal(code == "fdec.correct", result.Values.ContainsKey("x"));
    }

    [Fact]
    public void Anything_but_a_number_is_input_guidance() => Assert.Equal("invalid.notADecimal", Judge(Question(3, 4), "tre firedeler").Code);

    [Fact]
    public void Every_registered_code_is_given()
    {
        var emitted = Catalog.Validators["fraction-decimal-answer@1"].Emits.ToList();
        Assert.Equal(FeedbackCodes.FractionDecimalMisconceptions, emitted);
        Assert.Equal(emitted, new[] { (3, 4, "3,4"), (3, 4, "0,3"), (3, 4, "0,25"), (4, 5, "1,25"), (3, 4, "75"), (3, 4, "0,5") }.Select(q => Judge(Question(q.Item1, q.Item2), q.Item3).Code));
    }

    [Fact]
    public void Feedback_repeats_the_fraction_as_it_is_asked()
    {
        var values = Judge(Question(3, 4), "0,3").Values;
        Assert.Equal((3, 4, "0.3"), (values["a"], values["b"], values["v"]));
    }

    [Fact]
    public void The_fraction_read_as_digits_is_never_right()
    {
        foreach (var (a, b) in Families.SelectMany(Pool))
        {
            Assert.NotEqual("fdec.correct", Judge(Question(a, b), $"{a},{b}").Code);
            Assert.NotEqual("fdec.correct", Judge(Question(a, b), $"0,{a}{b}").Code);
        }
    }

    [Fact]
    public void The_example_beside_the_answer_is_never_an_answer() =>
        // The app shows how to write a decimal with 40,25 or 40.25 (specs/063 FR-007).
        Assert.All(Families.SelectMany(Pool), q => Assert.True(FractionDecimal.Answer(q.A, q.B) < 300));

    [Fact]
    public void The_answer_is_given_in_hundredths()
    {
        var validator = ValidatorRegistry.Default().Get(new NamedVersion("fraction-decimal-answer", 1));
        Assert.Equal((ResponseArtifact.Decimal, 75, 100), (validator.AnswerKind, validator.ExpectedAnswer(Question(3, 4)), validator.ExpectedDenominator(Question(3, 4))));
    }

    // The working (FR-003).

    [Theory]
    [InlineData(2, 5, "start", "cutTenths", "solvedTenths", 1, 10, 4, "0.4", null)]
    [InlineData(3, 10, "start", "cutReady", "solvedReady", 1, 10, 3, "0.3", null)]
    [InlineData(3, 4, "start", "cutHundredths", "solvedHundredths", 1, 100, 75, "0.75", null)]
    [InlineData(2, 4, "start", "cutHundredths", "solvedHundredthsShort", 1, 100, 50, "0.50", "0.5")]
    [InlineData(7, 5, "startMore", "cutTenths", "solvedTenths", 2, 10, 14, "1.4", null)]
    [InlineData(53, 20, "startMore", "cutHundredths", "solvedHundredths", 3, 100, 265, "2.65", null)]
    public void The_working_draws_the_fraction_cuts_it_and_counts_last(int a, int b, string start, string cut, string solved, int squares, int cells, int count, string x, string? shorter)
    {
        var steps = Steps(Question(a, b));
        Assert.Equal(new[] { start, cut, solved }.Select(t => $"explain.fractionDecimal.{t}"), steps.Select(s => s.Text.Code));
        Assert.Equal([false, false, true], steps.Select(s => s.Reveals));
        Assert.All(steps, s => Assert.Equal((squares, b, a), ((int)s.Visual["squares"], (int)s.Visual["parts"], (int)s.Visual["coloured"])));
        Assert.Equal(["coloured", "parts", "squares"], steps[0].Visual.Keys.Order());
        Assert.Equal(["cells", "coloured", "parts", "squares"], steps[1].Visual.Keys.Order());
        Assert.Equal((cells, count, x), ((int)steps[2].Visual["cells"], (int)steps[2].Visual["count"], (string)steps[2].Visual["x"]));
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
            Assert.Equal("fdec.correct", Judge(question, (string)steps[^1].Visual["x"]).Code);
            Assert.All(steps.Take(2).SelectMany(s => s.Text.Values.Values.Concat(s.Visual.Values)), value => Assert.NotEqual("fdec.correct", Judge(question, $"{value}").Code));
        }
    }

    [Fact]
    public void Numbers_the_working_cannot_show_are_refused()
    {
        Assert.Throws<UnsupportedStepsException>(() => Steps(Question(1, 3)));
        Assert.Throws<UnsupportedStepsException>(() => Steps(Question(8, 4)));
    }

    // Lessons (FR-005).

    [Theory]
    [InlineData(3, 4, true)]
    [InlineData(1, 4, false)]
    [InlineData(15, 20, false)] // equal, but another question
    public void A_visual_of_the_same_fraction_shows_the_answer(int a, int b, bool discloses)
    {
        var numbers = new Dictionary<string, int> { ["a"] = 3, ["b"] = 4 };
        Assert.Equal(discloses, LessonDisclosure.For(new LessonFacts([], [new LessonVisual(QuestionForms.FractionDecimal, numbers)]), Question(a, b)).Discloses);
        Assert.False(LessonDisclosure.For(new LessonFacts([], [new LessonVisual(QuestionForms.FractionPercent, numbers)]), Question(a, b)).Discloses);
    }

    [Theory]
    [InlineData("place-quotient", 700, 1000, 7, 10, true)] // 7 : 10 = 0.7 (PR 151 review)
    [InlineData("place-quotient", 700, 10000, 7, 10, false)]
    [InlineData("decimal-shift", 70, 1000, 7, 10, true)] // 0.7 · 10 = 7
    [InlineData("decimal-product", 60, 500, 3, 5, true)] // 0.6 · 5 = 3
    [InlineData("decimal-product", 60, 500, 3, 4, false)]
    [InlineData("fraction-decimal", 2, 5, 4, 10, true)] // 2/5 = 4/10 = 0.4
    [InlineData("fraction-decimal", 4, 10, 2, 5, false)]
    public void A_visual_of_the_division_or_its_check_shows_the_decimal(string type, int va, int vb, int a, int b, bool discloses) =>
        Assert.Equal(discloses, LessonDisclosure.For(new LessonFacts([], [new LessonVisual(type, new Dictionary<string, int> { ["a"] = va, ["b"] = vb })]), Question(a, b)).Discloses);

    [Theory]
    [InlineData("\\frac{3}{4} = 0,75", true)]
    [InlineData("0{,}75 = \\frac{3}{4}", true)]
    [InlineData("\\frac{3}{4} = \\frac{75}{100} = 0.75", true)]
    [InlineData("3/4 = 0.750", true)]
    [InlineData("3 : 4 = 0,75", true)]
    [InlineData("3 ÷ 4 = 0.75", true)]
    [InlineData("3 \\div 4 = 0.75", true)]
    [InlineData("(3) : (4) = 0,75", true)]
    [InlineData("0,75 \\cdot 4 = 3", true)] // the check
    [InlineData("4 \\times 0.75 = 3", true)]
    [InlineData("\\frac{3}{4} = \\frac{75}{100}", false)] // no decimal
    [InlineData("\\frac{75}{100} = 0,75", false)] // another question
    [InlineData("\\frac{3}{4} = 3,4", false)] // a slip
    [InlineData("\\frac{4}{3} = 0,75", false)]
    [InlineData("\\frac{3}{4}", false)]
    [InlineData("0,75", false)]
    public void The_fraction_and_its_decimal_written_out_show_it(string written, bool discloses) =>
        Assert.Equal(discloses, LessonDisclosure.For(new LessonFacts([new LessonExpression(written)], []), Question(3, 4)).Discloses);

    [Theory]
    [InlineData("1\\frac{3}{4} = 1,75", 7, 4)]
    [InlineData("\\frac{7}{4} = 1\\frac{3}{4} = 1.75", 7, 4)]
    [InlineData("\\frac{2}{4} = 0,5", 2, 4)]
    public void Mixed_numbers_and_shorter_decimals_are_read_too(string written, int a, int b) =>
        Assert.True(LessonDisclosure.For(new LessonFacts([new LessonExpression(written)], []), Question(a, b)).Discloses);

    [Fact]
    public void The_check_asks_nothing_the_lesson_has_answered()
    {
        foreach (var lang in new[] { "nb", "en" })
        {
            var facts = Catalog.Translation("fractions-as-decimals", lang).Facts;
            Assert.Empty(Catalog.Checks["numbers.fractions-as-decimals.check@1"].Questions
                .Select(q => Resolver.Resolve(new InstanceIdentity(q.Definition, q.Version, Seed.Parse(q.Seed!))))
                .Where(question => LessonDisclosure.For(facts, question).Discloses)
                .Select(question => question.Prompt));
            Assert.All(new[] { (2, 5), (3, 4), (7, 5) }, q =>
            {
                Assert.Equal(DisclosureSource.Expression, LessonDisclosure.For(facts, Question(q.Item1, q.Item2)).Where);
                Assert.True(LessonDisclosure.For(facts with { Expressions = [] }, Question(q.Item1, q.Item2)).Discloses);
            });
            // What it leaves to try stays unanswered, and each could be asked.
            Assert.All(new[] { (4, 5), (7, 20), (9, 4) }, q =>
            {
                Assert.True(FractionDecimal.Supports(q.Item1, q.Item2));
                Assert.False(LessonDisclosure.For(facts, Question(q.Item1, q.Item2)).Discloses);
            });
        }
    }

    // The loader (FR-002).

    private static ContentCatalog LoadFixed(int a, int b, string answer)
    {
        using var temp = new TempContent();
        temp.CopyRepositoryContent();
        temp.Rewrite("exercises/numbers/fraction-decimal-small.json", text =>
        {
            var definition = System.Text.Json.Nodes.JsonNode.Parse(text)!.AsObject();
            definition.Remove("generator");
            definition["source"] = "fixed";
            definition["instance"] = System.Text.Json.Nodes.JsonNode.Parse($$"""{ "prompt": { "a": {{a}}, "b": {{b}} }, "validation": { "answer": "{{answer}}" } }""");
            return definition.ToJsonString();
        });
        // The check asks this family by seed, and a fixed question has none.
        temp.Rewrite("checks/numbers/fractions-as-decimals.json", text =>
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
        var question = new InstanceResolver(LoadFixed(2, 5, "0.4"), GeneratorRegistry.Default(), ValidatorRegistry.Default()).Resolve(new InstanceIdentity(Families[0], 1, null));
        Assert.Equal("2/5 = ?", question.Prompt);
        Assert.Equal("fdec.correct", Judge(question, "0,4").Code);
    }

    [Theory]
    [InlineData(1, 8, "0.125")]
    [InlineData(8, 4, "2")]
    public void A_fixed_question_the_working_cannot_show_fails_fast(int a, int b, string answer) =>
        Assert.Contains("a fixed question on a fraction as a decimal needs", Assert.Throws<ContentLoadException>(() => LoadFixed(a, b, answer)).Message, StringComparison.Ordinal);
}
