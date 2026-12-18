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
/// Adding and subtracting fractions with different denominators (specs/022): the generators, judging an answer, the steps
/// of the two bars, and when a lesson shows the answer.
/// </summary>
public sealed class UnlikeFractionsTests
{
    private static readonly ContentCatalog Catalog = ContentLoader.Load(RepositoryContent.Root);
    private static readonly InstanceResolver Resolver = new(Catalog, GeneratorRegistry.Default(), ValidatorRegistry.Default());

    private const string Sum = QuestionForms.UnlikeFractionSum;
    private const string Difference = QuestionForms.UnlikeFractionDifference;

    private static Instance Question(string form, int a, int b, int c, int d) => new(
        new InstanceIdentity("numbers.test", 1, null),
        "numbers.unlike-fractions",
        a,
        b,
        new RepresentationRoles(["common-parts"], ["common-parts"]),
        null,
        new NamedVersion($"{form}-answer", 1),
        form,
        c,
        d);

    private static ValidationResult Judge(Instance question, string text)
    {
        var validator = ValidatorRegistry.Default().Get(question.Validator);
        return validator.Validate(question, validator.Read(text));
    }

    private static IReadOnlyList<StepModel> Steps(Instance question) => StepModels.For(question, "common-parts", StepKind.Help);

    private static int Int(object value) => Convert.ToInt32(value, System.Globalization.CultureInfo.InvariantCulture);

    // Generators (FR-001, FR-002).

    [Theory]
    [InlineData("numbers.unlike-fractions.add-to-a-half", 11)]
    [InlineData("numbers.unlike-fractions.add", 58)]
    [InlineData("numbers.unlike-fractions.subtract", 58)]
    public void Every_question_of_a_family_has_an_answer_and_help_that_keeps_it(string id, int size)
    {
        var definition = Catalog.Definitions[$"{id}@1"];
        var pool = QuestionPool.For(definition, GeneratorRegistry.Default()).Questions;
        Assert.Equal(size, pool.Count);
        var validator = ValidatorRegistry.Default().Get(definition.Validator);
        Assert.All(pool, q =>
        {
            var question = Resolver.Resolve(new InstanceIdentity(id, 1, q.Seed));
            Assert.NotEqual(question.B, question.D);
            var answer = $"{validator.ExpectedAnswer(question)}/{validator.ExpectedDenominator(question)}";
            Assert.Equal(ValidationStatus.Correct, validator.Validate(question, validator.Read(answer)).Status);
            var steps = Steps(question);
            Assert.True(steps[^1].Reveals);
            Assert.Equal(answer, steps[^1].Visual["x"]);
            Assert.Equal(answer, steps[^1].Text.Values["x"]);
            Assert.All(steps, s => Assert.Contains(s.Text.Code, StepModels.TextCodes));
            Assert.All(steps.Take(steps.Count - 1), s => Assert.False(s.Reveals || s.Visual.ContainsKey("x") || s.Text.Values.ContainsKey("x")));
        });
    }

    [Fact]
    public void A_question_has_two_proper_fractions_with_parts_a_bar_can_show()
    {
        Assert.True(UnlikeFractions.Supports(1, 2, 1, 3, difference: false));
        Assert.False(UnlikeFractions.Supports(1, 2, 2, 4, difference: false)); // 2/4 is a half written with more parts
        Assert.False(UnlikeFractions.Supports(1, 2, 6, 12, difference: false));
        Assert.False(UnlikeFractions.Supports(1, 2, 1, 2, difference: false)); // specs/016 asks it
        Assert.False(UnlikeFractions.Supports(3, 4, 1, 2, difference: false)); // above one whole
        Assert.False(UnlikeFractions.Supports(1, 4, 1, 5, difference: false)); // twentieths
        Assert.False(UnlikeFractions.Supports(2, 2, 1, 3, difference: false));
        Assert.True(UnlikeFractions.Supports(3, 4, 1, 6, difference: true));
        Assert.True(UnlikeFractions.Supports(1, 2, 1, 4, difference: false)); // a half and a quarter
        Assert.False(UnlikeFractions.Supports(1, 3, 1, 2, difference: true)); // below 0
        Assert.Equal((12, 9, 2), UnlikeFractions.Rewritten(3, 4, 1, 6));
        Assert.Equal(
            [new Operands(1, 2, 1, 3), new Operands(1, 2, 1, 4), new Operands(1, 2, 1, 5)],
            FractionGenerator.UnlikeSum().EnumerateOperands(Catalog.Definitions["numbers.unlike-fractions.add-to-a-half@1"]).Take(3));
    }

    // Judging (FR-001).

    [Theory]
    [InlineData(Sum, 1, 2, 1, 3, "5/6", "usum.correct")]
    [InlineData(Sum, 1, 2, 1, 3, "10/12", "usum.correct")]
    [InlineData(Sum, 1, 2, 1, 3, "2/5", "usum.parts")]
    [InlineData(Sum, 1, 2, 1, 3, "2/6", "usum.numerators")]
    [InlineData(Sum, 1, 2, 1, 3, "2/3", "usum.numerators")]
    [InlineData(Sum, 1, 2, 1, 3, "2/2", "usum.numerators")]
    [InlineData(Sum, 1, 2, 1, 4, "2/6", "usum.parts")] // the lesson's slip: 2/6 is less than the half
    [InlineData(Sum, 1, 2, 1, 3, "4/6", "usum.generic")]
    [InlineData(Sum, 1, 2, 1, 3, "2", "usum.count")]
    [InlineData(Difference, 3, 4, 1, 6, "7/12", "udiff.correct")]
    [InlineData(Difference, 3, 4, 1, 6, "2/2", "udiff.parts")]
    [InlineData(Difference, 3, 4, 1, 6, "2/12", "udiff.numerators")]
    [InlineData(Difference, 3, 4, 1, 6, "2/6", "udiff.numerators")]
    [InlineData(Difference, 3, 4, 1, 6, "1/12", "udiff.generic")]
    [InlineData(Difference, 1, 2, 3, 8, "-2/8", "udiff.numerators")] // 1 − 3 over the eighths, the sign kept
    [InlineData(Difference, 1, 2, 3, 8, "2/8", "udiff.numerators")]
    [InlineData(Difference, 1, 2, 3, 8, "-2/6", "udiff.parts")]
    public void A_wrong_answer_gets_one_code(string form, int a, int b, int c, int d, string text, string code)
    {
        var result = Judge(Question(form, a, b, c, d), text);
        Assert.Equal(code, result.Code);
        Assert.Equal(code.EndsWith(".correct", StringComparison.Ordinal), result.Values.ContainsKey("x"));
        Assert.Equal(d, Int(result.Values["d"]));
    }

    [Fact]
    public void The_codes_are_the_registered_ones()
    {
        Assert.Equal(FeedbackCodes.UnlikeSumMisconceptions, Catalog.Validators["unlike-fraction-sum-answer@1"].Emits);
        Assert.Equal(FeedbackCodes.UnlikeDifferenceMisconceptions, Catalog.Validators["unlike-fraction-difference-answer@1"].Emits);
    }

    [Theory]
    [InlineData("numbers.unlike-fractions.add-to-a-half")]
    [InlineData("numbers.unlike-fractions.add")]
    [InlineData("numbers.unlike-fractions.subtract")]
    public void Every_registered_code_can_be_reached(string id)
    {
        var definition = Catalog.Definitions[$"{id}@1"];
        var validator = ValidatorRegistry.Default().Get(definition.Validator);
        var answers = Enumerable.Range(0, 13).SelectMany(p => Enumerable.Range(1, 24).Select(q => $"{p}/{q}")).Append("2");
        var given = QuestionPool.For(definition, GeneratorRegistry.Default()).Questions
            .Select(q => Resolver.Resolve(new InstanceIdentity(id, 1, q.Seed)))
            .SelectMany(question => answers.Select(text => validator.Validate(question, validator.Read(text)).Code))
            .ToHashSet();
        Assert.Subset(given, Catalog.Validators[$"{definition.Validator.Name}@{definition.Validator.Version}"].Emits.ToHashSet());
    }

    // Figures (FR-003).

    [Fact]
    public void The_bars_are_cut_into_the_common_number_of_parts_before_the_answer()
    {
        var steps = Steps(Question(Sum, 1, 2, 1, 3));
        Assert.Equal(["explain.commonParts.show", "explain.commonParts.cut", "explain.commonParts.solvedSum"], steps.Select(s => s.Text.Code));
        Assert.Equal((2, 1, 3, 1), (Int(steps[0].Visual["firstParts"]), Int(steps[0].Visual["firstColoured"]), Int(steps[0].Visual["secondParts"]), Int(steps[0].Visual["secondColoured"])));
        Assert.Equal((6, 3, 6, 2), (Int(steps[1].Visual["firstParts"]), Int(steps[1].Visual["firstColoured"]), Int(steps[1].Visual["secondParts"]), Int(steps[1].Visual["secondColoured"])));
        Assert.Equal((3, 2), (Int(steps[1].Visual["firstCut"]), Int(steps[1].Visual["secondCut"])));
        Assert.Equal((6, 3, 2, 0), (Int(steps[2].Visual["parts"]), Int(steps[2].Visual["coloured"]), Int(steps[2].Visual["added"]), Int(steps[2].Visual["removed"])));
        Assert.Equal("5/6", steps[2].Visual["x"]);

        var difference = Steps(Question(Difference, 3, 4, 1, 6));
        Assert.Equal("explain.commonParts.solvedDifference", difference[2].Text.Code);
        Assert.Equal((12, 9, 0, 2), (Int(difference[2].Visual["parts"]), Int(difference[2].Visual["coloured"]), Int(difference[2].Visual["added"]), Int(difference[2].Visual["removed"])));
    }

    [Fact]
    public void Values_the_bars_cannot_show_are_refused()
    {
        Assert.Throws<UnsupportedStepsException>(() => Steps(Question(Sum, 1, 4, 1, 5)));
        Assert.Throws<UnsupportedStepsException>(() => Steps(Question(Difference, 1, 3, 1, 2)));
        Assert.Throws<UnsupportedStepsException>(() => StepModels.ForValues(1, 2, "common-parts", StepKind.Help, 1, null, Sum));
    }

    // Lessons (FR-005).

    [Theory]
    [InlineData("\\frac{1}{2} + \\frac{1}{3} = \\frac{5}{6}", Sum, 1, 2, 1, 3, true)]
    [InlineData("\\frac{1}{2} + \\frac{1}{3} = \\frac{3}{6} + \\frac{2}{6} = \\frac{5}{6}", Sum, 1, 2, 1, 3, true)]
    [InlineData("\\frac{1}{3} + \\frac{1}{2} = \\frac{10}{12}", Sum, 1, 2, 1, 3, true)]
    [InlineData("\\frac{1}{2} + \\frac{1}{3}", Sum, 1, 2, 1, 3, false)]
    [InlineData("\\frac{5}{6} = \\frac{1}{2} + \\frac{1}{3}", Sum, 1, 2, 1, 3, true)] // the result first
    [InlineData("\\frac{5}{6} = \\frac{3}{6} + \\frac{2}{6} = \\frac{1}{2} + \\frac{1}{3}", Sum, 1, 2, 1, 3, true)]
    [InlineData("\\frac{3}{4} - \\frac{1}{6} = \\frac{7}{12}", Difference, 3, 4, 1, 6, true)]
    [InlineData("\\frac{1}{6} - \\frac{3}{4} = \\frac{7}{12}", Difference, 3, 4, 1, 6, false)]
    public void A_lesson_shows_the_calculation_with_its_result(string expression, string form, int a, int b, int c, int d, bool discloses)
    {
        var facts = new LessonFacts([new LessonExpression(expression)], []);
        Assert.Equal(discloses, LessonDisclosure.For(facts, Question(form, a, b, c, d)).Discloses);
    }

    [Theory]
    [InlineData("unlike-fraction-sum", Sum, 1, 2, 1, 3, true)]
    [InlineData("unlike-fraction-sum", Sum, 1, 3, 1, 2, true)]
    [InlineData("unlike-fraction-sum", Sum, 1, 2, 1, 4, false)]
    [InlineData("unlike-fraction-difference", Sum, 1, 2, 1, 3, false)]
    public void A_visual_shows_the_same_calculation(string type, string form, int a, int b, int c, int d, bool discloses)
    {
        var visual = new LessonVisual(type, new Dictionary<string, int> { ["a"] = 1, ["b"] = 2, ["c"] = 1, ["d"] = 3 });
        Assert.Equal(discloses, LessonDisclosure.For(new LessonFacts([], [visual]), Question(form, a, b, c, d)).Discloses);
    }

    [Fact]
    public void The_check_asks_nothing_the_lesson_has_answered_and_the_lesson_shows_its_examples()
    {
        foreach (var lang in new[] { "nb", "en" })
        {
            var facts = Catalog.Translation("unlike-fractions", lang).Facts;
            Assert.Empty(Catalog.Checks["numbers.unlike-fractions.check@1"].Questions
                .Select(q => Resolver.Resolve(new InstanceIdentity(q.Definition, q.Version, Seed.Parse(q.Seed!))))
                .Where(question => LessonDisclosure.For(facts, question).Discloses)
                .Select(question => question.Prompt));
            Assert.True(LessonDisclosure.For(facts, Question(Sum, 1, 2, 1, 4)).Discloses);
            Assert.True(LessonDisclosure.For(facts, Question(Sum, 1, 3, 1, 2)).Discloses);
            Assert.True(LessonDisclosure.For(facts, Question(Difference, 3, 4, 1, 6)).Discloses);
            Assert.True(LessonDisclosure.For(facts, Question(Difference, 2, 3, 1, 4)).Discloses); // the worked example
            Assert.False(LessonDisclosure.For(facts, Question(Sum, 1, 2, 1, 8)).Discloses); // "try it" asks, without the answer
            Assert.False(LessonDisclosure.For(facts, Question(Difference, 3, 4, 1, 2)).Discloses);
        }
    }
}
