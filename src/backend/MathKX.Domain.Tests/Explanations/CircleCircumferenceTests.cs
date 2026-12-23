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
/// The circumference of a circle (specs/076): the generator, judging an answer, the circle in the working, and when a lesson
/// shows the answer. The question gives <c>a</c> cm, the diameter when <c>b</c> is 1 and the radius when it is 2.
/// </summary>
public sealed class CircleCircumferenceTests
{
    private static readonly ContentCatalog Catalog = ContentLoader.Load(RepositoryContent.Root);
    private static readonly InstanceResolver Resolver = new(Catalog, GeneratorRegistry.Default(), ValidatorRegistry.Default());
    private static readonly string[] Families = ["geometry.circle-circumference.circle-small", "geometry.circle-circumference.circle-medium", "geometry.circle-circumference.circle-large"];

    private static Instance Question(int a, int b) => new(
        new InstanceIdentity("geometry.test", 1, null),
        "geometry.circle-circumference",
        a,
        b,
        new RepresentationRoles(["circle-unroll"], ["circle-unroll"]),
        null,
        new NamedVersion("circle-circumference-answer", 1),
        QuestionForms.CircleCircumference);

    private static readonly IAnswerValidator Validator = ValidatorRegistry.Default().Get(new NamedVersion("circle-circumference-answer", 1));

    private static ValidationResult Judge(Instance question, string text) => Validator.Validate(question, Validator.Read(text));

    private static IReadOnlyList<StepModel> Steps(Instance question) => StepModels.For(question, "circle-unroll", StepKind.Help);

    private static List<(int A, int B)> Pool(string id) =>
        SignedGenerator.CircleCircumference().EnumerateOperands(Catalog.Definitions[$"{id}@1"]).Select(q => (q.A, q.B)).ToList();

    // The generator (FR-001, FR-002).

    [Theory]
    [InlineData("geometry.circle-circumference.circle-small", 8, 1)]
    [InlineData("geometry.circle-circumference.circle-medium", 18, 1)]
    [InlineData("geometry.circle-circumference.circle-large", 13, 2)]
    public void Each_family_has_its_questions(string id, int size, int given)
    {
        var questions = Pool(id);
        Assert.Equal((size, size), (questions.Count, questions.Distinct().Count()));
        Assert.All(questions, q => Assert.True(CircleCircumference.Supports(q.A, q.B)));
        Assert.All(questions, q => Assert.Equal(given, q.B));
    }

    [Theory]
    [InlineData(3, 1, true)]
    [InlineData(30, 1, true)]
    [InlineData(3, 2, true)]
    [InlineData(4, 2, true)]
    [InlineData(15, 2, true)]
    [InlineData(2, 1, false)]
    [InlineData(4, 1, false)] // the area is as many
    [InlineData(8, 1, false)] // and here twice as many
    [InlineData(31, 1, false)]
    [InlineData(2, 2, false)]
    [InlineData(16, 2, false)]
    [InlineData(5, 0, false)]
    [InlineData(5, 3, false)]
    [InlineData(int.MinValue, 1, false)]
    [InlineData(int.MaxValue, 2, false)]
    public void Only_circles_with_slips_of_their_own_are_asked(int a, int b, bool supported) => Assert.Equal(supported, CircleCircumference.Supports(a, b));

    [Fact]
    public void The_prompt_says_which_length_is_given() =>
        Assert.Equal(("circumference(diameter 5)", "circumference(radius 3)"), (Question(5, 1).Prompt, Question(3, 2).Prompt));

    // Judging (FR-001).

    [Theory]
    [InlineData(5, 1, "15,7", "circ.correct")]
    [InlineData(5, 1, "15.70", "circ.correct")]
    [InlineData(5, 1, "15,7 cm", "circ.correct")] // with its unit (specs/077)
    [InlineData(5, 1, "7,85", "circ.radius")]
    [InlineData(5, 1, "31,4", "circ.doubled")]
    [InlineData(5, 1, "19,625", "circ.area")]
    [InlineData(5, 1, "15", "circ.three")]
    [InlineData(5, 1, "8,14", "circ.added")]
    [InlineData(5, 1, "157", "circ.point")]
    [InlineData(5, 1, "1,57", "circ.point")]
    [InlineData(5, 1, "15,71", "circ.near")] // with more decimals of pi
    [InlineData(5, 1, "15,5", "circ.near")] // with 3.1
    [InlineData(5, 1, "16", "circ.near")] // rounded
    [InlineData(5, 1, "15,4", "circ.generic")]
    [InlineData(5, 1, "15,8", "circ.generic")]
    [InlineData(5, 1, "0", "circ.generic")]
    [InlineData(5, 1, "-15,7", "circ.generic")]
    [InlineData(3, 1, "9", "circ.three")] // rounded, or three diameters
    [InlineData(3, 2, "18,84", "circ.correct")]
    [InlineData(3, 2, "9,42", "circ.radius")]
    [InlineData(3, 2, "28,26", "circ.area")]
    [InlineData(3, 2, "18", "circ.three")]
    [InlineData(3, 2, "6,14", "circ.added")] // to the radius
    [InlineData(3, 2, "9,14", "circ.added")] // to the diameter
    [InlineData(3, 2, "37,68", "circ.generic")] // a radius is doubled once, so this has no name
    [InlineData(3, 2, "19", "circ.near")]
    [InlineData(10, 2, "62,8", "circ.correct")]
    public void An_answer_is_named(int a, int b, string text, string code)
    {
        var result = Judge(Question(a, b), text);
        Assert.Equal(code, result.Code);
        Assert.Equal(code == "circ.correct", result.Values.ContainsKey("x"));
        Assert.Equal(a, result.Values["a"]); // in centimetres, not hundredths
    }

    [Theory]
    [InlineData("3/4")]
    [InlineData("pi")]
    public void Only_a_decimal_can_be_read(string text) => Assert.Equal("invalid.notADecimal", Judge(Question(5, 1), text).Code);

    [Fact]
    public void Every_registered_code_is_given()
    {
        var emitted = Catalog.Validators["circle-circumference-answer@1"].Emits.ToList();
        Assert.Equal(FeedbackCodes.CircumferenceMisconceptions, emitted);
        Assert.Equal(emitted, new[] { "7.85", "31.4", "19.625", "15", "8.14", "157", "15.71", "1" }.Select(text => Judge(Question(5, 1), text).Code));
    }

    /// <summary>The usual slips, by the numbers they give, with the code each must get.</summary>
    private static (decimal Value, string Code)[] Slips((int A, int B) q)
    {
        decimal d = q.A * q.B;
        return
        [
            (1.57m * d, "radius"), .. q.B == 1 ? new[] { (6.28m * d, "doubled") } : [], (0.785m * d * d, "area"), (3 * d, "three"), (d + 3.14m, "added"), (q.A + 3.14m, "added"),
            (314 * d, "point"), (31.4m * d, "point"), (0.314m * d, "point"), (3.1m * d, "near"), (3.1416m * d, "near"),
        ];
    }

    [Fact]
    public void Every_slip_gets_its_own_code_in_every_question() => Assert.All(Families.SelectMany(Pool), q => Assert.All(Slips(q), slip =>
        Assert.Equal($"circ.{slip.Code}", Judge(Question(q.A, q.B), slip.Value.ToString(System.Globalization.CultureInfo.InvariantCulture)).Code)));

    [Fact]
    public void Each_family_declares_the_codes_it_can_give()
    {
        foreach (var id in Families)
        {
            var given = Pool(id).SelectMany(q => Slips(q).Select(s => $"circ.{s.Code}")).Append("circ.generic").ToHashSet();
            Assert.Equal(Catalog.Definitions[$"{id}@1"].MisconceptionCodes.Order(), given.Order());
        }
    }

    [Fact]
    public void The_answer_is_given_in_hundredths() =>
        Assert.Equal((ResponseArtifact.Decimal, 1570, 100), (Validator.AnswerKind, Validator.ExpectedAnswer(Question(5, 1)), Validator.ExpectedDenominator(Question(5, 1))));

    // The working (FR-003).

    [Fact]
    public void A_diameter_is_laid_along_the_circumference_before_the_answer_is_given()
    {
        var steps = Steps(Question(5, 1));
        Assert.Equal(["explain.circumference.startDiameter", "explain.circumference.unroll", "explain.circumference.solved"], steps.Select(s => s.Text.Code));
        Assert.Equal([false, false, true], steps.Select(s => s.Reveals));
        Assert.Equal(["diameter"], steps[0].Visual.Keys);
        Assert.Equal((5, 15), ((int)steps[1].Visual["diameter"], (int)steps[1].Visual["three"]));
        Assert.Equal("15.7", steps[2].Visual["x"]);
    }

    [Fact]
    public void A_radius_is_doubled_first()
    {
        var steps = Steps(Question(3, 2));
        Assert.Equal(["explain.circumference.startRadius", "explain.circumference.diameter", "explain.circumference.unroll", "explain.circumference.solved"], steps.Select(s => s.Text.Code));
        Assert.Equal(["radius"], steps[0].Visual.Keys);
        Assert.Equal((3, 6, "18.84"), ((int)steps[3].Visual["radius"], (int)steps[3].Visual["diameter"], (string)steps[3].Visual["x"]));
    }

    [Fact]
    public void Every_question_has_help_whose_last_step_alone_is_right()
    {
        foreach (var (a, b) in Families.SelectMany(Pool))
        {
            var question = Question(a, b);
            var steps = Steps(question);
            Assert.All(steps, s => Assert.Contains(s.Text.Code, StepModels.TextCodes));
            Assert.Equal("circ.correct", Judge(question, (string)steps[^1].Visual["x"]).Code);
            Assert.All(steps.SkipLast(1).SelectMany(s => s.Text.Values.Values.Concat(s.Visual.Values)), value => Assert.NotEqual("circ.correct", Judge(question, $"{value}").Code));
        }
    }

    [Fact]
    public void Lengths_the_working_does_not_take_are_refused()
    {
        Assert.Throws<UnsupportedStepsException>(() => Steps(Question(4, 1)));
        Assert.Throws<UnsupportedStepsException>(() => Steps(Question(16, 2)));
    }

    // Lessons (FR-004).

    private static bool Shows(Instance question, string type, int a, int b) =>
        LessonDisclosure.For(new LessonFacts([], [new LessonVisual(type, new Dictionary<string, int> { ["a"] = a, ["b"] = b })]), question).Discloses;

    [Theory]
    [InlineData(QuestionForms.CircleCircumference, 6, 1, true)]
    [InlineData(QuestionForms.CircleCircumference, 3, 2, true)] // the same circle
    [InlineData(QuestionForms.CircleCircumference, 6, 2, false)]
    [InlineData(QuestionForms.CircleCircumference, 3, 1, false)]
    [InlineData(QuestionForms.DecimalShift, 314, 1000, false)] // 3.14 · 10
    public void A_visual_of_the_same_circle_shows_the_answer(string type, int a, int b, bool discloses)
    {
        Assert.Equal(discloses, Shows(Question(6, 1), type, a, b));
        Assert.Equal(discloses, Shows(Question(3, 2), type, a, b));
    }

    [Fact]
    public void So_does_pi_times_ten_worked_out_in_a_table_of_places()
    {
        Assert.True(Shows(Question(10, 1), QuestionForms.DecimalShift, 314, 1000));
        Assert.True(Shows(Question(5, 2), QuestionForms.DecimalShift, 314, 1000));
        Assert.True(Shows(Question(10, 1), QuestionForms.PlaceQuotient, 3140, 1000)); // and 31.4 : 10
        Assert.False(Shows(Question(10, 1), QuestionForms.DecimalShift, 314, 10000));
    }

    private static Instance Other(string form, int a, int b) => new(
        new InstanceIdentity("numbers.test", 1, null), "numbers.test", a, b, new RepresentationRoles([], []), null, new NamedVersion("integer-answer", 1), form);

    [Theory]
    [InlineData(QuestionForms.Times, 3, 6, 3, 2, true)] // three diameters
    [InlineData(QuestionForms.Times, 6, 3, 6, 1, true)]
    [InlineData(QuestionForms.Times, 2, 3, 3, 2, true)] // the diameter from the radius
    [InlineData(QuestionForms.Times, 2, 3, 6, 1, false)] // no radius is given
    [InlineData(QuestionForms.Times, 3, 5, 3, 2, false)]
    [InlineData(QuestionForms.Quotient, 18, 3, 6, 1, true)]
    [InlineData(QuestionForms.Quotient, 18, 6, 6, 1, true)]
    [InlineData(QuestionForms.Quotient, 18, 2, 6, 1, false)]
    [InlineData(QuestionForms.DecimalShift, 314, 1000, 10, 1, true)] // 3.14 · 10 = 31.4
    [InlineData(QuestionForms.DecimalShift, 314, 1000, 5, 2, true)]
    [InlineData(QuestionForms.DecimalShift, 314, 1000, 20, 1, false)]
    [InlineData(QuestionForms.PlaceQuotient, 3140, 1000, 10, 1, true)]
    [InlineData(QuestionForms.PlaceQuotient, 3140, 1000, 9, 1, false)]
    public void Its_visual_shows_what_else_it_works_out(string form, int a, int b, int length, int given, bool discloses) =>
        Assert.Equal(discloses, Shows(Other(form, a, b), QuestionForms.CircleCircumference, length, given));

    [Theory]
    [InlineData("3,14 \\cdot 6 = 18,84", true)]
    [InlineData("3.14 \\cdot 6 = 18.84", true)]
    [InlineData("6 · 3,14 = 18,84", true)]
    [InlineData("18,84 = 3,14 · 6", true)]
    [InlineData("\\pi \\cdot 6 = 18,84", true)]
    [InlineData("\\pi \\cdot 6 \\approx 18,84", true)]
    [InlineData("π · 6 ≈ 18,84", true)]
    [InlineData("O = \\pi \\cdot d = 3,14 \\cdot 6 = 18,84", true)]
    [InlineData("2 \\cdot 3 \\cdot 3,14 = 18,84", true)]
    [InlineData("2 \\cdot \\pi \\cdot 3 = 18,84", true)]
    [InlineData("2\\pi 3 = 18,84", true)]
    [InlineData("(2 \\cdot 3) \\cdot 3,14 = 18,84", true)]
    [InlineData("3,14 \\cdot \\left(2 \\cdot 3\\right) = 18,84", true)]
    [InlineData("3,14(6) = 18,84", true)]
    [InlineData("18,84 : 6 = 3,14", true)] // and back again
    [InlineData("18,84 : 3,14 = 6", true)]
    [InlineData("\\frac{18,84}{6} = 3,14", true)]
    [InlineData("\\frac{18,84}{6} = \\pi", true)]
    [InlineData("18.84 / 6 = 3.14", true)] // with a slash (PR 159 review)
    [InlineData("18,84/3,14 = 6", true)]
    [InlineData("18,84 ÷ \\pi \\approx 6", true)] // divided by π (PR 159 review)
    [InlineData("18.84 ÷ π ≈ 6", true)]
    [InlineData("18,84 / π = 6", true)]
    [InlineData("\\frac{18,84}{\\pi} = 6", true)]
    [InlineData("18,84 : (2 \\cdot 3) = 3,14", true)]
    [InlineData("18,84 : 3,14 = 2 \\cdot 3", true)]
    [InlineData("6\\pi = 18,84", true)]
    [InlineData("\\pi(6) = 18,84", true)]
    [InlineData("3,14 \\cdot 6 = \\frac{1884}{100}", true)]
    [InlineData("18,84 : 2 = 9,42", false)]
    [InlineData("18,84 / 6", false)]
    [InlineData("9,42 / 3 = 3,14", false)]
    [InlineData("3,14 \\cdot 3 = 9,42", false)] // half of it, a slip
    [InlineData("3,14 \\cdot 12 = 37,68", false)]
    [InlineData("3 \\cdot 6 = 18", false)]
    [InlineData("2 \\cdot 3 = 6", false)]
    [InlineData("\\pi \\approx 3,14", false)]
    [InlineData("3,14 \\cdot 6", false)]
    [InlineData("3,14 \\cdot 6 = \\pi \\cdot 6", false)] // not worked out
    [InlineData("3,14 \\cdot 3 \\cdot 3 = 28,26", false)] // the area
    [InlineData("18,84 = 18,84", false)]
    public void Pi_times_the_diameter_and_its_product_written_equal_show_it(string written, bool discloses)
    {
        var facts = new LessonFacts([new LessonExpression(written)], []);
        Assert.Equal(discloses, LessonDisclosure.For(facts, Question(6, 1)).Discloses);
        Assert.Equal(discloses, LessonDisclosure.For(facts, Question(3, 2)).Discloses);
    }

    [Fact]
    public void The_check_asks_nothing_the_lesson_has_answered()
    {
        foreach (var lang in new[] { "nb", "en" })
        {
            var facts = Catalog.Translation("circle-circumference", lang).Facts;
            Assert.Empty(Catalog.Checks["geometry.circle-circumference.check@1"].Questions
                .Select(q => Resolver.Resolve(new InstanceIdentity(q.Definition, q.Version, Seed.Parse(q.Seed!))))
                .Where(question => LessonDisclosure.For(facts, question).Discloses)
                .Select(question => question.Prompt));
            Assert.All(new[] { (5, 1), (3, 2), (10, 1) }, q => Assert.Equal(DisclosureSource.Expression, LessonDisclosure.For(facts, Question(q.Item1, q.Item2)).Where));
            Assert.All(new[] { (5, 1), (3, 2) }, q => Assert.Equal(DisclosureSource.Visual, LessonDisclosure.For(facts with { Expressions = [] }, Question(q.Item1, q.Item2)).Where));
            // What it leaves to try stays unanswered, and each could be asked.
            Assert.All(new[] { (7, 1), (20, 1), (6, 2) }, q =>
            {
                Assert.True(CircleCircumference.Supports(q.Item1, q.Item2));
                Assert.False(LessonDisclosure.For(facts, Question(q.Item1, q.Item2)).Discloses);
            });
        }
    }

    // The loader (FR-002).

    private static ContentCatalog LoadFixed(int a, int b, string answer)
    {
        using var temp = new TempContent();
        temp.CopyRepositoryContent();
        temp.Rewrite("exercises/geometry/circle-small.json", text =>
        {
            var definition = System.Text.Json.Nodes.JsonNode.Parse(text)!.AsObject();
            definition.Remove("generator");
            definition["source"] = "fixed";
            definition["instance"] = System.Text.Json.Nodes.JsonNode.Parse($$"""{ "prompt": { "a": {{a}}, "b": {{b}} }, "validation": { "answer": "{{answer}}" } }""");
            return definition.ToJsonString();
        });
        // The check asks this family by seed, and a fixed question has none.
        temp.Rewrite("checks/geometry/circle-circumference.json", text =>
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
        var question = new InstanceResolver(LoadFixed(5, 1, "15.7"), GeneratorRegistry.Default(), ValidatorRegistry.Default()).Resolve(new InstanceIdentity(Families[0], 1, null));
        Assert.Equal("circumference(diameter 5)", question.Prompt);
        Assert.Equal("circ.correct", Judge(question, "15.7").Code);
    }

    [Theory]
    [InlineData(4, 1, "12.56")]
    [InlineData(16, 2, "100.48")]
    public void A_fixed_question_the_working_does_not_take_fails_fast(int a, int b, string answer) =>
        Assert.Contains("a fixed question on the circumference of a circle needs", Assert.Throws<ContentLoadException>(() => LoadFixed(a, b, answer)).Message, StringComparison.Ordinal);
}
