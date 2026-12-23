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
/// A fraction divided by a whole number (specs/074): the generator, judging an answer, the rectangle in the working, and when a
/// lesson shows the answer. The question is <c>a/b : c</c>.
/// </summary>
public sealed class FractionShareTests
{
    private static readonly ContentCatalog Catalog = ContentLoader.Load(RepositoryContent.Root);
    private static readonly InstanceResolver Resolver = new(Catalog, GeneratorRegistry.Default(), ValidatorRegistry.Default());
    private static readonly string[] Families = ["numbers.dividing-fractions-by-whole-numbers.fraction-share-small", "numbers.dividing-fractions-by-whole-numbers.fraction-share-medium", "numbers.dividing-fractions-by-whole-numbers.fraction-share-large"];

    private static Instance Question(int a, int b, int c) => new(
        new InstanceIdentity("numbers.test", 1, null),
        "numbers.dividing-fractions-by-whole-numbers",
        a,
        b,
        new RepresentationRoles(["shared-grid"], ["shared-grid"]),
        null,
        new NamedVersion("fraction-share-answer", 1),
        QuestionForms.FractionShare,
        c);

    /// <summary>One for the class: the test of every family asks it thousands of times.</summary>
    private static readonly IAnswerValidator Validator = ValidatorRegistry.Default().Get(new NamedVersion("fraction-share-answer", 1));

    private static ValidationResult Judge(Instance question, string text) => Validator.Validate(question, Validator.Read(text));

    private static IReadOnlyList<StepModel> Steps(Instance question) => StepModels.For(question, "shared-grid", StepKind.Help);

    private static List<(int A, int B, int C)> Pool(string id) =>
        SignedGenerator.FractionShare().EnumerateOperands(Catalog.Definitions[$"{id}@1"]).Select(q => (q.A, q.B, q.C ?? 0)).ToList();

    // The generator (FR-001, FR-002, FR-006).

    [Theory]
    [InlineData("numbers.dividing-fractions-by-whole-numbers.fraction-share-small", 21, false)]
    [InlineData("numbers.dividing-fractions-by-whole-numbers.fraction-share-medium", 35, true)]
    [InlineData("numbers.dividing-fractions-by-whole-numbers.fraction-share-large", 64, true)]
    public void Each_family_has_its_questions(string id, int size, bool cuts)
    {
        var questions = Pool(id);
        Assert.Equal((size, size), (questions.Count, questions.Distinct().Count()));
        Assert.All(questions, q => Assert.True(FractionShare.Supports(q.A, q.B, q.C)));
        Assert.All(questions, q => Assert.Equal(cuts, FractionShare.Cuts(q.A, q.C)));
        Assert.All(questions, q => Assert.Equal(id == Families[1], q.A == 1));
    }

    [Theory]
    [InlineData(3, 4, 2, true)]
    [InlineData(6, 7, 3, true)]
    [InlineData(9, 10, 5, true)]
    [InlineData(1, 2, 3, true)]
    [InlineData(1, 2, 2, false)] // 2 + 2 is 2 · 2
    [InlineData(4, 5, 2, false)] // 4 − 2 is 4 : 2
    [InlineData(2, 4, 3, false)] // not in lowest terms
    [InlineData(4, 4, 3, false)]
    [InlineData(5, 4, 3, false)]
    [InlineData(0, 4, 3, false)]
    [InlineData(-1, 4, 3, false)]
    [InlineData(3, 4, 1, false)]
    [InlineData(3, 4, 6, false)]
    [InlineData(3, 4, 0, false)]
    [InlineData(3, 11, 2, false)]
    [InlineData(int.MinValue, int.MinValue, int.MinValue, false)]
    [InlineData(int.MaxValue, int.MaxValue, int.MaxValue, false)]
    public void Only_divisions_the_rectangle_can_show_are_asked(int a, int b, int c, bool supported) => Assert.Equal(supported, FractionShare.Supports(a, b, c));

    [Fact]
    public void The_prompt_writes_the_division() => Assert.Equal("3/4 : 2 = ?", Question(3, 4, 2).Prompt);

    // Judging (FR-001).

    [Theory]
    [InlineData(3, 4, 2, "3/8", "fshare.correct")]
    [InlineData(3, 4, 2, "6/16", "fshare.correct")]
    [InlineData(3, 4, 2, "3", "fshare.count")]
    [InlineData(3, 4, 2, "3/1", "fshare.count")]
    [InlineData(3, 4, 2, "6/4", "fshare.multiplied")]
    [InlineData(3, 4, 2, "3/2", "fshare.multiplied")]
    [InlineData(3, 4, 2, "6/8", "fshare.same")]
    [InlineData(3, 4, 2, "3/4", "fshare.same")]
    [InlineData(3, 4, 2, "1/4", "fshare.subtracted")]
    [InlineData(2, 3, 2, "0/3", "fshare.subtracted")] // nothing left, or less than nothing (PR 157 review)
    [InlineData(2, 3, 4, "-2/3", "fshare.subtracted")]
    [InlineData(1, 5, 3, "-2/5", "fshare.subtracted")]
    [InlineData(2, 3, 2, "0", "fshare.generic")]
    [InlineData(3, 4, 2, "3/6", "fshare.added")]
    [InlineData(3, 4, 2, "1/2", "fshare.generic")] // as much as 3/6, but not the numbers that slip gives
    [InlineData(3, 4, 2, "8/3", "fshare.flipped")]
    [InlineData(3, 4, 2, "5/8", "fshare.generic")]
    [InlineData(3, 4, 2, "-3/8", "fshare.generic")]
    [InlineData(3, 4, 2, "2147483647/2147483647", "fshare.generic")]
    [InlineData(6, 7, 3, "2/7", "fshare.correct")]
    [InlineData(6, 7, 3, "6/21", "fshare.correct")] // the denominator can always be multiplied
    [InlineData(6, 7, 3, "2", "fshare.count")]
    [InlineData(6, 7, 3, "3/7", "fshare.subtracted")]
    [InlineData(6, 7, 3, "7/2", "fshare.flipped")]
    [InlineData(2, 5, 4, "1/10", "fshare.correct")]
    [InlineData(1, 6, 2, "12", "fshare.flipped")] // and with a denominator
    [InlineData(1, 6, 2, "12/1", "fshare.flipped")]
    [InlineData(3, 4, 4, "3", "fshare.count")] // and 3/4 · 4
    [InlineData(3, 4, 4, "12/4", "fshare.multiplied")]
    public void An_answer_is_named(int a, int b, int c, string text, string code)
    {
        var result = Judge(Question(a, b, c), text);
        Assert.Equal(code, result.Code);
        Assert.Equal(code == "fshare.correct", result.Values.ContainsKey("x"));
    }

    [Theory]
    [InlineData("1,5/4")]
    [InlineData("0,375")]
    public void Only_a_fraction_of_whole_numbers_can_be_read(string text) => Assert.Equal("invalid.notAFraction", Judge(Question(3, 4, 2), text).Code);

    [Fact]
    public void Every_registered_code_is_given()
    {
        var emitted = Catalog.Validators["fraction-share-answer@1"].Emits.ToList();
        Assert.Equal(FeedbackCodes.FractionShareMisconceptions, emitted);
        Assert.Equal(emitted, new[] { "3", "6/4", "6/8", "1/4", "3/6", "8/3", "5/8" }.Select(text => Judge(Question(3, 4, 2), text).Code));
    }

    [Fact]
    public void Each_family_declares_the_codes_it_can_give()
    {
        foreach (var id in Families)
        {
            var given = Pool(id).SelectMany(q => Enumerable.Range(-4, 55).SelectMany(n => new[] { $"{n}", $"{n}/{q.B}", $"{n}/{q.B + q.C}", $"{q.B * q.C}/{Math.Max(n, 1)}" })
                .Select(text => Judge(Question(q.A, q.B, q.C), text).Code)).Where(code => code != "fshare.correct").ToHashSet();
            Assert.Equal(Catalog.Definitions[$"{id}@1"].MisconceptionCodes.Order(), given.Order());
        }
    }

    [Fact]
    public void No_slip_is_ever_the_right_answer()
    {
        // The usual slips, by the numbers they give: a question that one of them answers by chance is not asked.
        Assert.All(Families.SelectMany(Pool), q => Assert.All(
            new[] { $"{q.A}", $"{q.A * q.C}/{q.B}", $"{q.A * q.C}/{q.B * q.C}", $"{q.A - q.C}/{q.B}", $"{q.A}/{q.B + q.C}", $"{q.B * q.C}/{q.A}" },
            slip => Assert.NotEqual("fshare.correct", Judge(Question(q.A, q.B, q.C), slip).Code)));
    }

    [Fact]
    public void The_answer_is_given_as_the_help_writes_it()
    {
        Assert.Equal((ResponseArtifact.Fraction, 3, 8), (Validator.AnswerKind, Validator.ExpectedAnswer(Question(3, 4, 2)), Validator.ExpectedDenominator(Question(3, 4, 2))));
        Assert.Equal((2, 7), (Validator.ExpectedAnswer(Question(6, 7, 3)), Validator.ExpectedDenominator(Question(6, 7, 3))));
    }

    // The working (FR-003).

    [Fact]
    public void Parts_that_can_be_shared_are_shared_as_they_are()
    {
        var steps = Steps(Question(6, 7, 3));
        Assert.Equal(["explain.fractionShare.start", "explain.fractionShare.share", "explain.fractionShare.solvedShared"], steps.Select(s => s.Text.Code));
        Assert.Equal([false, false, true], steps.Select(s => s.Reveals));
        Assert.All(steps, s => Assert.Equal((7, 6, 3), ((int)s.Visual["columns"], (int)s.Visual["shaded"], (int)s.Visual["shares"])));
        Assert.Equal(["columns", "shaded", "shares"], steps[0].Visual.Keys.Order());
        Assert.Equal(["columns", "group", "shaded", "shares"], steps[1].Visual.Keys.Order());
        Assert.Equal((2, 2, "2/7", false), ((int)steps[2].Visual["group"], (int)steps[2].Visual["taken"], (string)steps[2].Visual["x"], steps[2].Visual.ContainsKey("lowest")));
    }

    [Fact]
    public void Parts_that_cannot_be_shared_are_cut_first()
    {
        var steps = Steps(Question(3, 4, 2));
        Assert.Equal(["explain.fractionShare.start", "explain.fractionShare.cut", "explain.fractionShare.solved"], steps.Select(s => s.Text.Code));
        Assert.Equal([false, false, true], steps.Select(s => s.Reveals));
        Assert.Equal(["all", "columns", "shaded", "shares"], steps[1].Visual.Keys.Order());
        Assert.Equal((8, 3, "3/8", false), ((int)steps[2].Visual["all"], (int)steps[2].Visual["taken"], (string)steps[2].Visual["x"], steps[2].Visual.ContainsKey("lowest")));
        var last = Steps(Question(2, 5, 4))[^1];
        Assert.Equal(("explain.fractionShare.solvedLowest", "2/20", "1/10", "1/10"), (last.Text.Code, (string)last.Visual["x"], (string)last.Visual["lowest"], (string)last.Text.Values["y"]));
    }

    [Fact]
    public void Every_question_has_help_whose_last_step_alone_is_right()
    {
        foreach (var (a, b, c) in Families.SelectMany(Pool))
        {
            var question = Question(a, b, c);
            var steps = Steps(question);
            Assert.All(steps, s => Assert.Contains(s.Text.Code, StepModels.TextCodes));
            Assert.All(new[] { "x", "lowest" }.Where(steps[^1].Visual.ContainsKey), key => Assert.Equal("fshare.correct", Judge(question, (string)steps[^1].Visual[key]).Code));
            Assert.All(steps.Take(2).SelectMany(s => s.Text.Values.Values.Concat(s.Visual.Values)), value => Assert.NotEqual("fshare.correct", Judge(question, $"{value}").Code));
        }
    }

    [Fact]
    public void Numbers_the_working_cannot_show_are_refused()
    {
        Assert.Throws<UnsupportedStepsException>(() => Steps(Question(2, 4, 3)));
        Assert.Throws<UnsupportedStepsException>(() => Steps(Question(3, 4, 6)));
        Assert.Throws<UnsupportedStepsException>(() => Steps(Question(3, 4, 2) with { C = null }));
    }

    // Lessons (FR-004).

    private static LessonVisual Visual(string type, params int[] numbers) =>
        new(type, numbers.Select((n, i) => ("abcd"[i].ToString(), n)).ToDictionary(p => p.Item1, p => p.n));

    private static bool Shows(Instance question, string type, params int[] numbers) => LessonDisclosure.For(new LessonFacts([], [Visual(type, numbers)]), question).Discloses;

    [Theory]
    [InlineData(QuestionForms.FractionShare, true, 3, 4, 2)]
    [InlineData(QuestionForms.FractionShare, false, 3, 4, 5)]
    [InlineData(QuestionForms.FractionShare, false, 1, 4, 2)]
    [InlineData(QuestionForms.FractionTimes, true, 2, 3, 8)] // 2 · 3/8 = 6/8 = 3/4
    [InlineData(QuestionForms.FractionTimes, false, 2, 3, 7)]
    [InlineData(QuestionForms.FractionProduct, true, 3, 4, 1, 2)] // half of it
    [InlineData(QuestionForms.FractionProduct, true, 1, 2, 3, 4)]
    [InlineData(QuestionForms.FractionProduct, false, 3, 4, 1, 3)]
    [InlineData(QuestionForms.FractionQuotient, false, 3, 4, 1, 2)] // how many halves, which is 3/4 · 2
    public void A_visual_of_the_same_division_shows_the_answer(string type, bool discloses, params int[] numbers) =>
        Assert.Equal(discloses, Shows(Question(3, 4, 2), type, numbers));

    private static Instance Other(string form, int a, int b, int? c, int? d = null) => new(
        new InstanceIdentity("numbers.test", 1, null), "numbers.test", a, b, new RepresentationRoles([], []), null, new NamedVersion("integer-answer", 1), form, c) { D = d };

    [Theory]
    [InlineData(QuestionForms.Times, 4, 2, 0, 0, true)] // 4 · 2 = 8 parts in all
    [InlineData(QuestionForms.Times, 2, 4, 0, 0, true)]
    [InlineData(QuestionForms.Times, 3, 2, 0, 0, false)]
    [InlineData(QuestionForms.Quotient, 8, 2, 0, 0, true)]
    [InlineData(QuestionForms.Quotient, 8, 4, 0, 0, true)]
    [InlineData(QuestionForms.Quotient, 6, 2, 0, 0, false)]
    [InlineData(QuestionForms.FractionTimes, 2, 3, 8, 0, true)] // the shares put together again
    [InlineData(QuestionForms.FractionTimes, 3, 3, 8, 0, false)]
    [InlineData(QuestionForms.FractionProduct, 3, 4, 1, 2, true)]
    [InlineData(QuestionForms.FractionProduct, 1, 2, 3, 4, true)]
    [InlineData(QuestionForms.FractionProduct, 3, 4, 1, 3, false)]
    public void Its_visual_shows_what_else_it_works_out(string form, int a, int b, int c, int d, bool discloses) =>
        Assert.Equal(discloses, Shows(Other(form, a, b, c == 0 ? null : c, d == 0 ? null : d), QuestionForms.FractionShare, 3, 4, 2));

    [Fact]
    public void Its_visual_shows_the_parts_shared_and_the_quotient_in_lowest_terms_too()
    {
        Assert.Equal((true, true, true, false), (Shows(Other(QuestionForms.Quotient, 6, 3, null), QuestionForms.FractionShare, 6, 7, 3), Shows(Other(QuestionForms.Quotient, 6, 2, null), QuestionForms.FractionShare, 6, 7, 3),
            Shows(Other(QuestionForms.Times, 2, 3, null), QuestionForms.FractionShare, 6, 7, 3), Shows(Other(QuestionForms.Times, 7, 3, null), QuestionForms.FractionShare, 6, 7, 3)));
        // The last step writes 2/20 = 1/10.
        Assert.Equal((true, false), (Shows(Other(QuestionForms.SimplifyFraction, 2, 20, null), QuestionForms.FractionShare, 2, 5, 4), Shows(Other(QuestionForms.SimplifyFraction, 4, 20, null), QuestionForms.FractionShare, 2, 5, 4)));
        Assert.Equal((true, false), (Shows(Other(QuestionForms.EqualFraction, 2, 20, 10), QuestionForms.FractionShare, 2, 5, 4), Shows(Other(QuestionForms.EqualFraction, 2, 20, 30), QuestionForms.FractionShare, 2, 5, 4)));
    }

    private static bool Writes(string written, Instance question) => LessonDisclosure.For(new LessonFacts([new LessonExpression(written)], []), question).Discloses;

    [Theory]
    [InlineData("\\frac{3}{4} : 2 = \\frac{3}{8}", true)]
    [InlineData("\\frac{3}{4} ÷ 2 = \\frac{3}{8}", true)]
    [InlineData("\\frac{3}{4} \\div 2 = \\frac{3}{8}", true)]
    [InlineData("\\frac{3}{8} = \\frac{3}{4} : 2", true)]
    [InlineData("3/4 : 2 = 3/8", true)]
    [InlineData("3 / 4 : 2 = 3 / 8", true)]
    [InlineData("\\left(\\frac{3}{4}\\right) : (2) = (\\frac{3}{8})", true)]
    [InlineData("(\\frac{3}{4} : 2) = \\frac{3}{8}", true)]
    [InlineData("\\frac{3}{4} : \\frac{2}{1} = \\frac{3}{8}", true)]
    [InlineData("\\frac{\\frac{3}{4}}{2} = \\frac{3}{8}", true)]
    [InlineData("(3/4)/2 = 3/8", true)] // with a slash (PR 157 review)
    [InlineData("\\frac{3}{4}/2 = \\frac{3}{8}", true)]
    [InlineData("(6/8)/2 = 3/8", true)]
    [InlineData("\\frac{\\frac{6}{8}}{2} = \\frac{3}{8}", true)]
    [InlineData("(3/4)/3 = 1/4", false)]
    [InlineData("\\frac{3}{4} : 2 = \\frac{6}{16}", true)] // any equal fraction is a right answer
    [InlineData("\\frac{3}{4} : 2 = 0,375", true)]
    [InlineData("\\frac{6}{8} : 2 = \\frac{3}{8}", true)] // the same fraction, written another way
    [InlineData("\\frac{3}{4} \\cdot \\frac{1}{2} = \\frac{3}{8}", true)]
    [InlineData("\\frac{1}{2} \\cdot \\frac{3}{4} = \\frac{3}{8}", true)]
    [InlineData("\\frac{3}{4 \\cdot 2} = \\frac{3}{8}", true)]
    [InlineData("3/(4 \\cdot 2) = 3/8", true)]
    [InlineData("2 \\cdot \\frac{3}{8} = \\frac{3}{4}", true)] // the shares put together again
    [InlineData("\\frac{3}{8} \\cdot 2 = \\frac{6}{8}", true)]
    [InlineData("\\frac{3}{8} + \\frac{3}{8} = \\frac{3}{4}", true)]
    [InlineData("\\frac{3}{4} : 2 = \\frac{3}{4 \\cdot 2}", false)] // not worked out
    [InlineData("\\frac{3}{4} : 2 = \\frac{6}{4}", false)] // a slip
    [InlineData("\\frac{3}{4} : 3 = \\frac{1}{4}", false)]
    [InlineData("\\frac{1}{4} : 2 = \\frac{1}{8}", false)]
    [InlineData("3 \\cdot \\frac{3}{8} = \\frac{9}{8}", false)]
    [InlineData("\\frac{6}{16} = \\frac{3}{8}", false)] // no division
    [InlineData("\\frac{3}{4} : 2", false)]
    public void The_division_and_its_answer_written_equal_show_it(string written, bool discloses) => Assert.Equal(discloses, Writes(written, Question(3, 4, 2)));

    [Theory]
    [InlineData("\\frac{6 : 3}{7} = \\frac{2}{7}", true)]
    [InlineData("(6 : 3)/7 = 2/7", true)]
    [InlineData("\\frac{6}{7} : 3 = \\frac{6}{21}", true)]
    [InlineData("6 : 3 = 2", false)]
    public void The_numerator_divided_shows_it_too(string written, bool discloses) => Assert.Equal(discloses, Writes(written, Question(6, 7, 3)));

    [Theory]
    [InlineData(3, 2, 7, true)]
    [InlineData(2, 2, 7, false)]
    [InlineData(3, 2, 9, false)]
    public void The_division_written_shows_the_multiplication_that_undoes_it(int a, int b, int c, bool discloses) =>
        Assert.Equal(discloses, Writes("\\frac{6}{7} : 3 = \\frac{2}{7}", Other(QuestionForms.FractionTimes, a, b, c)));

    [Fact]
    public void The_check_asks_nothing_the_lesson_has_answered()
    {
        foreach (var lang in new[] { "nb", "en" })
        {
            var facts = Catalog.Translation("dividing-fractions-by-whole-numbers", lang).Facts;
            Assert.Empty(Catalog.Checks["numbers.dividing-fractions-by-whole-numbers.check@1"].Questions
                .Select(q => Resolver.Resolve(new InstanceIdentity(q.Definition, q.Version, Seed.Parse(q.Seed!))))
                .Where(question => LessonDisclosure.For(facts, question).Discloses)
                .Select(question => question.Prompt));
            Assert.All(new[] { (6, 7, 3), (3, 4, 2), (2, 5, 4) }, q => Assert.Equal(DisclosureSource.Expression, LessonDisclosure.For(facts, Question(q.Item1, q.Item2, q.Item3)).Where));
            Assert.All(new[] { (6, 7, 3), (3, 4, 2) }, q => Assert.Equal(DisclosureSource.Visual, LessonDisclosure.For(facts with { Expressions = [] }, Question(q.Item1, q.Item2, q.Item3)).Where));
            // What it leaves to try stays unanswered, and each could be asked.
            Assert.All(new[] { (8, 9, 4), (1, 5, 3), (5, 6, 2) }, q =>
            {
                Assert.True(FractionShare.Supports(q.Item1, q.Item2, q.Item3));
                Assert.False(LessonDisclosure.For(facts, Question(q.Item1, q.Item2, q.Item3)).Discloses);
            });
        }
    }

    // The loader (FR-002).

    private static ContentCatalog LoadFixed(int a, int b, int c, string answer)
    {
        using var temp = new TempContent();
        temp.CopyRepositoryContent();
        temp.Rewrite("exercises/numbers/fraction-share-small.json", text =>
        {
            var definition = System.Text.Json.Nodes.JsonNode.Parse(text)!.AsObject();
            definition.Remove("generator");
            definition["source"] = "fixed";
            definition["instance"] = System.Text.Json.Nodes.JsonNode.Parse($$"""{ "prompt": { "a": {{a}}, "b": {{b}}, "c": {{c}} }, "validation": { "answer": "{{answer}}" } }""");
            return definition.ToJsonString();
        });
        // The check asks this family by seed, and a fixed question has none.
        temp.Rewrite("checks/numbers/dividing-fractions-by-whole-numbers.json", text =>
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
        var question = new InstanceResolver(LoadFixed(3, 4, 2, "3/8"), GeneratorRegistry.Default(), ValidatorRegistry.Default()).Resolve(new InstanceIdentity(Families[0], 1, null));
        Assert.Equal("3/4 : 2 = ?", question.Prompt);
        Assert.Equal("fshare.correct", Judge(question, "3/8").Code);
    }

    [Theory]
    [InlineData(1, 2, 2, "1/4")]
    [InlineData(3, 4, 6, "3/24")]
    public void A_fixed_question_the_working_cannot_show_fails_fast(int a, int b, int c, string answer) =>
        Assert.Contains("a fixed question on a fraction divided by a whole number needs", Assert.Throws<ContentLoadException>(() => LoadFixed(a, b, c, answer)).Message, StringComparison.Ordinal);
}
