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
/// Common factors and multiples (specs/025): the generators, how a question is written, judging an answer, the lists of
/// the working, and when a lesson shows the answer. A question is the greatest common factor or the least common multiple
/// of <c>a</c> and <c>b</c>, <c>a &lt; b</c>.
/// </summary>
public sealed class CommonFactorsTests
{
    private const string Factor = QuestionForms.CommonFactor;
    private const string Multiple = QuestionForms.CommonMultiple;

    private static readonly ContentCatalog Catalog = ContentLoader.Load(RepositoryContent.Root);
    private static readonly InstanceResolver Resolver = new(Catalog, GeneratorRegistry.Default(), ValidatorRegistry.Default());

    private static Instance Question(string form, int a, int b) => new(
        new InstanceIdentity("numbers.test", 1, null),
        "numbers.factors-and-multiples",
        a,
        b,
        new RepresentationRoles(["common-lists"], ["common-lists"]),
        null,
        new NamedVersion($"{form}-answer", 1),
        form);

    private static ValidationResult Judge(Instance question, string text)
    {
        var validator = ValidatorRegistry.Default().Get(question.Validator);
        return validator.Validate(question, validator.Read(text));
    }

    private static IReadOnlyList<StepModel> Steps(Instance question) => StepModels.For(question, "common-lists", StepKind.Help);

    private static int Int(object value) => Convert.ToInt32(value, System.Globalization.CultureInfo.InvariantCulture);

    // Generators (FR-001, FR-002, FR-006).

    [Theory]
    [InlineData("numbers.factors-and-multiples.common-multiple", 36)]
    [InlineData("numbers.factors-and-multiples.common-factor", 158)]
    [InlineData("numbers.factors-and-multiples.common-factor-to-60", 669)]
    public void Each_family_has_its_pool(string id, int size)
    {
        Assert.Equal(size, QuestionPool.For(Catalog.Definitions[$"{id}@1"], GeneratorRegistry.Default()).Questions.Count);
    }

    [Fact]
    public void The_generators_enumerate_a_then_b()
    {
        var multiples = SignedGenerator.Common(Multiple).EnumerateOperands(Catalog.Definitions["numbers.factors-and-multiples.common-multiple@1"]);
        Assert.Equal([new Operands(2, 3), new Operands(2, 4), new Operands(2, 5)], multiples.Take(3));
        var factors = SignedGenerator.Common(Factor).EnumerateOperands(Catalog.Definitions["numbers.factors-and-multiples.common-factor@1"]);
        Assert.Equal([new Operands(2, 4), new Operands(2, 6)], factors.Take(2)); // 2 and 3 have no common factor but 1
        Assert.All(factors, q => Assert.True(CommonFactors.Gcd(q.A, q.B) > 1));
    }

    [Theory]
    [InlineData(Factor, 12, 18, true)]
    [InlineData(Factor, 2, 4, true)] // a factor of the other: the answer is a
    [InlineData(Factor, 3, 4, false)] // only 1 in common
    [InlineData(Factor, 18, 12, false)] // a < b, so each pair is asked once
    [InlineData(Factor, 6, 6, false)]
    [InlineData(Factor, 30, 60, true)] // the largest
    [InlineData(Factor, 30, 62, false)]
    [InlineData(Factor, 1, 4, false)]
    [InlineData(Multiple, 4, 6, true)]
    [InlineData(Multiple, 3, 4, true)] // no common factor: the product
    [InlineData(Multiple, 11, 12, true)] // the largest: 132
    [InlineData(Multiple, 4, 13, false)] // a list of more than 12 multiples
    [InlineData(Multiple, 6, 4, false)]
    [InlineData(Multiple, 1, 4, false)]
    [InlineData(QuestionForms.Times, 4, 6, false)]
    [InlineData(Factor, int.MinValue, 4, false)]
    public void Supports_only_the_questions_it_asks(string form, int a, int b, bool supported)
    {
        Assert.Equal(supported, CommonFactors.Supports(form, a, b));
    }

    [Theory]
    [InlineData(Factor, 12, 18, "gcd(12, 18)")]
    [InlineData(Multiple, 4, 6, "lcm(4, 6)")]
    public void A_question_is_written_by_its_short_name(string form, int a, int b, string prompt)
    {
        Assert.Equal(prompt, Question(form, a, b).Prompt);
    }

    // Judging (FR-004).

    [Theory]
    [InlineData(Factor, 12, 18, "6", "gcd.correct")]
    [InlineData(Factor, 12, 18, "36", "gcd.multiple")]
    [InlineData(Factor, 12, 18, "3", "gcd.notLargest")]
    [InlineData(Factor, 12, 18, "1", "gcd.notLargest")]
    [InlineData(Factor, 12, 18, "4", "gcd.generic")] // a factor of 12, not of 18
    [InlineData(Factor, 12, 18, "0", "gcd.generic")]
    [InlineData(Multiple, 4, 6, "12", "lcm.correct")]
    [InlineData(Multiple, 4, 6, "24", "lcm.product")]
    [InlineData(Multiple, 4, 6, "2", "lcm.factor")]
    [InlineData(Multiple, 4, 6, "36", "lcm.notLeast")]
    [InlineData(Multiple, 4, 6, "6", "lcm.generic")]
    [InlineData(Multiple, 3, 4, "12", "lcm.correct")] // the product, and the answer
    [InlineData(Multiple, 3, 4, "24", "lcm.notLeast")]
    public void A_wrong_answer_gets_one_code(string form, int a, int b, string text, string code)
    {
        var result = Judge(Question(form, a, b), text);
        Assert.Equal(code, result.Code);
        Assert.Equal(code.EndsWith(".correct", StringComparison.Ordinal), result.Values.ContainsKey("x"));
    }

    [Fact]
    public void The_codes_are_the_registered_ones_and_each_can_be_reached()
    {
        var emitted = new[] { Factor, Multiple }.SelectMany(form => Catalog.Validators[$"{form}-answer@1"].Emits).ToList();
        Assert.Equal(FeedbackCodes.CommonMisconceptions, emitted);
        var given = new HashSet<string>(StringComparer.Ordinal);
        foreach (var id in new[] { "common-multiple", "common-factor", "common-factor-to-60" }.Select(n => $"numbers.factors-and-multiples.{n}"))
        {
            var definition = Catalog.Definitions[$"{id}@1"];
            var validator = ValidatorRegistry.Default().Get(definition.Validator);
            foreach (var question in QuestionPool.For(definition, GeneratorRegistry.Default()).Questions.Select(q => Resolver.Resolve(new InstanceIdentity(id, 1, q.Seed))))
            {
                var (gcd, lcm) = (CommonFactors.Gcd(question.A, question.B), CommonFactors.Lcm(question.A, question.B));
                foreach (var v in new[] { 0, 1, gcd, lcm, question.A * question.B, 2 * lcm })
                {
                    given.Add(validator.Validate(question, validator.Read(v.ToString(System.Globalization.CultureInfo.InvariantCulture))).Code);
                }
            }
        }

        Assert.Subset(given, emitted.ToHashSet());
    }

    // The working (FR-003).

    [Fact]
    public void The_factors_of_each_come_first_and_the_greatest_in_both_last()
    {
        var steps = Steps(Question(Factor, 12, 18));
        Assert.Equal(["explain.commonLists.factorsOf", "explain.commonLists.factorsThen", "explain.commonLists.greatestFactor"], steps.Select(s => s.Text.Code));
        Assert.Equal([false, false, true], steps.Select(s => s.Reveals));
        Assert.Equal([new[] { 1, 2, 3, 4, 6, 12 }], (int[][])steps[0].Visual["lists"]);
        Assert.Equal([new[] { 1, 2, 3, 4, 6, 12 }, new[] { 1, 2, 3, 6, 9, 18 }], (int[][])steps[1].Visual["lists"]);
        Assert.Equal([12, 18], (int[])steps[1].Visual["of"]);
        Assert.Equal([1, 2, 3, 6], (int[])steps[2].Visual["common"]);
        Assert.Equal(6, Int(steps[2].Visual["x"]));
        Assert.All(steps.Take(2), s => Assert.False(s.Visual.ContainsKey("x") || s.Visual.ContainsKey("common") || s.Text.Values.ContainsKey("x")));
    }

    [Fact]
    public void The_multiples_run_to_the_product_so_both_reach_the_answer()
    {
        var steps = Steps(Question(Multiple, 4, 6));
        Assert.Equal(["explain.commonLists.multiplesOf", "explain.commonLists.multiplesThen", "explain.commonLists.leastMultiple"], steps.Select(s => s.Text.Code));
        Assert.Equal([new[] { 4, 8, 12, 16, 20, 24 }, new[] { 6, 12, 18, 24 }], (int[][])steps[2].Visual["lists"]);
        Assert.Equal([12, 24], (int[])steps[2].Visual["common"]);
        Assert.Equal(12, Int(steps[2].Visual["x"]));
        Assert.Equal(12, ((int[][])Steps(Question(Multiple, 11, 12))[2].Visual["lists"])[0].Length); // at most 12 in a list
    }

    [Fact]
    public void Questions_the_working_cannot_show_are_refused()
    {
        Assert.Throws<UnsupportedStepsException>(() => Steps(Question(Factor, 3, 4)));
        Assert.Throws<UnsupportedStepsException>(() => StepModels.ForValues(4, 13, "common-lists", StepKind.Help, null, null, Multiple));
    }

    // Lessons (FR-005).

    [Theory]
    [InlineData(new[] { "4, 8, 12, 16", "6, 12, 18" }, Multiple, 4, 6, true)]
    [InlineData(new[] { "4, 8", "6, 12, 18" }, Multiple, 4, 6, false)] // the list of 4 stops short of 12
    [InlineData(new[] { "4, 8, 12, 16" }, Multiple, 4, 6, false)] // one list only
    [InlineData(new[] { "4, 8, 12, 16", "6, 12, 18" }, Multiple, 3, 4, false)] // 6, 12, 18 is not the list of the multiples of 3
    [InlineData(new[] { "1, 2, 3, 4, 6, 12", "1, 2, 3, 6, 9, 18" }, Factor, 12, 18, true)]
    [InlineData(new[] { "1, 2, 3, 4, 6, 12", "1, 2, 3, 6, 9" }, Factor, 12, 18, false)] // not every factor of 18
    [InlineData(new[] { "1, 2, 4, 8", "1, 2, 4, 5, 10, 20" }, Factor, 8, 20, true)]
    [InlineData(new[] { "12 = 2 \\cdot 6" }, Factor, 12, 18, false)]
    [InlineData(new[] { "2, 4", "4" }, Multiple, 2, 4, true)] // one number is the whole list of 4 up to 4 (PR 106 review)
    [InlineData(new[] { "2,4", "4,8" }, Multiple, 2, 4, false)] // decimals, not lists (PR 106 review)
    [InlineData(new[] { "4,8,12", "6,12" }, Multiple, 4, 6, false)]
    public void A_lesson_shows_both_lists(string[] expressions, string form, int a, int b, bool discloses)
    {
        var facts = new LessonFacts([.. expressions.Select(e => new LessonExpression(e))], []);
        Assert.Equal(discloses, LessonDisclosure.For(facts, Question(form, a, b)).Discloses);
    }

    [Theory]
    [InlineData(Multiple, 4, 6, true)]
    [InlineData(Factor, 4, 6, false)] // the visual is another form
    [InlineData(Multiple, 4, 10, false)]
    public void A_visual_shows_the_same_question(string form, int a, int b, bool discloses)
    {
        var visual = new LessonVisual(Multiple, new Dictionary<string, int> { ["a"] = 4, ["b"] = 6 });
        Assert.Equal(discloses, LessonDisclosure.For(new LessonFacts([], [visual]), Question(form, a, b)).Discloses);
    }

    [Fact]
    public void The_check_asks_nothing_the_lesson_has_answered_and_the_lesson_shows_its_examples()
    {
        foreach (var lang in new[] { "nb", "en" })
        {
            var facts = Catalog.Translation("factors-and-multiples", lang).Facts;
            Assert.Empty(Catalog.Checks["numbers.factors-and-multiples.check@1"].Questions
                .Select(q => Resolver.Resolve(new InstanceIdentity(q.Definition, q.Version, Seed.Parse(q.Seed!))))
                .Where(question => LessonDisclosure.For(facts, question).Discloses)
                .Select(question => question.Prompt));
            Assert.True(LessonDisclosure.For(facts, Question(Multiple, 4, 6)).Discloses);
            Assert.True(LessonDisclosure.For(facts, Question(Factor, 12, 18)).Discloses);
            Assert.True(LessonDisclosure.For(facts, Question(Factor, 8, 20)).Discloses); // the worked example
            Assert.False(LessonDisclosure.For(facts, Question(Multiple, 3, 4)).Discloses); // "try it" asks, without the answer
            Assert.False(LessonDisclosure.For(facts, Question(Factor, 10, 15)).Discloses);
            Assert.False(LessonDisclosure.For(facts, Question(Multiple, 6, 8)).Discloses);
        }
    }
}
