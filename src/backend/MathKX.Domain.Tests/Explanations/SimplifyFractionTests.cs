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
/// A fraction in lowest terms (specs/072): the generator, judging an answer, the bar in the working, and when a lesson shows the
/// answer. The question is <c>a/b</c>, below 1.
/// </summary>
public sealed class SimplifyFractionTests
{
    private static readonly ContentCatalog Catalog = ContentLoader.Load(RepositoryContent.Root);
    private static readonly InstanceResolver Resolver = new(Catalog, GeneratorRegistry.Default(), ValidatorRegistry.Default());
    private static readonly string[] Families = ["numbers.simplifying-fractions.simplify-small", "numbers.simplifying-fractions.simplify-medium", "numbers.simplifying-fractions.simplify-large"];

    private static Instance Question(int a, int b) => new(
        new InstanceIdentity("numbers.test", 1, null),
        "numbers.simplifying-fractions",
        a,
        b,
        new RepresentationRoles(["joined-bar"], ["joined-bar"]),
        null,
        new NamedVersion("simplify-fraction-answer", 1),
        QuestionForms.SimplifyFraction);

    /// <summary>One for the class: the test of every family asks it thousands of times.</summary>
    private static readonly IAnswerValidator Validator = ValidatorRegistry.Default().Get(new NamedVersion("simplify-fraction-answer", 1));

    private static ValidationResult Judge(Instance question, string text) => Validator.Validate(question, Validator.Read(text));

    private static IReadOnlyList<StepModel> Steps(Instance question) => StepModels.For(question, "joined-bar", StepKind.Help);

    private static List<(int A, int B)> Pool(string id) =>
        SignedGenerator.SimplifyFraction().EnumerateOperands(Catalog.Definitions[$"{id}@1"]).Select(q => (q.A, q.B)).ToList();

    // The generator (FR-001, FR-002, FR-006).

    [Theory]
    [InlineData("numbers.simplifying-fractions.simplify-small", 42, 2, 3, 4, 20)]
    [InlineData("numbers.simplifying-fractions.simplify-medium", 55, 4, 6, 8, 36)]
    [InlineData("numbers.simplifying-fractions.simplify-large", 28, 7, 12, 14, 36)]
    public void Each_family_has_its_questions(string id, int size, int smallest, int greatest, int fewestParts, int mostParts)
    {
        var questions = Pool(id);
        Assert.Equal((size, size), (questions.Count, questions.Distinct().Count()));
        Assert.All(questions, q => Assert.True(SimplifyFraction.Supports(q.A, q.B)));
        Assert.All(questions, q => Assert.InRange(SimplifyFraction.Factor(q.A, q.B), smallest, greatest));
        Assert.All(questions, q => Assert.InRange(q.B, fewestParts, mostParts));
    }

    [Theory]
    [InlineData(2, 4, true)]
    [InlineData(24, 36, true)]
    [InlineData(3, 4, false)] // in lowest terms already
    [InlineData(13, 26, false)] // a common factor of 13
    [InlineData(4, 4, false)]
    [InlineData(6, 4, false)]
    [InlineData(0, 4, false)]
    [InlineData(2, 38, false)]
    [InlineData(-2, 4, false)]
    [InlineData(2, -4, false)]
    [InlineData(int.MinValue, 36, false)]
    public void Only_proper_fractions_that_can_be_simplified_are_asked(int a, int b, bool supported) => Assert.Equal(supported, SimplifyFraction.Supports(a, b));

    [Fact]
    public void The_prompt_writes_the_fraction() => Assert.Equal("8/12 = ?", Question(8, 12).Prompt);

    // Judging (FR-001).

    [Theory]
    [InlineData(8, 12, "2/3", "simp.correct")]
    [InlineData(8, 12, " 2 ⁄ 3 ", "simp.correct")]
    [InlineData(8, 12, "4/6", "simp.partly")]
    [InlineData(8, 12, "6/9", "simp.partly")]
    [InlineData(8, 12, "8/12", "simp.kept")]
    [InlineData(8, 12, "16/24", "simp.kept")]
    [InlineData(8, 12, "4", "simp.factor")]
    [InlineData(8, 12, "2", "simp.factor")]
    [InlineData(8, 12, "2/12", "simp.oneSide")]
    [InlineData(8, 12, "8/3", "simp.oneSide")]
    [InlineData(8, 12, "8/6", "simp.oneSide")]
    [InlineData(8, 12, "3/2", "simp.flipped")]
    [InlineData(8, 12, "12/8", "simp.flipped")]
    [InlineData(8, 12, "4/3", "simp.different")]
    [InlineData(8, 12, "2/6", "simp.different")]
    [InlineData(8, 12, "4/8", "simp.subtracted")]
    [InlineData(8, 12, "6/10", "simp.subtracted")]
    [InlineData(8, 12, "7/11", "simp.generic")]
    [InlineData(8, 12, "3", "simp.generic")]
    [InlineData(8, 12, "0/3", "simp.generic")]
    [InlineData(8, 12, "2147483647/2147483647", "simp.generic")]
    [InlineData(8, 16, "8/4", "simp.oneSide")] // as much as 16/8, but the numerator is still 8
    [InlineData(8, 16, "1/2", "simp.correct")]
    [InlineData(4, 6, "2/3", "simp.correct")]
    [InlineData(8, 24, "3", "simp.flipped")] // 24/8, written as a whole number (PR 155 review)
    [InlineData(8, 24, "3/1", "simp.flipped")]
    [InlineData(8, 24, "2", "simp.factor")]
    [InlineData(8, 16, "2", "simp.factor")] // upside down too, but a common factor first
    [InlineData(2, 4, "0/2", "simp.subtracted")]
    public void An_answer_is_named(int a, int b, string text, string code)
    {
        var result = Judge(Question(a, b), text);
        Assert.Equal(code, result.Code);
        Assert.Equal(code == "simp.correct" ? ValidationStatus.Correct : ValidationStatus.Incorrect, result.Status);
        Assert.Equal(code == "simp.correct", result.Values.ContainsKey("x"));
    }

    [Theory]
    [InlineData("to tredeler", "invalid.notAFraction")]
    [InlineData("2/0", "invalid.zeroDenominator")]
    [InlineData("  ", "invalid.empty")]
    public void What_cannot_be_read_is_input_guidance(string text, string code) =>
        Assert.Equal((ValidationStatus.InvalidResponse, code), (Judge(Question(8, 12), text).Status, Judge(Question(8, 12), text).Code));

    [Fact]
    public void Every_registered_code_is_given()
    {
        var emitted = Catalog.Validators["simplify-fraction-answer@1"].Emits.ToList();
        Assert.Equal(FeedbackCodes.SimplifyFractionMisconceptions, emitted);
        Assert.Equal(emitted, new[] { "4/6", "8/12", "4", "2/12", "3/2", "4/3", "4/8", "7/11" }.Select(text => Judge(Question(8, 12), text).Code));
    }

    [Fact]
    public void Each_family_declares_the_codes_it_can_give()
    {
        foreach (var id in Families)
        {
            var given = Pool(id).SelectMany(q => Enumerable.Range(0, 37).SelectMany(top => Enumerable.Range(1, 37).Select(bottom => $"{top}/{bottom}").Append($"{top}"))
                .Select(text => Judge(Question(q.A, q.B), text)).Where(result => result.Status == ValidationStatus.Incorrect).Select(result => result.Code)).ToHashSet();
            Assert.Equal(Catalog.Definitions[$"{id}@1"].MisconceptionCodes.Order(), given.Order());
        }
    }

    [Fact]
    public void Only_the_fraction_in_lowest_terms_is_right()
    {
        foreach (var (a, b) in Families.SelectMany(Pool))
        {
            var right = Enumerable.Range(1, 37).SelectMany(top => Enumerable.Range(1, 37).Select(bottom => (top, bottom))).Where(f => Judge(Question(a, b), $"{f.top}/{f.bottom}").Status == ValidationStatus.Correct);
            var (numerator, denominator) = Assert.Single(right);
            Assert.Equal((1, a * denominator), (CommonFactors.Gcd(numerator, denominator), b * numerator));
        }
    }

    [Fact]
    public void The_answer_is_given_in_lowest_terms() =>
        Assert.Equal((ResponseArtifact.Fraction, 2, 3), (Validator.AnswerKind, Validator.ExpectedAnswer(Question(8, 12)), Validator.ExpectedDenominator(Question(8, 12))));

    // The working (FR-003).

    [Fact]
    public void The_working_draws_the_parts_gathers_them_and_names_the_answer_last()
    {
        var steps = Steps(Question(8, 12));
        Assert.Equal(["explain.simplify.start", "explain.simplify.group", "explain.simplify.solved"], steps.Select(s => s.Text.Code));
        Assert.Equal([false, false, true], steps.Select(s => s.Reveals));
        Assert.All(steps, s => Assert.Equal((8, 12, "8/12"), ((int)s.Visual["coloured"], (int)s.Visual["parts"], (string)s.Visual["fraction"])));
        Assert.Equal([false, true, true], steps.Select(s => s.Visual.ContainsKey("group")));
        Assert.All(new[] { "top", "bottom", "x" }, key => Assert.Equal([false, false, true], steps.Select(s => s.Visual.ContainsKey(key))));
        Assert.Equal((4, 2, 3, "2/3"), ((int)steps[2].Visual["group"], (int)steps[2].Visual["top"], (int)steps[2].Visual["bottom"], (string)steps[2].Visual["x"]));
    }

    [Fact]
    public void Every_question_has_help_whose_last_step_alone_is_right()
    {
        foreach (var (a, b) in Families.SelectMany(Pool))
        {
            var question = Question(a, b);
            var steps = Steps(question);
            Assert.All(steps, s => Assert.Contains(s.Text.Code, StepModels.TextCodes));
            Assert.Equal("simp.correct", Judge(question, (string)steps[^1].Visual["x"]).Code);
            Assert.All(steps.Take(2).SelectMany(s => s.Text.Values.Values.Concat(s.Visual.Values)), value => Assert.NotEqual("simp.correct", Judge(question, $"{value}").Code));
        }
    }

    [Fact]
    public void Numbers_the_working_cannot_show_are_refused()
    {
        Assert.Throws<UnsupportedStepsException>(() => Steps(Question(3, 4)));
        Assert.Throws<UnsupportedStepsException>(() => Steps(Question(2, 38)));
        Assert.Throws<UnsupportedStepsException>(() => Steps(Question(13, 26)));
    }

    // Lessons (FR-004).

    [Theory]
    [InlineData(8, 12, QuestionForms.SimplifyFraction, true, 8, 12)]
    [InlineData(8, 12, QuestionForms.SimplifyFraction, false, 4, 6)]
    [InlineData(8, 12, QuestionForms.EqualFraction, true, 8, 12, 3)]
    [InlineData(8, 12, QuestionForms.EqualFraction, true, 2, 3, 12)]
    [InlineData(8, 12, QuestionForms.EqualFraction, false, 8, 12, 6)] // 4/6 is not the answer
    [InlineData(8, 12, QuestionForms.EqualFraction, false, 2, 3, 9)]
    [InlineData(4, 8, "equal-fractions-explorer", true, 1, 2)]
    [InlineData(4, 8, "equal-fractions-explorer", false, 1, 3)]
    [InlineData(4, 10, QuestionForms.DecimalFraction, true, 4, 10)] // 0.4 = 4/10 = 2/5
    [InlineData(4, 10, QuestionForms.FractionDecimal, true, 2, 5)] // 2/5 = 4/10 = 0.4
    [InlineData(4, 10, QuestionForms.FractionDecimal, false, 1, 5)]
    [InlineData(8, 12, QuestionForms.Probability, true, 8, 4)]
    [InlineData(8, 12, QuestionForms.Probability, false, 8, 12)]
    [InlineData(5, 20, QuestionForms.FindPercent, true, 5, 20)]
    [InlineData(10, 20, QuestionForms.CutPercent, true, 20, 10)]
    [InlineData(10, 20, QuestionForms.RisePercent, true, 20, 30)]
    [InlineData(8, 12, QuestionForms.UnlikeFractionSum, true, 2, 3, 1, 4)] // 2/3 = 8/12
    [InlineData(3, 12, QuestionForms.UnlikeFractionDifference, true, 2, 3, 1, 4)] // 1/4 = 3/12
    [InlineData(6, 12, QuestionForms.UnlikeFractionSum, false, 2, 3, 1, 4)]
    [InlineData(2, 6, QuestionForms.FractionProduct, true, 2, 3, 1, 2)] // 2/3 · 1/2 = 2/6 = 1/3
    [InlineData(8, 12, QuestionForms.FractionQuotient, true, 2, 3, 3, 4)] // cut into twelfths
    [InlineData(2, 4, QuestionForms.FractionQuotient, true, 1, 2, 3, 4)] // 1/2 = 2/4
    [InlineData(8, 12, QuestionForms.FractionSum, false, 8, 12, 12)]
    public void A_visual_that_writes_both_fractions_shows_the_answer(int a, int b, string type, bool discloses, params int[] numbers) =>
        Assert.Equal(discloses, LessonDisclosure.For(new LessonFacts([], [Visual(type, numbers)]), Question(a, b)).Discloses);

    [Theory]
    [InlineData(8, 12, 3, true)]
    [InlineData(2, 3, 12, true)]
    [InlineData(8, 12, 6, false)]
    [InlineData(1, 3, 12, false)]
    public void Its_visual_shows_an_equal_fraction_too(int a, int b, int c, bool discloses)
    {
        // specs/016 asks 8/12 = ?/3, and the last step here writes 8/12 = 2/3.
        var question = new Instance(new InstanceIdentity("numbers.test", 1, null), "numbers.equal-fractions", a, b, new RepresentationRoles(["fraction-cut"], ["fraction-cut"]), null, new NamedVersion("equal-fraction-answer", 1), QuestionForms.EqualFraction, c);
        Assert.Equal(discloses, LessonDisclosure.For(new LessonFacts([], [Visual(QuestionForms.SimplifyFraction, 8, 12)]), question).Discloses);
    }

    [Theory]
    [InlineData(QuestionForms.CommonFactor, 8, 12, true)] // the second step names 4 (PR 155 review)
    [InlineData(QuestionForms.CommonFactor, 12, 8, true)]
    [InlineData(QuestionForms.CommonFactor, 8, 20, false)]
    [InlineData(QuestionForms.CommonMultiple, 8, 12, false)]
    public void Its_visual_shows_the_greatest_common_factor_too(string form, int a, int b, bool discloses)
    {
        var name = form == QuestionForms.CommonFactor ? "common-factor-answer" : "common-multiple-answer";
        var question = new Instance(new InstanceIdentity("numbers.test", 1, null), "numbers.factors-and-multiples", a, b, new RepresentationRoles(["number-lists"], ["number-lists"]), null, new NamedVersion(name, 1), form);
        Assert.Equal(discloses, LessonDisclosure.For(new LessonFacts([], [Visual(QuestionForms.SimplifyFraction, 8, 12)]), question).Discloses);
    }

    private static LessonVisual Visual(string type, params int[] numbers) =>
        new(type, numbers.Select((n, i) => ("abcd"[i].ToString(), n)).ToDictionary(p => p.Item1, p => p.n));

    [Theory]
    [InlineData("\\frac{8}{12} = \\frac{2}{3}", true)]
    [InlineData("\\frac{2}{3} = \\frac{8}{12}", true)]
    [InlineData("8/12 = 2/3", true)]
    [InlineData("8 / 12 = 2 / 3", true)]
    [InlineData("8 : 12 = \\frac{2}{3}", true)]
    [InlineData("(\\frac{8}{12}) = \\left(\\frac{2}{3}\\right)", true)]
    [InlineData("\\frac{8}{12} = \\frac{4}{6} = \\frac{2}{3}", true)]
    [InlineData("\\frac{8}{12} = \\frac{8 : 4}{12 : 4} = \\frac{2}{3}", true)]
    [InlineData("\\frac{8 : 4}{12 : 4} = \\frac{2}{3}", true)]
    [InlineData("\\frac{8 \\div 4}{12 \\div 4} = \\frac{2}{3}", true)]
    [InlineData("\\frac{8 ÷ 4}{12 ÷ 4} = \\frac{2}{3}", true)]
    [InlineData("(8 : 4)/(12 : 4) = 2/3", true)]
    [InlineData("\\frac{(8 ÷ 4)}{(12 ÷ 4)} = \\frac{2}{3}", true)] // brackets round each division (PR 155 review)
    [InlineData("\\left(\\frac{8 : 4}{12 : 4}\\right) = \\frac{2}{3}", true)]
    [InlineData("((8 : 4)/(12 : 4)) = 2/3", true)]
    [InlineData("\\frac{(8 ÷ 4)}{(12 ÷ 2)} = \\frac{2}{3}", false)]
    [InlineData("\\frac{5}{12} + \\frac{3}{12} = \\frac{8}{12} = \\frac{2}{3}", true)]
    [InlineData("\\frac{8}{12} = \\frac{4}{6}", false)] // not in lowest terms
    [InlineData("\\frac{4}{6} = \\frac{2}{3}", false)] // another question
    [InlineData("\\frac{16}{24} = \\frac{2}{3}", false)]
    [InlineData("\\frac{8 : 4}{12 : 2} = \\frac{2}{3}", false)]
    [InlineData("\\frac{8}{12} = \\frac{2}{12}", false)] // a slip
    [InlineData("\\frac{8}{12}", false)]
    public void The_fraction_and_its_answer_written_equal_show_it(string written, bool discloses) =>
        Assert.Equal(discloses, LessonDisclosure.For(new LessonFacts([new LessonExpression(written)], []), Question(8, 12)).Discloses);

    [Fact]
    public void The_check_asks_nothing_the_lesson_has_answered()
    {
        foreach (var lang in new[] { "nb", "en" })
        {
            var facts = Catalog.Translation("simplifying-fractions", lang).Facts;
            Assert.Empty(Catalog.Checks["numbers.simplifying-fractions.check@1"].Questions
                .Select(q => Resolver.Resolve(new InstanceIdentity(q.Definition, q.Version, Seed.Parse(q.Seed!))))
                .Where(question => LessonDisclosure.For(facts, question).Discloses)
                .Select(question => question.Prompt));
            Assert.All(new[] { (6, 9), (12, 18), (24, 32) }, q => Assert.Equal(DisclosureSource.Expression, LessonDisclosure.For(facts, Question(q.Item1, q.Item2)).Where));
            Assert.All(new[] { (6, 9), (12, 18) }, q => Assert.Equal(DisclosureSource.Visual, LessonDisclosure.For(facts with { Expressions = [] }, Question(q.Item1, q.Item2)).Where));
            // What it leaves to try stays unanswered, and each could be asked.
            Assert.All(new[] { (10, 15), (8, 28), (27, 36) }, q =>
            {
                Assert.True(SimplifyFraction.Supports(q.Item1, q.Item2));
                Assert.False(LessonDisclosure.For(facts, Question(q.Item1, q.Item2)).Discloses);
            });
        }
    }

    // The loader (FR-002).

    private static ContentCatalog LoadFixed(int a, int b, string answer)
    {
        using var temp = new TempContent();
        temp.CopyRepositoryContent();
        temp.Rewrite("exercises/numbers/simplify-small.json", text =>
        {
            var definition = System.Text.Json.Nodes.JsonNode.Parse(text)!.AsObject();
            definition.Remove("generator");
            definition["source"] = "fixed";
            definition["instance"] = System.Text.Json.Nodes.JsonNode.Parse($$"""{ "prompt": { "a": {{a}}, "b": {{b}} }, "validation": { "answer": "{{answer}}" } }""");
            return definition.ToJsonString();
        });
        // The check asks this family by seed, and a fixed question has none.
        temp.Rewrite("checks/numbers/simplifying-fractions.json", text =>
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
        var question = new InstanceResolver(LoadFixed(8, 12, "2/3"), GeneratorRegistry.Default(), ValidatorRegistry.Default()).Resolve(new InstanceIdentity(Families[0], 1, null));
        Assert.Equal("8/12 = ?", question.Prompt);
        Assert.Equal("simp.correct", Judge(question, "2/3").Code);
    }

    [Theory]
    [InlineData(3, 4, "3/4")]
    [InlineData(2, 38, "1/19")]
    public void A_fixed_question_the_working_cannot_show_fails_fast(int a, int b, string answer) =>
        Assert.Contains("a fixed question on a fraction in lowest terms needs", Assert.Throws<ContentLoadException>(() => LoadFixed(a, b, answer)).Message, StringComparison.Ordinal);
}
