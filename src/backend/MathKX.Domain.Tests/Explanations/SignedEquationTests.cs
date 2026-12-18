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
/// Equations with negative numbers (specs/023): the generator, how an equation is written, judging an answer, the lines of
/// the working, and when a lesson shows the answer. A question is <c>ax + c = b</c>: A is a, B is b, and C is c.
/// </summary>
public sealed class SignedEquationTests
{
    private static readonly ContentCatalog Catalog = ContentLoader.Load(RepositoryContent.Root);
    private static readonly InstanceResolver Resolver = new(Catalog, GeneratorRegistry.Default(), ValidatorRegistry.Default());

    private static Instance Question(int a, int c, int b) => new(
        new InstanceIdentity("algebra.test", 1, null),
        "algebra.linear-equations",
        a,
        b,
        new RepresentationRoles(["inverse-steps"], ["inverse-steps"]),
        null,
        new NamedVersion("signed-equation-answer", 1),
        QuestionForms.SignedEquation,
        c);

    private static ValidationResult Judge(Instance question, string text)
    {
        var validator = ValidatorRegistry.Default().Get(question.Validator);
        return validator.Validate(question, validator.Read(text));
    }

    private static IReadOnlyList<StepModel> Steps(Instance question) => StepModels.For(question, "inverse-steps", StepKind.Help);

    private static int Int(object value) => Convert.ToInt32(value, System.Globalization.CultureInfo.InvariantCulture);

    // Generator (FR-001, FR-002, FR-006).

    [Theory]
    [InlineData("algebra.linear-equations.undo-a-sum", 270)]
    [InlineData("algebra.linear-equations.undo-a-product", 260)]
    [InlineData("algebra.linear-equations.two-steps", 2880)]
    public void Each_family_has_its_pool(string id, int size)
    {
        Assert.Equal(size, QuestionPool.For(Catalog.Definitions[$"{id}@1"], GeneratorRegistry.Default()).Questions.Count);
    }

    [Fact]
    public void The_generator_enumerates_a_then_c_then_x()
    {
        var generator = SignedGenerator.Equation();
        var questions = generator.EnumerateOperands(Catalog.Definitions["algebra.linear-equations.two-steps@1"]);
        Assert.Equal([new Operands(-5, 41, -9), new Operands(-5, 36, -9), new Operands(-5, 31, -9)], questions.Take(3)); // −5x − 9 with x = −10, −9, −8
        Assert.All(questions, q => Assert.True(SignedEquation.Supports(q.A, q.C!.Value, q.B)));
        Assert.All(questions, q => Assert.True(q.A != 1 && q.C != 0, $"{q} takes one step")); // two-operations (PR 104 review)
        Assert.Same(questions, generator.EnumerateOperands(Catalog.Definitions["algebra.linear-equations.two-steps@1"])); // built once
    }

    [Fact]
    public void The_one_step_rungs_keep_their_one_operation_and_an_unknown_constraint_is_refused()
    {
        var generator = SignedGenerator.Equation();
        Assert.All(generator.EnumerateOperands(Catalog.Definitions["algebra.linear-equations.undo-a-sum@1"]), q => Assert.Equal(1, q.A));
        Assert.All(generator.EnumerateOperands(Catalog.Definitions["algebra.linear-equations.undo-a-product@1"]), q => Assert.Equal(0, q.C));
        var definition = Catalog.Definitions["algebra.linear-equations.two-steps@1"];
        var unknown = definition with { Generator = definition.Generator! with { Constraints = ["integer-solution"] } };
        Assert.Throws<ArgumentException>(() => generator.EnumerateOperands(unknown));
    }

    [Theory]
    [InlineData(int.MinValue, 0, 5)]
    [InlineData(2, int.MinValue, 0)]
    [InlineData(int.MaxValue, 0, 5)]
    public void The_extremes_of_an_integer_are_refused_rather_than_overflowing(int a, int c, int b)
    {
        Assert.False(SignedEquation.Supports(a, c, b));
    }

    [Theory]
    [InlineData(1, 7, 3, true)] // x = −4
    [InlineData(1, -4, -9, true)]
    [InlineData(-3, 0, 12, true)]
    [InlineData(2, -5, -11, true)]
    [InlineData(2, 3, 11, false)] // only positive numbers: specs/011
    [InlineData(1, 0, -4, false)] // nothing to undo
    [InlineData(0, 3, 3, false)]
    [InlineData(3, 1, 1, false)] // x = 0
    [InlineData(2, 1, -4, false)] // not whole
    [InlineData(11, 0, -22, false)]
    [InlineData(2, 21, 1, false)]
    [InlineData(1, -1, -12, false)] // x = −11
    public void Supports_only_the_equations_it_asks(int a, int c, int b, bool supported)
    {
        Assert.Equal(supported, SignedEquation.Supports(a, c, b));
    }

    [Theory]
    [InlineData(1, 7, 3, "x + 7 = 3")]
    [InlineData(1, -4, -9, "x − 4 = −9")]
    [InlineData(-1, 4, -2, "−x + 4 = −2")]
    [InlineData(-3, 0, 12, "−3x = 12")]
    [InlineData(2, -5, -11, "2x − 5 = −11")]
    public void An_equation_is_written_as_mathematics_writes_it(int a, int c, int b, string prompt)
    {
        Assert.Equal(prompt, Question(a, c, b).Prompt);
    }

    // Judging (FR-001).

    [Theory]
    [InlineData(1, 7, 3, "-4", "lineq.correct")]
    [InlineData(1, 7, 3, "−4", "lineq.correct")]
    [InlineData(1, 7, 3, "4", "lineq.sign")]
    [InlineData(1, 7, 3, "10", "lineq.addend")]
    [InlineData(1, 7, 3, "3", "lineq.generic")]
    [InlineData(-3, 0, 12, "4", "lineq.sign")]
    [InlineData(-3, 0, 12, "-36", "lineq.multiplied")]
    [InlineData(-3, 0, 12, "15", "lineq.generic")]
    [InlineData(2, -5, -11, "-3", "lineq.correct")]
    [InlineData(2, -5, -11, "3", "lineq.sign")]
    [InlineData(2, -5, -11, "-8", "lineq.addend")] // −11 − 5 = −16, then : 2
    [InlineData(2, -5, -11, "-12", "lineq.multiplied")] // (−11 + 5) · 2
    [InlineData(4, 3, -9, "0", "lineq.generic")]
    [InlineData(2, 4, -10, "-9", "lineq.order")] // −10 : 2 − 4
    public void A_wrong_answer_gets_one_code(int a, int c, int b, string text, string code)
    {
        var result = Judge(Question(a, c, b), text);
        Assert.Equal(code, result.Code);
        Assert.Equal(code.EndsWith(".correct", StringComparison.Ordinal), result.Values.ContainsKey("x"));
        Assert.Equal(c, Int(result.Values["c"]));
    }

    [Fact]
    public void The_codes_are_the_registered_ones()
    {
        Assert.Equal(FeedbackCodes.SignedEquationMisconceptions, Catalog.Validators["signed-equation-answer@1"].Emits);
    }

    [Fact]
    public void Every_registered_code_can_be_reached()
    {
        var given = new HashSet<string>(StringComparer.Ordinal);
        foreach (var id in new[] { "algebra.linear-equations.undo-a-sum", "algebra.linear-equations.undo-a-product", "algebra.linear-equations.two-steps" })
        {
            var definition = Catalog.Definitions[$"{id}@1"];
            var validator = ValidatorRegistry.Default().Get(definition.Validator);
            foreach (var question in QuestionPool.For(definition, GeneratorRegistry.Default()).Questions.Select(q => Resolver.Resolve(new InstanceIdentity(id, 1, q.Seed))))
            {
                foreach (var v in Enumerable.Range(-300, 601))
                {
                    given.Add(validator.Validate(question, validator.Read(v.ToString(System.Globalization.CultureInfo.InvariantCulture))).Code);
                }
            }
        }

        Assert.Subset(given, Catalog.Validators["signed-equation-answer@1"].Emits.ToHashSet());
    }

    // The working (FR-003).

    [Fact]
    public void Two_steps_undo_the_sum_then_the_product_and_name_x_last()
    {
        var steps = Steps(Question(2, -5, -11));
        Assert.Equal(["explain.inverseSteps.showAdd", "explain.inverseSteps.added", "explain.inverseSteps.solvedDivide"], steps.Select(s => s.Text.Code));
        Assert.Equal([false, false, true], steps.Select(s => s.Reveals));
        Assert.Equal([[2, -5, -11]], (int[][])steps[0].Visual["rows"]);
        Assert.Equal([[2, -5, -11], [2, 0, -6]], (int[][])steps[1].Visual["rows"]);
        Assert.Equal(["add"], (string[])steps[1].Visual["ops"]);
        Assert.Equal([5], (int[])steps[1].Visual["by"]);
        Assert.Equal([[2, -5, -11], [2, 0, -6], [1, 0, -3]], (int[][])steps[2].Visual["rows"]);
        Assert.Equal(["add", "divide"], (string[])steps[2].Visual["ops"]);
        Assert.Equal([5, 2], (int[])steps[2].Visual["by"]);
        Assert.Equal([false, false, true], steps.Select(s => s.Visual.ContainsKey("x")));
        Assert.DoesNotContain(steps.Take(2), s => s.Text.Values.ContainsKey("x"));
    }

    [Fact]
    public void One_step_names_x_on_its_second_step()
    {
        var sum = Steps(Question(1, 7, 3));
        Assert.Equal(["explain.inverseSteps.showSubtract", "explain.inverseSteps.solvedSubtract"], sum.Select(s => s.Text.Code));
        Assert.Equal(-4, Int(sum[1].Visual["x"]));
        Assert.Equal(["subtract"], (string[])sum[1].Visual["ops"]);

        var product = Steps(Question(-3, 0, 12));
        Assert.Equal(["explain.inverseSteps.showDivide", "explain.inverseSteps.solvedDivide"], product.Select(s => s.Text.Code));
        Assert.Equal([[-3, 0, 12], [1, 0, -4]], (int[][])product[1].Visual["rows"]);
        Assert.Equal([-3], (int[])product[1].Visual["by"]);
    }

    [Fact]
    public void Equations_the_working_cannot_show_are_refused()
    {
        Assert.Throws<UnsupportedStepsException>(() => Steps(Question(2, 3, 11)));
        Assert.Throws<UnsupportedStepsException>(() => Steps(Question(2, 1, -4)));
        Assert.Throws<UnsupportedStepsException>(() => StepModels.ForValues(2, -11, "inverse-steps", StepKind.Help, null, null, QuestionForms.SignedEquation));
    }

    // Lessons (FR-005).

    [Theory]
    [InlineData(new[] { "x + 7 = 3", "x + 7 − 7 = 3 − 7", "x = −4" }, 1, 7, 3, true)]
    [InlineData(new[] { "x − 4 = −9", "x = −9 + 4 = −5" }, 1, -4, -9, true)]
    [InlineData(new[] { "x + (−4) = −9", "x = −5" }, 1, -4, -9, true)]
    [InlineData(new[] { "2x − 5 = −11", "2x = −6", "x = −3" }, 2, -5, -11, true)]
    [InlineData(new[] { "2x − 5 = −11", "2x = −6", "x = −3" }, 2, 0, -6, true)]
    [InlineData(new[] { "−x + 4 = −2", "x = 6" }, -1, 4, -2, true)]
    [InlineData(new[] { "2x − 5 = −11", "3x = 6", "x = −3" }, 2, -5, -11, false)] // another equation began
    [InlineData(new[] { "2x − 5 = −11" }, 2, -5, -11, false)] // asked, not answered
    [InlineData(new[] { "x = −4" }, 1, 7, 3, false)]
    [InlineData(new[] { "−2x = 6", "3x + 9 = x + 3", "x = −3" }, -2, 0, 6, false)] // another kind of equation began (PR 104 review)
    public void A_lesson_shows_the_equation_with_its_solution(string[] expressions, int a, int c, int b, bool discloses)
    {
        var facts = new LessonFacts([.. expressions.Select(e => new LessonExpression(e))], []);
        Assert.Equal(discloses, LessonDisclosure.For(facts, Question(a, c, b)).Discloses);
    }

    [Theory]
    [InlineData(2, -5, -11, true)]
    [InlineData(2, -5, -9, false)]
    [InlineData(-2, -5, -11, false)]
    [InlineData(2, 0, -6, true)] // the line 2x = −6 on the way (PR 104 review)
    [InlineData(2, 0, -11, false)]
    [InlineData(2, 0, -16, false)]
    public void A_visual_shows_the_same_equation(int a, int c, int b, bool discloses)
    {
        var visual = new LessonVisual("signed-equation", new Dictionary<string, int> { ["a"] = 2, ["c"] = -5, ["b"] = -11 });
        Assert.Equal(discloses, LessonDisclosure.For(new LessonFacts([], [visual]), Question(a, c, b)).Discloses);
    }

    [Fact]
    public void The_check_asks_nothing_the_lesson_has_answered_and_the_lesson_shows_its_examples()
    {
        foreach (var lang in new[] { "nb", "en" })
        {
            var facts = Catalog.Translation("signed-equations", lang).Facts;
            Assert.Empty(Catalog.Checks["algebra.linear-equations.check@1"].Questions
                .Select(q => Resolver.Resolve(new InstanceIdentity(q.Definition, q.Version, Seed.Parse(q.Seed!))))
                .Where(question => LessonDisclosure.For(facts, question).Discloses)
                .Select(question => question.Prompt));
            Assert.True(LessonDisclosure.For(facts, Question(1, 7, 3)).Discloses);
            Assert.True(LessonDisclosure.For(facts, Question(1, -4, -9)).Discloses);
            Assert.True(LessonDisclosure.For(facts, Question(-3, 0, 12)).Discloses);
            Assert.True(LessonDisclosure.For(facts, Question(2, -5, -11)).Discloses);
            Assert.True(LessonDisclosure.For(facts, Question(-4, 3, 15)).Discloses); // the worked example
            Assert.True(LessonDisclosure.For(facts, Question(-4, 0, 12)).Discloses); // and its line halfway
            Assert.False(LessonDisclosure.For(facts, Question(1, 9, 2)).Discloses); // "try it" asks, without the answer
            Assert.False(LessonDisclosure.For(facts, Question(3, 4, -8)).Discloses);
        }
    }
}
