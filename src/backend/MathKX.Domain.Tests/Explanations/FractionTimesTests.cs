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
/// A whole number times a fraction (specs/073): the generator, judging an answer, the bars in the working, and when a lesson shows
/// the answer. The question is <c>a · b/c</c>.
/// </summary>
public sealed class FractionTimesTests
{
    private static readonly ContentCatalog Catalog = ContentLoader.Load(RepositoryContent.Root);
    private static readonly InstanceResolver Resolver = new(Catalog, GeneratorRegistry.Default(), ValidatorRegistry.Default());
    private static readonly string[] Families = ["numbers.fractions-times-whole-numbers.fraction-times-small", "numbers.fractions-times-whole-numbers.fraction-times-medium", "numbers.fractions-times-whole-numbers.fraction-times-large"];

    private static Instance Question(int a, int b, int c) => new(
        new InstanceIdentity("numbers.test", 1, null),
        "numbers.fractions-times-whole-numbers",
        a,
        b,
        new RepresentationRoles(["repeated-bars"], ["repeated-bars"]),
        null,
        new NamedVersion("fraction-times-answer", 1),
        QuestionForms.FractionTimes,
        c);

    /// <summary>One for the class: the test of every family asks it thousands of times.</summary>
    private static readonly IAnswerValidator Validator = ValidatorRegistry.Default().Get(new NamedVersion("fraction-times-answer", 1));

    private static ValidationResult Judge(Instance question, string text) => Validator.Validate(question, Validator.Read(text));

    private static IReadOnlyList<StepModel> Steps(Instance question) => StepModels.For(question, "repeated-bars", StepKind.Help);

    private static List<(int A, int B, int C)> Pool(string id) =>
        SignedGenerator.FractionTimes().EnumerateOperands(Catalog.Definitions[$"{id}@1"]).Select(q => (q.A, q.B, q.C ?? 0)).ToList();

    // The generator (FR-001, FR-002, FR-006).

    [Theory]
    [InlineData("numbers.fractions-times-whole-numbers.fraction-times-small", 37, 2, 6, 1, 1)]
    [InlineData("numbers.fractions-times-whole-numbers.fraction-times-medium", 39, 2, 3, 2, 9)]
    [InlineData("numbers.fractions-times-whole-numbers.fraction-times-large", 60, 4, 6, 2, 9)]
    public void Each_family_has_its_questions(string id, int size, int fewest, int most, int lowTop, int highTop)
    {
        var questions = Pool(id);
        Assert.Equal((size, size), (questions.Count, questions.Distinct().Count()));
        Assert.All(questions, q => Assert.True(FractionTimes.Supports(q.A, q.B, q.C)));
        Assert.All(questions, q => Assert.InRange(q.A, fewest, most));
        Assert.All(questions, q => Assert.InRange(q.B, lowTop, highTop));
    }

    [Theory]
    [InlineData(2, 1, 3, true)]
    [InlineData(6, 9, 10, true)]
    [InlineData(5, 1, 2, true)]
    [InlineData(3, 2, 3, false)] // 2, a whole number
    [InlineData(4, 1, 2, false)]
    [InlineData(2, 2, 5, false)] // 2 + 2 is 2 · 2
    [InlineData(3, 2, 4, false)] // not in lowest terms
    [InlineData(3, 4, 4, false)]
    [InlineData(3, 5, 4, false)]
    [InlineData(3, 0, 4, false)]
    [InlineData(1, 3, 4, false)]
    [InlineData(7, 3, 4, false)]
    [InlineData(3, 1, 11, false)]
    [InlineData(3, 1, 0, false)]
    [InlineData(int.MinValue, int.MinValue, int.MinValue, false)]
    [InlineData(int.MaxValue, int.MaxValue, int.MaxValue, false)]
    public void Only_products_the_bars_can_show_are_asked(int a, int b, int c, bool supported) => Assert.Equal(supported, FractionTimes.Supports(a, b, c));

    [Fact]
    public void The_prompt_writes_the_product() => Assert.Equal("3 · 2/5 = ?", Question(3, 2, 5).Prompt);

    // Judging (FR-001).

    [Theory]
    [InlineData(3, 2, 5, "6/5", "ftimes.correct")]
    [InlineData(3, 2, 5, "12/10", "ftimes.correct")]
    [InlineData(4, 3, 8, "3/2", "ftimes.correct")]
    [InlineData(3, 2, 5, "6", "ftimes.count")]
    [InlineData(3, 2, 5, "1", "ftimes.generic")]
    [InlineData(3, 2, 5, "6/15", "ftimes.both")]
    [InlineData(3, 2, 5, "2/5", "ftimes.both")]
    [InlineData(3, 2, 5, "2/15", "ftimes.denominator")]
    [InlineData(3, 2, 5, "5/5", "ftimes.added")]
    [InlineData(3, 2, 5, "17/5", "ftimes.sum")]
    [InlineData(3, 2, 5, "5/6", "ftimes.flipped")]
    [InlineData(3, 2, 5, "7/5", "ftimes.generic")]
    [InlineData(3, 2, 5, "-6/5", "ftimes.generic")]
    [InlineData(3, 2, 5, "2147483647/2147483647", "ftimes.generic")]
    [InlineData(2, 1, 6, "3/1", "ftimes.flipped")] // 1/3 upside down, with a denominator or without (PR 156 review)
    [InlineData(2, 1, 6, "3", "ftimes.flipped")]
    [InlineData(2, 1, 6, "2", "ftimes.count")]
    [InlineData(5, 1, 7, "5/35", "ftimes.both")]
    [InlineData(5, 1, 7, "1/35", "ftimes.denominator")]
    [InlineData(5, 1, 7, "6/7", "ftimes.added")]
    public void An_answer_is_named(int a, int b, int c, string text, string code)
    {
        var result = Judge(Question(a, b, c), text);
        Assert.Equal(code, result.Code);
        Assert.Equal(code == "ftimes.correct", result.Values.ContainsKey("x"));
    }

    [Theory]
    [InlineData("1 1/5")]
    [InlineData("1,2")]
    public void Only_one_fraction_can_be_read(string text) => Assert.Equal("invalid.notAFraction", Judge(Question(3, 2, 5), text).Code);

    [Fact]
    public void Every_registered_code_is_given()
    {
        var emitted = Catalog.Validators["fraction-times-answer@1"].Emits.ToList();
        Assert.Equal(FeedbackCodes.FractionTimesMisconceptions, emitted);
        Assert.Equal(emitted, new[] { "6", "6/15", "2/15", "5/5", "17/5", "5/6", "1/2" }.Select(text => Judge(Question(3, 2, 5), text).Code));
    }

    [Fact]
    public void Each_family_declares_the_codes_it_can_give()
    {
        foreach (var id in Families)
        {
            var given = Pool(id).SelectMany(q => Enumerable.Range(1, 70).SelectMany(top => new[] { $"{top}", $"{top}/{q.C}", $"{q.C}/{top}", $"{q.B}/{top}" })
                .Select(text => Judge(Question(q.A, q.B, q.C), text).Code)).Where(code => code != "ftimes.correct").ToHashSet();
            Assert.Equal(Catalog.Definitions[$"{id}@1"].MisconceptionCodes.Order(), given.Order());
        }
    }

    [Fact]
    public void No_slip_is_ever_the_right_answer()
    {
        // The usual slips, by the numbers they give: a question that one of them answers by chance is not asked.
        Assert.All(Families.SelectMany(Pool), q => Assert.All(
            new[] { $"{q.A * q.B}", $"{q.A * q.B}/{q.A * q.C}", $"{q.B}/{q.A * q.C}", $"{q.A + q.B}/{q.C}", $"{(q.A * q.C) + q.B}/{q.C}", $"{q.C}/{q.A * q.B}" },
            slip => Assert.NotEqual("ftimes.correct", Judge(Question(q.A, q.B, q.C), slip).Code)));
    }

    [Fact]
    public void The_answer_is_given_over_the_same_denominator() =>
        Assert.Equal((ResponseArtifact.Fraction, 6, 5), (Validator.AnswerKind, Validator.ExpectedAnswer(Question(3, 2, 5)), Validator.ExpectedDenominator(Question(3, 2, 5))));

    // The working (FR-003).

    [Fact]
    public void The_working_draws_the_bars_counts_the_parts_and_names_the_product_last()
    {
        var steps = Steps(Question(3, 2, 5));
        Assert.Equal(["explain.fractionTimes.start", "explain.fractionTimes.count", "explain.fractionTimes.solved"], steps.Select(s => s.Text.Code));
        Assert.Equal([false, false, true], steps.Select(s => s.Reveals));
        Assert.All(steps, s => Assert.Equal((3, 2, 5, "3 · 2/5"), ((int)s.Visual["times"], (int)s.Visual["top"], (int)s.Visual["parts"], (string)s.Visual["product"])));
        Assert.Equal(["parts", "product", "times", "top"], steps[0].Visual.Keys.Order());
        Assert.Equal([2, 4, 6], (int[])steps[1].Visual["counts"]);
        Assert.Equal(["count", "counts", "parts", "product", "times", "top"], steps[1].Visual.Keys.Order());
        Assert.Equal((6, "6/5", false), ((int)steps[2].Visual["count"], (string)steps[2].Visual["x"], steps[2].Visual.ContainsKey("lowest")));
    }

    [Fact]
    public void A_product_that_can_be_simplified_is_given_in_lowest_terms_too()
    {
        var last = Steps(Question(4, 3, 8))[^1];
        Assert.Equal(("explain.fractionTimes.solvedLowest", "12/8", "3/2"), (last.Text.Code, (string)last.Visual["x"], (string)last.Visual["lowest"]));
        Assert.Equal(("12/8", "3/2"), ((string)last.Text.Values["x"], (string)last.Text.Values["y"]));
    }

    [Fact]
    public void Every_question_has_help_whose_last_step_alone_is_right()
    {
        foreach (var (a, b, c) in Families.SelectMany(Pool))
        {
            var question = Question(a, b, c);
            var steps = Steps(question);
            Assert.All(steps, s => Assert.Contains(s.Text.Code, StepModels.TextCodes));
            Assert.All(new[] { "x", "lowest" }.Where(steps[^1].Visual.ContainsKey), key => Assert.Equal("ftimes.correct", Judge(question, (string)steps[^1].Visual[key]).Code));
            var shown = steps.Take(2).SelectMany(s => s.Text.Values.Values.Concat(s.Visual.Values)).SelectMany(value => value is int[] many ? many.Cast<object>() : [value]);
            Assert.All(shown, value => Assert.NotEqual("ftimes.correct", Judge(question, $"{value}").Code));
        }
    }

    [Fact]
    public void Numbers_the_working_cannot_show_are_refused()
    {
        Assert.Throws<UnsupportedStepsException>(() => Steps(Question(3, 2, 3)));
        Assert.Throws<UnsupportedStepsException>(() => Steps(Question(7, 2, 5)));
        Assert.Throws<UnsupportedStepsException>(() => Steps(Question(3, 2, 5) with { C = null }));
    }

    // Lessons (FR-004).

    private static LessonVisual Visual(string type, params int[] numbers) =>
        new(type, numbers.Select((n, i) => ("abcd"[i].ToString(), n)).ToDictionary(p => p.Item1, p => p.n));

    [Theory]
    [InlineData(3, 2, 5, QuestionForms.FractionTimes, true, 3, 2, 5)]
    [InlineData(3, 2, 5, QuestionForms.FractionTimes, false, 4, 2, 5)]
    [InlineData(3, 2, 5, QuestionForms.FractionTimes, false, 3, 2, 7)]
    [InlineData(3, 2, 5, QuestionForms.MixedFraction, false, 3, 2, 5)] // 3 + 2/5
    [InlineData(2, 3, 8, QuestionForms.FractionSum, true, 3, 3, 8)] // 3/8 + 3/8
    [InlineData(2, 3, 8, QuestionForms.FractionSum, false, 3, 2, 8)]
    [InlineData(3, 1, 8, QuestionForms.FractionSum, false, 1, 1, 8)]
    public void A_visual_of_the_same_product_shows_the_answer(int a, int b, int c, string type, bool discloses, params int[] numbers) =>
        Assert.Equal(discloses, LessonDisclosure.For(new LessonFacts([], [Visual(type, numbers)]), Question(a, b, c)).Discloses);

    private static Instance Other(string form, int a, int b, int? c, string validator) => new(
        new InstanceIdentity("numbers.test", 1, null), "numbers.test", a, b, new RepresentationRoles([], []), null, new NamedVersion(validator, 1), form, c);

    [Fact]
    public void Its_visual_shows_a_doubled_fraction_and_the_product_in_lowest_terms_too()
    {
        bool Shows(Instance question, params int[] numbers) => LessonDisclosure.For(new LessonFacts([], [Visual(QuestionForms.FractionTimes, numbers)]), question).Discloses;
        var doubled = Other(QuestionForms.FractionSum, 3, 3, 8, "fraction-sum-answer");
        Assert.Equal((true, false, false), (Shows(doubled, 2, 3, 8), Shows(doubled, 3, 3, 8), Shows(Other(QuestionForms.FractionDifference, 3, 3, 8, "fraction-difference-answer"), 2, 3, 8)));
        // The last step writes 6/10 = 3/5.
        Assert.Equal((true, false), (Shows(Other(QuestionForms.SimplifyFraction, 6, 10, null, "simplify-fraction-answer"), 2, 3, 10), Shows(Other(QuestionForms.SimplifyFraction, 4, 10, null, "simplify-fraction-answer"), 2, 3, 10)));
        Assert.Equal((true, false), (Shows(Other(QuestionForms.EqualFraction, 6, 10, 5, "equal-fraction-answer"), 2, 3, 10), Shows(Other(QuestionForms.EqualFraction, 6, 10, 20, "equal-fraction-answer"), 2, 3, 10)));
    }

    [Theory]
    [InlineData(QuestionForms.Times, 4, 3, true)] // the second step counts 4 · 3 = 12 (PR 156 review)
    [InlineData(QuestionForms.Times, 3, 4, true)]
    [InlineData(QuestionForms.Times, 4, 8, false)]
    [InlineData(QuestionForms.Quotient, 12, 3, true)]
    [InlineData(QuestionForms.Quotient, 12, 4, true)]
    [InlineData(QuestionForms.Quotient, 12, 6, false)]
    public void Its_count_of_the_parts_shows_a_product_of_whole_numbers_too(string form, int a, int b, bool discloses) =>
        Assert.Equal(discloses, LessonDisclosure.For(new LessonFacts([], [Visual(QuestionForms.FractionTimes, 4, 3, 8)]), Other(form, a, b, null, "integer-answer")).Discloses);

    [Theory]
    [InlineData("3 \\cdot \\frac{2}{5} = \\frac{6}{5}", true)]
    [InlineData("\\frac{6}{5} = 3 \\cdot \\frac{2}{5}", true)]
    [InlineData("\\frac{2}{5} \\cdot 3 = \\frac{6}{5}", true)]
    [InlineData("3 \\times 2/5 = 6/5", true)]
    [InlineData("3 · 2 / 5 = 6 / 5", true)]
    [InlineData("3(\\frac{2}{5}) = \\frac{6}{5}", true)]
    [InlineData("3 \\cdot \\left(\\frac{2}{5}\\right) = (\\frac{6}{5})", true)]
    [InlineData("(3 \\cdot \\frac{2}{5}) = \\frac{6}{5}", true)]
    [InlineData("(\\frac{2}{5})(3) = \\frac{6}{5}", true)] // the whole number in brackets (PR 156 review)
    [InlineData("(3) \\cdot (\\frac{2}{5}) = \\frac{6}{5}", true)]
    [InlineData("\\frac{(3)(2)}{5} = \\frac{6}{5}", true)]
    [InlineData("\\frac{3}{1} \\cdot \\frac{2}{5} = \\frac{6}{5}", true)]
    [InlineData("\\frac{2}{5} + \\frac{2}{5} + \\frac{2}{5} = \\frac{6}{5}", true)]
    [InlineData("\\frac{3 \\cdot 2}{5} = \\frac{6}{5}", true)]
    [InlineData("\\frac{2 + 2 + 2}{5} = \\frac{6}{5}", true)]
    [InlineData("(3 \\cdot 2)/5 = 6/5", true)]
    [InlineData("(3 \\cdot 2) : 5 = 6/5", true)]
    [InlineData("3 \\cdot \\frac{2}{5} = \\frac{12}{10}", true)] // any equal fraction is a right answer
    [InlineData("3 \\cdot \\frac{2}{5} = 1\\frac{1}{5}", true)]
    [InlineData("3 \\cdot \\frac{2}{5} = 1,2", true)]
    [InlineData("3 \\cdot \\frac{2}{5} = \\frac{3 \\cdot 2}{5}", false)] // not worked out
    [InlineData("3 \\cdot \\frac{2}{5} = \\frac{6}{15}", false)] // a slip
    [InlineData("3\\frac{2}{5} = \\frac{17}{5}", false)] // the mixed number
    [InlineData("3 \\cdot \\frac{2}{7} = \\frac{6}{7}", false)]
    [InlineData("\\frac{12}{10} = \\frac{6}{5}", false)] // no product
    [InlineData("3 \\cdot \\frac{2}{5}", false)]
    public void The_product_and_its_answer_written_equal_show_it(string written, bool discloses) =>
        Assert.Equal(discloses, LessonDisclosure.For(new LessonFacts([new LessonExpression(written)], []), Question(3, 2, 5)).Discloses);

    [Fact]
    public void The_check_asks_nothing_the_lesson_has_answered()
    {
        foreach (var lang in new[] { "nb", "en" })
        {
            var facts = Catalog.Translation("fractions-times-whole-numbers", lang).Facts;
            Assert.Empty(Catalog.Checks["numbers.fractions-times-whole-numbers.check@1"].Questions
                .Select(q => Resolver.Resolve(new InstanceIdentity(q.Definition, q.Version, Seed.Parse(q.Seed!))))
                .Where(question => LessonDisclosure.For(facts, question).Discloses)
                .Select(question => question.Prompt));
            Assert.All(new[] { (3, 2, 5), (4, 3, 8), (5, 2, 7) }, q => Assert.Equal(DisclosureSource.Expression, LessonDisclosure.For(facts, Question(q.Item1, q.Item2, q.Item3)).Where));
            Assert.All(new[] { (3, 2, 5), (4, 3, 8) }, q => Assert.Equal(DisclosureSource.Visual, LessonDisclosure.For(facts with { Expressions = [] }, Question(q.Item1, q.Item2, q.Item3)).Where));
            // What it leaves to try stays unanswered, and each could be asked.
            Assert.All(new[] { (4, 1, 9), (3, 3, 7), (6, 2, 9) }, q =>
            {
                Assert.True(FractionTimes.Supports(q.Item1, q.Item2, q.Item3));
                Assert.False(LessonDisclosure.For(facts, Question(q.Item1, q.Item2, q.Item3)).Discloses);
            });
        }
    }

    // The loader (FR-002).

    private static ContentCatalog LoadFixed(int a, int b, int c, string answer)
    {
        using var temp = new TempContent();
        temp.CopyRepositoryContent();
        temp.Rewrite("exercises/numbers/fraction-times-small.json", text =>
        {
            var definition = System.Text.Json.Nodes.JsonNode.Parse(text)!.AsObject();
            definition.Remove("generator");
            definition["source"] = "fixed";
            definition["instance"] = System.Text.Json.Nodes.JsonNode.Parse($$"""{ "prompt": { "a": {{a}}, "b": {{b}}, "c": {{c}} }, "validation": { "answer": "{{answer}}" } }""");
            return definition.ToJsonString();
        });
        // The check asks this family by seed, and a fixed question has none.
        temp.Rewrite("checks/numbers/fractions-times-whole-numbers.json", text =>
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
        var question = new InstanceResolver(LoadFixed(3, 2, 5, "6/5"), GeneratorRegistry.Default(), ValidatorRegistry.Default()).Resolve(new InstanceIdentity(Families[0], 1, null));
        Assert.Equal("3 · 2/5 = ?", question.Prompt);
        Assert.Equal("ftimes.correct", Judge(question, "6/5").Code);
    }

    [Theory]
    [InlineData(3, 2, 3, "2")]
    [InlineData(7, 2, 5, "14/5")]
    public void A_fixed_question_the_working_cannot_show_fails_fast(int a, int b, int c, string answer) =>
        Assert.Contains("a fixed question on a whole number times a fraction needs", Assert.Throws<ContentLoadException>(() => LoadFixed(a, b, c, answer)).Message, StringComparison.Ordinal);
}
