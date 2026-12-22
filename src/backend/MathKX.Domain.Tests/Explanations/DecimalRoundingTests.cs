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
/// A decimal rounded to the nearest tenth or whole number (specs/069): the generator, judging an answer, the number line in
/// the working, and when a lesson shows the answer. The number and the place are in hundredths.
/// </summary>
public sealed class DecimalRoundingTests
{
    private static readonly ContentCatalog Catalog = ContentLoader.Load(RepositoryContent.Root);
    private static readonly InstanceResolver Resolver = new(Catalog, GeneratorRegistry.Default(), ValidatorRegistry.Default());
    private static readonly string[] Families = ["numbers.rounding-decimals.decimal-round-small", "numbers.rounding-decimals.decimal-round-medium", "numbers.rounding-decimals.decimal-round-large"];

    private static Instance Question(int a, int b) => new(
        new InstanceIdentity("numbers.test", 1, null),
        "numbers.rounding-decimals",
        a,
        b,
        new RepresentationRoles(["rounding-line-decimal"], ["rounding-line-decimal"]),
        null,
        new NamedVersion("decimal-round-answer", 1),
        QuestionForms.DecimalRound);

    private static ValidationResult Judge(Instance question, string text)
    {
        var validator = ValidatorRegistry.Default().Get(question.Validator);
        return validator.Validate(question, validator.Read(text));
    }

    private static IReadOnlyList<StepModel> Steps(Instance question) => StepModels.For(question, "rounding-line-decimal", StepKind.Help);

    private static List<(int A, int B)> Pool(string id) =>
        SignedGenerator.DecimalRound().EnumerateOperands(Catalog.Definitions[$"{id}@1"]).Select(q => (q.A, q.B)).ToList();

    // The generator (FR-001, FR-002, FR-006).

    [Theory]
    [InlineData("numbers.rounding-decimals.decimal-round-small", 891, 1, 100, 110, 9990)]
    [InlineData("numbers.rounding-decimals.decimal-round-medium", 891, 2, 10, 11, 999)]
    [InlineData("numbers.rounding-decimals.decimal-round-large", 810, 2, 100, 101, 999)]
    public void Each_family_has_its_questions(string id, int size, int decimals, int place, int least, int most)
    {
        var questions = Pool(id);
        Assert.Equal(size, questions.Distinct().Count());
        Assert.All(questions, q => Assert.True(DecimalRounding.Supports(q.A, q.B)));
        Assert.All(questions, q => Assert.Equal((decimals, place), (DecimalRounding.Decimals(q.A), q.B)));
        Assert.Equal((least, most), (questions.Min(q => q.A), questions.Max(q => q.A)));
    }

    [Theory]
    [InlineData(347, 10, true)]
    [InlineData(347, 100, true)]
    [InlineData(470, 100, true)]
    [InlineData(9990, 100, true)]
    [InlineData(11, 10, true)]
    [InlineData(340, 10, false)] // nothing to round away
    [InlineData(400, 100, false)]
    [InlineData(1247, 10, false)] // 12.47 has four digits
    [InlineData(1247, 100, false)]
    [InlineData(9, 10, false)] // not above the place
    [InlineData(73, 100, false)]
    [InlineData(10010, 100, false)]
    [InlineData(0, 10, false)]
    [InlineData(-347, 10, false)]
    [InlineData(347, 1000, false)]
    [InlineData(347, 0, false)]
    public void Only_a_number_with_a_decimal_to_round_away_is_asked(int a, int b, bool supported) => Assert.Equal(supported, DecimalRounding.Supports(a, b));

    [Fact]
    public void The_prompt_names_the_number_and_the_place()
    {
        Assert.Equal("round(3.47, 0.1)", Question(347, 10).Prompt);
        Assert.Equal("round(4.7, 1)", Question(470, 100).Prompt);
    }

    // Judging (FR-001).

    [Theory]
    [InlineData(347, 10, "3,5", "correct")]
    [InlineData(347, 10, "3.50", "correct")]
    [InlineData(347, 10, "3,4", "wrongWay")]
    [InlineData(347, 10, "3,47", "unchanged")]
    [InlineData(347, 10, "3", "place")]
    [InlineData(347, 10, "35", "point")]
    [InlineData(347, 10, "3,6", "generic")]
    [InlineData(347, 10, "0", "generic")]
    [InlineData(347, 10, "-3,5", "generic")]
    [InlineData(347, 10, "999999999999,999999", "generic")]
    [InlineData(47, 10, "0", "place")] // the nearest whole number
    [InlineData(265, 10, "2,7", "correct")]
    [InlineData(265, 10, "2,6", "half")]
    [InlineData(296, 10, "3", "correct")]
    [InlineData(296, 10, "3,0", "correct")]
    [InlineData(296, 10, "2,9", "wrongWay")]
    [InlineData(296, 10, "2,10", "generic")]
    [InlineData(648, 100, "6", "correct")]
    [InlineData(648, 100, "6,0", "correct")]
    [InlineData(648, 100, "7", "chained")]
    [InlineData(648, 100, "6,5", "place")]
    [InlineData(648, 100, "0,6", "point")]
    [InlineData(620, 100, "7", "wrongWay")]
    [InlineData(620, 100, "6,2", "unchanged")]
    [InlineData(450, 100, "5", "correct")]
    [InlineData(450, 100, "4", "half")]
    [InlineData(9970, 100, "100", "correct")]
    [InlineData(9970, 100, "10", "point")]
    public void An_answer_is_named_by_its_value(int a, int b, string text, string code)
    {
        var result = Judge(Question(a, b), text);
        Assert.Equal($"decround.{code}", result.Code);
        Assert.Equal(code == "correct", result.Values.ContainsKey("x"));
    }

    [Fact]
    public void Anything_but_a_number_is_input_guidance() => Assert.Equal("invalid.notADecimal", Judge(Question(347, 10), "tre og en halv").Code);

    [Fact]
    public void Every_registered_code_is_given()
    {
        var emitted = Catalog.Validators["decimal-round-answer@1"].Emits.ToList();
        Assert.Equal(FeedbackCodes.DecimalRoundMisconceptions, emitted);
        (int A, int B, string Text)[] answers = [(265, 10, "2,6"), (648, 100, "7"), (347, 10, "3,4"), (648, 100, "6,48"), (648, 100, "6,5"), (648, 100, "60"), (648, 100, "8")];
        Assert.Equal(emitted, answers.Select(q => Judge(Question(q.A, q.B), q.Text).Code));
    }

    [Fact]
    public void No_slip_is_ever_right_and_each_family_declares_the_codes_it_can_give()
    {
        foreach (var family in Families)
        {
            var given = new HashSet<string>();
            foreach (var (a, b) in Pool(family))
            {
                var x = DecimalRounding.Answer(a, b);
                decimal[] slips = [DecimalRounding.Lower(a, b), DecimalRounding.Upper(a, b), a, DecimalRounding.Answer(a, 10), DecimalRounding.Answer(a, 100), DecimalRounding.Answer(DecimalRounding.Answer(a, 10), 100), x * 10m, x / 10m, x + 1000];
                foreach (var slip in slips.Where(slip => slip != x))
                {
                    given.Add(Judge(Question(a, b), DecimalText.Written(slip / 100m)).Code);
                }
            }

            Assert.DoesNotContain("decround.correct", given);
            Assert.Equal(Catalog.Definitions[$"{family}@1"].MisconceptionCodes!.Order(), given.Order());
        }
    }

    [Fact]
    public void The_answer_is_the_nearest_with_halfway_up()
    {
        foreach (var (a, b) in Families.SelectMany(Pool))
        {
            Assert.Equal(Math.Round((decimal)a / b, MidpointRounding.AwayFromZero) * b, DecimalRounding.Answer(a, b));
        }
    }

    [Fact]
    public void The_example_beside_the_answer_is_never_an_answer() =>
        Assert.DoesNotContain(4025, Families.SelectMany(Pool).Select(q => DecimalRounding.Answer(q.A, q.B)));

    [Fact]
    public void The_answer_is_given_in_hundredths()
    {
        var validator = ValidatorRegistry.Default().Get(new NamedVersion("decimal-round-answer", 1));
        Assert.Equal((ResponseArtifact.Decimal, 350, 100), (validator.AnswerKind, validator.ExpectedAnswer(Question(347, 10)), validator.ExpectedDenominator(Question(347, 10))));
    }

    // The working (FR-003).

    [Theory]
    [InlineData(347, 10, "3.4", "3.5", "3.45", "up", "3.5")]
    [InlineData(342, 10, "3.4", "3.5", "3.45", "down", "3.4")]
    [InlineData(265, 10, "2.6", "2.7", "2.65", "halfUp", "2.7")]
    [InlineData(296, 10, "2.9", "3.0", "2.95", "up", "3.0")] // as many decimals as the place
    [InlineData(304, 10, "3.0", "3.1", "3.05", "down", "3.0")]
    [InlineData(648, 100, "6", "7", "6.5", "down", "6")]
    [InlineData(9970, 100, "99", "100", "99.5", "up", "100")]
    public void The_line_runs_between_the_neighbours_then_marks_halfway_and_the_answer_last(int a, int b, string lower, string upper, string half, string closing, string x)
    {
        var steps = Steps(Question(a, b));
        Assert.Equal(new[] { "between", "half", closing }.Select(t => $"explain.roundingLine.{t}"), steps.Select(s => s.Text.Code));
        Assert.Equal([false, false, true], steps.Select(s => s.Reveals));
        Assert.All(steps, s => Assert.Equal((lower, upper), ((string)s.Visual["lower"], (string)s.Visual["upper"])));
        Assert.Equal(["lower", "upper"], steps[0].Visual.Keys.Order());
        Assert.Equal(["half", "lower", "upper"], steps[1].Visual.Keys.Order());
        Assert.Equal((half, x), ((string)steps[2].Visual["half"], (string)steps[2].Visual["x"]));
    }

    [Fact]
    public void Every_question_has_help_whose_last_step_is_right()
    {
        foreach (var (a, b) in Families.SelectMany(Pool))
        {
            var question = Question(a, b);
            var steps = Steps(question);
            Assert.All(steps, s => Assert.Contains(s.Text.Code, StepModels.TextCodes));
            Assert.Equal("decround.correct", Judge(question, (string)steps[^1].Visual["x"]).Code);
            Assert.All(steps.Take(2), s => Assert.False(s.Visual.ContainsKey("x")));
        }
    }

    [Fact]
    public void Numbers_the_working_cannot_show_are_refused()
    {
        Assert.Throws<UnsupportedStepsException>(() => Steps(Question(340, 10)));
        Assert.Throws<UnsupportedStepsException>(() => Steps(Question(1247, 100)));
    }

    // Lessons (FR-005).

    [Theory]
    [InlineData("decimal-round", 347, 10, true)]
    [InlineData("decimal-round", 347, 100, false)]
    [InlineData("decimal-round", 348, 10, false)]
    [InlineData("round", 347, 10, false)] // the whole number 347
    public void Only_a_visual_of_the_same_question_shows_the_answer(string type, int a, int b, bool discloses) =>
        Assert.Equal(discloses, LessonDisclosure.For(new LessonFacts([], [new LessonVisual(type, new Dictionary<string, int> { ["a"] = a, ["b"] = b })]), Question(347, 10)).Discloses);

    [Fact]
    public void The_check_asks_nothing_the_lesson_has_answered()
    {
        foreach (var lang in new[] { "nb", "en" })
        {
            var facts = Catalog.Translation("rounding-decimals", lang).Facts;
            Assert.Empty(Catalog.Checks["numbers.rounding-decimals.check@1"].Questions
                .Select(q => Resolver.Resolve(new InstanceIdentity(q.Definition, q.Version, Seed.Parse(q.Seed!))))
                .Where(question => LessonDisclosure.For(facts, question).Discloses)
                .Select(question => question.Prompt));
            Assert.All(new[] { (470, 100), (347, 10), (265, 10), (296, 10), (648, 100) }, q => Assert.Equal(DisclosureSource.Visual, LessonDisclosure.For(facts, Question(q.Item1, q.Item2)).Where));
            // What it leaves to try stays unanswered, and each could be asked.
            Assert.All(new[] { (830, 100), (562, 10), (562, 100) }, q =>
            {
                Assert.True(DecimalRounding.Supports(q.Item1, q.Item2));
                Assert.False(LessonDisclosure.For(facts, Question(q.Item1, q.Item2)).Discloses);
            });
        }
    }

    // The loader (FR-002).

    private static ContentCatalog LoadFixed(int a, int b, string answer)
    {
        using var temp = new TempContent();
        temp.CopyRepositoryContent();
        temp.Rewrite("exercises/numbers/decimal-round-small.json", text =>
        {
            var definition = System.Text.Json.Nodes.JsonNode.Parse(text)!.AsObject();
            definition.Remove("generator");
            definition["source"] = "fixed";
            definition["instance"] = System.Text.Json.Nodes.JsonNode.Parse($$"""{ "prompt": { "a": {{a}}, "b": {{b}} }, "validation": { "answer": "{{answer}}" } }""");
            return definition.ToJsonString();
        });
        // The check asks this family by seed, and a fixed question has none.
        temp.Rewrite("checks/numbers/rounding-decimals.json", text =>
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
        var question = new InstanceResolver(LoadFixed(470, 100, "5"), GeneratorRegistry.Default(), ValidatorRegistry.Default()).Resolve(new InstanceIdentity(Families[0], 1, null));
        Assert.Equal("round(4.7, 1)", question.Prompt);
        Assert.Equal("decround.correct", Judge(question, "5").Code);
    }

    [Theory]
    [InlineData(400, 100, "4")]
    [InlineData(1247, 10, "12.5")]
    [InlineData(347, 1000, "0")]
    public void A_fixed_question_the_working_cannot_show_fails_fast(int a, int b, string answer) =>
        Assert.Contains("a fixed question on rounding a decimal needs", Assert.Throws<ContentLoadException>(() => LoadFixed(a, b, answer)).Message, StringComparison.Ordinal);
}
