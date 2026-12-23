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
/// A whole number divided by a fraction (specs/075): the generator, judging an answer, the bar in the working, and when a
/// lesson shows the answer. The question is <c>a : b/c</c>.
/// </summary>
public sealed class WholeByFractionTests
{
    private static readonly ContentCatalog Catalog = ContentLoader.Load(RepositoryContent.Root);
    private static readonly InstanceResolver Resolver = new(Catalog, GeneratorRegistry.Default(), ValidatorRegistry.Default());
    private static readonly string[] Families = ["numbers.dividing-whole-numbers-by-fractions.whole-by-fraction-small", "numbers.dividing-whole-numbers-by-fractions.whole-by-fraction-medium", "numbers.dividing-whole-numbers-by-fractions.whole-by-fraction-large"];

    private static Instance Question(int a, int b, int c) => new(
        new InstanceIdentity("numbers.test", 1, null),
        "numbers.dividing-whole-numbers-by-fractions",
        a,
        b,
        new RepresentationRoles(["fit-bar"], ["fit-bar"]),
        null,
        new NamedVersion("whole-by-fraction-answer", 1),
        QuestionForms.WholeByFraction,
        c);

    /// <summary>One for the class: the test of every family asks it thousands of times.</summary>
    private static readonly IAnswerValidator Validator = ValidatorRegistry.Default().Get(new NamedVersion("whole-by-fraction-answer", 1));

    private static ValidationResult Judge(Instance question, string text) => Validator.Validate(question, Validator.Read(text));

    private static IReadOnlyList<StepModel> Steps(Instance question) => StepModels.For(question, "fit-bar", StepKind.Help);

    private static List<(int A, int B, int C)> Pool(string id) =>
        SignedGenerator.WholeByFraction().EnumerateOperands(Catalog.Definitions[$"{id}@1"]).Select(q => (q.A, q.B, q.C ?? 0)).ToList();

    // The generator (FR-001, FR-002, FR-006).

    [Theory]
    [InlineData("numbers.dividing-whole-numbers-by-fractions.whole-by-fraction-small", 53, true)]
    [InlineData("numbers.dividing-whole-numbers-by-fractions.whole-by-fraction-medium", 13, true)]
    [InlineData("numbers.dividing-whole-numbers-by-fractions.whole-by-fraction-large", 72, false)]
    public void Each_family_has_its_questions(string id, int size, bool fits)
    {
        var questions = Pool(id);
        Assert.Equal((size, size), (questions.Count, questions.Distinct().Count()));
        Assert.All(questions, q => Assert.True(WholeByFraction.Supports(q.A, q.B, q.C)));
        Assert.All(questions, q => Assert.Equal(fits, WholeByFraction.Fits(q.A, q.B, q.C)));
        Assert.All(questions, q => Assert.Equal(id == Families[0], q.B == 1));
    }

    [Theory]
    [InlineData(2, 3, 4, true)]
    [InlineData(4, 2, 3, true)]
    [InlineData(4, 1, 10, true)] // 40 parts
    [InlineData(10, 1, 4, true)]
    [InlineData(5, 1, 9, false)] // 45 parts
    [InlineData(3, 3, 4, false)] // 4 quarters in each whole, and 4 is the answer
    [InlineData(1, 3, 4, false)]
    [InlineData(11, 1, 2, false)]
    [InlineData(2, 2, 4, false)] // not in lowest terms
    [InlineData(3, 2, 4, false)]
    [InlineData(2, 4, 4, false)]
    [InlineData(2, 5, 4, false)]
    [InlineData(2, 0, 4, false)]
    [InlineData(2, -3, 4, false)]
    [InlineData(2, 3, 11, false)]
    [InlineData(int.MinValue, int.MinValue, int.MinValue, false)]
    [InlineData(int.MaxValue, int.MaxValue, int.MaxValue, false)]
    public void Only_divisions_the_bar_can_show_are_asked(int a, int b, int c, bool supported) => Assert.Equal(supported, WholeByFraction.Supports(a, b, c));

    [Fact]
    public void The_prompt_writes_the_division() => Assert.Equal("2 : 3/4 = ?", Question(2, 3, 4).Prompt);

    // Judging (FR-001).

    [Theory]
    [InlineData(2, 3, 4, "8/3", "wfrac.correct")]
    [InlineData(2, 3, 4, "16/6", "wfrac.correct")]
    [InlineData(2, 3, 4, "8", "wfrac.parts")]
    [InlineData(2, 3, 4, "8/1", "wfrac.parts")]
    [InlineData(2, 3, 4, "6/4", "wfrac.multiplied")]
    [InlineData(2, 3, 4, "3/2", "wfrac.multiplied")]
    [InlineData(2, 3, 4, "2/3", "wfrac.numerator")]
    [InlineData(2, 3, 4, "3/8", "wfrac.flipped")]
    [InlineData(2, 3, 4, "5/4", "wfrac.subtracted")]
    [InlineData(2, 3, 4, "2", "wfrac.wholes")]
    [InlineData(2, 3, 4, "10/4", "wfrac.remainder")]
    [InlineData(2, 3, 4, "5/2", "wfrac.remainder")]
    [InlineData(2, 3, 4, "7/3", "wfrac.generic")]
    [InlineData(2, 3, 4, "-8/3", "wfrac.generic")]
    [InlineData(2, 3, 4, "2147483647/2147483647", "wfrac.generic")]
    [InlineData(4, 2, 3, "6", "wfrac.correct")]
    [InlineData(4, 2, 3, "6/1", "wfrac.correct")]
    [InlineData(4, 2, 3, "12/2", "wfrac.correct")]
    [InlineData(4, 2, 3, "12", "wfrac.parts")]
    [InlineData(4, 2, 3, "2", "wfrac.numerator")]
    [InlineData(4, 2, 3, "1/6", "wfrac.flipped")]
    [InlineData(3, 1, 4, "12", "wfrac.correct")]
    [InlineData(3, 1, 4, "3/4", "wfrac.multiplied")]
    [InlineData(3, 1, 4, "3", "wfrac.numerator")]
    [InlineData(3, 1, 4, "1/12", "wfrac.flipped")]
    [InlineData(3, 1, 4, "11/4", "wfrac.subtracted")]
    [InlineData(2, 4, 5, "5/2", "wfrac.correct")]
    public void An_answer_is_named(int a, int b, int c, string text, string code)
    {
        var result = Judge(Question(a, b, c), text);
        Assert.Equal(code, result.Code);
        Assert.Equal(code == "wfrac.correct", result.Values.ContainsKey("x"));
    }

    [Theory]
    [InlineData("1,5/4")]
    [InlineData("2,67")]
    public void Only_a_fraction_of_whole_numbers_can_be_read(string text) => Assert.Equal("invalid.notAFraction", Judge(Question(2, 3, 4), text).Code);

    [Fact]
    public void Every_registered_code_is_given()
    {
        var emitted = Catalog.Validators["whole-by-fraction-answer@1"].Emits.ToList();
        Assert.Equal(FeedbackCodes.WholeByFractionMisconceptions, emitted);
        Assert.Equal(emitted, new[] { "8", "6/4", "2/3", "3/8", "5/4", "2", "10/4", "7/3" }.Select(text => Judge(Question(2, 3, 4), text).Code));
    }

    /// <summary>The usual slips, by the numbers they give.</summary>
    private static string[] Slips((int A, int B, int C) q) =>
    [
        .. q.B > 1 ? new[] { $"{q.A * q.C}" } : [], $"{q.A * q.B}/{q.C}", $"{q.A}/{q.B}", $"{q.B}/{q.A * q.C}", $"{(q.A * q.C) - q.B}/{q.C}",
        .. q.A * q.C % q.B == 0 ? [] : new[] { $"{q.A * q.C / q.B}", $"{(q.A * q.C / q.B * q.C) + (q.A * q.C % q.B)}/{q.C}" },
    ];

    [Fact]
    public void Each_family_declares_the_codes_it_can_give()
    {
        foreach (var id in Families)
        {
            var given = Pool(id).SelectMany(q => Slips(q).Concat(Enumerable.Range(1, 50).SelectMany(n => new[] { $"{n}", $"{n}/{q.B}", $"{n}/{q.C}" }))
                .Select(text => Judge(Question(q.A, q.B, q.C), text).Code)).Where(code => code != "wfrac.correct").ToHashSet();
            Assert.Equal(Catalog.Definitions[$"{id}@1"].MisconceptionCodes.Order(), given.Order());
        }
    }

    [Fact]
    public void No_slip_is_ever_the_right_answer_or_another_slip() => Assert.All(Families.SelectMany(Pool), q =>
    {
        var codes = Slips(q).Select(slip => Judge(Question(q.A, q.B, q.C), slip).Code).ToList();
        Assert.Equal(codes.Count, codes.Distinct().Count());
        Assert.DoesNotContain("wfrac.correct", codes);
        Assert.DoesNotContain("wfrac.generic", codes);
    });

    [Fact]
    public void The_answer_is_given_as_the_help_writes_it()
    {
        Assert.Equal((ResponseArtifact.Fraction, 8, 3), (Validator.AnswerKind, Validator.ExpectedAnswer(Question(2, 3, 4)), Validator.ExpectedDenominator(Question(2, 3, 4))));
        Assert.Equal((6, 1), (Validator.ExpectedAnswer(Question(4, 2, 3)), Validator.ExpectedDenominator(Question(4, 2, 3)) ?? 1));
    }

    // The working (FR-003).

    [Fact]
    public void The_number_of_unit_fractions_is_not_given_before_the_last_step()
    {
        var steps = Steps(Question(3, 1, 4));
        Assert.Equal(["explain.wholeByFraction.start", "explain.wholeByFraction.each", "explain.wholeByFraction.solvedUnit"], steps.Select(s => s.Text.Code));
        Assert.Equal([false, false, true], steps.Select(s => s.Reveals));
        Assert.Equal(["wholes"], steps[0].Visual.Keys);
        Assert.Equal(["parts", "size", "wholes"], steps[1].Visual.Keys.Order());
        Assert.Equal((12, 12, 0, "12"), ((int)steps[2].Visual["all"], (int)steps[2].Visual["times"], (int)steps[2].Visual["rest"], (string)steps[2].Visual["x"]));
    }

    [Fact]
    public void Parts_are_counted_and_then_put_in_groups()
    {
        var even = Steps(Question(4, 2, 3));
        Assert.Equal(["explain.wholeByFraction.start", "explain.wholeByFraction.cut", "explain.wholeByFraction.solvedWhole"], even.Select(s => s.Text.Code));
        Assert.Equal((12, "6", 6, 0), ((int)even[1].Visual["all"], (string)even[2].Visual["x"], (int)even[2].Visual["times"], (int)even[2].Visual["rest"]));
        var left = Steps(Question(2, 3, 4))[^1];
        Assert.Equal(("explain.wholeByFraction.solved", "8/3", 2, 2, false), (left.Text.Code, (string)left.Visual["x"], (int)left.Visual["times"], (int)left.Visual["rest"], left.Visual.ContainsKey("lowest")));
        var last = Steps(Question(2, 4, 5))[^1];
        Assert.Equal(("explain.wholeByFraction.solvedLowest", "10/4", "5/2", "5/2"), (last.Text.Code, (string)last.Visual["x"], (string)last.Visual["lowest"], (string)last.Text.Values["y"]));
    }

    [Fact]
    public void Every_question_has_help_whose_last_step_alone_is_right()
    {
        foreach (var (a, b, c) in Families.SelectMany(Pool))
        {
            var question = Question(a, b, c);
            var steps = Steps(question);
            Assert.All(steps, s => Assert.Contains(s.Text.Code, StepModels.TextCodes));
            Assert.All(new[] { "x", "lowest" }.Where(steps[^1].Visual.ContainsKey), key => Assert.Equal("wfrac.correct", Judge(question, (string)steps[^1].Visual[key]).Code));
            Assert.All(steps.Take(2).SelectMany(s => s.Text.Values.Values.Concat(s.Visual.Values)), value => Assert.NotEqual("wfrac.correct", Judge(question, $"{value}").Code));
        }
    }

    [Fact]
    public void Numbers_the_working_cannot_show_are_refused()
    {
        Assert.Throws<UnsupportedStepsException>(() => Steps(Question(3, 2, 4)));
        Assert.Throws<UnsupportedStepsException>(() => Steps(Question(5, 1, 9)));
        Assert.Throws<UnsupportedStepsException>(() => Steps(Question(2, 3, 4) with { C = null }));
    }

    // Lessons (FR-004).

    private static LessonVisual Visual(string type, params int[] numbers) =>
        new(type, numbers.Select((n, i) => ("abcd"[i].ToString(), n)).ToDictionary(p => p.Item1, p => p.n));

    private static bool Shows(Instance question, string type, params int[] numbers) => LessonDisclosure.For(new LessonFacts([], [Visual(type, numbers)]), question).Discloses;

    [Theory]
    [InlineData(QuestionForms.WholeByFraction, true, 4, 2, 3)]
    [InlineData(QuestionForms.WholeByFraction, false, 6, 2, 3)]
    [InlineData(QuestionForms.WholeByFraction, false, 4, 1, 3)]
    [InlineData(QuestionForms.FractionOf, true, 2, 3, 6)] // 2/3 of 6 is 4
    [InlineData(QuestionForms.FractionOf, false, 2, 3, 9)]
    [InlineData(QuestionForms.FractionShare, false, 2, 3, 4)] // the other way round
    public void A_visual_of_the_same_division_shows_the_answer(string type, bool discloses, params int[] numbers) =>
        Assert.Equal(discloses, Shows(Question(4, 2, 3), type, numbers));

    private static Instance Other(string form, int a, int b, int? c) => new(
        new InstanceIdentity("numbers.test", 1, null), "numbers.test", a, b, new RepresentationRoles([], []), null, new NamedVersion("integer-answer", 1), form, c);

    [Theory]
    [InlineData(QuestionForms.Times, 4, 3, 0, true)] // 4 · 3 = 12 parts in all
    [InlineData(QuestionForms.Times, 2, 6, 0, true)] // in 6 groups of 2
    [InlineData(QuestionForms.Times, 4, 2, 0, false)]
    [InlineData(QuestionForms.Quotient, 12, 2, 0, true)]
    [InlineData(QuestionForms.Quotient, 12, 3, 0, true)]
    [InlineData(QuestionForms.Quotient, 12, 1, 0, false)]
    [InlineData(QuestionForms.FractionOf, 2, 3, 6, true)]
    [InlineData(QuestionForms.FractionOf, 1, 3, 6, false)]
    public void Its_visual_shows_what_else_it_works_out(string form, int a, int b, int c, bool discloses) =>
        Assert.Equal(discloses, Shows(Other(form, a, b, c == 0 ? null : c), QuestionForms.WholeByFraction, 4, 2, 3));

    [Fact]
    public void Its_visual_shows_the_quotient_as_a_mixed_number_and_in_lowest_terms_too()
    {
        // 2 : 3/4 is 8/3, 2 whole times and 2/3.
        Assert.Equal((true, true, false), (Shows(Other(QuestionForms.FractionMixed, 8, 3, null), QuestionForms.WholeByFraction, 2, 3, 4), Shows(Other(QuestionForms.MixedFraction, 2, 2, 3), QuestionForms.WholeByFraction, 2, 3, 4),
            Shows(Other(QuestionForms.FractionMixed, 7, 3, null), QuestionForms.WholeByFraction, 2, 3, 4)));
        // And 2 : 4/5 is 10/4 = 5/2, 2 whole times and 2/4 (PR 158 review).
        Assert.Equal((true, true, false), (Shows(Other(QuestionForms.FractionMixed, 5, 2, null), QuestionForms.WholeByFraction, 2, 4, 5), Shows(Other(QuestionForms.MixedFraction, 2, 1, 2), QuestionForms.WholeByFraction, 2, 4, 5),
            Shows(Other(QuestionForms.FractionMixed, 7, 2, null), QuestionForms.WholeByFraction, 2, 4, 5)));
        // Two parts over are not shared.
        Assert.False(Shows(Other(QuestionForms.Times, 3, 2, null), QuestionForms.WholeByFraction, 2, 3, 4));
        // The last step writes 10/4 = 5/2.
        Assert.Equal((true, false), (Shows(Other(QuestionForms.EqualFraction, 10, 4, 2), QuestionForms.WholeByFraction, 2, 4, 5), Shows(Other(QuestionForms.EqualFraction, 10, 4, 6), QuestionForms.WholeByFraction, 2, 4, 5)));
    }

    [Fact]
    public void The_same_division_in_decimals_shows_the_answer_and_the_other_way_round()
    {
        // 2 : 1/2 is 2 : 0.5, in hundredths (PR 158 review).
        Assert.True(DecimalQuotient.Supports(200, 50));
        Assert.Equal((true, false, false), (Shows(Question(2, 1, 2), QuestionForms.DecimalQuotient, 200, 50), Shows(Question(3, 1, 2), QuestionForms.DecimalQuotient, 200, 50), Shows(Question(2, 1, 5), QuestionForms.DecimalQuotient, 200, 50)));
        Assert.False(Shows(Question(2, 1, 3), QuestionForms.DecimalQuotient, 200, 50)); // a third is no number of hundredths
        Assert.Equal((true, false), (Shows(Other(QuestionForms.DecimalQuotient, 200, 50, null), QuestionForms.WholeByFraction, 2, 1, 2), Shows(Other(QuestionForms.DecimalQuotient, 200, 50, null), QuestionForms.WholeByFraction, 2, 1, 4)));
    }

    private static bool Writes(string written, Instance question) => LessonDisclosure.For(new LessonFacts([new LessonExpression(written)], []), question).Discloses;

    [Theory]
    [InlineData("2 : \\frac{3}{4} = \\frac{8}{3}", true)]
    [InlineData("2 ÷ \\frac{3}{4} = \\frac{8}{3}", true)]
    [InlineData("2 \\div \\frac{3}{4} = \\frac{8}{3}", true)]
    [InlineData("\\frac{8}{3} = 2 : \\frac{3}{4}", true)]
    [InlineData("2 : 3/4 = 8/3", true)]
    [InlineData("2 : 3 / 4 = 8 / 3", true)]
    [InlineData("(2) : \\left(\\frac{3}{4}\\right) = (\\frac{8}{3})", true)]
    [InlineData("(2 : \\frac{3}{4}) = \\frac{8}{3}", true)]
    [InlineData("2/(3/4) = 8/3", true)]
    [InlineData("\\frac{2}{\\frac{3}{4}} = \\frac{8}{3}", true)]
    [InlineData("\\frac{2}{1} : \\frac{3}{4} = \\frac{8}{3}", true)]
    [InlineData("\\frac{8}{4} : \\frac{3}{4} = \\frac{8}{3}", true)] // both as quarters
    [InlineData("2 : \\frac{6}{8} = \\frac{8}{3}", true)]
    [InlineData("2 : 0,75 = \\frac{8}{3}", true)]
    [InlineData("2 : \\frac{3}{4} = 2 \\frac{2}{3}", true)] // a mixed number
    [InlineData("2 : \\frac{3}{4} = \\frac{16}{6}", true)] // any equal fraction is a right answer
    [InlineData("2 \\cdot \\frac{4}{3} = \\frac{8}{3}", true)] // turned over
    [InlineData("\\frac{4}{3} \\cdot 2 = \\frac{8}{3}", true)]
    [InlineData("\\frac{2}{1} \\cdot \\frac{4}{3} = \\frac{8}{3}", true)] // PR 158 review
    [InlineData("\\frac{4}{3} \\cdot \\frac{2}{1} = \\frac{8}{3}", true)]
    [InlineData("\\frac{2}{1} \\cdot \\frac{3}{4} = \\frac{6}{4}", false)]
    [InlineData("\\frac{2 \\cdot 4}{3} = \\frac{8}{3}", true)]
    [InlineData("(4 \\cdot 2) : 3 = \\frac{8}{3}", true)]
    [InlineData("\\frac{8}{3} \\cdot \\frac{3}{4} = 2", true)] // and back again
    [InlineData("2 : \\frac{3}{4} = \\frac{2 \\cdot 4}{3}", false)] // not worked out
    [InlineData("2 : \\frac{3}{4} = 8", false)] // a slip
    [InlineData("\\frac{3}{4} : 2 = \\frac{3}{8}", false)] // the other way round
    [InlineData("(2/3)/4 = 1/6", false)]
    [InlineData("4 : \\frac{3}{4} = \\frac{16}{3}", false)]
    [InlineData("2 : \\frac{1}{4} = 8", false)]
    [InlineData("\\frac{16}{6} = \\frac{8}{3}", false)] // no division
    [InlineData("2 : \\frac{3}{4}", false)]
    public void The_division_and_its_answer_written_equal_show_it(string written, bool discloses) => Assert.Equal(discloses, Writes(written, Question(2, 3, 4)));

    [Theory]
    [InlineData("2 : \\frac{1}{4} = 8", true)]
    [InlineData("8 \\cdot \\frac{1}{4} = 2", true)]
    [InlineData("\\frac{1}{4} + \\frac{1}{4} + \\frac{1}{4} + \\frac{1}{4} + \\frac{1}{4} + \\frac{1}{4} + \\frac{1}{4} + \\frac{1}{4} = 2", true)]
    [InlineData("\\frac{1}{4} + \\frac{1}{4} = \\frac{1}{2}", false)]
    [InlineData("2 \\cdot \\frac{4}{1} = 8", true)] // turned over
    [InlineData("\\frac{2}{1} \\cdot \\frac{4}{1} = 8", true)]
    [InlineData("2 \\cdot 4 = 8", false)] // a multiplication of its own, which names no quarters
    [InlineData("2 : 4 = \\frac{1}{2}", false)]
    public void A_whole_answer_shows_in_the_fraction_added_up_too(string written, bool discloses) => Assert.Equal(discloses, Writes(written, Question(2, 1, 4)));

    [Fact]
    public void The_check_asks_nothing_the_lesson_has_answered()
    {
        foreach (var lang in new[] { "nb", "en" })
        {
            var facts = Catalog.Translation("dividing-whole-numbers-by-fractions", lang).Facts;
            Assert.Empty(Catalog.Checks["numbers.dividing-whole-numbers-by-fractions.check@1"].Questions
                .Select(q => Resolver.Resolve(new InstanceIdentity(q.Definition, q.Version, Seed.Parse(q.Seed!))))
                .Where(question => LessonDisclosure.For(facts, question).Discloses)
                .Select(question => question.Prompt));
            Assert.All(new[] { (3, 1, 4), (4, 2, 3), (2, 3, 4), (2, 4, 5) }, q => Assert.Equal(DisclosureSource.Expression, LessonDisclosure.For(facts, Question(q.Item1, q.Item2, q.Item3)).Where));
            Assert.All(new[] { (3, 1, 4), (4, 2, 3), (2, 3, 4) }, q => Assert.Equal(DisclosureSource.Visual, LessonDisclosure.For(facts with { Expressions = [] }, Question(q.Item1, q.Item2, q.Item3)).Where));
            // What it leaves to try stays unanswered, and each could be asked.
            Assert.All(new[] { (5, 1, 3), (6, 2, 3), (3, 2, 5) }, q =>
            {
                Assert.True(WholeByFraction.Supports(q.Item1, q.Item2, q.Item3));
                Assert.False(LessonDisclosure.For(facts, Question(q.Item1, q.Item2, q.Item3)).Discloses);
            });
        }
    }

    // The loader (FR-002).

    private static ContentCatalog LoadFixed(int a, int b, int c, string answer)
    {
        using var temp = new TempContent();
        temp.CopyRepositoryContent();
        temp.Rewrite("exercises/numbers/whole-by-fraction-small.json", text =>
        {
            var definition = System.Text.Json.Nodes.JsonNode.Parse(text)!.AsObject();
            definition.Remove("generator");
            definition["source"] = "fixed";
            definition["instance"] = System.Text.Json.Nodes.JsonNode.Parse($$"""{ "prompt": { "a": {{a}}, "b": {{b}}, "c": {{c}} }, "validation": { "answer": "{{answer}}" } }""");
            return definition.ToJsonString();
        });
        // The check asks this family by seed, and a fixed question has none.
        temp.Rewrite("checks/numbers/dividing-whole-numbers-by-fractions.json", text =>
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
        var question = new InstanceResolver(LoadFixed(2, 3, 4, "8/3"), GeneratorRegistry.Default(), ValidatorRegistry.Default()).Resolve(new InstanceIdentity(Families[0], 1, null));
        Assert.Equal("2 : 3/4 = ?", question.Prompt);
        Assert.Equal("wfrac.correct", Judge(question, "8/3").Code);
    }

    [Theory]
    [InlineData(3, 3, 4, "4")]
    [InlineData(5, 1, 9, "45")]
    public void A_fixed_question_the_working_cannot_show_fails_fast(int a, int b, int c, string answer) =>
        Assert.Contains("a fixed question on a whole number divided by a fraction needs", Assert.Throws<ContentLoadException>(() => LoadFixed(a, b, c, answer)).Message, StringComparison.Ordinal);
}
