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
/// Multiplying and dividing negative numbers (specs/021): the generators, reading and judging an answer, the steps of
/// each figure, and when a lesson shows the answer.
/// </summary>
public sealed class SignedArithmeticTests
{
    private static readonly ContentCatalog Catalog = ContentLoader.Load(RepositoryContent.Root);
    private static readonly InstanceResolver Resolver = new(Catalog, GeneratorRegistry.Default(), ValidatorRegistry.Default());

    private static readonly Dictionary<string, string> Figures = new()
    {
        [QuestionForms.SignedProduct] = "sign-pattern",
        [QuestionForms.SignedQuotient] = "sign-rule",
    };

    private const string Product = QuestionForms.SignedProduct;
    private const string Quotient = QuestionForms.SignedQuotient;

    private static Instance Question(string form, int a, int b) => new(
        new InstanceIdentity("numbers.test", 1, null),
        "numbers.integer-operations",
        a,
        b,
        new RepresentationRoles([Figures[form]], [Figures[form]]),
        null,
        new NamedVersion($"{form}-answer", 1),
        form);

    private static ValidationResult Judge(Instance question, string text)
    {
        var validator = ValidatorRegistry.Default().Get(question.Validator);
        return validator.Validate(question, validator.Read(text));
    }

    private static IReadOnlyList<StepModel> Steps(Instance question) => StepModels.For(question, Figures[question.Form], StepKind.Help);

    private static int Int(object value) => Convert.ToInt32(value, System.Globalization.CultureInfo.InvariantCulture);

    // Generators (FR-001, FR-002).

    [Theory]
    [InlineData("numbers.integer-operations.times-a-negative", 64)]
    [InlineData("numbers.integer-operations.negative-times", 162)]
    [InlineData("numbers.integer-operations.divide-negatives", 216)]
    public void Every_question_of_a_family_has_an_answer_and_help_that_keeps_it(string id, int size)
    {
        var definition = Catalog.Definitions[$"{id}@1"];
        var pool = QuestionPool.For(definition, GeneratorRegistry.Default()).Questions;
        Assert.Equal(size, pool.Count);
        var validator = ValidatorRegistry.Default().Get(definition.Validator);
        Assert.All(pool, q =>
        {
            var question = Resolver.Resolve(new InstanceIdentity(id, 1, q.Seed));
            Assert.True(question.A < 0 || question.B < 0);
            var answer = validator.ExpectedAnswer(question);
            Assert.Equal(ValidationStatus.Correct, validator.Validate(question, validator.Read($"{answer}")).Status);
            var steps = Steps(question);
            Assert.True(steps[^1].Reveals);
            Assert.Equal(answer, Int(steps[^1].Visual["x"]));
            Assert.Equal(answer, Int(steps[^1].Text.Values["x"]));
            Assert.All(steps, s => Assert.Contains(s.Text.Code, StepModels.TextCodes));
            Assert.All(steps.Take(steps.Count - 1), s => Assert.False(s.Reveals || s.Visual.ContainsKey("x") || s.Text.Values.ContainsKey("x")));
        });
    }

    [Fact]
    public void A_question_has_no_zero_and_a_negative_number()
    {
        Assert.True(SignedArithmetic.ProductSupports(3, -4));
        Assert.True(SignedArithmetic.ProductSupports(-3, -4));
        Assert.False(SignedArithmetic.ProductSupports(3, 4)); // specs/020 asks it
        Assert.False(SignedArithmetic.ProductSupports(0, -4));
        Assert.False(SignedArithmetic.ProductSupports(-11, 2));
        Assert.True(SignedArithmetic.QuotientSupports(-12, 3));
        Assert.True(SignedArithmetic.QuotientSupports(12, -3));
        Assert.True(SignedArithmetic.QuotientSupports(-12, -3));
        Assert.False(SignedArithmetic.QuotientSupports(12, 3));
        Assert.False(SignedArithmetic.QuotientSupports(-7, 1));
        Assert.False(SignedArithmetic.QuotientSupports(-7, -1));
        Assert.False(SignedArithmetic.QuotientSupports(-13, 3));
        Assert.False(SignedArithmetic.QuotientSupports(-44, 4)); // an answer of −11
        Assert.Equal([(81, -9), (72, -9), (63, -9)], SignedGenerator.Quotient().Enumerate(Catalog.Definitions["numbers.integer-operations.divide-negatives@1"]).Take(3));
    }

    // Reading and judging (FR-001).

    [Theory]
    [InlineData("-12", -12)]
    [InlineData("−12", -12)]
    [InlineData(" 12 ", 12)]
    [InlineData("–12", -12)]
    [InlineData("-12 cm", null)]
    public void An_answer_is_a_whole_number_with_any_minus_sign(string text, int? value)
    {
        Assert.Equal(value, ValidatorRegistry.Default().Get(new NamedVersion("signed-product-answer", 1)).Read(text).Value);
    }

    [Theory]
    [InlineData(Product, 3, -4, "-12", "negtimes.correct")]
    [InlineData(Product, 3, -4, "12", "negtimes.sign")]
    [InlineData(Product, 3, -4, "-1", "negtimes.added")]
    [InlineData(Product, 3, -4, "-8", "negtimes.factor")]
    [InlineData(Product, 3, -4, "-9", "negtimes.factor")]
    [InlineData(Product, 3, -4, "-16", "negtimes.factor")]
    [InlineData(Product, 3, -4, "-13", "negtimes.generic")]
    [InlineData(Product, -3, -4, "12", "negtimes.correct")]
    [InlineData(Product, -3, -4, "-12", "negtimes.sign")]
    [InlineData(Product, -3, -4, "-7", "negtimes.added")]
    [InlineData(Product, -2, -2, "-4", "negtimes.sign")] // also −2 + (−2); the sign comes first
    [InlineData(Quotient, -12, 3, "-4", "negdivide.correct")]
    [InlineData(Quotient, -12, 3, "4", "negdivide.sign")]
    [InlineData(Quotient, -12, 3, "-36", "negdivide.multiplied")]
    [InlineData(Quotient, -12, 3, "3", "negdivide.divisor")]
    [InlineData(Quotient, -12, 3, "-5", "negdivide.generic")]
    [InlineData(Quotient, 20, -4, "-5", "negdivide.correct")]
    [InlineData(Quotient, -4, 2, "2", "negdivide.sign")] // also the divisor
    public void A_wrong_answer_gets_one_code(string form, int a, int b, string text, string code)
    {
        var result = Judge(Question(form, a, b), text);
        Assert.Equal(code, result.Code);
        Assert.Equal(code.EndsWith(".correct", StringComparison.Ordinal), result.Values.ContainsKey("x"));
    }

    [Fact]
    public void An_unreadable_answer_is_not_judged()
    {
        Assert.Equal(FeedbackCodes.InvalidEmpty, Judge(Question(Product, 3, -4), " ").Code);
        Assert.Equal(FeedbackCodes.InvalidNotAnInteger, Judge(Question(Quotient, -12, 3), "minus fire").Code);
    }

    [Fact]
    public void The_codes_are_the_registered_ones()
    {
        Assert.Equal(FeedbackCodes.SignedProductMisconceptions, Catalog.Validators["signed-product-answer@1"].Emits);
        Assert.Equal(FeedbackCodes.SignedQuotientMisconceptions, Catalog.Validators["signed-quotient-answer@1"].Emits);
    }

    [Theory]
    [InlineData("numbers.integer-operations.times-a-negative")]
    [InlineData("numbers.integer-operations.negative-times")]
    [InlineData("numbers.integer-operations.divide-negatives")]
    public void Every_registered_code_can_be_reached(string id)
    {
        var definition = Catalog.Definitions[$"{id}@1"];
        var validator = ValidatorRegistry.Default().Get(definition.Validator);
        var given = QuestionPool.For(definition, GeneratorRegistry.Default()).Questions
            .Select(q => Resolver.Resolve(new InstanceIdentity(id, 1, q.Seed)))
            .SelectMany(question => Enumerable.Range(-100, 201).Select(v => validator.Validate(question, validator.Read($"{v}")).Code))
            .ToHashSet();
        Assert.Subset(given, Catalog.Validators[$"{definition.Validator.Name}@{definition.Validator.Version}"].Emits.ToHashSet());
    }

    // Figures (FR-003).

    [Theory]
    [InlineData(Product, 3, -4, "explain.signPattern.showSecond,explain.signPattern.smaller,explain.signPattern.solved")]
    [InlineData(Product, -3, 4, "explain.signPattern.showFirst,explain.signPattern.smaller,explain.signPattern.solved")]
    [InlineData(Product, -3, -4, "explain.signPattern.showFirst,explain.signPattern.larger,explain.signPattern.solved")]
    [InlineData(Quotient, -12, 3, "explain.signRule.show,explain.signRule.negative,explain.signRule.solved")]
    [InlineData(Quotient, -12, -3, "explain.signRule.show,explain.signRule.positive,explain.signRule.solved")]
    public void The_steps_lead_to_the_answer(string form, int a, int b, string codes)
    {
        Assert.Equal(codes.Split(','), Steps(Question(form, a, b)).Select(s => s.Text.Code));
    }

    [Fact]
    public void A_product_counts_its_negative_factor_down_from_2_and_writes_the_asked_row_last()
    {
        var steps = Steps(Question(Product, -3, -4));
        int[][] Rows(int step) => (int[][])steps[step].Visual["rows"];
        Assert.Equal([[2, -4, -8], [1, -4, -4], [0, -4, 0]], Rows(0));
        Assert.Equal([[2, -4, -8], [1, -4, -4], [0, -4, 0], [-1, -4, 4], [-2, -4, 8]], Rows(1));
        Assert.Equal([-3, -4, 12], Rows(2)[^1]);
        Assert.Equal(["known", "pattern", "pattern"], steps.Select(s => (string)s.Visual["mark"]));
        Assert.Equal(4, Int(steps[1].Text.Values["n"]));

        Assert.Equal([[3, 2, 6], [3, 1, 3], [3, 0, 0], [3, -1, -3]], SignedArithmetic.Pattern(3, -1));
        Assert.Equal(13, SignedArithmetic.Pattern(-10, 4).Length);

        // −1 · 4 (spec 021 edge cases): the list counts 2, 1, 0, −1, so its second step adds no row.
        var minusOne = Steps(Question(Product, -1, 4));
        Assert.Equal(((int[][])minusOne[0].Visual["rows"]).Length, ((int[][])minusOne[1].Visual["rows"]).Length);
        Assert.Equal([-1, 4, -4], ((int[][])minusOne[2].Visual["rows"])[^1]);
    }

    [Fact]
    public void A_division_marks_the_sign_of_its_answer_before_the_answer()
    {
        var steps = Steps(Question(Quotient, 20, -4));
        Assert.Equal(["none", "cell", "cell"], steps.Select(s => (string)s.Visual["mark"]));
        Assert.Equal(("negative", "negative"), ((string)steps[1].Visual["answer"], (string)steps[1].Visual["divisor"]));
        Assert.Equal(-5, Int(steps[2].Visual["x"]));
    }

    [Fact]
    public void A_figure_it_does_not_draw_is_refused()
    {
        Assert.Throws<UnsupportedStepsException>(() => Steps(Question(Product, 3, 4)));
        Assert.Throws<UnsupportedStepsException>(() => Steps(Question(Product, -11, 4)));
        Assert.Throws<UnsupportedStepsException>(() => Steps(Question(Quotient, -13, 3)));
        Assert.Throws<UnsupportedStepsException>(() => Steps(Question(Quotient, -7, 1)));
    }

    // Lessons (FR-005).

    [Theory]
    [InlineData("3 \\cdot (−4) = −12", Product, 3, -4, true)]
    [InlineData("3 \\cdot (−4) = (−4) + (−4) + (−4) = −12", Product, 3, -4, true)]
    [InlineData("−4 \\cdot 3 = −12", Product, 3, -4, true)]
    [InlineData("(−4) \\cdot 3 = −12", Product, 3, -4, true)]
    [InlineData("−12 = 3 \\cdot (−4)", Product, 3, -4, true)]
    [InlineData("3 \\cdot (−4)", Product, 3, -4, false)]
    [InlineData("3 \\cdot (−4) = 12", Product, 3, -4, false)]
    [InlineData("−3 \\cdot 5 = 5 \\cdot (−3) = −15", Product, 5, -3, true)]
    [InlineData("−12 : 3 = −4", Quotient, -12, 3, true)]
    [InlineData("−4 \\cdot 3 = −12", Quotient, -12, 3, true)]
    [InlineData("−12 : 3", Quotient, -12, 3, false)]
    [InlineData("−18 : (−6) = 3", Quotient, -18, -6, true)]
    [InlineData("18 : 6 = 3", Quotient, -18, -6, false)]
    public void A_calculation_shows_the_questions_it_answers(string expression, string form, int a, int b, bool discloses)
    {
        var facts = new LessonFacts([new LessonExpression(expression)], []);
        Assert.Equal(discloses, LessonDisclosure.For(facts, Question(form, a, b)).Discloses);
    }

    [Theory]
    [InlineData("signed-product", "a=3,b=-4", Product, 3, -4, true)]
    [InlineData("signed-product", "a=3,b=-4", Product, -4, 3, true)]
    [InlineData("signed-product", "a=3,b=-4", Product, 3, -2, true)] // a row on the way
    [InlineData("signed-product", "a=3,b=-4", Product, 3, -5, false)]
    [InlineData("signed-product", "a=3,b=-4", Quotient, -6, 3, true)] // 3 · (−2) = −6 is a row
    [InlineData("signed-quotient", "a=20,b=-4", Quotient, 20, -4, true)]
    [InlineData("signed-quotient", "a=20,b=-4", Quotient, 20, -5, true)] // its last step writes −5 · (−4) = 20
    [InlineData("signed-quotient", "a=20,b=-4", Quotient, 20, 5, false)]
    [InlineData("signed-quotient", "a=20,b=-4", Quotient, -20, -4, false)]
    [InlineData("signed-quotient", "a=20,b=-4", Product, -5, -4, true)]
    public void A_visual_shows_the_questions_it_can_show(string type, string attributes, string form, int a, int b, bool discloses)
    {
        var values = attributes.Split(',').Select(p => p.Split('=')).ToDictionary(p => p[0], p => int.Parse(p[1], System.Globalization.CultureInfo.InvariantCulture));
        Assert.Equal(discloses, LessonDisclosure.For(new LessonFacts([], [new LessonVisual(type, values)]), Question(form, a, b)).Discloses);
    }

    [Fact]
    public void The_check_asks_nothing_the_lesson_has_answered()
    {
        foreach (var lang in new[] { "nb", "en" })
        {
            var facts = Catalog.Translation("multiplying-negative-numbers", lang).Facts;
            Assert.Empty(Catalog.Checks["numbers.integer-operations.check@1"].Questions
                .Select(q => Resolver.Resolve(new InstanceIdentity(q.Definition, q.Version, Seed.Parse(q.Seed!))))
                .Where(question => LessonDisclosure.For(facts, question).Discloses)
                .Select(question => question.Prompt));
        }
    }

    [Fact]
    public void The_lesson_shows_its_own_examples_in_both_languages_and_not_what_it_asks()
    {
        foreach (var lang in new[] { "nb", "en" })
        {
            bool Shows(string form, int a, int b) =>
                LessonDisclosure.For(Catalog.Translation("multiplying-negative-numbers", lang).Facts, Question(form, a, b)).Discloses;

            Assert.True(Shows(Product, 3, -4));
            Assert.True(Shows(Product, -3, 5));
            Assert.True(Shows(Product, -2, -3));
            Assert.True(Shows(Quotient, -12, 3));
            Assert.True(Shows(Quotient, 20, -4));
            Assert.True(Shows(Quotient, -18, -6));
            Assert.False(Shows(Product, 6, -2)); // "try it" asks, without the answer
            Assert.False(Shows(Product, -7, -2));
            Assert.False(Shows(Quotient, -24, 8));
        }
    }
}
