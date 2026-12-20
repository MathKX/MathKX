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
/// Putting a number in an expression (specs/051): the generator, how a question is written, judging an answer, the
/// working line by line, and when a lesson shows the answer. A question gives the coefficient <c>a</c>, the constant
/// <c>b</c>, and the value <c>c</c> of <c>x</c>, and asks for <c>a · c + b</c>.
/// </summary>
public sealed class SubstitutionTests
{
    private static readonly ContentCatalog Catalog = ContentLoader.Load(RepositoryContent.Root);
    private static readonly InstanceResolver Resolver = new(Catalog, GeneratorRegistry.Default(), ValidatorRegistry.Default());

    private static Instance Question(int a, int b, int c) => new(
        new InstanceIdentity("algebra.test", 1, null),
        "algebra.substitution",
        a,
        b,
        new RepresentationRoles(["substitute-steps"], ["substitute-steps"]),
        null,
        new NamedVersion("substitution-answer", 1),
        QuestionForms.Substitution,
        c);

    private static ValidationResult Judge(Instance question, string text)
    {
        var validator = ValidatorRegistry.Default().Get(question.Validator);
        return validator.Validate(question, validator.Read(text));
    }

    private static IReadOnlyList<StepModel> Steps(Instance question) => StepModels.For(question, "substitute-steps", StepKind.Help);

    private static int Int(object value) => Convert.ToInt32(value, System.Globalization.CultureInfo.InvariantCulture);

    // The generator (FR-001, FR-002, FR-006).

    [Theory]
    [InlineData("algebra.substitution.substitute-small", 160)]
    [InlineData("algebra.substitution.substitute-medium", 1280)]
    [InlineData("algebra.substitution.substitute-large", 4050)]
    public void Each_family_has_its_pool(string id, int size)
    {
        Assert.Equal(size, QuestionPool.For(Catalog.Definitions[$"{id}@1"], GeneratorRegistry.Default()).Questions.Count);
    }

    [Fact]
    public void The_generator_gives_coefficient_constant_then_value()
    {
        var small = SignedGenerator.Substitution().EnumerateOperands(Catalog.Definitions["algebra.substitution.substitute-small@1"]);
        Assert.Equal([new Operands(2, 1, 2), new Operands(2, 1, 3), new Operands(2, 1, 4)], small.Take(3));
    }

    [Theory]
    [InlineData(3, 2, 4, 14)]
    [InlineData(5, 1, 3, 16)]
    [InlineData(10, 50, 10, 150)]
    [InlineData(2, 1, 2, 5)]
    public void The_value_is_the_coefficient_times_the_value_plus_the_constant(int a, int b, int c, int x)
    {
        Assert.True(Substitution.Supports(a, b, c));
        Assert.Equal(x, Substitution.Answer(a, b, c));
        Assert.Equal($"substitute({a}, {b}, {c})", Question(a, b, c).Prompt);
    }

    [Theory]
    [InlineData(1, 2, 4)]
    [InlineData(11, 2, 4)]
    [InlineData(3, 0, 4)]
    [InlineData(3, 51, 4)]
    [InlineData(3, 2, 1)]
    [InlineData(3, 2, 11)]
    public void It_asks_only_about_expressions_it_can_work(int a, int b, int c)
    {
        Assert.False(Substitution.Supports(a, b, c));
    }

    // Judging (FR-001).

    [Theory]
    [InlineData(3, 2, 4, "14", "subst.correct")]
    [InlineData(3, 2, 4, "36", "subst.joined")] // 34 + 2
    [InlineData(3, 2, 4, "34", "subst.joined")]
    [InlineData(9, 40, 10, "950", "subst.joined")] // 910 + 40
    [InlineData(3, 2, 4, "9", "subst.added")]
    [InlineData(3, 2, 4, "12", "subst.product")]
    [InlineData(2, 1, 2, "5", "subst.correct")] // 2 + 1 + 2 is the value too: a right answer comes first
    [InlineData(3, 2, 4, "15", "subst.generic")]
    [InlineData(3, 2, 4, "−14", "subst.generic")]
    [InlineData(3, 2, 4, "14 cm", "invalid.notAnInteger")]
    public void A_wrong_answer_gets_one_code(int a, int b, int c, string text, string code)
    {
        var result = Judge(Question(a, b, c), text);
        Assert.Equal(code, result.Code);
        Assert.Equal(code.EndsWith(".correct", StringComparison.Ordinal), result.Values.ContainsKey("x"));
    }

    [Fact]
    public void A_fixed_question_keeps_its_value()
    {
        Assert.Equal(4, QuestionForms.ThirdNumber(QuestionForms.Substitution, new Dictionary<string, int> { ["a"] = 3, ["b"] = 2, ["c"] = 4 }));
    }

    [Fact]
    public void The_codes_are_the_registered_ones_and_each_can_be_reached()
    {
        var emitted = Catalog.Validators["substitution-answer@1"].Emits.ToList();
        Assert.Equal(FeedbackCodes.SubstitutionMisconceptions, emitted);
        var given = new HashSet<string>(StringComparer.Ordinal);
        foreach (var id in new[] { "substitute-small", "substitute-medium", "substitute-large" }.Select(n => $"algebra.substitution.{n}"))
        {
            var definition = Catalog.Definitions[$"{id}@1"];
            var validator = ValidatorRegistry.Default().Get(definition.Validator);
            foreach (var question in QuestionPool.For(definition, GeneratorRegistry.Default()).Questions.Take(200).Select(q => Resolver.Resolve(new InstanceIdentity(id, 1, q.Seed))))
            {
                var c = question.C!.Value;
                foreach (var v in new long[] { Substitution.Answer(question.A, question.B, c), Substitution.Joined(question.A, c) + question.B, question.A + question.B + c, question.A * c, -1 })
                {
                    given.Add(validator.Validate(question, validator.Read(v.ToString(System.Globalization.CultureInfo.InvariantCulture))).Code);
                }
            }
        }

        Assert.Equal(new HashSet<string>(["subst.correct", .. emitted], StringComparer.Ordinal), given);
    }

    // The working (FR-003).

    [Fact]
    public void The_working_swaps_x_multiplies_and_names_the_value_last()
    {
        var steps = Steps(Question(3, 2, 4));
        Assert.Equal(["explain.substitution.swap", "explain.substitution.times", "explain.substitution.solved"], steps.Select(s => s.Text.Code));
        Assert.Equal([false, false, true], steps.Select(s => s.Reveals));
        Assert.All(steps, s => Assert.Equal((3, 2, 4), (Int(s.Visual["coefficient"]), Int(s.Visual["constant"]), Int(s.Visual["value"]))));
        Assert.False(steps[0].Visual.ContainsKey("product"));
        Assert.Equal(12, Int(steps[1].Visual["product"]));
        Assert.Equal(14, Int(steps[2].Visual["x"]));
        Assert.Equal(14, Int(steps[2].Text.Values["x"]));
        Assert.All(steps.Take(2), s => Assert.False(s.Visual.ContainsKey("x") || s.Text.Values.ContainsKey("x")));
    }

    [Fact]
    public void No_step_before_the_last_names_the_value()
    {
        foreach (var (a, b, c) in from a in Enumerable.Range(2, 9) from b in Enumerable.Range(1, 50) from c in Enumerable.Range(2, 9) select (a, b, c))
        {
            var x = Substitution.Answer(a, b, c);
            var steps = Steps(Question(a, b, c));
            Assert.All(steps.Take(2), s => Assert.DoesNotContain(s.Text.Values.Values.Concat(s.Visual.Values), v => v is int n && n == x));
        }
    }

    [Fact]
    public void Questions_the_working_cannot_show_are_refused()
    {
        Assert.Throws<UnsupportedStepsException>(() => Steps(Question(1, 2, 4)));
        Assert.Throws<UnsupportedStepsException>(() => StepModels.ForValues(3, 2, "substitute-steps", StepKind.Help, null, null, QuestionForms.Substitution));
        Assert.Throws<UnsupportedStepsException>(() => StepModels.ForValues(3, 2, "order-steps", StepKind.Help, 4, null, QuestionForms.Substitution));
    }

    // Lessons (FR-005).

    [Theory]
    [InlineData(3, 2, 4, true)] // the visual
    [InlineData(4, 2, 3, false)] // the same value, another expression
    [InlineData(3, 2, 5, false)]
    public void A_visual_of_the_same_expression_shows_the_answer(int a, int b, int c, bool discloses)
    {
        var visual = new LessonVisual(QuestionForms.Substitution, new Dictionary<string, int> { ["a"] = 3, ["b"] = 2, ["c"] = 4 });
        Assert.Equal(discloses, LessonDisclosure.For(new LessonFacts([], [visual]), Question(a, b, c)).Discloses);
    }

    [Theory]
    [InlineData("3 \\cdot 4 + 2 = 14", true)]
    [InlineData("4 \\cdot 3 + 2 = 14", true)]
    [InlineData("2 + 3 \\cdot 4 = 14", true)]
    [InlineData("14 = 3 \\cdot 4 + 2", true)]
    [InlineData("3 \\times 4 + 2 = 14", true)]
    [InlineData("3(4) + 2 = 14", true)]
    [InlineData("12 + 2 = 14", true)] // the product and the constant: the same sum
    [InlineData("3x + 2 = 14", true)]
    [InlineData("3 \\cdot x + 2 = 14", true)]
    [InlineData("2 + 3 \\cdot x = 14", true)]
    [InlineData("x \\cdot 3 + 2 = 14", true)]
    [InlineData("3 \\cdot 4 + 2", false)] // no result
    [InlineData("3 \\cdot 4 = 12", false)]
    public void A_calculation_with_its_result_shows_the_answer(string written, bool discloses)
    {
        var facts = new LessonFacts([new LessonExpression(written)], []);
        Assert.Equal(discloses, LessonDisclosure.For(facts, Question(3, 2, 4)).Discloses);
    }

    [Fact]
    public void The_check_asks_nothing_the_lesson_has_answered()
    {
        foreach (var lang in new[] { "nb", "en" })
        {
            var facts = Catalog.Translation("substitution", lang).Facts;
            Assert.Empty(Catalog.Checks["algebra.substitution.check@1"].Questions
                .Select(q => Resolver.Resolve(new InstanceIdentity(q.Definition, q.Version, Seed.Parse(q.Seed!))))
                .Where(question => LessonDisclosure.For(facts, question).Discloses)
                .Select(question => question.Prompt));
            Assert.True(LessonDisclosure.For(facts, Question(3, 2, 4)).Discloses);
            Assert.True(LessonDisclosure.For(facts, Question(5, 1, 3)).Discloses);
        }
    }
}
