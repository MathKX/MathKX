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
/// A fraction divided by a fraction (specs/060): the generator, judging an answer, the two bars in the working, and when a
/// lesson shows the answer. The question is <c>a/b : c/d</c>.
/// </summary>
public sealed class FractionQuotientTests
{
    private static readonly ContentCatalog Catalog = ContentLoader.Load(RepositoryContent.Root);
    private static readonly InstanceResolver Resolver = new(Catalog, GeneratorRegistry.Default(), ValidatorRegistry.Default());
    private static readonly string[] Families = ["numbers.dividing-fractions.fraction-quotient-small", "numbers.dividing-fractions.fraction-quotient-medium", "numbers.dividing-fractions.fraction-quotient-large"];

    private static Instance Question(int a, int b, int c, int d) => new(
        new InstanceIdentity("numbers.test", 1, null),
        "numbers.dividing-fractions",
        a,
        b,
        new RepresentationRoles(["quotient-bars"], ["quotient-bars"]),
        null,
        new NamedVersion("fraction-quotient-answer", 1),
        QuestionForms.FractionQuotient,
        c,
        d);

    private static ValidationResult Judge(Instance question, string text)
    {
        var validator = ValidatorRegistry.Default().Get(question.Validator);
        return validator.Validate(question, validator.Read(text));
    }

    private static IReadOnlyList<StepModel> Steps(Instance question) => StepModels.For(question, "quotient-bars", StepKind.Help);

    private static int Int(object value) => Convert.ToInt32(value, System.Globalization.CultureInfo.InvariantCulture);

    private static List<(int A, int B, int C, int D)> Pool(string id) =>
        FractionGenerator.Quotient().EnumerateOperands(Catalog.Definitions[$"{id}@1"]).Select(q => (q.A, q.B, q.C!.Value, q.D!.Value)).ToList();

    // The generator (FR-001, FR-002, FR-006).

    [Theory]
    [InlineData("numbers.dividing-fractions.fraction-quotient-small", 44, 1, 1)]
    [InlineData("numbers.dividing-fractions.fraction-quotient-medium", 32, 2, 4)]
    [InlineData("numbers.dividing-fractions.fraction-quotient-large", 128, 6, 24)]
    public void Each_family_has_its_questions(string id, int size, int fewest, int most)
    {
        var questions = Pool(id);
        Assert.Equal(size, questions.Distinct().Count());
        Assert.Equal(size, QuestionPool.For(Catalog.Definitions[$"{id}@1"], GeneratorRegistry.Default()).Questions.Count);
        Assert.All(questions, q => Assert.True(FractionQuotient.Supports(q.A, q.B, q.C, q.D)));
        Assert.All(questions, q => Assert.InRange(FractionQuotient.Cuts(q.B, q.D), fewest, most));
    }

    [Fact]
    public void Every_question_that_can_be_asked_is_in_one_family()
    {
        var numbers = Enumerable.Range(1, 9).ToList();
        var askable = (from a in numbers from b in numbers from c in numbers from d in numbers where FractionQuotient.Supports(a, b, c, d) select (a, b, c, d)).ToHashSet();
        Assert.Equal(askable.Count, Families.Sum(id => Pool(id).Count));
        Assert.True(askable.SetEquals(Families.SelectMany(Pool)));
    }

    [Theory]
    [InlineData(3, 4, 2, 3, true)]
    [InlineData(6, 7, 2, 7, true)] // 3
    [InlineData(7, 8, 1, 3, true)] // 24 parts
    [InlineData(3, 4, 1, 8, false)] // 6, and 3/4 is 6/8
    [InlineData(4, 5, 2, 5, false)] // 2, a numerator
    [InlineData(1, 4, 1, 2, false)] // 1/2, the second fraction
    [InlineData(2, 3, 2, 3, false)] // 1
    [InlineData(2, 5, 3, 8, false)] // 40 parts
    [InlineData(2, 4, 1, 3, false)] // not in lowest terms
    [InlineData(5, 3, 1, 2, false)]
    [InlineData(0, 3, 1, 2, false)]
    [InlineData(1, 9, 1, 3, false)]
    [InlineData(1, int.MaxValue, 1, 2, false)]
    public void Only_fractions_the_bars_can_show_with_an_answer_they_do_not_are_asked(int a, int b, int c, int d, bool supported) =>
        Assert.Equal(supported, FractionQuotient.Supports(a, b, c, d));

    [Fact]
    public void The_prompt_writes_both_fractions() => Assert.Equal("3/4 : 2/3", Question(3, 4, 2, 3).Prompt);

    // Judging (FR-001, FR-004).

    [Theory]
    [InlineData(3, 4, 2, 3, "9/8", "fquot.correct")]
    [InlineData(3, 4, 2, 3, "18 / 16", "fquot.correct")]
    [InlineData(6, 7, 2, 7, "3", "fquot.correct")]
    [InlineData(6, 7, 2, 7, "6/2", "fquot.correct")]
    [InlineData(3, 4, 2, 3, "6/12", "fquot.product")]
    [InlineData(3, 4, 2, 3, "1/2", "fquot.product")]
    [InlineData(3, 4, 2, 3, "8/9", "fquot.flipped")]
    [InlineData(3, 4, 2, 3, "3/2", "fquot.numerators")]
    [InlineData(6, 7, 2, 7, "3/7", "fquot.kept")]
    [InlineData(3, 4, 2, 3, "9/96", "fquot.kept")]
    [InlineData(3, 4, 2, 3, "1", "fquot.generic")]
    [InlineData(3, 4, 2, 3, "-9/8", "fquot.generic")]
    public void An_answer_is_named_by_its_value(int a, int b, int c, int d, string text, string code)
    {
        var result = Judge(Question(a, b, c, d), text);
        Assert.Equal(code, result.Code);
        Assert.Equal(code == "fquot.correct", result.Values.ContainsKey("x"));
    }

    [Fact]
    public void Every_registered_code_is_given_and_no_slip_is_ever_right()
    {
        var emitted = Catalog.Validators["fraction-quotient-answer@1"].Emits.ToList();
        Assert.Equal(FeedbackCodes.FractionQuotientMisconceptions, emitted);
        Assert.Equal(emitted, new[] { "6/12", "8/9", "3/2", "9/96", "1" }.Select(text => Judge(Question(3, 4, 2, 3), text).Code));
        foreach (var (a, b, c, d) in Families.SelectMany(Pool))
        {
            var (top, bottom) = FractionQuotient.Answer(a, b, c, d);
            var (parts, first, second) = UnlikeFractions.Rewritten(a, b, c, d);
            Assert.Equal(top * b * c, bottom * a * d); // the same as a/b · d/c
            (int Top, int Bottom)[] slips = [(a * c, b * d), (second, first), (first, second * parts), .. b == d ? Array.Empty<(int, int)>() : [(a, c)]];
            Assert.All(slips, slip => Assert.NotEqual(slip.Top * bottom, top * slip.Bottom));
        }
    }

    [Theory]
    [InlineData(6, 7, 2, 7, 3, null)]
    [InlineData(5, 8, 3, 4, 5, 6)]
    public void The_answer_has_a_denominator_only_when_it_is_not_whole(int a, int b, int c, int d, int value, int? denominator)
    {
        var question = Question(a, b, c, d);
        var validator = ValidatorRegistry.Default().Get(question.Validator);
        Assert.Equal((value, denominator), (validator.ExpectedAnswer(question), validator.ExpectedDenominator(question)));
    }

    // The working (FR-003).

    [Theory]
    [InlineData(3, 4, 2, 3, "cut", 12, 9, 8, 1, 1, "9/8", null)]
    [InlineData(1, 2, 3, 4, "cut", 4, 2, 3, 0, 2, "2/3", null)]
    [InlineData(6, 7, 2, 7, "same", 7, 6, 2, 3, 0, "3", null)]
    [InlineData(5, 6, 1, 4, "cut", 12, 10, 3, 3, 1, "10/3", null)]
    [InlineData(2, 3, 1, 2, "cut", 6, 4, 3, 1, 1, "4/3", null)]
    [InlineData(6, 7, 4, 7, "same", 7, 6, 4, 1, 2, "6/4", "3/2")]
    public void The_working_makes_the_parts_alike_and_divides_them_last(int a, int b, int c, int d, string middle, int parts, int first, int second, int times, int rest, string x, string? lowest)
    {
        var steps = Steps(Question(a, b, c, d));
        Assert.Equal(["explain.fractionQuotient.show", $"explain.fractionQuotient.{middle}", lowest is null ? "explain.fractionQuotient.solved" : "explain.fractionQuotient.solvedLowest"], steps.Select(s => s.Text.Code));
        Assert.Equal([false, false, true], steps.Select(s => s.Reveals));
        Assert.Equal((b, a, d, c), (Int(steps[0].Visual["firstParts"]), Int(steps[0].Visual["first"]), Int(steps[0].Visual["secondParts"]), Int(steps[0].Visual["second"])));
        Assert.All(steps.Skip(1), s => Assert.Equal((parts, first, parts, second), (Int(s.Visual["firstParts"]), Int(s.Visual["first"]), Int(s.Visual["secondParts"]), Int(s.Visual["second"]))));
        Assert.Equal((parts / b, parts / d), (Int(steps[1].Visual["firstCut"]), Int(steps[1].Visual["secondCut"])));
        Assert.All(steps.Take(2), s => Assert.False(s.Visual.ContainsKey("times") || s.Visual.ContainsKey("rest") || s.Visual.ContainsKey("x")));
        Assert.Equal((times, rest, (object)x), (Int(steps[2].Visual["times"]), Int(steps[2].Visual["rest"]), steps[2].Visual["x"]));
        Assert.Equal(lowest, steps[2].Visual.TryGetValue("lowest", out var y) ? y : null);
    }

    [Fact]
    public void Every_question_has_help_that_keeps_its_answer_to_the_last_step()
    {
        foreach (var (a, b, c, d) in Families.SelectMany(Pool))
        {
            var question = Question(a, b, c, d);
            var steps = Steps(question);
            Assert.Equal("fquot.correct", Judge(question, (string)steps[^1].Visual["x"]).Code);
            if (steps[^1].Visual.TryGetValue("lowest", out var lowest))
            {
                Assert.Equal("fquot.correct", Judge(question, (string)lowest).Code);
            }

            Assert.All(steps, s => Assert.Contains(s.Text.Code, StepModels.TextCodes));
            // Neither a number nor a fraction shown before the last step is the answer.
            // firstCut and secondCut only say where to draw the joints between the question's own parts.
            var shown = steps.Take(2).SelectMany(s => s.Visual.Where(v => !v.Key.EndsWith("Cut", StringComparison.Ordinal)).Select(v => v.Value).Concat(s.Text.Values.Values)).Select(v => $"{Int(v)}")
                .Concat(steps.Take(2).SelectMany(s => new[] { $"{s.Visual["first"]}/{s.Visual["firstParts"]}", $"{s.Visual["second"]}/{s.Visual["secondParts"]}" }));
            Assert.All(shown.Where(text => text != "1"), text => Assert.NotEqual("fquot.correct", Judge(question, text).Code));
        }
    }

    [Fact]
    public void Fractions_the_working_cannot_show_are_refused()
    {
        Assert.Throws<UnsupportedStepsException>(() => Steps(Question(3, 4, 1, 8)));
        Assert.Throws<UnsupportedStepsException>(() => StepModels.ForValues(3, 4, "quotient-bars", StepKind.Help, 2, null, QuestionForms.FractionQuotient));
    }

    // Lessons (FR-005).

    [Theory]
    [InlineData(3, 4, 2, 3, true)]
    [InlineData(2, 3, 3, 4, false)] // the other way round is another question
    [InlineData(3, 4, 1, 3, false)]
    public void A_visual_of_the_same_fractions_shows_the_answer(int a, int b, int c, int d, bool discloses)
    {
        var visual = new LessonVisual(QuestionForms.FractionQuotient, new Dictionary<string, int> { ["a"] = 3, ["b"] = 4, ["c"] = 2, ["d"] = 3 });
        Assert.Equal(discloses, LessonDisclosure.For(new LessonFacts([], [visual]), Question(a, b, c, d)).Discloses);
    }

    [Theory]
    [InlineData("\\frac{3}{4} : \\frac{2}{3} = \\frac{9}{8}", true)]
    [InlineData("\\frac{3}{4} ÷ \\frac{2}{3} = \\frac{9}{12} ÷ \\frac{8}{12} = \\frac{18}{16}", true)]
    [InlineData("\\frac{3}{4} \\div \\frac{2}{3} = \\frac{9}{8}", true)]
    [InlineData("(3/4) : (2/3) = 9/8", true)]
    [InlineData("\\frac{\\frac{3}{4}}{\\frac{2}{3}} = \\frac{9}{8}", true)]
    [InlineData("\\frac{3}{4} \\cdot \\frac{3}{2} = \\frac{9}{8}", true)]
    [InlineData("\\frac{3 \\cdot 3}{4 \\cdot 2} = \\frac{9}{8}", true)]
    [InlineData("\\frac{3}{4} : \\frac{2}{3} = 1.125", true)] // as a decimal (PR 143 review)
    [InlineData("\\frac{3}{4} : \\frac{2}{3} = 1,125", true)]
    [InlineData("\\frac{3}{4} : \\frac{2}{3} = 1{,}125", true)]
    [InlineData("\\frac{3}{4} : \\frac{2}{3} = 1\\frac{1}{8}", true)]
    [InlineData("\\frac{3}{4} : \\frac{2}{3} = 1,12", false)]
    [InlineData("\\frac{3}{4} : \\frac{2}{3}", false)] // no result
    [InlineData("\\frac{3}{4} : \\frac{2}{3} = \\frac{8}{9}", false)] // a slip
    [InlineData("\\frac{2}{3} : \\frac{3}{4} = \\frac{8}{9}", false)] // the other way round
    [InlineData("\\frac{3}{4} \\cdot \\frac{2}{3} = \\frac{1}{2}", false)] // the product
    public void The_quotient_written_out_shows_it(string written, bool discloses) =>
        Assert.Equal(discloses, LessonDisclosure.For(new LessonFacts([new LessonExpression(written)], []), Question(3, 4, 2, 3)).Discloses);

    [Theory]
    [InlineData("\\frac{3}{4} \\cdot 2 = \\frac{3}{2}", true)] // a half turned over is 2 (PR 143 review)
    [InlineData("2 \\cdot \\frac{3}{4} = 1,5", true)]
    [InlineData("\\frac{3 \\cdot 2}{4} = \\frac{6}{4}", true)]
    [InlineData("\\frac{3}{4} \\cdot \\frac{2}{1} = 1\\frac{1}{2}", true)]
    [InlineData("\\frac{3}{4} \\cdot 2", false)]
    public void A_unit_fraction_may_be_turned_over_to_a_whole_number(string written, bool discloses) =>
        Assert.Equal(discloses, LessonDisclosure.For(new LessonFacts([new LessonExpression(written)], []), Question(3, 4, 1, 2)).Discloses);

    [Fact]
    public void A_whole_answer_written_out_shows_it() =>
        Assert.True(LessonDisclosure.For(new LessonFacts([new LessonExpression("\\frac{6}{7} : \\frac{2}{7} = 3")], []), Question(6, 7, 2, 7)).Discloses);

    [Fact]
    public void The_check_asks_nothing_the_lesson_has_answered()
    {
        foreach (var lang in new[] { "nb", "en" })
        {
            var facts = Catalog.Translation("dividing-fractions", lang).Facts;
            Assert.Empty(Catalog.Checks["numbers.dividing-fractions.check@1"].Questions
                .Select(q => Resolver.Resolve(new InstanceIdentity(q.Definition, q.Version, Seed.Parse(q.Seed!))))
                .Where(question => LessonDisclosure.For(facts, question).Discloses)
                .Select(question => question.Prompt));
            Assert.All(new[] { (6, 7, 2, 7), (3, 4, 2, 3), (1, 2, 3, 4) }, q => Assert.True(LessonDisclosure.For(facts, Question(q.Item1, q.Item2, q.Item3, q.Item4)).Discloses));
            // What it leaves to try stays unanswered, and each could be asked.
            Assert.All(new[] { (5, 7, 3, 7), (5, 8, 3, 4), (2, 5, 1, 2) }, q =>
            {
                Assert.True(FractionQuotient.Supports(q.Item1, q.Item2, q.Item3, q.Item4));
                Assert.False(LessonDisclosure.For(facts, Question(q.Item1, q.Item2, q.Item3, q.Item4)).Discloses);
            });
        }
    }

    // The loader (FR-002).

    private static ContentCatalog LoadFixed(int a, int b, int c, int d, string answer)
    {
        using var temp = new TempContent();
        temp.CopyRepositoryContent();
        temp.Rewrite("exercises/numbers/fraction-quotient-small.json", text =>
        {
            var definition = System.Text.Json.Nodes.JsonNode.Parse(text)!.AsObject();
            definition.Remove("generator");
            definition["source"] = "fixed";
            definition["instance"] = System.Text.Json.Nodes.JsonNode.Parse($$"""{ "prompt": { "a": {{a}}, "b": {{b}}, "c": {{c}}, "d": {{d}} }, "validation": { "answer": "{{answer}}" } }""");
            return definition.ToJsonString();
        });
        // The check asks this family by seed, and a fixed question has none.
        temp.Rewrite("checks/numbers/dividing-fractions.json", text =>
        {
            var check = System.Text.Json.Nodes.JsonNode.Parse(text)!.AsObject();
            check["questions"]!.AsArray().Single(q => (string?)q!["definition"] == Families[0])!.AsObject().Remove("seed");
            return check.ToJsonString();
        });
        return ContentLoader.Load(temp.Root);
    }

    [Theory]
    [InlineData(3, 4, 2, 3, "9/8")]
    [InlineData(6, 7, 2, 7, "3")]
    public void A_fixed_question_loads_and_resolves(int a, int b, int c, int d, string answer)
    {
        var question = new InstanceResolver(LoadFixed(a, b, c, d, answer), GeneratorRegistry.Default(), ValidatorRegistry.Default()).Resolve(new InstanceIdentity(Families[0], 1, null));
        Assert.Equal($"{a}/{b} : {c}/{d}", question.Prompt);
        Assert.Equal("fquot.correct", Judge(question, answer).Code);
    }

    [Theory]
    [InlineData(3, 4, 1, 8, "6")]
    [InlineData(2, 5, 3, 8, "16/15")]
    public void A_fixed_question_the_working_cannot_show_fails_fast(int a, int b, int c, int d, string answer) =>
        Assert.Contains("a fixed question on a fraction divided by a fraction needs", Assert.Throws<ContentLoadException>(() => LoadFixed(a, b, c, d, answer)).Message, StringComparison.Ordinal);
}
