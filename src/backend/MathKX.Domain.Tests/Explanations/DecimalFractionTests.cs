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
/// A decimal as a fraction (specs/066): the generator, judging an answer, the squares in the working, and when a lesson shows
/// the answer. The question is <c>a</c> tenths or hundredths.
/// </summary>
public sealed class DecimalFractionTests
{
    private static readonly ContentCatalog Catalog = ContentLoader.Load(RepositoryContent.Root);
    private static readonly InstanceResolver Resolver = new(Catalog, GeneratorRegistry.Default(), ValidatorRegistry.Default());
    private static readonly string[] Families = ["numbers.decimals-as-fractions.decimal-fraction-small", "numbers.decimals-as-fractions.decimal-fraction-medium", "numbers.decimals-as-fractions.decimal-fraction-large"];

    private static Instance Question(int a, int b) => new(
        new InstanceIdentity("numbers.test", 1, null),
        "numbers.decimals-as-fractions",
        a,
        b,
        new RepresentationRoles(["place-square"], ["place-square"]),
        null,
        new NamedVersion("decimal-fraction-answer", 1),
        QuestionForms.DecimalFraction);

    private static ValidationResult Judge(Instance question, string text)
    {
        var validator = ValidatorRegistry.Default().Get(question.Validator);
        return validator.Validate(question, validator.Read(text));
    }

    private static IReadOnlyList<StepModel> Steps(Instance question) => StepModels.For(question, "place-square", StepKind.Help);

    private static List<(int A, int B)> Pool(string id) =>
        SignedGenerator.DecimalFraction().EnumerateOperands(Catalog.Definitions[$"{id}@1"]).Select(q => (q.A, q.B)).ToList();

    // The generator (FR-001, FR-002, FR-006).

    [Theory]
    [InlineData("numbers.decimals-as-fractions.decimal-fraction-small", 9, 1, 1, false)]
    [InlineData("numbers.decimals-as-fractions.decimal-fraction-medium", 90, 2, 2, false)]
    [InlineData("numbers.decimals-as-fractions.decimal-fraction-large", 198, 1, 2, true)]
    public void Each_family_has_its_questions(string id, int size, int fewest, int most, bool aboveOne)
    {
        var questions = Pool(id);
        Assert.Equal(size, questions.Distinct().Count());
        Assert.All(questions, q => Assert.True(DecimalFraction.Supports(q.A, q.B)));
        Assert.All(questions, q => Assert.InRange(DecimalFraction.Places(q.B), fewest, most));
        Assert.All(questions, q => Assert.Equal(aboveOne, q.A > q.B));
    }

    [Theory]
    [InlineData(4, 10, true)]
    [InlineData(7, 100, true)]
    [InlineData(29, 10, true)]
    [InlineData(299, 100, true)]
    [InlineData(40, 100, false)] // 0.4, asked in tenths
    [InlineData(10, 10, false)] // a whole number
    [InlineData(200, 100, false)]
    [InlineData(31, 10, false)] // above 3
    [InlineData(301, 100, false)]
    [InlineData(3, 4, false)]
    [InlineData(3, 1000, false)]
    [InlineData(1, 0, false)]
    [InlineData(0, 10, false)]
    [InlineData(-3, 10, false)]
    [InlineData(int.MinValue, 10, false)]
    [InlineData(int.MaxValue, 100, false)]
    public void Only_tenths_and_hundredths_below_three_are_asked(int a, int b, bool supported) => Assert.Equal(supported, DecimalFraction.Supports(a, b));

    [Theory]
    [InlineData(75, 100, "0.75 = ?")]
    [InlineData(7, 100, "0.07 = ?")]
    [InlineData(16, 10, "1.6 = ?")]
    public void The_prompt_writes_the_decimal(int a, int b, string prompt) => Assert.Equal(prompt, Question(a, b).Prompt);

    // Judging (FR-001).

    [Theory]
    [InlineData(75, 100, "75/100", "dfrac.correct")]
    [InlineData(75, 100, "3/4", "dfrac.correct")]
    [InlineData(75, 100, "750/1000", "dfrac.correct")]
    [InlineData(75, 100, "75", "dfrac.count")]
    [InlineData(75, 100, "7/5", "dfrac.digits")]
    [InlineData(75, 100, "1/75", "dfrac.digits")]
    [InlineData(75, 100, "0/75", "dfrac.digits")]
    [InlineData(75, 100, "100/75", "dfrac.flipped")]
    [InlineData(75, 100, "4/3", "dfrac.flipped")]
    [InlineData(75, 100, "75/10", "dfrac.place")]
    [InlineData(75, 100, "75/1000", "dfrac.place")]
    [InlineData(75, 100, "1/2", "dfrac.generic")]
    [InlineData(75, 100, "-3/4", "dfrac.generic")]
    [InlineData(4, 10, "4/10", "dfrac.correct")]
    [InlineData(4, 10, "2/5", "dfrac.correct")]
    [InlineData(4, 10, "1/4", "dfrac.digits")]
    [InlineData(4, 10, "4/100", "dfrac.place")]
    [InlineData(4, 10, "4/1000", "dfrac.place")]
    [InlineData(4, 10, "10/4", "dfrac.flipped")]
    [InlineData(5, 10, "1/2", "dfrac.correct")]
    [InlineData(5, 10, "1/5", "dfrac.digits")]
    [InlineData(1, 10, "10/1", "dfrac.flipped")]
    [InlineData(7, 100, "7/100", "dfrac.correct")]
    [InlineData(7, 100, "7/10", "dfrac.place")] // the zero passed over
    [InlineData(7, 100, "1/7", "dfrac.digits")]
    [InlineData(14, 10, "14/10", "dfrac.correct")]
    [InlineData(14, 10, "7/5", "dfrac.correct")]
    [InlineData(14, 10, "1/4", "dfrac.digits")]
    [InlineData(14, 10, "4/10", "dfrac.whole")]
    [InlineData(14, 10, "2/5", "dfrac.whole")]
    [InlineData(14, 10, "14/100", "dfrac.place")]
    [InlineData(235, 100, "47/20", "dfrac.correct")]
    [InlineData(235, 100, "2/35", "dfrac.digits")]
    [InlineData(235, 100, "35/100", "dfrac.whole")]
    [InlineData(299, 100, "2147483647/2147483647", "dfrac.generic")]
    public void An_answer_is_named_by_its_value(int a, int b, string text, string code)
    {
        var result = Judge(Question(a, b), text);
        Assert.Equal(code, result.Code);
        Assert.Equal(code == "dfrac.correct", result.Values.ContainsKey("x"));
    }

    [Fact]
    public void The_decimal_itself_is_input_guidance() => Assert.Equal("invalid.notAFraction", Judge(Question(75, 100), "0,75").Code);

    [Fact]
    public void Every_registered_code_is_given()
    {
        var emitted = Catalog.Validators["decimal-fraction-answer@1"].Emits.ToList();
        Assert.Equal(FeedbackCodes.DecimalFractionMisconceptions, emitted);
        Assert.Equal(emitted, new[] { (75, 100, "75"), (75, 100, "7/5"), (14, 10, "4/10"), (75, 100, "4/3"), (75, 100, "75/10"), (75, 100, "1/2") }.Select(q => Judge(Question(q.Item1, q.Item2), q.Item3).Code));
    }

    [Fact]
    public void Feedback_repeats_the_decimal_as_it_is_asked()
    {
        var values = Judge(Question(75, 100), "75/10").Values;
        Assert.Equal(("0.75", 100, "75/10"), (values["a"], values["b"], values["v"]));
    }

    [Fact]
    public void No_slip_is_ever_right()
    {
        foreach (var (a, b) in Families.SelectMany(Pool))
        {
            string[] slips = [$"{a}", $"{a / b}/{a % b}", $"1/{a % b}", $"{a}/{b * 10}", $"{a * 10}/{b}", $"{b}/{a}", .. a > b ? [$"{a % b}/{b}"] : Array.Empty<string>()];
            Assert.All(slips, slip => Assert.NotEqual("dfrac.correct", Judge(Question(a, b), slip).Code));
        }
    }

    [Fact]
    public void The_answer_is_given_in_tenths_or_hundredths()
    {
        var validator = ValidatorRegistry.Default().Get(new NamedVersion("decimal-fraction-answer", 1));
        Assert.Equal((ResponseArtifact.Fraction, 75, 100), (validator.AnswerKind, validator.ExpectedAnswer(Question(75, 100)), validator.ExpectedDenominator(Question(75, 100))));
    }

    // The working (FR-003).

    [Theory]
    [InlineData(4, 10, "start", "cutTenths", "solvedTenthsLowest", 1, "0.4", "4/10", "2/5")]
    [InlineData(3, 10, "start", "cutTenths", "solvedTenths", 1, "0.3", "3/10", null)]
    [InlineData(35, 100, "start", "cutHundredths", "solvedHundredthsLowest", 1, "0.35", "35/100", "7/20")]
    [InlineData(7, 100, "start", "cutHundredths", "solvedHundredths", 1, "0.07", "7/100", null)]
    [InlineData(16, 10, "startMore", "cutTenths", "solvedTenthsLowest", 2, "1.6", "16/10", "8/5")]
    [InlineData(299, 100, "startMore", "cutHundredths", "solvedHundredths", 3, "2.99", "299/100", null)]
    public void The_working_draws_the_decimal_cuts_it_and_names_the_fraction_last(int a, int b, string start, string cut, string solved, int squares, string shown, string x, string? lowest)
    {
        var steps = Steps(Question(a, b));
        Assert.Equal(new[] { start, cut, solved }.Select(t => $"explain.decimalFraction.{t}"), steps.Select(s => s.Text.Code));
        Assert.Equal([false, false, true], steps.Select(s => s.Reveals));
        Assert.All(steps, s => Assert.Equal((squares, b, a, shown), ((int)s.Visual["squares"], (int)s.Visual["parts"], (int)s.Visual["coloured"], (string)s.Visual["decimal"])));
        Assert.Equal(["coloured", "decimal", "parts", "squares"], steps[0].Visual.Keys.Order());
        Assert.Equal(["cells", "coloured", "decimal", "parts", "squares"], steps[1].Visual.Keys.Order());
        Assert.Equal((b, x), ((int)steps[2].Visual["cells"], (string)steps[2].Visual["x"]));
        Assert.Equal(lowest, steps[2].Visual.TryGetValue("lowest", out var y) ? y : null);
    }

    [Fact]
    public void Every_question_has_help_whose_last_step_is_right()
    {
        foreach (var (a, b) in Families.SelectMany(Pool))
        {
            var question = Question(a, b);
            var steps = Steps(question);
            Assert.All(steps, s => Assert.Contains(s.Text.Code, StepModels.TextCodes));
            Assert.Equal("dfrac.correct", Judge(question, (string)steps[^1].Visual["x"]).Code);
            Assert.Equal("dfrac.correct", Judge(question, (string)steps[^1].Visual.GetValueOrDefault("lowest", $"{a}/{b}")).Code);
            Assert.All(steps.Take(2).SelectMany(s => s.Text.Values.Values.Concat(s.Visual.Values)), value => Assert.NotEqual("dfrac.correct", Judge(question, $"{value}").Code));
        }
    }

    [Fact]
    public void Numbers_the_working_cannot_show_are_refused()
    {
        Assert.Throws<UnsupportedStepsException>(() => Steps(Question(40, 100)));
        Assert.Throws<UnsupportedStepsException>(() => Steps(Question(3, 4)));
    }

    // Lessons (FR-005).

    [Theory]
    [InlineData(700, 1000, 7, 10, true)] // 7 : 10 = 0.7 (PR 151 review)
    [InlineData(7500, 10000, 75, 100, true)]
    [InlineData(750, 1000, 75, 100, false)] // 7.5 : 10 names no fraction of whole numbers
    [InlineData(700, 10000, 7, 10, false)]
    public void A_visual_of_the_division_shows_the_fraction(int va, int vb, int a, int b, bool discloses) =>
        Assert.Equal(discloses, LessonDisclosure.For(new LessonFacts([], [new LessonVisual(QuestionForms.PlaceQuotient, new Dictionary<string, int> { ["a"] = va, ["b"] = vb })]), Question(a, b)).Discloses);

    [Theory]
    [InlineData(QuestionForms.DecimalFraction, 75, 100, true)]
    [InlineData(QuestionForms.DecimalFraction, 7, 10, false)]
    [InlineData(QuestionForms.FractionDecimal, 3, 4, true)] // shows 3/4 = 0.75
    [InlineData(QuestionForms.FractionDecimal, 1, 4, false)]
    [InlineData(QuestionForms.FractionPercent, 3, 4, false)]
    public void A_visual_of_the_same_number_shows_the_answer(string type, int a, int b, bool discloses) =>
        Assert.Equal(discloses, LessonDisclosure.For(new LessonFacts([], [new LessonVisual(type, new Dictionary<string, int> { ["a"] = a, ["b"] = b })]), Question(75, 100)).Discloses);

    [Theory]
    [InlineData("0,75 = \\frac{3}{4}", true)]
    [InlineData("\\frac{75}{100} = 0{,}75", true)]
    [InlineData("0.75 = 75/100 = 3/4", true)]
    [InlineData("0.750 = \\frac{6}{8}", true)] // any equal fraction is a right answer
    [InlineData("3 : 4 = 0,75", true)]
    [InlineData("(3) ÷ (4) = 0.75", true)]
    [InlineData("0,75 = (\\frac{3}{4})", true)]
    [InlineData("\\frac{3}{4} = \\frac{75}{100}", false)] // no decimal
    [InlineData("0,75 = 0,750", false)] // no fraction
    [InlineData("0,75 = \\frac{7}{5}", false)] // a slip
    [InlineData("0,25 = \\frac{1}{4}", false)]
    [InlineData("0,75", false)]
    public void The_decimal_and_a_fraction_written_equal_show_it(string written, bool discloses) =>
        Assert.Equal(discloses, LessonDisclosure.For(new LessonFacts([new LessonExpression(written)], []), Question(75, 100)).Discloses);

    [Fact]
    public void A_mixed_number_shows_it_too() =>
        Assert.True(LessonDisclosure.For(new LessonFacts([new LessonExpression("1,6 = 1\\frac{6}{10}")], []), Question(16, 10)).Discloses);

    [Theory]
    [InlineData(75, 100, true)]
    [InlineData(3, 4, true)]
    [InlineData(15, 20, false)]
    public void Its_visual_shows_the_fraction_as_a_decimal_too(int a, int b, bool discloses)
    {
        // specs/065 asks 3/4 = ?, and the last step here writes 0.75 = 75/100 = 3/4.
        var question = Question(a, b) with { Form = QuestionForms.FractionDecimal };
        Assert.Equal(discloses, LessonDisclosure.For(new LessonFacts([], [new LessonVisual(QuestionForms.DecimalFraction, new Dictionary<string, int> { ["a"] = 75, ["b"] = 100 })]), question).Discloses);
    }

    [Fact]
    public void The_check_asks_nothing_the_lesson_has_answered()
    {
        foreach (var lang in new[] { "nb", "en" })
        {
            var facts = Catalog.Translation("decimals-as-fractions", lang).Facts;
            Assert.Empty(Catalog.Checks["numbers.decimals-as-fractions.check@1"].Questions
                .Select(q => Resolver.Resolve(new InstanceIdentity(q.Definition, q.Version, Seed.Parse(q.Seed!))))
                .Where(question => LessonDisclosure.For(facts, question).Discloses)
                .Select(question => question.Prompt));
            Assert.All(new[] { (4, 10), (35, 100), (16, 10) }, q =>
            {
                Assert.Equal(DisclosureSource.Expression, LessonDisclosure.For(facts, Question(q.Item1, q.Item2)).Where);
                Assert.True(LessonDisclosure.For(facts with { Expressions = [] }, Question(q.Item1, q.Item2)).Discloses);
            });
            // Written out beside its visuals: the zero in 0.07, and the 0.7 it is told from (PR 149 review).
            Assert.All(new[] { (7, 10), (7, 100) }, q => Assert.True(LessonDisclosure.For(facts, Question(q.Item1, q.Item2)).Discloses));
            // What it leaves to try stays unanswered, and each could be asked.
            Assert.All(new[] { (6, 10), (45, 100), (25, 10) }, q =>
            {
                Assert.True(DecimalFraction.Supports(q.Item1, q.Item2));
                Assert.False(LessonDisclosure.For(facts, Question(q.Item1, q.Item2)).Discloses);
            });
        }
    }

    // The loader (FR-002).

    private static ContentCatalog LoadFixed(int a, int b, string answer)
    {
        using var temp = new TempContent();
        temp.CopyRepositoryContent();
        temp.Rewrite("exercises/numbers/decimal-fraction-small.json", text =>
        {
            var definition = System.Text.Json.Nodes.JsonNode.Parse(text)!.AsObject();
            definition.Remove("generator");
            definition["source"] = "fixed";
            definition["instance"] = System.Text.Json.Nodes.JsonNode.Parse($$"""{ "prompt": { "a": {{a}}, "b": {{b}} }, "validation": { "answer": "{{answer}}" } }""");
            return definition.ToJsonString();
        });
        // The check asks this family by seed, and a fixed question has none.
        temp.Rewrite("checks/numbers/decimals-as-fractions.json", text =>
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
        var question = new InstanceResolver(LoadFixed(4, 10, "4/10"), GeneratorRegistry.Default(), ValidatorRegistry.Default()).Resolve(new InstanceIdentity(Families[0], 1, null));
        Assert.Equal("0.4 = ?", question.Prompt);
        Assert.Equal("dfrac.correct", Judge(question, "2/5").Code);
    }

    [Theory]
    [InlineData(40, 100, "2/5")]
    [InlineData(3, 4, "3/4")]
    public void A_fixed_question_the_working_cannot_show_fails_fast(int a, int b, string answer) =>
        Assert.Contains("a fixed question on a decimal as a fraction needs", Assert.Throws<ContentLoadException>(() => LoadFixed(a, b, answer)).Message, StringComparison.Ordinal);
}
