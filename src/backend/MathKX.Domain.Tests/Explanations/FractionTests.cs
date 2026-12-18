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
/// Fractions (specs/016): the generators, reading and judging a fraction, the steps of each figure, the explorers, and
/// when a lesson shows the answer.
/// </summary>
public sealed class FractionTests
{
    private static readonly ContentCatalog Catalog = ContentLoader.Load(RepositoryContent.Root);
    private static readonly InstanceResolver Resolver = new(Catalog, GeneratorRegistry.Default(), ValidatorRegistry.Default());

    private static readonly Dictionary<string, (string Representation, string Codes)> Forms = new()
    {
        [QuestionForms.FractionPart] = ("fraction-bar", "part"),
        [QuestionForms.FractionPoint] = ("fraction-line", "point"),
        [QuestionForms.EqualFraction] = ("fraction-cut", "same"),
        [QuestionForms.FractionSum] = ("fraction-parts", "fsum"),
        [QuestionForms.FractionDifference] = ("fraction-parts", "fdiff"),
    };

    private static Instance Question(string form, int a, int b, int? c = null) => new(
        new InstanceIdentity("numbers.test", 1, null),
        "numbers.fractions",
        a,
        b,
        new RepresentationRoles([Forms[form].Representation], [Forms[form].Representation]),
        null,
        new NamedVersion($"{form}-answer", 1),
        form,
        c);

    private static ValidationResult Judge(Instance question, string text)
    {
        var validator = ValidatorRegistry.Default().Get(question.Validator);
        return validator.Validate(question, validator.Read(text));
    }

    // Generators (FR-003).

    [Theory]
    [InlineData("numbers.fractions.read-a-bar", 45)]
    [InlineData("numbers.fractions.read-a-point", 28)]
    [InlineData("numbers.equal-fractions.more-parts", 21)]
    [InlineData("numbers.equal-fractions.fewer-parts", 26)]
    [InlineData("numbers.adding-fractions.add", 83)]
    [InlineData("numbers.adding-fractions.subtract", 83)]
    public void Every_question_of_a_family_has_an_answer_and_help(string id, int size)
    {
        var definition = Catalog.Definitions[$"{id}@1"];
        var pool = QuestionPool.For(definition, GeneratorRegistry.Default()).Questions;
        Assert.Equal(size, pool.Count);
        Assert.Equal(size, pool.Select(q => (q.A, q.B, q.C)).Distinct().Count());
        var validator = ValidatorRegistry.Default().Get(definition.Validator);
        Assert.All(pool, q =>
        {
            var question = Resolver.Resolve(new InstanceIdentity(id, 1, q.Seed));
            var answer = FractionAnswerValidator.Written(validator.ExpectedAnswer(question), validator.ExpectedDenominator(question));
            Assert.Equal(ValidationStatus.Correct, validator.Validate(question, validator.Read(answer)).Status);
            var steps = StepModels.For(question, definition.Representations.Help[0], StepKind.Help);
            Assert.Equal([false, false, true], steps.Select(s => s.Reveals));
            Assert.All(steps, s => Assert.Contains(s.Text.Code, StepModels.TextCodes));
            Assert.All(steps.Take(2), s => Assert.False(s.Visual.ContainsKey("x") || s.Text.Values.ContainsKey("x")));
            Assert.True(steps[2].Visual.ContainsKey("x") && steps[2].Text.Values.ContainsKey("x"));
        });
    }

    [Fact]
    public void Lists_by_denominator_and_then_by_the_other_numbers()
    {
        static IReadOnlyList<Operands> Pool(FractionGenerator generator, params (string Name, int Min, int Max)[] bounds) =>
            generator.EnumerateOperands(Catalog.Definitions["numbers.fractions.read-a-bar@1"] with
            {
                Generator = new GeneratorSpec(generator.Name, 1, bounds.ToDictionary(p => p.Name, p => new Bounds(p.Min, p.Max)), null),
            });

        Assert.Equal([new(1, 2), new(1, 3), new(2, 3)], Pool(FractionGenerator.Part(), ("coloured", 1, 9), ("parts", 2, 3)));
        Assert.Equal([new(1, 2, 4), new(1, 2, 6), new(1, 3, 6), new(2, 3, 6)], Pool(FractionGenerator.Equal(), ("from", 2, 3), ("to", 4, 6)));
        Assert.Equal([new(2, 4, 2)], Pool(FractionGenerator.Equal(), ("from", 4, 4), ("to", 2, 3)));
        Assert.Equal([new(1, 1, 2), new(1, 1, 3), new(1, 2, 3), new(2, 1, 3)], Pool(FractionGenerator.Sum(), ("parts", 2, 3)));
        Assert.Equal([new(2, 1, 2), new(2, 1, 3), new(3, 1, 3), new(3, 2, 3)], Pool(FractionGenerator.Difference(), ("parts", 2, 3)));
        Assert.Throws<ArgumentException>(() => Pool(FractionGenerator.Sum(), ("parts", 1, 3)));
        Assert.Throws<ArgumentException>(() => Pool(FractionGenerator.Sum()));
    }

    [Theory]
    [InlineData("numbers.fractions.read-a-bar", 14, 3, 8, null)]
    [InlineData("numbers.fractions.read-a-point", 1, 4, 5, null)]
    [InlineData("numbers.equal-fractions.more-parts", 17, 2, 3, 6)]
    [InlineData("numbers.equal-fractions.fewer-parts", 0, 6, 9, 3)]
    [InlineData("numbers.adding-fractions.add", 9, 2, 3, 7)]
    [InlineData("numbers.adding-fractions.subtract", 14, 6, 3, 8)]
    public void Golden_seeds_give_the_pinned_questions(string id, ulong seed, int a, int b, int? c)
    {
        var question = Resolver.Resolve(new InstanceIdentity(id, 1, new Seed(seed)));
        Assert.Equal((a, b, c), (question.A, question.B, question.C));
    }

    [Fact]
    public void A_question_is_written_with_slashes_and_a_picture_never_writes_its_answer()
    {
        Assert.Equal("1/2 = ?/6", Question(QuestionForms.EqualFraction, 1, 2, 6).Prompt);
        Assert.Equal("2/5 + 1/5", Question(QuestionForms.FractionSum, 2, 1, 5).Prompt);
        Assert.Equal("5/8 − 2/8", Question(QuestionForms.FractionDifference, 5, 2, 8).Prompt);
        Assert.Equal("?/?", Question(QuestionForms.FractionPart, 3, 4).Prompt);
        Assert.Equal("?/?", Question(QuestionForms.FractionPoint, 3, 4).Prompt);
    }

    // Reading (FR-002).

    [Theory]
    [InlineData("3/4", 3, 4)]
    [InlineData(" 3 / 4 ", 3, 4)]
    [InlineData("3⁄4", 3, 4)]
    [InlineData("1", 1, null)]
    [InlineData("-3/4", -3, 4)]
    [InlineData("−3/4", -3, 4)]
    [InlineData("3/0", null, 0)]
    [InlineData("", null, null)]
    [InlineData("3/", null, null)]
    [InlineData("/4", null, null)]
    [InlineData("3/4/5", null, null)]
    [InlineData("3/-4", null, null)]
    [InlineData("1 1/2", null, null)]
    [InlineData("0,75", null, null)]
    [InlineData("tre firedeler", null, null)]
    [InlineData("3/99999999999", null, null)]
    public void Reads_a_whole_number_or_two_with_a_slash(string text, int? top, int? bottom)
    {
        var read = ResponseArtifact.ReadFraction(text);
        Assert.Equal((ResponseArtifact.Fraction, text, top, bottom), (read.Kind, read.OriginalText, read.Value, read.Denominator));
    }

    [Theory]
    [InlineData("", FeedbackCodes.InvalidEmpty)]
    [InlineData("3/0", FeedbackCodes.InvalidZeroDenominator)]
    [InlineData("tre", FeedbackCodes.InvalidNotAFraction)]
    public void Unreadable_input_is_guidance(string text, string code)
    {
        var result = Judge(Question(QuestionForms.FractionPart, 3, 4), text);
        Assert.Equal((ValidationStatus.InvalidResponse, code), (result.Status, result.Code));
    }

    // Judging (FR-002, FR-004).

    [Theory]
    [InlineData(QuestionForms.FractionPart, 3, 4, null, "3/4", "part.correct")]
    [InlineData(QuestionForms.FractionPart, 3, 4, null, "6/8", "part.correct")]
    [InlineData(QuestionForms.FractionPart, 2, 4, null, "1/2", "part.correct")]
    [InlineData(QuestionForms.FractionPart, 3, 4, null, "3", "part.count")]
    [InlineData(QuestionForms.FractionPart, 1, 4, null, "4", "part.count")] // the value of 4/1, but not written as one
    [InlineData(QuestionForms.FractionPart, 3, 4, null, "4/3", "part.flipped")]
    [InlineData(QuestionForms.FractionPart, 3, 4, null, "1/4", "part.rest")]
    [InlineData(QuestionForms.FractionPart, 3, 4, null, "3/1", "part.toRest")]
    [InlineData(QuestionForms.FractionPart, 3, 4, null, "2/4", "part.generic")]
    [InlineData(QuestionForms.FractionPart, 3, 4, null, "-3/4", "part.generic")]
    [InlineData(QuestionForms.FractionPart, 3, 4, null, "2147483647/2147483647", "part.generic")] // no overflow
    [InlineData(QuestionForms.FractionPoint, 2, 5, null, "2/5", "point.correct")]
    [InlineData(QuestionForms.FractionPoint, 2, 5, null, "2", "point.count")]
    [InlineData(QuestionForms.FractionPoint, 2, 5, null, "5/2", "point.flipped")]
    [InlineData(QuestionForms.FractionPoint, 2, 5, null, "3/5", "point.fromEnd")]
    [InlineData(QuestionForms.FractionPoint, 2, 5, null, "3/6", "point.marks")]
    [InlineData(QuestionForms.FractionPoint, 2, 5, null, "2/4", "point.marks")]
    [InlineData(QuestionForms.FractionPoint, 2, 5, null, "1/5", "point.generic")]
    [InlineData(QuestionForms.EqualFraction, 1, 2, 6, "3", "same.correct")] // also the factor: the answer comes first
    [InlineData(QuestionForms.EqualFraction, 2, 3, 12, "8", "same.correct")]
    [InlineData(QuestionForms.EqualFraction, 2, 3, 12, "2", "same.kept")]
    [InlineData(QuestionForms.EqualFraction, 2, 3, 12, "11", "same.added")]
    [InlineData(QuestionForms.EqualFraction, 2, 3, 12, "4", "same.factor")]
    [InlineData(QuestionForms.EqualFraction, 2, 3, 12, "9", "same.offByOne")]
    [InlineData(QuestionForms.EqualFraction, 2, 3, 12, "5", "same.generic")]
    [InlineData(QuestionForms.EqualFraction, 6, 8, 4, "3", "same.correct")]
    [InlineData(QuestionForms.EqualFraction, 6, 8, 4, "2", "same.added")] // 4 fewer above too; also the factor
    [InlineData(QuestionForms.EqualFraction, 2, 3, 12, "2147483647", "same.generic")]
    [InlineData(QuestionForms.FractionSum, 1, 1, 4, "2/4", "fsum.correct")]
    [InlineData(QuestionForms.FractionSum, 1, 1, 4, "1/2", "fsum.correct")]
    [InlineData(QuestionForms.FractionSum, 1, 3, 4, "1", "fsum.correct")]
    [InlineData(QuestionForms.FractionSum, 1, 3, 4, "4/4", "fsum.correct")]
    [InlineData(QuestionForms.FractionSum, 2, 1, 5, "3", "fsum.count")]
    [InlineData(QuestionForms.FractionSum, 2, 1, 5, "3/10", "fsum.denominators")]
    [InlineData(QuestionForms.FractionSum, 2, 1, 5, "1/5", "fsum.operation")]
    [InlineData(QuestionForms.FractionSum, 1, 3, 5, "-2/5", "fsum.operation")]
    [InlineData(QuestionForms.FractionSum, 1, 3, 5, "2/5", "fsum.operation")]
    [InlineData(QuestionForms.FractionSum, 3, 1, 5, "-2/5", "fsum.generic")]
    [InlineData(QuestionForms.FractionSum, 2, 1, 5, "4/5", "fsum.offByOne")]
    [InlineData(QuestionForms.FractionSum, 2, 1, 5, "3/6", "fsum.generic")]
    [InlineData(QuestionForms.FractionDifference, 5, 2, 8, "3/8", "fdiff.correct")]
    [InlineData(QuestionForms.FractionDifference, 4, 2, 8, "1/4", "fdiff.correct")]
    [InlineData(QuestionForms.FractionDifference, 5, 2, 8, "3", "fdiff.count")]
    [InlineData(QuestionForms.FractionDifference, 5, 2, 8, "7/8", "fdiff.operation")]
    [InlineData(QuestionForms.FractionDifference, 5, 2, 8, "2/8", "fdiff.offByOne")]
    [InlineData(QuestionForms.FractionDifference, 5, 2, 8, "3/16", "fdiff.generic")]
    public void Chooses_one_code_in_precedence_order(string form, int a, int b, int? c, string text, string code)
    {
        var result = Judge(Question(form, a, b, c), text);
        Assert.Equal(code, result.Code);
        Assert.Equal(code.EndsWith(".correct", StringComparison.Ordinal) ? ValidationStatus.Correct : ValidationStatus.Incorrect, result.Status);
        Assert.Equal(result.Status == ValidationStatus.Correct, result.Values.ContainsKey("x"));
    }

    [Fact]
    public void A_fraction_is_kept_as_the_learner_wrote_it()
    {
        Assert.Equal("6/8", Judge(Question(QuestionForms.FractionPart, 3, 4), " 6 / 8").Values["v"]);
        Assert.Equal("1", Judge(Question(QuestionForms.FractionSum, 1, 3, 4), "1").Values["v"]);
    }

    [Fact]
    public void The_registry_entries_emit_the_validators_codes()
    {
        (string Form, IReadOnlyList<string> Codes)[] expected =
        [
            (QuestionForms.FractionPart, FeedbackCodes.PartMisconceptions),
            (QuestionForms.FractionPoint, FeedbackCodes.PointMisconceptions),
            (QuestionForms.EqualFraction, FeedbackCodes.EqualFractionMisconceptions),
            (QuestionForms.FractionSum, FeedbackCodes.FractionSumMisconceptions),
            (QuestionForms.FractionDifference, FeedbackCodes.FractionDifferenceMisconceptions),
        ];
        Assert.All(expected, e =>
        {
            var entry = Catalog.Validators[$"{e.Form}-answer@1"];
            Assert.Equal(e.Codes, entry.Emits);
            Assert.Equal(e.Form, entry.Form);
            Assert.Equal(ValidatorRegistry.Default().Get(new NamedVersion(entry.Name, entry.Version)).AnswerKind, entry.Artifact.Type);
        });
    }

    // Figures (FR-005).

    [Theory]
    [InlineData(QuestionForms.FractionPart, 3, 4, null, "explain.fractionBar.parts", "explain.fractionBar.coloured", "explain.fractionBar.solved", "3/4")]
    [InlineData(QuestionForms.FractionPoint, 3, 4, null, "explain.fractionLine.parts", "explain.fractionLine.point", "explain.fractionLine.solved", "3/4")]
    [InlineData(QuestionForms.EqualFraction, 2, 3, 12, "explain.fractionCut.show", "explain.fractionCut.cut", "explain.fractionCut.solvedCut", "8/12")]
    [InlineData(QuestionForms.EqualFraction, 6, 8, 4, "explain.fractionCut.show", "explain.fractionCut.join", "explain.fractionCut.solvedJoin", "3/4")]
    [InlineData(QuestionForms.FractionSum, 2, 1, 5, "explain.fractionParts.show", "explain.fractionParts.add", "explain.fractionParts.solvedSum", "3/5")]
    [InlineData(QuestionForms.FractionDifference, 5, 2, 8, "explain.fractionParts.show", "explain.fractionParts.remove", "explain.fractionParts.solvedDifference", "3/8")]
    public void Three_steps_lead_to_the_answer(string form, int a, int b, int? c, string first, string second, string third, string x)
    {
        var steps = StepModels.For(Question(form, a, b, c), Forms[form].Representation, StepKind.Explanation);
        Assert.Equal([first, second, third], steps.Select(s => s.Text.Code));
        Assert.Equal(x, steps[2].Visual["x"]);
    }

    [Fact]
    public void A_picture_never_says_how_many_parts_are_coloured_before_the_last_step()
    {
        foreach (var form in new[] { QuestionForms.FractionPart, QuestionForms.FractionPoint })
        {
            var steps = StepModels.For(Question(form, 3, 4), Forms[form].Representation, StepKind.Help);
            Assert.All(steps.Take(2), s => Assert.DoesNotContain("a", s.Text.Values.Keys));
        }
    }

    [Theory]
    [InlineData(QuestionForms.FractionPart, 4, 4, null)]
    [InlineData(QuestionForms.FractionPart, 5, 13, null)]
    [InlineData(QuestionForms.EqualFraction, 1, 2, 2)]
    [InlineData(QuestionForms.EqualFraction, 1, 4, 6)]
    [InlineData(QuestionForms.EqualFraction, 1, 4, 2)]
    [InlineData(QuestionForms.EqualFraction, 1, 2, 14)]
    [InlineData(QuestionForms.FractionSum, 3, 3, 5)]
    [InlineData(QuestionForms.FractionDifference, 2, 2, 5)]
    public void A_figure_refuses_what_it_cannot_draw(string form, int a, int b, int? c)
    {
        Assert.Throws<UnsupportedStepsException>(() => StepModels.For(Question(form, a, b, c), Forms[form].Representation, StepKind.Help));
    }

    [Fact]
    public void The_explorer_gives_every_fraction_it_can_cut()
    {
        Assert.Equal([new(1, 2, 3), new(2, 4, 6), new(3, 6, 9), new(4, 8, 12)], EqualFractionsExplorer.States(2, 3));
        Assert.Throws<ArgumentOutOfRangeException>(() => EqualFractionsExplorer.States(1, 7));
        Assert.Throws<ArgumentOutOfRangeException>(() => EqualFractionsExplorer.States(2, 2));
    }

    // Disclosure (FR-007).

    [Theory]
    [InlineData(@"\frac{1}{2} = \frac{3}{6}", QuestionForms.EqualFraction, 1, 2, 6, true)]
    [InlineData(@"\frac{3}{6} = \frac{1}{2}", QuestionForms.EqualFraction, 1, 2, 6, true)]
    [InlineData(@"\frac{2}{3} = \frac{2 \cdot 4}{3 \cdot 4} = \frac{8}{12}", QuestionForms.EqualFraction, 2, 3, 12, true)]
    [InlineData(@"\frac{1}{2} = \frac{?}{6}", QuestionForms.EqualFraction, 1, 2, 6, false)] // the question alone
    [InlineData(@"\frac{1}{2} = \frac{2}{4}", QuestionForms.EqualFraction, 1, 2, 6, false)]
    [InlineData(@"\frac{1}{4} + \frac{1}{4} = \frac{2}{4} = \frac{1}{2}", QuestionForms.FractionSum, 1, 1, 4, true)]
    [InlineData(@"\frac{1}{4} + \frac{1}{4} = \frac{2}{4} = \frac{1}{2}", QuestionForms.EqualFraction, 2, 4, 2, true)]
    [InlineData(@"\frac{2}{5} + \frac{1}{5} = \frac{3}{5}", QuestionForms.FractionSum, 1, 2, 5, true)] // in the other order
    [InlineData(@"\frac{2}{5} + \frac{1}{5}", QuestionForms.FractionSum, 2, 1, 5, false)]
    [InlineData(@"\frac{1}{4} + \frac{3}{4} = 1", QuestionForms.FractionSum, 1, 3, 4, true)]
    [InlineData(@"\frac{3}{5} = \frac{2}{5} + \frac{1}{5}", QuestionForms.FractionSum, 2, 1, 5, true)] // the result first
    [InlineData(@"\frac{5}{8} − \frac{2}{8} = \frac{3}{8}", QuestionForms.FractionDifference, 5, 2, 8, true)]
    [InlineData(@"\frac{5}{8} − \frac{2}{8} = \frac{3}{8}", QuestionForms.FractionSum, 5, 2, 8, false)]
    [InlineData(@"\frac{3}{4}", QuestionForms.FractionPart, 3, 4, null, false)] // an example, not this picture
    public void An_expression_shows_the_answer_when_it_writes_the_question_and_its_result(string expression, string form, int a, int b, int? c, bool discloses)
    {
        var facts = new LessonFacts([new LessonExpression(expression)], []);
        Assert.Equal(discloses, LessonDisclosure.For(facts, Question(form, a, b, c)).Discloses);
    }

    [Theory]
    [InlineData("equal-fractions-explorer", 1, 2, null, QuestionForms.EqualFraction, 1, 2, 10, true)]
    [InlineData("equal-fractions-explorer", 1, 2, null, QuestionForms.EqualFraction, 3, 6, 4, true)] // 3/6 and 2/4, both on the way
    [InlineData("equal-fractions-explorer", 1, 2, null, QuestionForms.EqualFraction, 1, 3, 6, false)]
    [InlineData("equal-fraction", 6, 8, 4, QuestionForms.EqualFraction, 6, 8, 4, true)]
    [InlineData("equal-fraction", 6, 8, 4, QuestionForms.EqualFraction, 3, 4, 8, true)] // the same two fractions
    [InlineData("equal-fraction", 6, 8, 4, QuestionForms.EqualFraction, 2, 8, 4, false)]
    [InlineData("fraction-sum", 2, 1, 5, QuestionForms.FractionSum, 1, 2, 5, true)]
    [InlineData("fraction-sum", 2, 1, 5, QuestionForms.FractionSum, 2, 1, 6, false)]
    [InlineData("fraction-sum", 2, 1, 5, QuestionForms.FractionDifference, 2, 1, 5, false)]
    [InlineData("fraction-difference", 5, 2, 8, QuestionForms.FractionDifference, 5, 2, 8, true)]
    public void A_visual_shows_the_questions_it_steps_through(string type, int va, int vb, int? vc, string form, int a, int b, int c, bool discloses)
    {
        var attributes = new Dictionary<string, int> { ["a"] = va, ["b"] = vb };
        if (vc is int third)
        {
            attributes["c"] = third;
        }

        Assert.Equal(discloses, LessonDisclosure.For(new LessonFacts([], [new LessonVisual(type, attributes)]), Question(form, a, b, c)).Discloses);
    }

    [Fact]
    public void A_fraction_explorer_shows_every_picture()
    {
        var facts = new LessonFacts([], [new LessonVisual("fraction-explorer", new Dictionary<string, int> { ["parts"] = 4 })]);
        Assert.True(LessonDisclosure.For(facts, Question(QuestionForms.FractionPart, 5, 9)).Discloses);
        Assert.True(LessonDisclosure.For(facts, Question(QuestionForms.FractionPoint, 1, 2)).Discloses);
        Assert.False(LessonDisclosure.For(facts, Question(QuestionForms.EqualFraction, 1, 2, 4)).Discloses);
    }

    // The first lesson's explorer makes every picture, as the ten-frame explorer makes every number bond, so only the
    // other two checks can ask what their lesson has left open.
    [Theory]
    [InlineData("numbers.equal-fractions.check@1", "equal-fractions")]
    [InlineData("numbers.adding-fractions.check@1", "adding-fractions")]
    public void A_check_asks_nothing_its_lesson_has_answered(string check, string lesson)
    {
        foreach (var lang in new[] { "nb", "en" })
        {
            var facts = Catalog.Translation(lesson, lang).Facts;
            Assert.Empty(Catalog.Checks[check].Questions
                .Select(q => Resolver.Resolve(new InstanceIdentity(q.Definition, q.Version, Seed.Parse(q.Seed!))))
                .Where(question => LessonDisclosure.For(facts, question).Discloses)
                .Select(question => question.Prompt));
        }
    }

    [Fact]
    public void The_lessons_show_their_own_examples_in_both_languages_and_not_what_they_ask()
    {
        foreach (var lang in new[] { "nb", "en" })
        {
            var equal = Catalog.Translation("equal-fractions", lang).Facts;
            Assert.True(LessonDisclosure.For(equal, Question(QuestionForms.EqualFraction, 2, 3, 12)).Discloses);
            Assert.All(new[] { (3, 5, 10), (1, 3, 9), (4, 10, 5) }, q =>
                Assert.False(LessonDisclosure.For(equal, Question(QuestionForms.EqualFraction, q.Item1, q.Item2, q.Item3)).Discloses));

            var adding = Catalog.Translation("adding-fractions", lang).Facts;
            Assert.True(LessonDisclosure.For(adding, Question(QuestionForms.FractionSum, 1, 1, 2)).Discloses);
            Assert.True(LessonDisclosure.For(adding, Question(QuestionForms.FractionDifference, 5, 2, 8)).Discloses);
            Assert.False(LessonDisclosure.For(adding, Question(QuestionForms.FractionSum, 3, 4, 8)).Discloses);
            Assert.False(LessonDisclosure.For(adding, Question(QuestionForms.FractionDifference, 4, 1, 5)).Discloses);
            Assert.False(LessonDisclosure.For(adding, Question(QuestionForms.FractionSum, 1, 3, 6)).Discloses);
        }
    }
}
