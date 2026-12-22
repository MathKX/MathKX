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
/// Where a line through two points crosses the y axis (specs/055): the generator, how a question is written, judging an
/// answer, the grid in the working, and when a lesson shows the answer. A question gives the points (<c>a</c>, <c>b</c>)
/// and (<c>c</c>, <c>d</c>) and asks for the value of y where the line through them crosses the y axis.
/// </summary>
public sealed class InterceptTests
{
    private static readonly ContentCatalog Catalog = ContentLoader.Load(RepositoryContent.Root);
    private static readonly InstanceResolver Resolver = new(Catalog, GeneratorRegistry.Default(), ValidatorRegistry.Default());

    private static Instance Question(int a, int b, int c, int d) => new(
        new InstanceIdentity("functions.test", 1, null),
        "functions.intercept",
        a,
        b,
        new RepresentationRoles(["intercept-grid"], ["intercept-grid"]),
        null,
        new NamedVersion("intercept-answer", 1),
        QuestionForms.Intercept,
        c,
        d);

    private static ValidationResult Judge(Instance question, string text)
    {
        var validator = ValidatorRegistry.Default().Get(question.Validator);
        return validator.Validate(question, validator.Read(text));
    }

    private static IReadOnlyList<StepModel> Steps(Instance question) => StepModels.For(question, "intercept-grid", StepKind.Help);

    private static int Int(object value) => Convert.ToInt32(value, System.Globalization.CultureInfo.InvariantCulture);

    // The generator (FR-001, FR-002, FR-006).

    [Theory]
    [InlineData("functions.intercept.intercept-small", 28)]
    [InlineData("functions.intercept.intercept-medium", 74)]
    [InlineData("functions.intercept.intercept-large", 16)]
    public void Each_family_has_its_pool(string id, int size)
    {
        Assert.Equal(size, QuestionPool.For(Catalog.Definitions[$"{id}@1"], GeneratorRegistry.Default()).Questions.Count);
    }

    [Theory]
    [InlineData("functions.intercept.intercept-small", 1, 1)]
    [InlineData("functions.intercept.intercept-medium", -1, -1)]
    [InlineData("functions.intercept.intercept-large", -3, -2)]
    public void The_generator_gives_two_points_on_a_line_with_the_familys_slope(string id, int least, int most)
    {
        var questions = SignedGenerator.Intercept().EnumerateOperands(Catalog.Definitions[$"{id}@1"]);
        Assert.All(questions, q => Assert.True(Intercept.Supports(q.A, q.B, q.C!.Value, q.D!.Value)));
        Assert.All(questions, q => Assert.InRange(Intercept.Slope(q.A, q.B, q.C!.Value, q.D!.Value), least, most));
        Assert.Contains(questions, q => Intercept.Slope(q.A, q.B, q.C!.Value, q.D!.Value) == most);
    }

    [Fact]
    public void The_first_small_question_is_the_first_the_parameters_give()
    {
        // x 1, run 2, slope 1: the intercepts 1, 2, and 3 are the first point's x, the run, and the second point's x.
        Assert.Equal(new Operands(1, 5, 3, 7), SignedGenerator.Intercept().EnumerateOperands(Catalog.Definitions["functions.intercept.intercept-small@1"]).First());
    }

    [Theory]
    [InlineData(2, 6, 5, 9, 4)]
    [InlineData(1, 7, 3, 3, 9)]
    [InlineData(3, 5, 6, 8, 2)]
    [InlineData(2, 6, 4, 4, 8)]
    [InlineData(1, 6, 3, 2, 8)]
    [InlineData(1, 7, 3, 1, 10)]
    public void The_intercept_is_the_first_point_walked_back_to_the_y_axis(int a, int b, int c, int d, int x)
    {
        Assert.True(Intercept.Supports(a, b, c, d));
        Assert.Equal(x, Intercept.Answer(a, b, c, d));
        Assert.Equal($"intercept({a}, {b}, {c}, {d})", Question(a, b, c, d).Prompt);
    }

    [Theory]
    [InlineData(0, 3, 2, 5)] // the first point on the y axis
    [InlineData(2, 6, 5, 8)] // not a whole slope
    [InlineData(2, 6, 3, 7)] // one step right
    [InlineData(5, 9, 2, 6)] // the second point to the left of the first
    [InlineData(2, 6, 7, 6)] // a flat line
    [InlineData(1, 3, 3, 5)] // the intercept 2 is how far x grows
    [InlineData(3, 4, 5, 6)] // the intercept 1 is the slope
    [InlineData(1, 4, 3, 6)] // the intercept 3 is the second point's x
    [InlineData(2, 2, 4, 6)] // the intercept -2 is below the grid
    [InlineData(1, 9, 3, 5)] // the intercept 11 is above it
    [InlineData(1, 3, 4, 12)] // off the grid
    [InlineData(-1, 3, 2, 9)]
    public void It_asks_only_whole_intercepts_on_the_grid_that_the_working_does_not_name(int a, int b, int c, int d)
    {
        Assert.False(Intercept.Supports(a, b, c, d));
    }

    [Fact]
    public void No_number_the_working_shows_before_its_last_step_is_the_answer()
    {
        // The working shows the four coordinates, how far x grows, how far y changes, and the slope.
        for (var a = 0; a <= Intercept.MaxCoordinate; a++)
        {
            for (var b = 0; b <= Intercept.MaxCoordinate; b++)
            {
                for (var c = 0; c <= Intercept.MaxCoordinate; c++)
                {
                    for (var d = 0; d <= Intercept.MaxCoordinate; d++)
                    {
                        if (Intercept.Supports(a, b, c, d))
                        {
                            Assert.DoesNotContain(Intercept.Answer(a, b, c, d), new[] { a, b, c, d, Intercept.Run(a, c), Intercept.Rise(b, d), Intercept.Slope(a, b, c, d) });
                            Assert.InRange(Intercept.Answer(a, b, c, d), 1, Intercept.MaxCoordinate);
                        }
                    }
                }
            }
        }
    }

    // Judging (FR-001).

    [Theory]
    [InlineData(2, 6, 5, 9, "4", "intercept.correct")]
    [InlineData(2, 6, 5, 9, "6", "intercept.point")] // the first point's y
    [InlineData(2, 6, 5, 9, "9", "intercept.point")] // the second point's y
    [InlineData(2, 6, 5, 9, "1", "intercept.slope")]
    [InlineData(2, 6, 5, 9, "8", "intercept.direction")] // 6 + 2 · 1: as if the y axis lay to the right
    [InlineData(2, 6, 5, 9, "5", "intercept.onestep")] // 6 - 1: one step back only
    [InlineData(2, 6, 5, 9, "7", "intercept.generic")]
    [InlineData(2, 6, 5, 9, "-4", "intercept.generic")]
    [InlineData(1, 7, 3, 3, "9", "intercept.correct")]
    [InlineData(1, 7, 3, 3, "-2", "intercept.slope")]
    [InlineData(1, 7, 3, 3, "−2", "intercept.slope")]
    [InlineData(1, 7, 3, 3, "5", "intercept.direction")] // 7 + 1 · (-2)
    [InlineData(1, 7, 3, 3, "3", "intercept.point")]
    [InlineData(1, 7, 3, 3, "2", "intercept.generic")]
    [InlineData(2, 6, 4, 4, "4", "intercept.point")] // 6 - 2 is also the second point's y
    [InlineData(2, 6, 4, 4, "7", "intercept.onestep")] // 6 + 1
    [InlineData(2, 6, 5, 9, "4 cm", "invalid.notAnInteger")]
    public void A_wrong_answer_gets_one_code(int a, int b, int c, int d, string text, string code)
    {
        var result = Judge(Question(a, b, c, d), text);
        Assert.Equal(code, result.Code);
        Assert.Equal(code.EndsWith(".correct", StringComparison.Ordinal), result.Values.ContainsKey("x"));
    }

    [Fact]
    public void The_codes_are_the_registered_ones_and_each_can_be_reached()
    {
        var emitted = Catalog.Validators["intercept-answer@1"].Emits.ToList();
        Assert.Equal(FeedbackCodes.InterceptMisconceptions, emitted);
        var given = new HashSet<string>(StringComparer.Ordinal);
        foreach (var id in new[] { "intercept-small", "intercept-medium", "intercept-large" }.Select(n => $"functions.intercept.{n}"))
        {
            var definition = Catalog.Definitions[$"{id}@1"];
            var validator = ValidatorRegistry.Default().Get(definition.Validator);
            foreach (var question in QuestionPool.For(definition, GeneratorRegistry.Default()).Questions.Select(q => Resolver.Resolve(new InstanceIdentity(id, 1, q.Seed))))
            {
                var (a, b, c, d) = (question.A, question.B, question.C!.Value, question.D!.Value);
                var m = Intercept.Slope(a, b, c, d);
                foreach (var v in new[] { b, d, m, b + (m * a), b - m, 99 })
                {
                    given.Add(validator.Validate(question, validator.Read(v.ToString(System.Globalization.CultureInfo.InvariantCulture))).Code);
                }
            }
        }

        Assert.Subset(given, emitted.ToHashSet());
    }

    // The working (FR-003).

    [Fact]
    public void The_working_steps_to_the_slope_and_names_the_intercept_last()
    {
        var steps = Steps(Question(2, 6, 5, 9));
        Assert.Equal(["explain.intercept.start", "explain.intercept.up", "explain.intercept.solved"], steps.Select(s => s.Text.Code));
        Assert.Equal([false, false, true], steps.Select(s => s.Reveals));
        Assert.All(steps, s => Assert.Equal((2, 6, 5, 9), (Int(s.Visual["a"]), Int(s.Visual["b"]), Int(s.Visual["c"]), Int(s.Visual["d"]))));
        Assert.False(steps[0].Visual.ContainsKey("run"));
        Assert.Equal((3, 3, 1), (Int(steps[1].Visual["run"]), Int(steps[1].Visual["rise"]), Int(steps[1].Visual["m"])));
        Assert.Equal(1, Int(steps[1].Text.Values["m"]));
        Assert.Equal(4, Int(steps[2].Visual["x"]));
        Assert.Equal((2, 6, 1, 4), (Int(steps[2].Text.Values["a"]), Int(steps[2].Text.Values["b"]), Int(steps[2].Text.Values["m"]), Int(steps[2].Text.Values["x"])));
        Assert.All(steps.Take(2), s => Assert.DoesNotContain(s.Text.Values.Values.Concat(s.Visual.Values), v => Equals(v, 4)));
    }

    [Fact]
    public void A_falling_line_is_stepped_down()
    {
        var steps = Steps(Question(1, 7, 3, 3));
        Assert.Equal(["explain.intercept.start", "explain.intercept.down", "explain.intercept.solved"], steps.Select(s => s.Text.Code));
        Assert.Equal((2, 4, -2), (Int(steps[1].Text.Values["run"]), Int(steps[1].Text.Values["fall"]), Int(steps[1].Text.Values["m"])));
        Assert.Equal(-4, Int(steps[1].Visual["rise"]));
        Assert.Equal(9, Int(steps[2].Visual["x"]));
    }

    [Fact]
    public void Questions_the_working_cannot_show_are_refused()
    {
        Assert.Throws<UnsupportedStepsException>(() => Steps(Question(2, 6, 5, 8)));
        Assert.Throws<UnsupportedStepsException>(() => StepModels.ForValues(2, 6, "intercept-grid", StepKind.Help, 5, 8, QuestionForms.Intercept));
        // It needs both points: three numbers are not a question.
        Assert.Throws<UnsupportedStepsException>(() => StepModels.ForValues(2, 6, "intercept-grid", StepKind.Help, 5, null, QuestionForms.Intercept));
    }

    // Lessons (FR-005).

    [Theory]
    [InlineData(2, 6, 5, 9, true)] // the visual
    [InlineData(3, 7, 5, 9, false)] // the same line, other points
    [InlineData(3, 5, 6, 8, false)]
    public void A_visual_of_the_same_points_shows_the_answer(int a, int b, int c, int d, bool discloses)
    {
        var visual = new LessonVisual(QuestionForms.Intercept, new Dictionary<string, int> { ["a"] = 2, ["b"] = 6, ["c"] = 5, ["d"] = 9 });
        Assert.Equal(discloses, LessonDisclosure.For(new LessonFacts([], [visual]), Question(a, b, c, d)).Discloses);
    }

    [Fact]
    public void A_visual_of_another_form_with_the_same_numbers_does_not()
    {
        var visual = new LessonVisual(QuestionForms.Slope, new Dictionary<string, int> { ["a"] = 2, ["b"] = 6, ["c"] = 5, ["d"] = 9 });
        Assert.False(LessonDisclosure.For(new LessonFacts([], [visual]), Question(2, 6, 5, 9)).Discloses);
    }

    [Theory]
    [InlineData(new[] { "6 - 2 \\cdot 1 = 4" }, true)]
    [InlineData(new[] { "6 - 1 · 2 = 4" }, true)]
    [InlineData(new[] { "6 - 2 \\times 1 = 4" }, true)] // Codex review
    [InlineData(new[] { "6 - 2 × 1 = 4" }, true)]
    [InlineData(new[] { "6 − 2 = 4" }, true)]
    [InlineData(new[] { "4 = 6 - 2" }, true)]
    [InlineData(new[] { "9 - 5 \\cdot 1 = 4" }, true)] // from the second point
    [InlineData(new[] { "9 - 5 = 4" }, true)]
    [InlineData(new[] { "6 - 2" }, false)] // without the result
    [InlineData(new[] { "6 + 2 = 8" }, false)] // the wrong way
    [InlineData(new[] { "7 - 3 = 4" }, false)] // another point of the line
    public void The_way_back_written_with_its_result_shows_it(string[] written, bool discloses)
    {
        var facts = new LessonFacts([.. written.Select(w => new LessonExpression(w))], []);
        Assert.Equal(discloses, LessonDisclosure.For(facts, Question(2, 6, 5, 9)).Discloses);
    }

    [Theory]
    [InlineData("7 - 1 \\cdot (-2) = 9")]
    [InlineData("7 − 1 · (−2) = 9")]
    [InlineData("7 + 1 \\cdot 2 = 9")]
    [InlineData("7 - 1 \\times (-2) = 9")]
    [InlineData("7 + 2 = 9")]
    [InlineData("3 - 3 \\cdot (-2) = 9")]
    [InlineData("3 - (-6) = 9")]
    [InlineData("3 + 6 = 9")]
    public void A_falling_line_written_with_its_result_shows_it(string written)
    {
        var facts = new LessonFacts([new LessonExpression(written)], []);
        Assert.True(LessonDisclosure.For(facts, Question(1, 7, 3, 3)).Discloses);
    }

    [Fact]
    public void The_check_asks_nothing_the_lesson_has_answered()
    {
        foreach (var lang in new[] { "nb", "en" })
        {
            var facts = Catalog.Translation("intercept", lang).Facts;
            Assert.Empty(Catalog.Checks["functions.intercept.check@1"].Questions
                .Select(q => Resolver.Resolve(new InstanceIdentity(q.Definition, q.Version, Seed.Parse(q.Seed!))))
                .Where(question => LessonDisclosure.For(facts, question).Discloses)
                .Select(question => question.Prompt));
            Assert.True(LessonDisclosure.For(facts, Question(2, 6, 5, 9)).Discloses);
            Assert.True(LessonDisclosure.For(facts, Question(1, 7, 3, 3)).Discloses);
        }
    }

    [Fact]
    public void A_fixed_question_keeps_both_points()
    {
        // The second point of a fixed line reaches its instance and pool, so it can be judged and explained (Codex review).
        using var temp = new TempContent();
        temp.CopyRepositoryContent();
        File.WriteAllText(Path.Combine(temp.Root, "exercises", "functions", "intercept-fixed.json"), """
            {
              "$schema": "../../../schemas/exercise-definition.pilot.schema.json",
              "schemaVersion": "0.1-pilot",
              "id": "functions.intercept.fixed",
              "version": 1,
              "skill": "functions.intercept",
              "source": "fixed",
              "validator": { "name": "intercept-answer", "version": 1 },
              "instance": { "prompt": { "a": 2, "b": 6, "c": 5, "d": 9 }, "validation": { "answer": 4 } },
              "representations": { "help": ["intercept-grid"], "explanation": ["intercept-grid"] },
              "misconceptionCodes": ["intercept.point", "intercept.slope", "intercept.direction", "intercept.onestep", "intercept.generic"]
            }
            """);
        var catalog = ContentLoader.Load(temp.Root);
        var definition = catalog.Definitions["functions.intercept.fixed@1"];

        var instance = new InstanceResolver(catalog, GeneratorRegistry.Default(), ValidatorRegistry.Default()).Resolve(new InstanceIdentity("functions.intercept.fixed", 1, null));
        Assert.Equal((2, 6, 5, 9), (instance.A, instance.B, instance.C, instance.D));
        Assert.Equal(3, StepModels.For(instance, StepModels.RepresentationFor(instance, StepKind.Help)!, StepKind.Help).Count);
        var question = Assert.Single(QuestionPool.For(definition, GeneratorRegistry.Default(), ValidatorRegistry.Default()).Questions);
        Assert.Equal((5, 9), (question.C, question.D));
    }
}
