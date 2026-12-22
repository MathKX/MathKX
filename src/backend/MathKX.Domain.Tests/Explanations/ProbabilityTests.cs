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
/// The probability of one draw (specs/057): the generator, how a question is written, judging an answer, the balls in the
/// working, and when a lesson shows the answer. A bag holds <c>a</c> red and <c>b</c> blue balls, and the question asks for
/// the probability of drawing a red one.
/// </summary>
public sealed class ProbabilityTests
{
    private static readonly ContentCatalog Catalog = ContentLoader.Load(RepositoryContent.Root);
    private static readonly InstanceResolver Resolver = new(Catalog, GeneratorRegistry.Default(), ValidatorRegistry.Default());
    private static readonly string[] Families = ["statistics.probability.probability-small", "statistics.probability.probability-medium", "statistics.probability.probability-large"];

    private static Instance Question(int a, int b) => new(
        new InstanceIdentity("statistics.test", 1, null),
        "statistics.probability",
        a,
        b,
        new RepresentationRoles(["probability-balls"], ["probability-balls"]),
        null,
        new NamedVersion("probability-answer", 1),
        QuestionForms.Probability);

    private static ValidationResult Judge(Instance question, string text)
    {
        var validator = ValidatorRegistry.Default().Get(question.Validator);
        return validator.Validate(question, validator.Read(text));
    }

    private static IReadOnlyList<StepModel> Steps(Instance question) => StepModels.For(question, "probability-balls", StepKind.Help);

    private static int Int(object value) => Convert.ToInt32(value, System.Globalization.CultureInfo.InvariantCulture);

    private static IEnumerable<Operands> Pool(string id) => SignedGenerator.Probability().EnumerateOperands(Catalog.Definitions[$"{id}@1"]);

    // The generator (FR-001, FR-002, FR-006).

    [Theory]
    [InlineData("statistics.probability.probability-small", 14, 5, 8)]
    [InlineData("statistics.probability.probability-medium", 30, 9, 12)]
    [InlineData("statistics.probability.probability-large", 108, 13, 20)]
    public void Each_family_has_its_bags(string id, int size, int least, int most)
    {
        var questions = Pool(id).ToList();
        Assert.Equal(size, QuestionPool.For(Catalog.Definitions[$"{id}@1"], GeneratorRegistry.Default()).Questions.Count);
        Assert.Equal(size, questions.Distinct().Count());
        Assert.All(questions, q => Assert.True(Probability.Supports(q.A, q.B) && q.A + q.B >= least && q.A + q.B <= most));
        Assert.All(questions, q => Assert.Null(q.C));
    }

    [Fact]
    public void The_smallest_family_starts_with_two_red_of_five() =>
        Assert.Equal([new Operands(2, 3), new Operands(3, 2), new Operands(2, 4)], Pool(Families[0]).Take(3));

    [Theory]
    [InlineData(2, 2, true)]
    [InlineData(18, 2, true)]
    [InlineData(1, 5, false)] // "1 røde" and "1 red balls" would read wrong
    [InlineData(5, 1, false)]
    [InlineData(11, 10, false)] // 21 balls
    [InlineData(int.MaxValue, int.MaxValue, false)]
    public void A_bag_has_two_of_each_colour_and_twenty_in_all(int a, int b, bool supported) => Assert.Equal(supported, Probability.Supports(a, b));

    [Fact]
    public void The_prompt_names_the_form_and_both_numbers() => Assert.Equal("probability(3, 5)", Question(3, 5).Prompt);

    // Judging (FR-001, FR-004).

    [Theory]
    [InlineData(4, 2, "4/6", "chance.correct")]
    [InlineData(4, 2, "2/3", "chance.correct")] // any equal fraction
    [InlineData(4, 2, " 8 / 12 ", "chance.correct")]
    [InlineData(4, 2, "4", "chance.count")]
    [InlineData(4, 2, "4/2", "chance.toOther")]
    [InlineData(4, 2, "2/1", "chance.toOther")] // the same slip, simplified
    [InlineData(4, 2, "2/6", "chance.other")]
    [InlineData(4, 2, "1/3", "chance.other")]
    [InlineData(4, 2, "6/4", "chance.flipped")]
    [InlineData(4, 2, "3/2", "chance.flipped")]
    [InlineData(4, 2, "1/6", "chance.one")]
    [InlineData(4, 2, "3/6", "chance.generic")]
    [InlineData(4, 2, "-4/6", "chance.generic")]
    [InlineData(3, 3, "3/6", "chance.correct")] // as many of each: blue is as probable as red
    [InlineData(3, 3, "3/3", "chance.toOther")]
    public void An_answer_is_named_by_its_value(int a, int b, string text, string code)
    {
        var result = Judge(Question(a, b), text);
        Assert.Equal(code, result.Code);
        Assert.Equal(code == "chance.correct", result.Values.ContainsKey("x"));
    }

    [Theory]
    [InlineData("rød")]
    [InlineData("4/0")]
    [InlineData("")]
    public void Text_that_is_no_fraction_is_not_judged_wrong(string text) =>
        Assert.StartsWith("invalid.", Judge(Question(4, 2), text).Code, StringComparison.Ordinal);

    [Fact]
    public void No_slip_is_ever_right_and_no_two_are_equal()
    {
        foreach (var (a, b) in Families.SelectMany(Pool).Select(q => (q.A, q.B)))
        {
            var total = a + b;
            var named = new Dictionary<string, (int Top, int Bottom)> { ["toOther"] = (a, b), ["other"] = (b, total), ["flipped"] = (total, a), ["one"] = (1, total) };
            foreach (var (slip, (top, bottom)) in named)
            {
                // With as many of each colour, the probability of blue is the answer.
                var expected = slip == "other" && a == b ? "chance.correct" : $"chance.{slip}";
                Assert.Equal(expected, Judge(Question(a, b), $"{top}/{bottom}").Code);
            }
        }
    }

    [Fact]
    public void Every_registered_code_is_given()
    {
        var emitted = Catalog.Validators["probability-answer@1"].Emits.ToList();
        Assert.Equal(FeedbackCodes.ProbabilityMisconceptions, emitted);
        var given = new[] { "4", "4/2", "2/6", "6/4", "1/6", "5/6" }.Select(text => Judge(Question(4, 2), text).Code);
        Assert.Equal(emitted, given);
    }

    // The working (FR-003).

    [Theory]
    [InlineData(3, 5, "explain.probability.solved", "3/8", null)]
    [InlineData(4, 8, "explain.probability.solvedLowest", "4/12", "1/3")]
    [InlineData(10, 10, "explain.probability.solvedLowest", "10/20", "1/2")]
    public void The_working_shows_the_balls_counts_them_and_names_the_probability_last(int a, int b, string solved, string x, string? lowest)
    {
        var steps = Steps(Question(a, b));
        Assert.Equal(["explain.probability.start", "explain.probability.total", solved], steps.Select(s => s.Text.Code));
        Assert.Equal([false, false, true], steps.Select(s => s.Reveals));
        Assert.All(steps, s => Assert.Equal((a, b), (Int(s.Visual["red"]), Int(s.Visual["blue"]))));
        Assert.False(steps[0].Visual.ContainsKey("all"));
        Assert.Equal(a + b, Int(steps[1].Visual["all"]));
        Assert.All(steps.Take(2), s => Assert.False(s.Visual.ContainsKey("x")));
        Assert.Equal(x, steps[2].Visual["x"]);
        Assert.Equal(lowest, steps[2].Visual.GetValueOrDefault("lowest"));
        Assert.Equal("chance.correct", Judge(Question(a, b), x).Code);
    }

    [Fact]
    public void Bags_the_working_cannot_draw_are_refused()
    {
        Assert.Throws<UnsupportedStepsException>(() => Steps(Question(1, 5)));
        Assert.Throws<UnsupportedStepsException>(() => Steps(Question(11, 10)));
        // It reads a and b only, so a third number would be ignored.
        Assert.Throws<UnsupportedStepsException>(() => StepModels.ForValues(3, 5, "probability-balls", StepKind.Help, 3, null, QuestionForms.Probability));
    }

    // Lessons (FR-005).

    [Theory]
    [InlineData(4, 2, true)]
    [InlineData(2, 4, false)] // the colours the other way round
    [InlineData(6, 3, false)] // the same probability, another bag
    public void A_visual_of_the_same_bag_shows_the_answer(int a, int b, bool discloses)
    {
        var visual = new LessonVisual(QuestionForms.Probability, new Dictionary<string, int> { ["a"] = 4, ["b"] = 2 });
        Assert.Equal(discloses, LessonDisclosure.For(new LessonFacts([], [visual]), Question(a, b)).Discloses);
    }

    [Theory]
    [InlineData("\\frac{4}{4 + 2} = \\frac{4}{6}", true)]
    [InlineData("\\frac{4}{2 + 4} = \\frac{2}{3}", true)] // simplified at once
    [InlineData("\\frac{4}{4 + 2} = \\frac{4}{6} = \\frac{2}{3}", true)]
    [InlineData("4/(4 + 2) = 4/6", true)]
    [InlineData("4 : (4 + 2) = 2/3", true)]
    [InlineData("\\frac{2}{3} = \\frac{4}{4 + 2}", true)]
    [InlineData("\\frac{4}{4 + 2}", false)] // no result
    [InlineData("\\frac{4}{6} = \\frac{2}{3}", false)] // equal fractions, of no bag
    [InlineData("4 + 2 = 6", false)]
    [InlineData("\\frac{2}{4 + 2} = \\frac{2}{6}", false)] // the probability of blue
    public void The_probability_written_out_shows_it(string written, bool discloses) =>
        Assert.Equal(discloses, LessonDisclosure.For(new LessonFacts([new LessonExpression(written)], []), Question(4, 2)).Discloses);

    [Fact]
    public void The_check_asks_nothing_the_lesson_has_answered()
    {
        foreach (var lang in new[] { "nb", "en" })
        {
            var facts = Catalog.Translation("probability", lang).Facts;
            Assert.Empty(Catalog.Checks["statistics.probability.check@1"].Questions
                .Select(q => Resolver.Resolve(new InstanceIdentity(q.Definition, q.Version, Seed.Parse(q.Seed!))))
                .Where(question => LessonDisclosure.For(facts, question).Discloses)
                .Select(question => question.Prompt));
            Assert.True(LessonDisclosure.For(facts, Question(3, 4)).Discloses);
            Assert.True(LessonDisclosure.For(facts, Question(6, 4)).Discloses);
            // What it leaves to try stays unanswered.
            Assert.All(new[] { (2, 6), (5, 7), (8, 12) }, q => Assert.False(LessonDisclosure.For(facts, Question(q.Item1, q.Item2)).Discloses));
        }
    }

    // The loader (FR-002).

    private static ContentCatalog LoadFixed(int a, int b, string answer)
    {
        using var temp = new TempContent();
        temp.CopyRepositoryContent();
        temp.Rewrite("exercises/statistics/probability-small.json", text =>
        {
            var definition = System.Text.Json.Nodes.JsonNode.Parse(text)!.AsObject();
            definition.Remove("generator");
            definition["source"] = "fixed";
            definition["instance"] = System.Text.Json.Nodes.JsonNode.Parse($$"""{ "prompt": { "a": {{a}}, "b": {{b}} }, "validation": { "answer": "{{answer}}" } }""");
            return definition.ToJsonString();
        });
        // The check asks this family by seed, and a fixed question has none.
        temp.Rewrite("checks/statistics/probability.json", text =>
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
        var question = new InstanceResolver(LoadFixed(4, 2, "4/6"), GeneratorRegistry.Default(), ValidatorRegistry.Default()).Resolve(new InstanceIdentity(Families[0], 1, null));
        Assert.Equal("probability(4, 2)", question.Prompt);
        Assert.Equal("chance.correct", Judge(question, "4/6").Code);
    }

    [Theory]
    [InlineData(1, 5, "1/6", "at least 2 of each")]
    [InlineData(11, 10, "11/21", "at most 20 together")]
    public void A_fixed_bag_the_figure_cannot_draw_fails_fast(int a, int b, string answer, string reason) =>
        Assert.Contains(reason, Assert.Throws<ContentLoadException>(() => LoadFixed(a, b, answer)).Message, StringComparison.Ordinal);
}
