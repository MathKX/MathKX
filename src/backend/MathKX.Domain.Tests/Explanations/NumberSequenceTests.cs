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
/// A term of a sequence that changes by the same amount each time (specs/058): the generator, how a question is written,
/// judging an answer, the boxes in the working, and when a lesson shows the answer. A sequence starts <c>a</c>, <c>b</c>,
/// <c>c</c>, and the question asks for term number <c>d</c>.
/// </summary>
public sealed class NumberSequenceTests
{
    private static readonly ContentCatalog Catalog = ContentLoader.Load(RepositoryContent.Root);
    private static readonly InstanceResolver Resolver = new(Catalog, GeneratorRegistry.Default(), ValidatorRegistry.Default());
    private static readonly string[] Families = ["functions.number-sequences.sequence-small", "functions.number-sequences.sequence-medium", "functions.number-sequences.sequence-large"];

    private static Instance Question(int a, int b, int c, int d) => new(
        new InstanceIdentity("functions.test", 1, null),
        "functions.number-sequences",
        a,
        b,
        new RepresentationRoles(["sequence-steps"], ["sequence-steps"]),
        null,
        new NamedVersion("sequence-answer", 1),
        QuestionForms.NumberSequence,
        c,
        d);

    private static ValidationResult Judge(Instance question, string text)
    {
        var validator = ValidatorRegistry.Default().Get(question.Validator);
        return validator.Validate(question, validator.Read(text));
    }

    private static IReadOnlyList<StepModel> Steps(Instance question) => StepModels.For(question, "sequence-steps", StepKind.Help);

    private static int Int(object value) => Convert.ToInt32(value, System.Globalization.CultureInfo.InvariantCulture);

    private static IEnumerable<Operands> Pool(string id) => SignedGenerator.NumberSequence().EnumerateOperands(Catalog.Definitions[$"{id}@1"]);

    // The generator (FR-001, FR-002, FR-006).

    [Theory]
    [InlineData("functions.number-sequences.sequence-small", 144)]
    [InlineData("functions.number-sequences.sequence-medium", 378)]
    [InlineData("functions.number-sequences.sequence-large", 1207)]
    public void Each_family_has_its_sequences(string id, int size)
    {
        var questions = Pool(id).ToList();
        Assert.Equal(size, QuestionPool.For(Catalog.Definitions[$"{id}@1"], GeneratorRegistry.Default()).Questions.Count);
        Assert.Equal(size, questions.Distinct().Count());
        Assert.All(questions, q => Assert.True(NumberSequence.Supports(q.A, q.B, q.C!.Value, q.D!.Value)));
        Assert.All(questions, q => Assert.Equal(id == Families[2], q.B < q.A)); // only the last family falls
        Assert.All(questions, q => Assert.True(NumberSequence.Answer(q.A, q.B, q.D!.Value) > 3));
    }

    [Fact]
    public void Bounds_that_give_more_questions_than_the_seeds_cover_are_refused()
    {
        using var temp = new TempContent();
        temp.CopyRepositoryContent();
        temp.Rewrite("exercises/functions/sequence-small.json", text =>
        {
            var definition = System.Text.Json.Nodes.JsonNode.Parse(text)!.AsObject();
            definition["generator"]!["parameters"] = System.Text.Json.Nodes.JsonNode.Parse("""{ "first": { "min": 1, "max": 200 }, "change": { "min": -10, "max": 10 }, "position": { "min": 5, "max": 20 } }""");
            return definition.ToJsonString();
        });
        var wide = ContentLoader.Load(temp.Root).Definitions[$"{Families[0]}@1"];
        Assert.Contains("more than the 4500 questions", Assert.Throws<InvalidOperationException>(() => SignedGenerator.NumberSequence().EnumerateOperands(wide)).Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(4, 7, 10, 8, true)]
    [InlineData(70, 66, 62, 9, true)]
    [InlineData(4, 7, 11, 8, false)] // changes by 3 and then 4
    [InlineData(4, 5, 6, 8, false)] // by 1
    [InlineData(4, 15, 26, 8, false)] // by 11
    [InlineData(4, 4, 4, 8, false)]
    [InlineData(4, 7, 10, 4, false)] // the next term
    [InlineData(4, 7, 10, 21, false)]
    [InlineData(3, 6, 9, 8, false)] // right without the first term
    [InlineData(45, 41, 37, 10, false)] // the answer is the number of steps
    [InlineData(20, 17, 14, 7, false)] // 2, a number the figure writes under a box
    [InlineData(20, 14, 8, 9, false)] // below 0
    [InlineData(int.MinValue, 0, int.MaxValue, 8, false)]
    public void Only_even_sequences_with_a_new_number_as_the_answer_are_asked(int a, int b, int c, int d, bool supported) =>
        Assert.Equal(supported, NumberSequence.Supports(a, b, c, d));

    [Fact]
    public void The_prompt_names_the_form_and_all_four_numbers() => Assert.Equal("sequence(4, 7, 10, 8)", Question(4, 7, 10, 8).Prompt);

    // Judging (FR-001, FR-004).

    [Theory]
    [InlineData(4, 7, 10, 8, "25", "sequence.correct")]
    [InlineData(4, 7, 10, 8, "28", "sequence.extra")] // 4 + 8 * 3
    [InlineData(4, 7, 10, 8, "21", "sequence.start")] // 7 * 3
    [InlineData(4, 7, 10, 8, "24", "sequence.times")] // 8 * 3
    [InlineData(4, 7, 10, 8, "13", "sequence.next")]
    [InlineData(4, 7, 10, 8, "26", "sequence.generic")]
    [InlineData(70, 66, 62, 9, "38", "sequence.correct")]
    [InlineData(70, 66, 62, 9, "34", "sequence.extra")]
    [InlineData(70, 66, 62, 9, "32", "sequence.start")]
    [InlineData(70, 66, 62, 9, "36", "sequence.times")]
    [InlineData(70, 66, 62, 9, "58", "sequence.next")]
    [InlineData(70, 66, 62, 9, "102", "sequence.generic")] // added, though it falls
    public void An_answer_is_named_by_its_value(int a, int b, int c, int d, string text, string code)
    {
        var result = Judge(Question(a, b, c, d), text);
        Assert.Equal(code, result.Code);
        Assert.Equal(code == "sequence.correct", result.Values.ContainsKey("x"));
    }

    [Fact]
    public void Every_registered_code_is_given_and_no_slip_is_ever_right()
    {
        var emitted = Catalog.Validators["sequence-answer@1"].Emits.ToList();
        Assert.Equal(FeedbackCodes.NumberSequenceMisconceptions, emitted);
        Assert.Equal(emitted, new[] { "28", "21", "24", "13", "26" }.Select(text => Judge(Question(4, 7, 10, 8), text).Code));
        foreach (var (a, b, c, d) in Families.SelectMany(Pool).Select(q => (q.A, q.B, q.C!.Value, q.D!.Value)))
        {
            var (change, size, x) = (b - a, Math.Abs(b - a), NumberSequence.Answer(a, b, d));
            Assert.All(new[] { a + (d * change), (d - 1) * size, d * size, c + change }, slip => Assert.NotEqual(x, slip));
        }
    }

    // The working (FR-003).

    [Theory]
    [InlineData(4, 7, 10, 8, "Rising", 3, 3, 7, 21, 25)]
    [InlineData(70, 66, 62, 9, "Falling", -4, 4, 8, 32, 38)]
    public void The_working_marks_the_change_counts_the_steps_and_names_the_term_last(int a, int b, int c, int d, string way, int change, int size, int count, int moved, int x)
    {
        var steps = Steps(Question(a, b, c, d));
        Assert.Equal([$"explain.sequence.change{way}", "explain.sequence.steps", $"explain.sequence.solved{way}"], steps.Select(s => s.Text.Code));
        Assert.Equal([false, false, true], steps.Select(s => s.Reveals));
        Assert.All(steps, s => Assert.Equal((a, b, c, d, change), (Int(s.Visual["first"]), Int(s.Visual["second"]), Int(s.Visual["third"]), Int(s.Visual["position"]), Int(s.Visual["change"]))));
        Assert.False(steps[0].Visual.ContainsKey("steps"));
        Assert.Equal(count, Int(steps[1].Visual["steps"]));
        Assert.All(steps.Take(2), s => Assert.False(s.Visual.ContainsKey("moved") || s.Visual.ContainsKey("x")));
        Assert.Equal((size, moved, x), (Int(steps[2].Visual["size"]), Int(steps[2].Visual["moved"]), Int(steps[2].Visual["x"])));
    }

    [Fact]
    public void No_question_shows_its_answer_before_the_last_step()
    {
        foreach (var q in Families.SelectMany(Pool))
        {
            var x = NumberSequence.Answer(q.A, q.B, q.D!.Value);
            Assert.All(Steps(Question(q.A, q.B, q.C!.Value, q.D!.Value)).Take(2), s => Assert.DoesNotContain(s.Text.Values.Values.Concat(s.Visual.Values), v => Equals(v, x)));
        }
    }

    [Fact]
    public void Sequences_the_working_cannot_show_are_refused()
    {
        Assert.Throws<UnsupportedStepsException>(() => Steps(Question(4, 7, 11, 8)));
        Assert.Throws<UnsupportedStepsException>(() => StepModels.ForValues(4, 7, "sequence-steps", StepKind.Help, 10, null, QuestionForms.NumberSequence));
    }

    // Lessons (FR-005).

    [Theory]
    [InlineData(4, 7, 10, 8, true)]
    [InlineData(4, 7, 10, 9, false)] // another term of the same sequence
    [InlineData(5, 8, 11, 8, false)]
    public void A_visual_of_the_same_question_shows_the_answer(int a, int b, int c, int d, bool discloses)
    {
        var visual = new LessonVisual(QuestionForms.NumberSequence, new Dictionary<string, int> { ["a"] = 4, ["b"] = 7, ["c"] = 10, ["d"] = 8 });
        Assert.Equal(discloses, LessonDisclosure.For(new LessonFacts([], [visual]), Question(a, b, c, d)).Discloses);
    }

    [Theory]
    [InlineData("4 + 7 \\cdot 3 = 4 + 21 = 25", true)]
    [InlineData("4 + 3 \\cdot 7 = 25", true)]
    [InlineData("4 + (8 - 1) \\cdot 3 = 25", true)]
    [InlineData("(8 - 1) \\cdot 3 + 4 = 25", true)]
    [InlineData("25 = 4 + 21", true)]
    [InlineData("7 \\cdot 3 = 21", false)] // without the first term
    [InlineData("4 + 7 \\cdot 3", false)] // no result
    [InlineData("4 + 8 \\cdot 3 = 28", false)]
    public void A_rising_term_written_out_shows_it(string written, bool discloses) =>
        Assert.Equal(discloses, LessonDisclosure.For(new LessonFacts([new LessonExpression(written)], []), Question(4, 7, 10, 8)).Discloses);

    [Theory]
    [InlineData("70 - 8 \\cdot 4 = 70 - 32 = 38", true)]
    [InlineData("70 - (9 - 1) \\cdot 4 = 38", true)]
    [InlineData("70 + 8 \\cdot (-4) = 38", true)]
    [InlineData("70 - 32 = 38", true)]
    [InlineData("70 - 4 = 66", false)]
    public void A_falling_term_written_out_shows_it(string written, bool discloses) =>
        Assert.Equal(discloses, LessonDisclosure.For(new LessonFacts([new LessonExpression(written)], []), Question(70, 66, 62, 9)).Discloses);

    [Fact]
    public void The_check_asks_nothing_the_lesson_has_answered()
    {
        foreach (var lang in new[] { "nb", "en" })
        {
            var facts = Catalog.Translation("number-sequences", lang).Facts;
            Assert.Empty(Catalog.Checks["functions.number-sequences.check@1"].Questions
                .Select(q => Resolver.Resolve(new InstanceIdentity(q.Definition, q.Version, Seed.Parse(q.Seed!))))
                .Where(question => LessonDisclosure.For(facts, question).Discloses)
                .Select(question => question.Prompt));
            Assert.True(LessonDisclosure.For(facts, Question(4, 7, 10, 8)).Discloses);
            Assert.True(LessonDisclosure.For(facts, Question(70, 66, 62, 9)).Discloses);
            // What it leaves to try stays unanswered, and each could be asked.
            Assert.All(new[] { (6, 11, 16, 7), (3, 10, 17, 12), (90, 84, 78, 10) }, q =>
            {
                Assert.True(NumberSequence.Supports(q.Item1, q.Item2, q.Item3, q.Item4));
                Assert.False(LessonDisclosure.For(facts, Question(q.Item1, q.Item2, q.Item3, q.Item4)).Discloses);
            });
        }
    }

    // The loader (FR-002).

    private static ContentCatalog LoadFixed(int a, int b, int c, int d, int answer)
    {
        using var temp = new TempContent();
        temp.CopyRepositoryContent();
        temp.Rewrite("exercises/functions/sequence-small.json", text =>
        {
            var definition = System.Text.Json.Nodes.JsonNode.Parse(text)!.AsObject();
            definition.Remove("generator");
            definition["source"] = "fixed";
            definition["instance"] = System.Text.Json.Nodes.JsonNode.Parse($$"""{ "prompt": { "a": {{a}}, "b": {{b}}, "c": {{c}}, "d": {{d}} }, "validation": { "answer": {{answer}} } }""");
            return definition.ToJsonString();
        });
        // The check asks this family by seed, and a fixed question has none.
        temp.Rewrite("checks/functions/number-sequences.json", text =>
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
        var question = new InstanceResolver(LoadFixed(4, 7, 10, 8, 25), GeneratorRegistry.Default(), ValidatorRegistry.Default()).Resolve(new InstanceIdentity(Families[0], 1, null));
        Assert.Equal("sequence(4, 7, 10, 8)", question.Prompt);
        Assert.Equal("sequence.correct", Judge(question, "25").Code);
    }

    [Theory]
    [InlineData(4, 7, 11, 8, 25)]
    [InlineData(3, 6, 9, 8, 24)]
    public void A_fixed_question_the_working_cannot_show_fails_fast(int a, int b, int c, int d, int answer) =>
        Assert.Contains("a fixed question on a sequence needs", Assert.Throws<ContentLoadException>(() => LoadFixed(a, b, c, d, answer)).Message, StringComparison.Ordinal);
}
