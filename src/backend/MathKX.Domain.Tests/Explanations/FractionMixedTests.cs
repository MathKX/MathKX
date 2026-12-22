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
/// A fraction as a mixed number (specs/071): the generator, judging an answer, the bars in the working, and when a lesson shows
/// the answer. The question is <c>a/b</c>, above 1.
/// </summary>
public sealed class FractionMixedTests
{
    private static readonly ContentCatalog Catalog = ContentLoader.Load(RepositoryContent.Root);
    private static readonly InstanceResolver Resolver = new(Catalog, GeneratorRegistry.Default(), ValidatorRegistry.Default());
    private static readonly string[] Families = ["numbers.fractions-as-mixed-numbers.fraction-mixed-small", "numbers.fractions-as-mixed-numbers.fraction-mixed-medium", "numbers.fractions-as-mixed-numbers.fraction-mixed-large"];

    private static Instance Question(int a, int b) => new(
        new InstanceIdentity("numbers.test", 1, null),
        "numbers.fractions-as-mixed-numbers",
        a,
        b,
        new RepresentationRoles(["whole-bars"], ["whole-bars"]),
        null,
        new NamedVersion("fraction-mixed-answer", 1),
        QuestionForms.FractionMixed);

    /// <summary>One for the class: the test of every family asks it thousands of times.</summary>
    private static readonly IAnswerValidator Validator = ValidatorRegistry.Default().Get(new NamedVersion("fraction-mixed-answer", 1));

    private static ValidationResult Judge(Instance question, string text) => Validator.Validate(question, Validator.Read(text));

    private static IReadOnlyList<StepModel> Steps(Instance question) => StepModels.For(question, "whole-bars", StepKind.Help);

    private static List<(int A, int B)> Pool(string id) =>
        SignedGenerator.FractionMixed().EnumerateOperands(Catalog.Definitions[$"{id}@1"]).Select(q => (q.A, q.B)).ToList();

    // The generator (FR-001, FR-002, FR-006).

    [Theory]
    [InlineData("numbers.fractions-as-mixed-numbers.fraction-mixed-small", 31, 1, 1, 2, 10)]
    [InlineData("numbers.fractions-as-mixed-numbers.fraction-mixed-medium", 22, 2, 3, 2, 6)]
    [InlineData("numbers.fractions-as-mixed-numbers.fraction-mixed-large", 80, 2, 5, 7, 10)]
    public void Each_family_has_its_questions(string id, int size, int fewest, int most, int fewestParts, int mostParts)
    {
        var questions = Pool(id);
        Assert.Equal((size, size), (questions.Count, questions.Distinct().Count()));
        Assert.All(questions, q => Assert.True(FractionMixed.Supports(q.A, q.B)));
        Assert.All(questions, q => Assert.InRange(q.A / q.B, fewest, most));
        Assert.All(questions, q => Assert.InRange(q.B, fewestParts, mostParts));
    }

    [Theory]
    [InlineData(3, 2, true)]
    [InlineData(59, 10, true)]
    [InlineData(10, 4, false)] // not in lowest terms
    [InlineData(8, 4, false)] // a whole number
    [InlineData(3, 4, false)] // below 1
    [InlineData(4, 4, false)]
    [InlineData(25, 4, false)] // above 6
    [InlineData(3, 1, false)]
    [InlineData(12, 11, false)]
    [InlineData(3, 0, false)]
    [InlineData(-11, 4, false)]
    [InlineData(11, -4, false)]
    [InlineData(int.MinValue, -1, false)]
    [InlineData(int.MaxValue, 10, false)]
    public void Only_fractions_above_one_in_lowest_terms_are_asked(int a, int b, bool supported) => Assert.Equal(supported, FractionMixed.Supports(a, b));

    [Fact]
    public void The_prompt_writes_the_fraction() => Assert.Equal("11/4 = ?", Question(11, 4).Prompt);

    // Judging (FR-001).

    [Theory]
    [InlineData(11, 4, "2 3/4", "fmix.correct")]
    [InlineData(11, 4, "2\u00a03/4", "fmix.correct")]
    [InlineData(11, 4, " 2  3 / 4 ", "fmix.correct")]
    [InlineData(11, 4, "2 3⁄4", "fmix.correct")]
    [InlineData(11, 4, "2 6/8", "fmix.correct")]
    [InlineData(11, 4, "1 7/4", "fmix.improper")]
    [InlineData(11, 4, "0 11/4", "fmix.improper")]
    [InlineData(11, 4, "3/4", "fmix.rest")]
    [InlineData(11, 4, "0 3/4", "fmix.rest")]
    [InlineData(11, 4, "6/8", "fmix.rest")]
    [InlineData(11, 4, "2", "fmix.wholes")]
    [InlineData(11, 4, "2 0/4", "fmix.wholes")]
    [InlineData(11, 4, "8/4", "fmix.wholes")]
    [InlineData(11, 4, "3 2/4", "fmix.swapped")]
    [InlineData(11, 4, "2 3/11", "fmix.parts")]
    [InlineData(11, 4, "2 1/4", "fmix.remainder")]
    [InlineData(11, 4, "2 7/4", "fmix.remainder")]
    [InlineData(11, 4, "1 3/4", "fmix.count")]
    [InlineData(11, 4, "3 3/4", "fmix.count")]
    [InlineData(11, 4, "3", "fmix.generic")]
    [InlineData(11, 4, "5/4", "fmix.generic")]
    [InlineData(11, 4, "1 1/4", "fmix.generic")] // the digits of 11
    [InlineData(11, 4, "2147483647 2147483647/2147483647", "fmix.generic")]
    [InlineData(7, 3, "2 1/3", "fmix.correct")]
    [InlineData(7, 3, "1 2/3", "fmix.swapped")]
    [InlineData(5, 4, "1 1/4", "fmix.correct")] // the wholes and the rest are alike
    public void An_answer_is_named(int a, int b, string text, string code)
    {
        var result = Judge(Question(a, b), text);
        Assert.Equal(code, result.Code);
        Assert.Equal(code == "fmix.correct" ? ValidationStatus.Correct : ValidationStatus.Incorrect, result.Status);
        Assert.Equal(code == "fmix.correct", result.Values.ContainsKey("x"));
    }

    [Theory]
    [InlineData("11/4", "invalid.notAMixedNumber")] // the question again
    [InlineData("22/8", "invalid.notAMixedNumber")]
    [InlineData("2,75", "invalid.notAMixedNumber")]
    [InlineData("2 og 3/4", "invalid.notAMixedNumber")]
    [InlineData("2 + 3/4", "invalid.notAMixedNumber")]
    [InlineData("-2 3/4", "invalid.notAMixedNumber")]
    [InlineData("2 3", "invalid.notAMixedNumber")]
    [InlineData("99999999999 3/4", "invalid.notAMixedNumber")]
    [InlineData("2 99999999999/4", "invalid.notAMixedNumber")]
    [InlineData("2 3/99999999999", "invalid.notAMixedNumber")]
    [InlineData("2 3/0", "invalid.zeroDenominator")]
    [InlineData("  ", "invalid.empty")]
    public void What_answers_nothing_yet_is_input_guidance(string text, string code)
    {
        var result = Judge(Question(11, 4), text);
        Assert.Equal((ValidationStatus.InvalidResponse, code), (result.Status, result.Code));
        Assert.Equal(text, result.Values["text"]);
    }

    [Fact]
    public void Every_registered_code_is_given()
    {
        var emitted = Catalog.Validators["fraction-mixed-answer@1"].Emits.ToList();
        Assert.Equal(FeedbackCodes.FractionMixedMisconceptions, emitted);
        Assert.Equal(emitted, new[] { "1 7/4", "3/4", "2", "3 2/4", "2 3/11", "2 1/4", "1 3/4", "3" }.Select(text => Judge(Question(11, 4), text).Code));
    }

    [Fact]
    public void Each_family_declares_the_codes_it_can_give()
    {
        foreach (var id in Families)
        {
            var given = Pool(id).SelectMany(q => Enumerable.Range(0, 10).SelectMany(w => Enumerable.Range(1, 12).SelectMany(top => new[] { $"{w}", $"{w} {top}/{q.B}", $"{w} {top}/{q.A}" }))
                .Select(text => Judge(Question(q.A, q.B), text)).Where(result => result.Status == ValidationStatus.Incorrect).Select(result => result.Code)).ToHashSet();
            Assert.Equal(Catalog.Definitions[$"{id}@1"].MisconceptionCodes.Order(), given.Order());
        }
    }

    [Fact]
    public void Feedback_repeats_the_answer_with_a_space_that_never_breaks()
    {
        var values = Judge(Question(11, 4), "1  7/4").Values;
        Assert.Equal((11, 4, "1\u00a07/4"), (values["a"], values["b"], values["v"]));
        Assert.Equal("2\u00a03/4", Judge(Question(11, 4), "2 3/4").Values["x"]);
    }

    [Fact]
    public void The_answer_is_given_as_its_wholes_and_its_fraction() =>
        Assert.Equal((ResponseArtifact.Mixed, 2, 3, 4), (Validator.AnswerKind, Validator.ExpectedWholes(Question(11, 4)), Validator.ExpectedAnswer(Question(11, 4)), Validator.ExpectedDenominator(Question(11, 4))));

    // The working (FR-004).

    [Fact]
    public void The_working_draws_the_parts_counts_the_wholes_and_names_the_rest_last()
    {
        var steps = Steps(Question(11, 4));
        Assert.Equal(["explain.fractionMixed.start", "explain.fractionMixed.wholes", "explain.fractionMixed.solved"], steps.Select(s => s.Text.Code));
        Assert.Equal([false, false, true], steps.Select(s => s.Reveals));
        Assert.All(steps, s => Assert.Equal((11, 4, 2, 3, "11/4"), ((int)s.Visual["coloured"], (int)s.Visual["parts"], (int)s.Visual["wholes"], (int)s.Visual["top"], (string)s.Visual["fraction"])));
        Assert.Equal([false, true, true], steps.Select(s => s.Visual.ContainsKey("taken")));
        Assert.Equal([false, false, true], steps.Select(s => s.Visual.ContainsKey("x")));
        Assert.Equal((8, "2\u00a03/4"), ((int)steps[2].Visual["taken"], (string)steps[2].Visual["x"]));
        Assert.Equal((11, 8, 3, "3/4"), ((int)steps[2].Text.Values["a"], (int)steps[2].Text.Values["t"], (int)steps[2].Text.Values["r"], (string)steps[2].Text.Values["p"]));
    }

    [Fact]
    public void Every_question_has_help_whose_last_step_alone_is_right()
    {
        foreach (var (a, b) in Families.SelectMany(Pool))
        {
            var question = Question(a, b);
            var steps = Steps(question);
            Assert.All(steps, s => Assert.Contains(s.Text.Code, StepModels.TextCodes));
            Assert.Equal("fmix.correct", Judge(question, (string)steps[^1].Visual["x"]).Code);
            Assert.All(steps.Take(2).SelectMany(s => s.Text.Values.Values.Concat(s.Visual.Values)), value => Assert.NotEqual("fmix.correct", Judge(question, $"{value}").Code));
        }
    }

    [Fact]
    public void Numbers_the_working_cannot_show_are_refused()
    {
        Assert.Throws<UnsupportedStepsException>(() => Steps(Question(10, 4)));
        Assert.Throws<UnsupportedStepsException>(() => Steps(Question(25, 4)));
        Assert.Throws<UnsupportedStepsException>(() => Steps(Question(3, 4)));
    }

    // Lessons (FR-005).

    [Theory]
    [InlineData(QuestionForms.FractionMixed, 11, 4, 0, true)]
    [InlineData(QuestionForms.FractionMixed, 9, 4, 0, false)]
    [InlineData(QuestionForms.FractionMixed, 11, 5, 0, false)]
    [InlineData(QuestionForms.MixedFraction, 2, 3, 4, true)] // the same equation, the other way
    [InlineData(QuestionForms.MixedFraction, 2, 1, 4, false)]
    [InlineData(QuestionForms.FractionDecimal, 11, 4, 0, false)]
    public void A_visual_of_the_same_number_shows_the_answer(string type, int a, int b, int c, bool discloses) =>
        Assert.Equal(discloses, LessonDisclosure.For(new LessonFacts([], [Visual(type, a, b, c)]), Question(11, 4)).Discloses);

    [Theory]
    [InlineData(11, 4, true)]
    [InlineData(9, 4, false)]
    [InlineData(11, 5, false)]
    public void Its_visual_shows_the_mixed_number_as_a_fraction_too(int a, int b, bool discloses)
    {
        // specs/070 asks 2 3/4 = ?, and the last step here writes 11/4 = 2 3/4.
        var question = new Instance(new InstanceIdentity("numbers.test", 1, null), "numbers.mixed-numbers-as-fractions", 2, 3, new RepresentationRoles(["mixed-bars"], ["mixed-bars"]), null, new NamedVersion("mixed-fraction-answer", 1), QuestionForms.MixedFraction, 4);
        Assert.Equal(discloses, LessonDisclosure.For(new LessonFacts([], [Visual(QuestionForms.FractionMixed, a, b, 0)]), question).Discloses);
    }

    private static LessonVisual Visual(string type, int a, int b, int c)
    {
        var attributes = new Dictionary<string, int> { ["a"] = a, ["b"] = b };
        if (c != 0)
        {
            attributes["c"] = c;
        }

        return new LessonVisual(type, attributes);
    }

    [Theory]
    [InlineData("\\frac{11}{4} = 2\\frac{3}{4}", true)]
    [InlineData("2\\frac{3}{4} = \\frac{11}{4}", true)]
    [InlineData("11/4 = 2 3/4", true)]
    [InlineData("\\frac{11}{4} = \\frac{8}{4} + \\frac{3}{4} = 2\\frac{3}{4}", true)]
    [InlineData("\\frac{22}{8} = 2\\frac{3}{4}", true)]
    [InlineData("11 / 4 = 2 3 / 4", true)] // spaces round the slash (PR 154 review)
    [InlineData("11 / 4 = 1 7 / 4", false)]
    [InlineData("\\frac{11}{4} = 2\\frac{6}{8}", true)] // any equal mixed number is a right answer
    [InlineData("11 : 4 = 2\\frac{3}{4}", true)]
    [InlineData("(\\frac{11}{4}) = (2\\frac{3}{4})", true)]
    [InlineData("\\frac{11}{4} = 2 + \\frac{3}{4}", true)]
    [InlineData("\\frac{11}{4} = (2 + \\frac{3}{4})", true)]
    [InlineData("\\frac{11}{4} = \\frac{3}{4} + 2", true)]
    [InlineData("\\frac{11}{4} = 2 + \\frac{6}{8}", true)]
    [InlineData("\\frac{11}{4} = 1\\frac{7}{4}", false)] // a whole is left in the fraction
    [InlineData("\\frac{11}{4} = \\frac{8}{4} + \\frac{3}{4}", false)] // the wholes are not named
    [InlineData("\\frac{11}{4} = 1 + \\frac{7}{4}", false)]
    [InlineData("\\frac{11}{4} = \\frac{22}{8}", false)]
    [InlineData("\\frac{11}{4} = 2{,}75", false)]
    [InlineData("\\frac{11}{4} = 3\\frac{2}{4}", false)] // a slip
    [InlineData("2\\frac{3}{4} = 2 + \\frac{3}{4}", false)] // no fraction
    [InlineData("\\frac{9}{4} = 2\\frac{1}{4}", false)]
    [InlineData("\\frac{11}{4}", false)]
    public void The_fraction_and_a_mixed_number_written_equal_show_it(string written, bool discloses) =>
        Assert.Equal(discloses, LessonDisclosure.For(new LessonFacts([new LessonExpression(written)], []), Question(11, 4)).Discloses);

    [Fact]
    public void The_check_asks_nothing_the_lesson_has_answered()
    {
        foreach (var lang in new[] { "nb", "en" })
        {
            var facts = Catalog.Translation("fractions-as-mixed-numbers", lang).Facts;
            Assert.Empty(Catalog.Checks["numbers.fractions-as-mixed-numbers.check@1"].Questions
                .Select(q => Resolver.Resolve(new InstanceIdentity(q.Definition, q.Version, Seed.Parse(q.Seed!))))
                .Where(question => LessonDisclosure.For(facts, question).Discloses)
                .Select(question => question.Prompt));
            Assert.All(new[] { (7, 4), (14, 5), (23, 6) }, q => Assert.Equal(DisclosureSource.Expression, LessonDisclosure.For(facts, Question(q.Item1, q.Item2)).Where));
            Assert.All(new[] { (7, 4), (14, 5) }, q => Assert.Equal(DisclosureSource.Visual, LessonDisclosure.For(facts with { Expressions = [] }, Question(q.Item1, q.Item2)).Where));
            // What it leaves to try stays unanswered, and each could be asked.
            Assert.All(new[] { (8, 5), (8, 3), (31, 7) }, q =>
            {
                Assert.True(FractionMixed.Supports(q.Item1, q.Item2));
                Assert.False(LessonDisclosure.For(facts, Question(q.Item1, q.Item2)).Discloses);
            });
        }
    }

    // The loader (FR-002).

    private static ContentCatalog LoadFixed(int a, int b, string answer)
    {
        using var temp = new TempContent();
        temp.CopyRepositoryContent();
        temp.Rewrite("exercises/numbers/fraction-mixed-small.json", text =>
        {
            var definition = System.Text.Json.Nodes.JsonNode.Parse(text)!.AsObject();
            definition.Remove("generator");
            definition["source"] = "fixed";
            definition["instance"] = System.Text.Json.Nodes.JsonNode.Parse($$"""{ "prompt": { "a": {{a}}, "b": {{b}} }, "validation": { "answer": "{{answer}}" } }""");
            return definition.ToJsonString();
        });
        // The check asks this family by seed, and a fixed question has none.
        temp.Rewrite("checks/numbers/fractions-as-mixed-numbers.json", text =>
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
        var question = new InstanceResolver(LoadFixed(11, 4, "2 3/4"), GeneratorRegistry.Default(), ValidatorRegistry.Default()).Resolve(new InstanceIdentity(Families[0], 1, null));
        Assert.Equal("11/4 = ?", question.Prompt);
        Assert.Equal("fmix.correct", Judge(question, "2 3/4").Code);
    }

    [Theory]
    [InlineData(10, 4, "2 2/4")]
    [InlineData(27, 4, "6 3/4")]
    public void A_fixed_question_the_working_cannot_show_fails_fast(int a, int b, string answer) =>
        Assert.Contains("a fixed question on a fraction as a mixed number needs", Assert.Throws<ContentLoadException>(() => LoadFixed(a, b, answer)).Message, StringComparison.Ordinal);
}
