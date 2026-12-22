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
/// A mixed number as a fraction (specs/070): the generator, judging an answer, the bars in the working, and when a lesson shows
/// the answer. The question is <c>a</c> wholes and <c>b/c</c>.
/// </summary>
public sealed class MixedFractionTests
{
    private static readonly ContentCatalog Catalog = ContentLoader.Load(RepositoryContent.Root);
    private static readonly InstanceResolver Resolver = new(Catalog, GeneratorRegistry.Default(), ValidatorRegistry.Default());
    private static readonly string[] Families = ["numbers.mixed-numbers-as-fractions.mixed-fraction-small", "numbers.mixed-numbers-as-fractions.mixed-fraction-medium", "numbers.mixed-numbers-as-fractions.mixed-fraction-large"];

    private static Instance Question(int a, int b, int c) => new(
        new InstanceIdentity("numbers.test", 1, null),
        "numbers.mixed-numbers-as-fractions",
        a,
        b,
        new RepresentationRoles(["mixed-bars"], ["mixed-bars"]),
        null,
        new NamedVersion("mixed-fraction-answer", 1),
        QuestionForms.MixedFraction,
        c);

    /// <summary>One for the class: the test of every family asks it thousands of times.</summary>
    private static readonly IAnswerValidator Validator = ValidatorRegistry.Default().Get(new NamedVersion("mixed-fraction-answer", 1));

    private static ValidationResult Judge(Instance question, string text) => Validator.Validate(question, Validator.Read(text));

    private static IReadOnlyList<StepModel> Steps(Instance question) => StepModels.For(question, "mixed-bars", StepKind.Help);

    private static List<(int A, int B, int C)> Pool(string id) =>
        SignedGenerator.MixedFraction().EnumerateOperands(Catalog.Definitions[$"{id}@1"]).Select(q => (q.A, q.B, q.C ?? 0)).ToList();

    // The generator (FR-001, FR-002, FR-006).

    [Theory]
    [InlineData("numbers.mixed-numbers-as-fractions.mixed-fraction-small", 31, 1, 1, 2, 10)]
    [InlineData("numbers.mixed-numbers-as-fractions.mixed-fraction-medium", 22, 2, 3, 2, 6)]
    [InlineData("numbers.mixed-numbers-as-fractions.mixed-fraction-large", 80, 2, 5, 7, 10)]
    public void Each_family_has_its_questions(string id, int size, int fewest, int most, int fewestParts, int mostParts)
    {
        var questions = Pool(id);
        Assert.Equal((size, size), (questions.Count, questions.Distinct().Count()));
        Assert.All(questions, q => Assert.True(MixedFraction.Supports(q.A, q.B, q.C)));
        Assert.All(questions, q => Assert.InRange(q.A, fewest, most));
        Assert.All(questions, q => Assert.InRange(q.C, fewestParts, mostParts));
    }

    [Theory]
    [InlineData(1, 1, 2, true)]
    [InlineData(5, 9, 10, true)]
    [InlineData(2, 2, 4, false)] // not in lowest terms
    [InlineData(2, 4, 4, false)] // no fraction is left
    [InlineData(2, 5, 4, false)]
    [InlineData(2, 0, 4, false)]
    [InlineData(2, -1, 4, false)]
    [InlineData(0, 3, 4, false)] // no wholes
    [InlineData(6, 3, 4, false)]
    [InlineData(2, 1, 1, false)]
    [InlineData(2, 1, 11, false)]
    [InlineData(2, 1, 0, false)]
    [InlineData(int.MinValue, int.MinValue, int.MinValue, false)]
    [InlineData(int.MaxValue, int.MaxValue, int.MaxValue, false)]
    public void Only_wholes_and_a_proper_fraction_in_lowest_terms_are_asked(int a, int b, int c, bool supported) => Assert.Equal(supported, MixedFraction.Supports(a, b, c));

    [Fact]
    public void The_prompt_writes_the_mixed_number_with_a_space_that_never_breaks() => Assert.Equal("2\u00a03/4 = ?", Question(2, 3, 4).Prompt);

    // Judging (FR-001).

    [Theory]
    [InlineData(2, 3, 4, "11/4", "mixed.correct")]
    [InlineData(2, 3, 4, "22/8", "mixed.correct")]
    [InlineData(2, 3, 4, "11", "mixed.count")]
    [InlineData(2, 3, 4, "2", "mixed.count")]
    [InlineData(2, 3, 4, "3/4", "mixed.rest")]
    [InlineData(2, 3, 4, "6/8", "mixed.rest")]
    [InlineData(2, 3, 4, "5/4", "mixed.added")]
    [InlineData(2, 3, 4, "6/4", "mixed.multiplied")]
    [InlineData(2, 3, 4, "23/4", "mixed.joined")]
    [InlineData(2, 3, 4, "8/4", "mixed.wholes")]
    [InlineData(2, 3, 4, "2/1", "mixed.wholes")]
    [InlineData(2, 3, 4, "4/11", "mixed.flipped")]
    [InlineData(2, 3, 4, "3/2", "mixed.generic")] // as much as 6/4, but not the numbers that slip gives
    [InlineData(2, 3, 4, "11/8", "mixed.generic")]
    [InlineData(2, 3, 4, "-11/4", "mixed.generic")]
    [InlineData(2, 3, 4, "2147483647/2147483647", "mixed.generic")]
    [InlineData(1, 3, 4, "3/4", "mixed.rest")] // and 1 · 3 over 4
    [InlineData(1, 3, 4, "4/4", "mixed.added")] // and the one whole alone
    [InlineData(1, 2, 5, "5/5", "mixed.wholes")]
    [InlineData(1, 2, 5, "3/5", "mixed.added")]
    [InlineData(2, 2, 5, "4/5", "mixed.added")] // and 2 · 2 over 5
    [InlineData(2, 3, 10, "23/10", "mixed.correct")] // tenths: the digits set together are right
    public void An_answer_is_named(int a, int b, int c, string text, string code)
    {
        var result = Judge(Question(a, b, c), text);
        Assert.Equal(code, result.Code);
        Assert.Equal(code == "mixed.correct", result.Values.ContainsKey("x"));
    }

    [Theory]
    [InlineData("2 3/4")]
    [InlineData("2\u00a03/4")]
    [InlineData("2,75")]
    public void The_mixed_number_itself_is_input_guidance(string text) => Assert.Equal("invalid.notAFraction", Judge(Question(2, 3, 4), text).Code);

    [Fact]
    public void Every_registered_code_is_given()
    {
        var emitted = Catalog.Validators["mixed-fraction-answer@1"].Emits.ToList();
        Assert.Equal(FeedbackCodes.MixedFractionMisconceptions, emitted);
        Assert.Equal(emitted, new[] { "11", "3/4", "5/4", "6/4", "23/4", "8/4", "4/11", "1/2" }.Select(text => Judge(Question(2, 3, 4), text).Code));
    }

    [Fact]
    public void Each_family_declares_the_codes_it_can_give()
    {
        foreach (var id in Families)
        {
            var given = Pool(id).SelectMany(q => Enumerable.Range(1, 60).SelectMany(top => new[] { $"{top}", $"{top}/{q.C}", $"{q.C}/{top}" })
                .Select(text => Judge(Question(q.A, q.B, q.C), text).Code)).Where(code => code != "mixed.correct").ToHashSet();
            Assert.Equal(Catalog.Definitions[$"{id}@1"].MisconceptionCodes.Order(), given.Order());
        }
    }

    [Fact]
    public void Feedback_repeats_the_mixed_number_as_it_is_asked()
    {
        var values = Judge(Question(2, 3, 4), "5/4").Values;
        Assert.Equal(("2\u00a03/4", 3, 4, "5/4"), (values["a"], values["b"], values["c"], values["v"]));
    }

    [Fact]
    public void The_answer_is_given_over_the_same_denominator()
    {
        Assert.Equal((ResponseArtifact.Fraction, 11, 4), (Validator.AnswerKind, Validator.ExpectedAnswer(Question(2, 3, 4)), Validator.ExpectedDenominator(Question(2, 3, 4))));
    }

    // The working (FR-003).

    [Fact]
    public void The_working_draws_the_number_cuts_it_and_counts_last()
    {
        var steps = Steps(Question(2, 3, 4));
        Assert.Equal(["explain.mixedFraction.start", "explain.mixedFraction.cut", "explain.mixedFraction.solved"], steps.Select(s => s.Text.Code));
        Assert.Equal([false, false, true], steps.Select(s => s.Reveals));
        Assert.All(steps, s => Assert.Equal((2, 3, 4, "2\u00a03/4"), ((int)s.Visual["wholes"], (int)s.Visual["top"], (int)s.Visual["parts"], (string)s.Visual["mixed"])));
        Assert.Equal(["mixed", "parts", "top", "wholes"], steps[0].Visual.Keys.Order());
        Assert.Equal(["cells", "mixed", "parts", "top", "wholes"], steps[1].Visual.Keys.Order());
        Assert.Equal((4, 11, "11/4"), ((int)steps[2].Visual["cells"], (int)steps[2].Visual["count"], (string)steps[2].Visual["x"]));
        Assert.Equal((2, 4, 3, 11), ((int)steps[2].Text.Values["w"], (int)steps[2].Text.Values["c"], (int)steps[2].Text.Values["b"], (int)steps[2].Text.Values["n"]));
    }

    [Fact]
    public void Every_question_has_help_whose_last_step_alone_is_right()
    {
        foreach (var (a, b, c) in Families.SelectMany(Pool))
        {
            var question = Question(a, b, c);
            var steps = Steps(question);
            Assert.All(steps, s => Assert.Contains(s.Text.Code, StepModels.TextCodes));
            Assert.Equal("mixed.correct", Judge(question, (string)steps[^1].Visual["x"]).Code);
            Assert.All(steps.Take(2).SelectMany(s => s.Text.Values.Values.Concat(s.Visual.Values)), value => Assert.NotEqual("mixed.correct", Judge(question, $"{value}").Code));
        }
    }

    [Fact]
    public void Numbers_the_working_cannot_show_are_refused()
    {
        Assert.Throws<UnsupportedStepsException>(() => Steps(Question(2, 2, 4)));
        Assert.Throws<UnsupportedStepsException>(() => Steps(Question(6, 3, 4)));
        Assert.Throws<UnsupportedStepsException>(() => Steps(Question(2, 3, 4) with { C = null }));
    }

    // Lessons (FR-005).

    [Theory]
    [InlineData(QuestionForms.MixedFraction, 2, 3, 4, true)]
    [InlineData(QuestionForms.MixedFraction, 2, 1, 4, false)]
    [InlineData(QuestionForms.MixedFraction, 3, 3, 4, false)]
    [InlineData(QuestionForms.MixedFraction, 2, 3, 5, false)]
    [InlineData(QuestionForms.FractionOf, 2, 3, 4, false)]
    public void A_visual_of_the_same_number_shows_the_answer(string type, int a, int b, int c, bool discloses) =>
        Assert.Equal(discloses, LessonDisclosure.For(new LessonFacts([], [new LessonVisual(type, new Dictionary<string, int> { ["a"] = a, ["b"] = b, ["c"] = c })]), Question(2, 3, 4)).Discloses);

    [Theory]
    [InlineData("2\\frac{3}{4} = \\frac{11}{4}", true)]
    [InlineData("\\frac{11}{4} = 2\\frac{3}{4}", true)]
    [InlineData("2 3/4 = 11/4", true)]
    [InlineData("2 3 / 4 = 11 / 4", true)] // spaces round the slash (PR 154 review)
    [InlineData("2 \\frac{3}{4} = \\frac{8}{4} + \\frac{3}{4} = \\frac{11}{4}", true)]
    [InlineData("2\\frac{3}{4} = \\frac{22}{8}", true)] // any equal fraction is a right answer
    [InlineData("2\\frac{6}{8} = \\frac{11}{4}", true)]
    [InlineData("11 : 4 = 2\\frac{3}{4}", true)]
    [InlineData("(2\\frac{3}{4}) = (\\frac{11}{4})", true)]
    [InlineData("2 + \\frac{3}{4} = \\frac{11}{4}", true)]
    [InlineData("\\frac{3}{4} + 2 = \\frac{11}{4}", true)]
    [InlineData("1 + 1 + \\frac{3}{4} = \\frac{11}{4}", true)]
    [InlineData("\\frac{8}{4} + \\frac{3}{4} = \\frac{11}{4}", true)]
    [InlineData("\\frac{4}{4} + \\frac{4}{4} + \\frac{3}{4} = \\frac{11}{4}", true)]
    [InlineData("\\frac{2 \\cdot 4 + 3}{4} = \\frac{11}{4}", true)]
    [InlineData("\\frac{8 + 3}{4} = \\frac{11}{4}", true)]
    [InlineData("(2 \\cdot 4 + 3) : 4 = 11/4", true)]
    [InlineData("(2 + 3/4) = 11/4", true)] // brackets that change nothing (PR 153 review)
    [InlineData("\\left(2 + \\frac{3}{4}\\right) = \\frac{11}{4}", true)]
    [InlineData("(\\frac{8}{4}) + (\\frac{3}{4}) = \\frac{11}{4}", true)]
    [InlineData("\\frac{(2 \\cdot 4) + 3}{4} = \\frac{11}{4}", true)]
    [InlineData("((2 \\cdot 4) + 3) / 4 = 11/4", true)]
    [InlineData("2\\frac{3}{4} = 2 + \\frac{3}{4}", false)] // not one fraction
    [InlineData("2\\frac{3}{4} = \\frac{2 \\cdot 4 + 3}{4}", false)] // not worked out
    [InlineData("2\\frac{3}{4} = 2\\frac{6}{8}", false)]
    [InlineData("2\\frac{3}{4} = 2,75", false)]
    [InlineData("2\\frac{3}{4} = \\frac{5}{4}", false)] // a slip
    [InlineData("\\frac{11}{4} = \\frac{22}{8}", false)] // no mixed number
    [InlineData("2\\frac{1}{4} = \\frac{9}{4}", false)]
    [InlineData("2\\frac{3}{4}", false)]
    public void The_mixed_number_and_a_fraction_written_equal_show_it(string written, bool discloses) =>
        Assert.Equal(discloses, LessonDisclosure.For(new LessonFacts([new LessonExpression(written)], []), Question(2, 3, 4)).Discloses);

    [Fact]
    public void The_check_asks_nothing_the_lesson_has_answered()
    {
        foreach (var lang in new[] { "nb", "en" })
        {
            var facts = Catalog.Translation("mixed-numbers-as-fractions", lang).Facts;
            Assert.Empty(Catalog.Checks["numbers.mixed-numbers-as-fractions.check@1"].Questions
                .Select(q => Resolver.Resolve(new InstanceIdentity(q.Definition, q.Version, Seed.Parse(q.Seed!))))
                .Where(question => LessonDisclosure.For(facts, question).Discloses)
                .Select(question => question.Prompt));
            Assert.All(new[] { (1, 2, 3), (2, 3, 4), (3, 5, 8) }, q => Assert.Equal(DisclosureSource.Expression, LessonDisclosure.For(facts, Question(q.Item1, q.Item2, q.Item3)).Where));
            Assert.All(new[] { (1, 2, 3), (2, 3, 4) }, q => Assert.Equal(DisclosureSource.Visual, LessonDisclosure.For(facts with { Expressions = [] }, Question(q.Item1, q.Item2, q.Item3)).Where));
            // What it leaves to try stays unanswered, and each could be asked.
            Assert.All(new[] { (1, 4, 5), (3, 1, 2), (4, 2, 7) }, q =>
            {
                Assert.True(MixedFraction.Supports(q.Item1, q.Item2, q.Item3));
                Assert.False(LessonDisclosure.For(facts, Question(q.Item1, q.Item2, q.Item3)).Discloses);
            });
        }
    }

    // The loader (FR-002).

    private static ContentCatalog LoadFixed(int a, int b, int c, string answer)
    {
        using var temp = new TempContent();
        temp.CopyRepositoryContent();
        temp.Rewrite("exercises/numbers/mixed-fraction-small.json", text =>
        {
            var definition = System.Text.Json.Nodes.JsonNode.Parse(text)!.AsObject();
            definition.Remove("generator");
            definition["source"] = "fixed";
            definition["instance"] = System.Text.Json.Nodes.JsonNode.Parse($$"""{ "prompt": { "a": {{a}}, "b": {{b}}, "c": {{c}} }, "validation": { "answer": "{{answer}}" } }""");
            return definition.ToJsonString();
        });
        // The check asks this family by seed, and a fixed question has none.
        temp.Rewrite("checks/numbers/mixed-numbers-as-fractions.json", text =>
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
        var question = new InstanceResolver(LoadFixed(2, 3, 4, "11/4"), GeneratorRegistry.Default(), ValidatorRegistry.Default()).Resolve(new InstanceIdentity(Families[0], 1, null));
        Assert.Equal("2\u00a03/4 = ?", question.Prompt);
        Assert.Equal("mixed.correct", Judge(question, "11/4").Code);
    }

    [Theory]
    [InlineData(2, 2, 4, "10/4")]
    [InlineData(6, 3, 4, "27/4")]
    public void A_fixed_question_the_working_cannot_show_fails_fast(int a, int b, int c, string answer) =>
        Assert.Contains("a fixed question on a mixed number as a fraction needs", Assert.Throws<ContentLoadException>(() => LoadFixed(a, b, c, answer)).Message, StringComparison.Ordinal);
}
