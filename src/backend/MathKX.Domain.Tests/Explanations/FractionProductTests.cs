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
/// A fraction times a fraction (specs/059): the generator, judging an answer, the rectangle in the working, and when a
/// lesson shows the answer. The question is <c>a/b · c/d</c>.
/// </summary>
public sealed class FractionProductTests
{
    private static readonly ContentCatalog Catalog = ContentLoader.Load(RepositoryContent.Root);
    private static readonly InstanceResolver Resolver = new(Catalog, GeneratorRegistry.Default(), ValidatorRegistry.Default());
    private static readonly string[] Families = ["numbers.multiplying-fractions.fraction-product-small", "numbers.multiplying-fractions.fraction-product-medium", "numbers.multiplying-fractions.fraction-product-large"];

    private static Instance Question(int a, int b, int c, int d) => new(
        new InstanceIdentity("numbers.test", 1, null),
        "numbers.multiplying-fractions",
        a,
        b,
        new RepresentationRoles(["product-grid"], ["product-grid"]),
        null,
        new NamedVersion("fraction-product-answer", 1),
        QuestionForms.FractionProduct,
        c,
        d);

    private static ValidationResult Judge(Instance question, string text)
    {
        var validator = ValidatorRegistry.Default().Get(question.Validator);
        return validator.Validate(question, validator.Read(text));
    }

    private static IReadOnlyList<StepModel> Steps(Instance question) => StepModels.For(question, "product-grid", StepKind.Help);

    private static int Int(object value) => Convert.ToInt32(value, System.Globalization.CultureInfo.InvariantCulture);

    private static List<(int A, int B, int C, int D)> Pool(string id) =>
        FractionGenerator.Product().EnumerateOperands(Catalog.Definitions[$"{id}@1"]).Select(q => (q.A, q.B, q.C!.Value, q.D!.Value)).ToList();

    // The generator (FR-001, FR-002, FR-006).

    [Theory]
    [InlineData("numbers.multiplying-fractions.fraction-product-small", 48)]
    [InlineData("numbers.multiplying-fractions.fraction-product-medium", 98)]
    [InlineData("numbers.multiplying-fractions.fraction-product-large", 196)]
    public void Each_family_has_its_questions(string id, int size)
    {
        var questions = Pool(id);
        Assert.Equal(size, questions.Distinct().Count());
        Assert.Equal(size, QuestionPool.For(Catalog.Definitions[$"{id}@1"], GeneratorRegistry.Default()).Questions.Count);
        Assert.All(questions, q => Assert.True(FractionProduct.Supports(q.A, q.B, q.C, q.D)));
        Assert.All(questions, q => Assert.Equal(id != Families[2], q.A == 1));
        Assert.All(questions, q => Assert.Equal(id == Families[0], q.C == 1));
    }

    [Theory]
    [InlineData(1, 2, 1, 3, true)]
    [InlineData(7, 8, 7, 8, true)]
    [InlineData(1, 2, 1, 2, false)] // 1/4 also by adding the denominators
    [InlineData(2, 4, 1, 3, false)] // not in lowest terms
    [InlineData(1, 3, 4, 6, false)]
    [InlineData(3, 3, 1, 2, false)] // a whole
    [InlineData(0, 3, 1, 2, false)]
    [InlineData(1, 9, 1, 2, false)]
    [InlineData(1, 2, 1, 9, false)]
    [InlineData(1, int.MaxValue, 1, 2, false)]
    public void Only_proper_fractions_in_lowest_terms_that_the_figure_can_draw_are_asked(int a, int b, int c, int d, bool supported) =>
        Assert.Equal(supported, FractionProduct.Supports(a, b, c, d));

    [Fact]
    public void The_prompt_writes_both_fractions() => Assert.Equal("2/3 · 4/5", Question(2, 3, 4, 5).Prompt);

    // Judging (FR-001, FR-004).

    [Theory]
    [InlineData(2, 3, 4, 5, "8/15", "fprod.correct")]
    [InlineData(2, 3, 4, 5, "16 / 30", "fprod.correct")]
    [InlineData(3, 4, 2, 3, "6/12", "fprod.correct")]
    [InlineData(3, 4, 2, 3, "1/2", "fprod.correct")]
    [InlineData(2, 3, 4, 5, "8", "fprod.count")]
    [InlineData(2, 3, 4, 5, "8/8", "fprod.denominators")]
    [InlineData(2, 5, 4, 5, "8/5", "fprod.denominators")] // the denominator both share, kept
    [InlineData(2, 5, 2, 5, "4/10", "fprod.denominators")] // 2 + 2 and 2 · 2 alike: the denominators are wrong either way
    [InlineData(2, 3, 4, 5, "6/8", "fprod.parts")]
    [InlineData(2, 3, 4, 5, "3/4", "fprod.parts")] // the same, simplified
    [InlineData(1, 3, 1, 3, "2/6", "fprod.parts")] // as written, though 2/6 is 1/3
    [InlineData(1, 3, 1, 3, "1/3", "fprod.denominators")]
    [InlineData(1, 3, 1, 3, "1/6", "fprod.denominators")]
    [InlineData(2, 3, 4, 5, "22/15", "fprod.sum")]
    [InlineData(2, 3, 4, 5, "10/12", "fprod.crossed")]
    [InlineData(2, 3, 4, 5, "12/10", "fprod.crossed")]
    [InlineData(2, 3, 4, 5, "7/15", "fprod.generic")]
    [InlineData(2, 3, 4, 5, "-8/15", "fprod.generic")]
    public void An_answer_is_named_by_its_value(int a, int b, int c, int d, string text, string code)
    {
        var result = Judge(Question(a, b, c, d), text);
        Assert.Equal(code, result.Code);
        Assert.Equal(code == "fprod.correct", result.Values.ContainsKey("x"));
    }

    [Fact]
    public void Every_registered_code_is_given_and_no_slip_is_ever_right()
    {
        var emitted = Catalog.Validators["fraction-product-answer@1"].Emits.ToList();
        Assert.Equal(FeedbackCodes.FractionProductMisconceptions, emitted);
        Assert.Equal(emitted, new[] { "8", "8/8", "6/8", "22/15", "10/12", "7/15" }.Select(text => Judge(Question(2, 3, 4, 5), text).Code));
        foreach (var (a, b, c, d) in Families.SelectMany(Pool))
        {
            var (top, bottom) = FractionProduct.Answer(a, b, c, d);
            (int Top, int Bottom)[] slips = [(a * c, b + d), (a + c, b + d), ((a * d) + (c * b), b * d), (a * d, b * c), (b * c, a * d), .. b == d ? [(a * c, b)] : Array.Empty<(int, int)>()];
            Assert.All(slips, slip => Assert.NotEqual(slip.Top * bottom, top * slip.Bottom));
        }
    }

    // The working (FR-003).

    [Theory]
    [InlineData(2, 3, 4, 5, 15, 8, null)]
    [InlineData(3, 4, 2, 3, 12, 6, "1/2")]
    public void The_working_shades_cuts_across_and_names_the_product_last(int a, int b, int c, int d, int all, int taken, string? lowest)
    {
        var steps = Steps(Question(a, b, c, d));
        Assert.Equal(["explain.fractionProduct.columns", "explain.fractionProduct.rows", lowest is null ? "explain.fractionProduct.solved" : "explain.fractionProduct.solvedLowest"], steps.Select(s => s.Text.Code));
        Assert.Equal([false, false, true], steps.Select(s => s.Reveals));
        Assert.All(steps, s => Assert.Equal((b, a), (Int(s.Visual["columns"]), Int(s.Visual["shaded"]))));
        Assert.False(steps[0].Visual.ContainsKey("rows"));
        Assert.Equal((d, all), (Int(steps[1].Visual["rows"]), Int(steps[1].Visual["all"])));
        Assert.All(steps.Take(2), s => Assert.False(s.Visual.ContainsKey("taken") || s.Visual.ContainsKey("chosen") || s.Visual.ContainsKey("x")));
        Assert.Equal((c, taken, (object)$"{taken}/{all}"), (Int(steps[2].Visual["chosen"]), Int(steps[2].Visual["taken"]), steps[2].Visual["x"]));
        Assert.Equal(lowest, steps[2].Visual.TryGetValue("lowest", out var y) ? y : null);
    }

    [Fact]
    public void Every_question_has_help_that_keeps_its_answer_to_the_last_step()
    {
        foreach (var (a, b, c, d) in Families.SelectMany(Pool))
        {
            var question = Question(a, b, c, d);
            var steps = Steps(question);
            Assert.Equal("fprod.correct", Judge(question, (string)steps[^1].Visual["x"]).Code);
            Assert.All(steps, s => Assert.Contains(s.Text.Code, StepModels.TextCodes));
            Assert.All(steps.Take(2), s => Assert.False(s.Text.Values.ContainsKey("x") || s.Text.Values.ContainsKey("e")));
        }
    }

    [Fact]
    public void Fractions_the_working_cannot_show_are_refused()
    {
        Assert.Throws<UnsupportedStepsException>(() => Steps(Question(2, 4, 1, 3)));
        Assert.Throws<UnsupportedStepsException>(() => StepModels.ForValues(2, 3, "product-grid", StepKind.Help, 4, null, QuestionForms.FractionProduct));
    }

    // Lessons (FR-005).

    [Theory]
    [InlineData(2, 3, 4, 5, true)]
    [InlineData(4, 5, 2, 3, true)] // the same two fractions
    [InlineData(2, 5, 4, 7, false)]
    [InlineData(2, 3, 3, 5, false)]
    public void A_visual_of_the_same_fractions_shows_the_answer(int a, int b, int c, int d, bool discloses)
    {
        var visual = new LessonVisual(QuestionForms.FractionProduct, new Dictionary<string, int> { ["a"] = 2, ["b"] = 3, ["c"] = 4, ["d"] = 5 });
        Assert.Equal(discloses, LessonDisclosure.For(new LessonFacts([], [visual]), Question(a, b, c, d)).Discloses);
    }

    [Theory]
    [InlineData("\\frac{3}{4} \\cdot \\frac{2}{3} = \\frac{6}{12} = \\frac{1}{2}", true)]
    [InlineData("\\frac{2}{3} \\cdot \\frac{3}{4} = \\frac{1}{2}", true)]
    [InlineData("\\frac{3}{4} \\cdot \\frac{2}{3} = \\frac{3 \\cdot 2}{4 \\cdot 3} = \\frac{6}{12}", true)]
    [InlineData("\\frac{3 \\cdot 2}{4 \\cdot 3} = \\frac{6}{12}", true)]
    [InlineData("\\frac{1}{2} = \\frac{3}{4} \\times \\frac{2}{3}", true)]
    [InlineData("(3/4) \\cdot (2/3) = 1/2", true)]
    [InlineData("(3/4)(2/3) = 1/2", true)] // no sign (PR 146 review)
    [InlineData("\\frac{3}{4} \\cdot \\frac{2}{3} = 0,5", true)] // (PR 143 review)
    [InlineData("\\left(\\frac{3}{4}\\right) \\cdot \\left(\\frac{2}{3}\\right) = \\frac{1}{2}", true)]
    [InlineData("(3 \\cdot 2)/(4 \\cdot 3) = 6/12", true)]
    [InlineData("\\frac{3}{4} \\cdot \\frac{2}{3}", false)] // no result
    [InlineData("\\frac{3}{4} \\cdot \\frac{2}{3} = \\frac{6}{7}", false)] // a slip
    [InlineData("\\frac{3}{4} - \\frac{1}{4} = \\frac{1}{2}", false)] // another calculation
    [InlineData("\\frac{6}{12} = \\frac{1}{2}", false)]
    public void The_product_written_out_shows_it(string written, bool discloses) =>
        Assert.Equal(discloses, LessonDisclosure.For(new LessonFacts([new LessonExpression(written)], []), Question(3, 4, 2, 3)).Discloses);

    [Fact]
    public void The_check_asks_nothing_the_lesson_has_answered()
    {
        foreach (var lang in new[] { "nb", "en" })
        {
            var facts = Catalog.Translation("multiplying-fractions", lang).Facts;
            Assert.Empty(Catalog.Checks["numbers.multiplying-fractions.check@1"].Questions
                .Select(q => Resolver.Resolve(new InstanceIdentity(q.Definition, q.Version, Seed.Parse(q.Seed!))))
                .Where(question => LessonDisclosure.For(facts, question).Discloses)
                .Select(question => question.Prompt));
            Assert.All(new[] { (1, 2, 1, 3), (2, 3, 4, 5), (3, 4, 2, 3) }, q => Assert.True(LessonDisclosure.For(facts, Question(q.Item1, q.Item2, q.Item3, q.Item4)).Discloses));
            // What it leaves to try stays unanswered, and each could be asked.
            Assert.All(new[] { (1, 4, 1, 5), (1, 3, 3, 5), (2, 5, 3, 4) }, q =>
            {
                Assert.True(FractionProduct.Supports(q.Item1, q.Item2, q.Item3, q.Item4));
                Assert.False(LessonDisclosure.For(facts, Question(q.Item1, q.Item2, q.Item3, q.Item4)).Discloses);
            });
        }
    }

    // The loader (FR-002).

    private static ContentCatalog LoadFixed(int a, int b, int c, int d, string answer)
    {
        using var temp = new TempContent();
        temp.CopyRepositoryContent();
        temp.Rewrite("exercises/numbers/fraction-product-small.json", text =>
        {
            var definition = System.Text.Json.Nodes.JsonNode.Parse(text)!.AsObject();
            definition.Remove("generator");
            definition["source"] = "fixed";
            definition["instance"] = System.Text.Json.Nodes.JsonNode.Parse($$"""{ "prompt": { "a": {{a}}, "b": {{b}}, "c": {{c}}, "d": {{d}} }, "validation": { "answer": "{{answer}}" } }""");
            return definition.ToJsonString();
        });
        // The check asks this family by seed, and a fixed question has none.
        temp.Rewrite("checks/numbers/multiplying-fractions.json", text =>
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
        var question = new InstanceResolver(LoadFixed(2, 3, 4, 5, "8/15"), GeneratorRegistry.Default(), ValidatorRegistry.Default()).Resolve(new InstanceIdentity(Families[0], 1, null));
        Assert.Equal("2/3 · 4/5", question.Prompt);
        Assert.Equal("fprod.correct", Judge(question, "8/15").Code);
    }

    [Theory]
    [InlineData(1, 2, 1, 2, "1/4")]
    [InlineData(2, 4, 1, 3, "2/12")]
    public void A_fixed_question_the_working_cannot_show_fails_fast(int a, int b, int c, int d, string answer) =>
        Assert.Contains("a fixed question on a fraction times a fraction needs", Assert.Throws<ContentLoadException>(() => LoadFixed(a, b, c, d, answer)).Message, StringComparison.Ordinal);
}
