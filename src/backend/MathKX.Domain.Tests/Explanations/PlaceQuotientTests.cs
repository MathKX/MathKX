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
/// A number divided by 10 or 100 (specs/068): the generator, judging an answer, the place value table in the working, and
/// when a lesson shows the answer. The question is <c>a : b</c>, both in hundredths.
/// </summary>
public sealed class PlaceQuotientTests
{
    private static readonly ContentCatalog Catalog = ContentLoader.Load(RepositoryContent.Root);
    private static readonly InstanceResolver Resolver = new(Catalog, GeneratorRegistry.Default(), ValidatorRegistry.Default());
    private static readonly string[] Families = ["numbers.dividing-by-ten.place-quotient-small", "numbers.dividing-by-ten.place-quotient-medium", "numbers.dividing-by-ten.place-quotient-large", "numbers.dividing-by-ten.place-quotient-fill"];

    private static Instance Question(int a, int b) => new(
        new InstanceIdentity("numbers.test", 1, null),
        "numbers.dividing-by-ten",
        a,
        b,
        new RepresentationRoles(["place-shift-right"], ["place-shift-right"]),
        null,
        new NamedVersion("place-quotient-answer", 1),
        QuestionForms.PlaceQuotient);

    private static ValidationResult Judge(Instance question, string text)
    {
        var validator = ValidatorRegistry.Default().Get(question.Validator);
        return validator.Validate(question, validator.Read(text));
    }

    private static IReadOnlyList<StepModel> Steps(Instance question) => StepModels.For(question, "place-shift-right", StepKind.Help);

    private static List<(int A, int B)> Pool(string id) =>
        SignedGenerator.PlaceQuotient().EnumerateOperands(Catalog.Definitions[$"{id}@1"]).Select(q => (q.A, q.B)).ToList();

    // The generator (FR-001, FR-002, FR-006).

    [Theory]
    [InlineData("numbers.dividing-by-ten.place-quotient-small", 90, 0, 1000, 100, 9900)]
    [InlineData("numbers.dividing-by-ten.place-quotient-medium", 900, 1, 1000, 10, 9990)]
    [InlineData("numbers.dividing-by-ten.place-quotient-large", 810, 0, 10000, 10100, 99900)]
    [InlineData("numbers.dividing-by-ten.place-quotient-fill", 90, 0, 10000, 100, 9900)]
    public void Each_family_has_its_questions(string id, int size, int decimals, int by, int least, int most)
    {
        var questions = Pool(id);
        Assert.Equal(size, questions.Distinct().Count());
        Assert.All(questions, q => Assert.True(PlaceQuotient.Supports(q.A, q.B)));
        Assert.All(questions, q => Assert.Equal((decimals, by), (PlaceQuotient.Decimals(q.A), q.B)));
        Assert.All(questions, q => Assert.InRange(q.A, least, most));
    }

    [Theory]
    [InlineData(3500, 1000, true)]
    [InlineData(100, 1000, true)]
    [InlineData(99900, 1000, true)]
    [InlineData(99900, 10000, true)]
    [InlineData(2460, 1000, true)]
    [InlineData(10, 1000, true)] // 0.1 : 10 = 0.01
    [InlineData(9990, 1000, true)]
    [InlineData(2460, 10000, false)] // 0.246 has three decimals
    [InlineData(10050, 1000, false)] // 100.5 has four digits
    [InlineData(3000, 1000, false)] // 30 : 10 = 3
    [InlineData(24000, 10000, false)] // 240 : 100 = 2.4
    [InlineData(100100, 1000, false)]
    [InlineData(245, 1000, false)] // 2.45 has two decimals
    [InlineData(0, 1000, false)]
    [InlineData(-3500, 1000, false)]
    [InlineData(3500, 100, false)]
    [InlineData(3500, 100000, false)]
    [InlineData(3500, 0, false)]
    [InlineData(int.MaxValue, int.MinValue, false)]
    public void Only_numbers_whose_digits_all_show_are_asked(int a, int b, bool supported) => Assert.Equal(supported, PlaceQuotient.Supports(a, b));

    [Fact]
    public void The_prompt_writes_both_numbers()
    {
        Assert.Equal("35 : 10", Question(3500, 1000).Prompt);
        Assert.Equal("24.6 : 10", Question(2460, 1000).Prompt);
        Assert.Equal("8 : 100", Question(800, 10000).Prompt);
    }

    // Judging (FR-001).

    [Theory]
    [InlineData(3500, 1000, "3,5", "placequot.correct")]
    [InlineData(3500, 1000, "3.50", "placequot.correct")]
    [InlineData(3500, 1000, "35,0", "placequot.unchanged")]
    [InlineData(3500, 1000, "350", "placequot.greater")]
    [InlineData(3500, 1000, "0,35", "placequot.places")]
    [InlineData(3500, 1000, "3", "placequot.dropped")]
    [InlineData(3500, 1000, "25", "placequot.subtracted")]
    [InlineData(3500, 1000, "3,05", "placequot.generic")] // a zero too many is not a zero lost
    [InlineData(3500, 1000, "3,6", "placequot.generic")]
    [InlineData(3500, 1000, "-3,5", "placequot.generic")]
    [InlineData(3500, 1000, "0", "placequot.generic")]
    [InlineData(3500, 1000, "999999999999,999999", "placequot.generic")]
    [InlineData(2460, 1000, "2,46", "placequot.correct")]
    [InlineData(2460, 1000, "2,4", "placequot.dropped")]
    [InlineData(2460, 1000, "2", "placequot.dropped")]
    [InlineData(2460, 1000, "14,6", "placequot.subtracted")]
    [InlineData(2460, 1000, "246", "placequot.greater")]
    [InlineData(20500, 10000, "2,05", "placequot.correct")]
    [InlineData(20500, 10000, "2,5", "placequot.zero")]
    [InlineData(20500, 10000, "20,5", "placequot.places")] // one place too few
    [InlineData(20500, 10000, "2", "placequot.dropped")]
    [InlineData(4060, 1000, "4,6", "placequot.zero")]
    [InlineData(10100, 1000, "1,1", "placequot.zero")]
    [InlineData(800, 10000, "0,08", "placequot.correct")]
    [InlineData(800, 10000, ",08", "invalid.notADecimal")]
    [InlineData(800, 10000, "0,8", "placequot.places")]
    [InlineData(800, 10000, "0,008", "placequot.places")]
    [InlineData(800, 10000, "0", "placequot.generic")] // nothing of the number is kept
    [InlineData(10, 1000, "0,01", "placequot.correct")]
    public void An_answer_is_named_by_its_value(int a, int b, string text, string code)
    {
        var result = Judge(Question(a, b), text);
        Assert.Equal(code, result.Code);
        Assert.Equal(code == "placequot.correct", result.Values.ContainsKey("x"));
    }

    [Fact]
    public void Anything_but_a_number_is_input_guidance() => Assert.Equal("invalid.notADecimal", Judge(Question(3500, 1000), "tre og en halv").Code);

    [Fact]
    public void Every_registered_code_is_given()
    {
        var emitted = Catalog.Validators["place-quotient-answer@1"].Emits.ToList();
        Assert.Equal(FeedbackCodes.PlaceQuotientMisconceptions, emitted);
        Assert.Equal(emitted, new[] { "205", "2050", "20,5", "2,5", "2", "105", "3" }.Select(text => Judge(Question(20500, 10000), text).Code));
    }

    [Fact]
    public void No_slip_is_ever_right_and_each_family_declares_the_codes_it_can_give()
    {
        foreach (var family in Families)
        {
            var given = new HashSet<string>();
            foreach (var (a, b) in Pool(family))
            {
                var x = PlaceQuotient.Answer(a, b);
                decimal[] slips = [a, a * 10m, x * 10m, x / 10m, a - b, x / 100 * 100, x / 10 * 10, x + 1000, (a / 1000 * 100) + (a % 100)];
                foreach (var slip in slips.Where(slip => slip != x))
                {
                    given.Add(Judge(Question(a, b), DecimalText.Written(slip / 100m)).Code);
                }

                var digits = a % 100 == 0 ? a / 100 : a / 10;
                if (digits > 100 && digits / 10 % 10 == 0)
                {
                    given.Add(Judge(Question(a, b), DecimalText.Written(((digits / 100 * 10) + (digits % 10)) / 10m)).Code);
                }
            }

            Assert.DoesNotContain("placequot.correct", given);
            Assert.Equal(Catalog.Definitions[$"{family}@1"].MisconceptionCodes!.Order(), given.Order());
        }
    }

    [Fact]
    public void The_example_beside_the_answer_is_never_an_answer() =>
        Assert.DoesNotContain(4025, Families.SelectMany(Pool).Select(q => PlaceQuotient.Answer(q.A, q.B)));

    [Fact]
    public void The_answer_is_given_in_hundredths()
    {
        var validator = ValidatorRegistry.Default().Get(new NamedVersion("place-quotient-answer", 1));
        Assert.Equal((ResponseArtifact.Decimal, 350, 100), (validator.AnswerKind, validator.ExpectedAnswer(Question(3500, 1000)), validator.ExpectedDenominator(Question(3500, 1000))));
    }

    // The working (FR-003). A dot is an empty place.

    [Theory]
    [InlineData(3500, 1000, "moveOne", "solved", 1, "35.", 1, ".35", "3.5")]
    [InlineData(700, 1000, "moveOne", "solvedOnes", 0, "7.", 1, "07", "0.7")]
    [InlineData(2460, 1000, "moveOne", "solved", 1, "246.", 1, ".246", "2.46")]
    [InlineData(380, 1000, "moveOne", "solvedOnes", 0, "38.", 1, "038", "0.38")]
    [InlineData(60, 1000, "moveOne", "solvedTenths", 0, "06.", 1, "006", "0.06")]
    [InlineData(40600, 10000, "moveTwo", "solved", 2, "406..", 2, "..406", "4.06")]
    [InlineData(4500, 10000, "moveTwo", "solvedOnes", 1, "45..", 2, ".045", "0.45")]
    [InlineData(800, 10000, "moveTwo", "solvedTenths", 0, "8..", 2, "008", "0.08")]
    [InlineData(23500, 1000, "moveOne", "solved", 2, "235.", 1, ".235", "23.5")]
    public void The_working_writes_the_digits_moves_them_and_reads_the_answer_last(int a, int b, string move, string solved, int top, string first, int moves, string second, string x)
    {
        static string Row(object digits) => string.Concat(((int?[])digits).Select(d => d is int n ? $"{n}" : "."));
        var steps = Steps(Question(a, b));
        Assert.Equal(new[] { "start", move, solved }.Select(t => $"explain.placeQuotient.{t}"), steps.Select(s => s.Text.Code));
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
            Assert.Equal("placequot.correct", Judge(question, (string)steps[^1].Visual["x"]).Code);
            Assert.All(steps.Take(2).SelectMany(s => s.Text.Values.Values), value => Assert.NotEqual("placequot.correct", Judge(question, $"{value}").Code));
            // Each digit of a row, read with its places, makes the number the row is about.
            var top = (int)steps[^1].Visual["top"];
            int Read(string row) => ((int?[])steps[^1].Visual[row]).Select((digit, i) => (digit ?? 0) * (int)Math.Pow(10, top - i + 2)).Sum();
            Assert.Equal((a, PlaceQuotient.Answer(a, b)), (Read("first"), Read("second")));
        }
    }

    [Fact]
    public void Numbers_the_working_cannot_show_are_refused()
    {
        Assert.Throws<UnsupportedStepsException>(() => Steps(Question(3000, 1000)));
        Assert.Throws<UnsupportedStepsException>(() => Steps(Question(2460, 10000)));
    }

    // Lessons (FR-005).

    [Theory]
    [InlineData("place-quotient", 700, 1000, true)]
    [InlineData("place-quotient", 700, 10000, false)]
    [InlineData("place-quotient", 70, 1000, false)]
    [InlineData("decimal-shift", 70, 1000, true)] // 0.7 · 10 = 7
    [InlineData("decimal-shift", 7, 1000, false)]
    [InlineData("fraction-decimal", 7, 10, true)] // 7/10 = 0.7
    [InlineData("fraction-decimal", 7, 100, false)]
    [InlineData("fraction-decimal", 14, 20, false)] // 14/20 is not 7/10, and is cut into 70/100
    [InlineData("decimal-fraction", 7, 10, true)] // 0.7 = 7/10
    [InlineData("decimal-fraction", 7, 100, false)]
    public void A_visual_of_the_same_numbers_shows_the_answer(string type, int a, int b, bool discloses) =>
        Assert.Equal(discloses, LessonDisclosure.For(new LessonFacts([], [new LessonVisual(type, new Dictionary<string, int> { ["a"] = a, ["b"] = b })]), Question(700, 1000)).Discloses);

    [Theory]
    [InlineData("fraction-decimal", 7, 20, true)] // 7/20 = 35/100 = 0.35
    [InlineData("decimal-fraction", 35, 100, true)]
    [InlineData("fraction-decimal", 35, 50, false)]
    public void A_visual_shows_the_hundredths_it_cuts_a_fraction_into(string type, int a, int b, bool discloses) =>
        Assert.Equal(discloses, LessonDisclosure.For(new LessonFacts([], [new LessonVisual(type, new Dictionary<string, int> { ["a"] = a, ["b"] = b })]), Question(3500, 10000)).Discloses);

    [Theory]
    [InlineData("35 : 10 = 3,5", true)]
    [InlineData("35 ÷ 10 = 3.50", true)]
    [InlineData("3{,}5 = 35 : 10", true)]
    [InlineData("\\frac{35}{10} = 3,5", true)]
    [InlineData("35/10 = 3,5", true)]
    [InlineData("3,5 \\cdot 10 = 35", true)] // the check
    [InlineData("35 : 10", false)] // no result
    [InlineData("\\frac{35}{10}", false)] // nor here (PR 151 review)
    [InlineData("35/10", false)]
    [InlineData("35/10 = 350", false)]
    [InlineData("\\frac{35}{10} \\cdot 10 = 35", false)]
    [InlineData("\\frac{35}{10} = 3\\frac{1}{2}", true)]
    [InlineData("35 : 10 = 350", false)] // a slip
    [InlineData("35 : 100 = 0,35", false)] // another question
    [InlineData("10 : 35 = 3,5", false)]
    [InlineData("350 : 100 = 3,5", false)]
    public void The_quotient_written_out_shows_it(string written, bool discloses) =>
        Assert.Equal(discloses, LessonDisclosure.For(new LessonFacts([new LessonExpression(written)], []), Question(3500, 1000)).Discloses);

    [Fact]
    public void The_check_asks_nothing_the_lesson_has_answered()
    {
        foreach (var lang in new[] { "nb", "en" })
        {
            var facts = Catalog.Translation("dividing-by-ten", lang).Facts;
            Assert.Empty(Catalog.Checks["numbers.dividing-by-ten.check@1"].Questions
                .Select(q => Resolver.Resolve(new InstanceIdentity(q.Definition, q.Version, Seed.Parse(q.Seed!))))
                .Where(question => LessonDisclosure.For(facts, question).Discloses)
                .Select(question => question.Prompt));
            Assert.All(new[] { (3500, 1000), (2460, 1000), (800, 10000) }, q =>
            {
                Assert.Equal(DisclosureSource.Expression, LessonDisclosure.For(facts, Question(q.Item1, q.Item2)).Where);
                Assert.True(LessonDisclosure.For(facts with { Expressions = [] }, Question(q.Item1, q.Item2)).Discloses);
            });
            // What it leaves to try stays unanswered, and each could be asked.
            Assert.All(new[] { (6400, 1000), (380, 1000), (700, 10000) }, q =>
            {
                Assert.True(PlaceQuotient.Supports(q.Item1, q.Item2));
                Assert.False(LessonDisclosure.For(facts, Question(q.Item1, q.Item2)).Discloses);
            });
        }
    }

    // The loader (FR-002).

    private static ContentCatalog LoadFixed(int a, int b, string answer)
    {
        using var temp = new TempContent();
        temp.CopyRepositoryContent();
        temp.Rewrite("exercises/numbers/place-quotient-small.json", text =>
        {
            var definition = System.Text.Json.Nodes.JsonNode.Parse(text)!.AsObject();
            definition.Remove("generator");
            definition["source"] = "fixed";
            definition["instance"] = System.Text.Json.Nodes.JsonNode.Parse($$"""{ "prompt": { "a": {{a}}, "b": {{b}} }, "validation": { "answer": "{{answer}}" } }""");
            return definition.ToJsonString();
        });
        // The check asks this family by seed, and a fixed question has none.
        temp.Rewrite("checks/numbers/dividing-by-ten.json", text =>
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
        var question = new InstanceResolver(LoadFixed(4700, 1000, "4.7"), GeneratorRegistry.Default(), ValidatorRegistry.Default()).Resolve(new InstanceIdentity(Families[0], 1, null));
        Assert.Equal("47 : 10", question.Prompt);
        Assert.Equal("placequot.correct", Judge(question, "4,7").Code);
    }

    [Theory]
    [InlineData(3000, 1000, "3")]
    [InlineData(3500, 300, "11.67")]
    [InlineData(2460, 10000, "0.246")]
    public void A_fixed_question_the_working_cannot_show_fails_fast(int a, int b, string answer) =>
        Assert.Contains("a fixed question on dividing by 10 or 100 needs", Assert.Throws<ContentLoadException>(() => LoadFixed(a, b, answer)).Message, StringComparison.Ordinal);
}
