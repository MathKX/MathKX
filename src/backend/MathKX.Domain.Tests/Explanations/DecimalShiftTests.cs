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
/// A decimal times 10 or 100 (specs/067): the generator, judging an answer, the place value table in the working, and
/// when a lesson shows the answer. The question is <c>a · b</c>, both in hundredths.
/// </summary>
public sealed class DecimalShiftTests
{
    private static readonly ContentCatalog Catalog = ContentLoader.Load(RepositoryContent.Root);
    private static readonly InstanceResolver Resolver = new(Catalog, GeneratorRegistry.Default(), ValidatorRegistry.Default());
    private static readonly string[] Families = ["numbers.decimals-times-ten.decimal-shift-small", "numbers.decimals-times-ten.decimal-shift-medium", "numbers.decimals-times-ten.decimal-shift-large", "numbers.decimals-times-ten.decimal-shift-fill"];

    private static Instance Question(int a, int b) => new(
        new InstanceIdentity("numbers.test", 1, null),
        "numbers.decimals-times-ten",
        a,
        b,
        new RepresentationRoles(["place-shift"], ["place-shift"]),
        null,
        new NamedVersion("decimal-shift-answer", 1),
        QuestionForms.DecimalShift);

    private static ValidationResult Judge(Instance question, string text)
    {
        var validator = ValidatorRegistry.Default().Get(question.Validator);
        return validator.Validate(question, validator.Read(text));
    }

    private static IReadOnlyList<StepModel> Steps(Instance question) => StepModels.For(question, "place-shift", StepKind.Help);

    private static List<(int A, int B)> Pool(string id) =>
        SignedGenerator.DecimalShift().EnumerateOperands(Catalog.Definitions[$"{id}@1"]).Select(q => (q.A, q.B)).ToList();

    // The generator (FR-001, FR-002, FR-006).

    [Theory]
    [InlineData("numbers.decimals-times-ten.decimal-shift-small", 90, 1, 1)]
    [InlineData("numbers.decimals-times-ten.decimal-shift-medium", 900, 2, 1)]
    [InlineData("numbers.decimals-times-ten.decimal-shift-large", 900, 2, 2)]
    [InlineData("numbers.decimals-times-ten.decimal-shift-fill", 90, 1, 2)]
    public void Each_family_has_its_questions(string id, int size, int places, int moves)
    {
        var questions = Pool(id);
        Assert.Equal(size, questions.Distinct().Count());
        Assert.All(questions, q => Assert.True(DecimalShift.Supports(q.A, q.B)));
        Assert.All(questions, q => Assert.Equal((places, moves), (DecimalSum.Places(q.A), DecimalShift.Moves(q.B))));
    }

    [Theory]
    [InlineData(350, 1000, true)]
    [InlineData(7, 1000, true)]
    [InlineData(1, 10000, true)]
    [InlineData(999, 10000, true)]
    [InlineData(300, 1000, false)] // a whole number
    [InlineData(1001, 1000, false)]
    [InlineData(0, 1000, false)]
    [InlineData(-350, 1000, false)]
    [InlineData(350, 10, false)] // 0.1
    [InlineData(350, 100, false)]
    [InlineData(350, 100000, false)]
    [InlineData(350, 0, false)]
    [InlineData(int.MaxValue, int.MinValue, false)]
    public void Only_decimals_below_ten_times_ten_or_a_hundred_are_asked(int a, int b, bool supported) => Assert.Equal(supported, DecimalShift.Supports(a, b));

    [Fact]
    public void The_prompt_writes_both_numbers()
    {
        Assert.Equal("3.5 · 10", Question(350, 1000).Prompt);
        Assert.Equal("0.07 · 100", Question(7, 10000).Prompt);
    }

    // Judging (FR-001).

    [Theory]
    [InlineData(350, 1000, "35", "decshift.correct")]
    [InlineData(350, 1000, "35,0", "decshift.correct")]
    [InlineData(350, 1000, "3,50", "decshift.unchanged")]
    [InlineData(350, 1000, "3,5", "decshift.unchanged")]
    [InlineData(350, 1000, "0,35", "decshift.smaller")]
    [InlineData(350, 1000, "350", "decshift.places")]
    [InlineData(350, 1000, "30,5", "decshift.parts")]
    [InlineData(350, 1000, "13,5", "decshift.added")]
    [InlineData(350, 1000, "36", "decshift.generic")]
    [InlineData(350, 1000, "-35", "decshift.generic")]
    [InlineData(350, 1000, "0", "decshift.generic")]
    [InlineData(350, 1000, "999999999999,999999", "decshift.generic")]
    [InlineData(347, 1000, "34,7", "decshift.correct")]
    [InlineData(347, 1000, "30,47", "decshift.parts")]
    [InlineData(347, 1000, "3470", "decshift.places")]
    [InlineData(47, 1000, "4,7", "decshift.correct")]
    [InlineData(47, 1000, "0,470", "decshift.unchanged")]
    [InlineData(7, 1000, "0,7", "decshift.correct")]
    [InlineData(620, 10000, "620", "decshift.correct")]
    [InlineData(620, 10000, "62", "decshift.places")] // one place too few
    [InlineData(620, 10000, "6,200", "decshift.unchanged")]
    [InlineData(620, 10000, "600,2", "decshift.parts")]
    [InlineData(620, 10000, "106,2", "decshift.added")]
    [InlineData(620, 10000, "0,062", "decshift.smaller")]
    [InlineData(7, 10000, "7", "decshift.correct")]
    public void An_answer_is_named_by_its_value(int a, int b, string text, string code)
    {
        var result = Judge(Question(a, b), text);
        Assert.Equal(code, result.Code);
        Assert.Equal(code == "decshift.correct", result.Values.ContainsKey("x"));
    }

    [Fact]
    public void Anything_but_a_number_is_input_guidance() => Assert.Equal("invalid.notADecimal", Judge(Question(350, 1000), "trettifem").Code);

    [Fact]
    public void Every_registered_code_is_given()
    {
        var emitted = Catalog.Validators["decimal-shift-answer@1"].Emits.ToList();
        Assert.Equal(FeedbackCodes.DecimalShiftMisconceptions, emitted);
        Assert.Equal(emitted, new[] { "3,50", "0,35", "350", "30,5", "13,5", "36" }.Select(text => Judge(Question(350, 1000), text).Code));
    }

    [Fact]
    public void No_slip_is_ever_right()
    {
        foreach (var (a, b) in Families.SelectMany(Pool))
        {
            int[] slips = [a, a + b, DecimalShift.Answer(a / 100 * 100, b) + (a % 100), DecimalShift.Answer(a, b == 1000 ? 10000 : 1000)];
            Assert.All(slips, slip => Assert.NotEqual("decshift.correct", Judge(Question(a, b), DecimalText.OfHundredths(slip)).Code));
        }
    }

    [Fact]
    public void The_example_beside_the_answer_is_never_an_answer()
    {
        // The app shows how to write a decimal with 40,25 or 40.25 (specs/063 FR-007); 40.5 is 4.05 · 10.
        Assert.DoesNotContain(4025, Families.SelectMany(Pool).Select(q => DecimalShift.Answer(q.A, q.B)));
        Assert.Contains(4050, Families.SelectMany(Pool).Select(q => DecimalShift.Answer(q.A, q.B)));
    }

    [Fact]
    public void The_answer_is_given_in_hundredths()
    {
        var validator = ValidatorRegistry.Default().Get(new NamedVersion("decimal-shift-answer", 1));
        Assert.Equal((ResponseArtifact.Decimal, 3500, 100), (validator.AnswerKind, validator.ExpectedAnswer(Question(350, 1000)), validator.ExpectedDenominator(Question(350, 1000))));
    }

    // The working (FR-003). A dot is an empty place.

    [Theory]
    [InlineData(350, 1000, "moveOne", "solvedWhole", 1, ".35", 1, "35.", "35")]
    [InlineData(40, 1000, "moveOne", "solvedWhole", 0, "04", 1, "4.", "4")]
    [InlineData(347, 1000, "moveOne", "solved", 1, ".347", 1, "347.", "34.7")]
    [InlineData(7, 1000, "moveOne", "solved", 0, "007", 1, "07.", "0.7")]
    [InlineData(306, 10000, "moveTwo", "solvedWhole", 2, "..306", 2, "306..", "306")]
    [InlineData(7, 10000, "moveTwo", "solvedWhole", 0, "007", 2, "7..", "7")]
    [InlineData(460, 10000, "moveTwo", "solvedZero", 2, "..46", 2, "460.", "460")]
    [InlineData(30, 10000, "moveTwo", "solvedZero", 1, ".03", 2, "30.", "30")]
    public void The_working_writes_the_digits_moves_them_and_reads_the_answer_last(int a, int b, string move, string solved, int top, string first, int moves, string second, string x)
    {
        static string Row(object digits) => string.Concat(((int?[])digits).Select(d => d is int n ? $"{n}" : "."));
        var steps = Steps(Question(a, b));
        Assert.Equal(new[] { "start", move, solved }.Select(t => $"explain.decimalShift.{t}"), steps.Select(s => s.Text.Code));
        Assert.Equal([false, false, true], steps.Select(s => s.Reveals));
        Assert.All(steps, s => Assert.Equal((top, first), ((int)s.Visual["top"], Row(s.Visual["first"]))));
        Assert.Equal(["first", "top"], steps[0].Visual.Keys.Order());
        Assert.Equal(["first", "moves", "top"], steps[1].Visual.Keys.Order());
        Assert.Equal((moves, second, x), ((int)steps[2].Visual["moves"], Row(steps[2].Visual["second"]), (string)steps[2].Visual["x"]));
    }

    [Fact]
    public void Every_question_has_help_whose_last_step_is_right()
    {
        foreach (var (a, b) in Families.SelectMany(Pool))
        {
            var question = Question(a, b);
            var steps = Steps(question);
            Assert.All(steps, s => Assert.Contains(s.Text.Code, StepModels.TextCodes));
            Assert.Equal("decshift.correct", Judge(question, (string)steps[^1].Visual["x"]).Code);
            Assert.All(steps.Take(2).SelectMany(s => s.Text.Values.Values), value => Assert.NotEqual("decshift.correct", Judge(question, $"{value}").Code));
            // Each digit of the second row, read with its places, makes the answer.
            var (top, second) = ((int)steps[^1].Visual["top"], (int?[])steps[^1].Visual["second"]);
            Assert.Equal(DecimalShift.Answer(a, b), second.Select((digit, i) => (digit ?? 0) * (int)Math.Pow(10, top - i + 2)).Sum());
        }
    }

    [Fact]
    public void Numbers_the_working_cannot_show_are_refused()
    {
        Assert.Throws<UnsupportedStepsException>(() => Steps(Question(300, 1000)));
        Assert.Throws<UnsupportedStepsException>(() => Steps(Question(350, 300)));
    }

    // Lessons (FR-005).

    [Theory]
    [InlineData(350, 1000, true)]
    [InlineData(350, 10000, false)]
    [InlineData(35, 1000, false)]
    public void A_visual_of_the_same_numbers_shows_the_answer(int a, int b, bool discloses) =>
        Assert.Equal(discloses, LessonDisclosure.For(new LessonFacts([], [new LessonVisual(QuestionForms.DecimalShift, new Dictionary<string, int> { ["a"] = 350, ["b"] = 1000 })]), Question(a, b)).Discloses);

    [Theory]
    [InlineData("3,5 \\cdot 10 = 35", true)]
    [InlineData("10 \\cdot 3,5 = 35", true)]
    [InlineData("3.50 × 10 = 35.0", true)]
    [InlineData("35 = 3{,}5 \\times 10", true)]
    [InlineData("(3,5)(10) = 35", true)]
    [InlineData("\\frac{35}{10} \\cdot 10 = 35", true)]
    [InlineData("3,5 \\cdot 10", false)] // no result
    [InlineData("3,5 \\cdot 10 = 3,50", false)] // a slip
    [InlineData("3,5 \\cdot 100 = 350", false)] // another question
    [InlineData("0,35 \\cdot 10 = 3,5", false)]
    public void The_product_written_out_shows_it(string written, bool discloses) =>
        Assert.Equal(discloses, LessonDisclosure.For(new LessonFacts([new LessonExpression(written)], []), Question(350, 1000)).Discloses);

    [Fact]
    public void The_check_asks_nothing_the_lesson_has_answered()
    {
        foreach (var lang in new[] { "nb", "en" })
        {
            var facts = Catalog.Translation("decimals-times-ten", lang).Facts;
            Assert.Empty(Catalog.Checks["numbers.decimals-times-ten.check@1"].Questions
                .Select(q => Resolver.Resolve(new InstanceIdentity(q.Definition, q.Version, Seed.Parse(q.Seed!))))
                .Where(question => LessonDisclosure.For(facts, question).Discloses)
                .Select(question => question.Prompt));
            Assert.All(new[] { (240, 1000), (135, 1000), (460, 10000) }, q =>
            {
                Assert.Equal(DisclosureSource.Expression, LessonDisclosure.For(facts, Question(q.Item1, q.Item2)).Where);
                Assert.True(LessonDisclosure.For(facts with { Expressions = [] }, Question(q.Item1, q.Item2)).Discloses);
            });
            // What it leaves to try stays unanswered, and each could be asked.
            Assert.All(new[] { (530, 1000), (62, 1000), (370, 10000) }, q =>
            {
                Assert.True(DecimalShift.Supports(q.Item1, q.Item2));
                Assert.False(LessonDisclosure.For(facts, Question(q.Item1, q.Item2)).Discloses);
            });
        }
    }

    // The loader (FR-002).

    private static ContentCatalog LoadFixed(int a, int b, string answer)
    {
        using var temp = new TempContent();
        temp.CopyRepositoryContent();
        temp.Rewrite("exercises/numbers/decimal-shift-small.json", text =>
        {
            var definition = System.Text.Json.Nodes.JsonNode.Parse(text)!.AsObject();
            definition.Remove("generator");
            definition["source"] = "fixed";
            definition["instance"] = System.Text.Json.Nodes.JsonNode.Parse($$"""{ "prompt": { "a": {{a}}, "b": {{b}} }, "validation": { "answer": "{{answer}}" } }""");
            return definition.ToJsonString();
        });
        // The check asks this family by seed, and a fixed question has none.
        temp.Rewrite("checks/numbers/decimals-times-ten.json", text =>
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
        var question = new InstanceResolver(LoadFixed(350, 1000, "35"), GeneratorRegistry.Default(), ValidatorRegistry.Default()).Resolve(new InstanceIdentity(Families[0], 1, null));
        Assert.Equal("3.5 · 10", question.Prompt);
        Assert.Equal("decshift.correct", Judge(question, "35").Code);
    }

    [Theory]
    [InlineData(300, 1000, "30")]
    [InlineData(350, 300, "10.5")]
    [InlineData(350, 10, "0.35")]
    public void A_fixed_question_the_working_cannot_show_fails_fast(int a, int b, string answer) =>
        Assert.Contains("a fixed question on a decimal times 10 or 100 needs", Assert.Throws<ContentLoadException>(() => LoadFixed(a, b, answer)).Message, StringComparison.Ordinal);
}
