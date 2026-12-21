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
/// The slope of a line through two points (specs/053): the generator, how a question is written, judging an answer,
/// the grid in the working, and when a lesson shows the answer. A question gives the points (<c>a</c>, <c>b</c>) and
/// (<c>c</c>, <c>d</c>) and asks for the slope of the line through them.
/// </summary>
public sealed class SlopeTests
{
    private static readonly ContentCatalog Catalog = ContentLoader.Load(RepositoryContent.Root);
    private static readonly InstanceResolver Resolver = new(Catalog, GeneratorRegistry.Default(), ValidatorRegistry.Default());

    private static Instance Question(int a, int b, int c, int d) => new(
        new InstanceIdentity("functions.test", 1, null),
        "functions.slope",
        a,
        b,
        new RepresentationRoles(["slope-grid"], ["slope-grid"]),
        null,
        new NamedVersion("slope-answer", 1),
        QuestionForms.Slope,
        c,
        d);

    private static ValidationResult Judge(Instance question, string text)
    {
        var validator = ValidatorRegistry.Default().Get(question.Validator);
        return validator.Validate(question, validator.Read(text));
    }

    private static IReadOnlyList<StepModel> Steps(Instance question) => StepModels.For(question, "slope-grid", StepKind.Help);

    private static int Int(object value) => Convert.ToInt32(value, System.Globalization.CultureInfo.InvariantCulture);

    // The generator (FR-001, FR-002, FR-006).

    [Theory]
    [InlineData("functions.slope.slope-small", 56)]
    [InlineData("functions.slope.slope-medium", 275)]
    [InlineData("functions.slope.slope-large", 732)]
    public void Each_family_has_its_pool(string id, int size)
    {
        Assert.Equal(size, QuestionPool.For(Catalog.Definitions[$"{id}@1"], GeneratorRegistry.Default()).Questions.Count);
    }

    [Fact]
    public void The_generator_gives_two_points_on_a_line()
    {
        var small = SignedGenerator.Slope().EnumerateOperands(Catalog.Definitions["functions.slope.slope-small@1"]);
        Assert.Equal(new Operands(0, 0, 2, 6), small.First());
        Assert.All(small, q => Assert.True(Slope.Supports(q.A, q.B, q.C!.Value, q.D!.Value)));
        Assert.All(small, q => Assert.InRange(Slope.Answer(q.A, q.B, q.C!.Value, q.D!.Value), 2, 3));
        var large = SignedGenerator.Slope().EnumerateOperands(Catalog.Definitions["functions.slope.slope-large@1"]);
        Assert.Contains(large, q => Slope.Answer(q.A, q.B, q.C!.Value, q.D!.Value) < 0);
    }

    [Theory]
    [InlineData(1, 3, 4, 9, 2)]
    [InlineData(2, 9, 5, 3, -2)]
    [InlineData(3, 2, 7, 6, 1)]
    [InlineData(1, 0, 3, 10, 5)]
    [InlineData(0, 9, 3, 0, -3)]
    public void The_slope_is_the_change_in_y_shared_by_the_change_in_x(int a, int b, int c, int d, int x)
    {
        Assert.True(Slope.Supports(a, b, c, d));
        Assert.Equal(x, Slope.Answer(a, b, c, d));
        Assert.Equal($"slope({a}, {b}, {c}, {d})", Question(a, b, c, d).Prompt);
    }

    [Theory]
    [InlineData(1, 3, 4, 8)] // not a whole slope
    [InlineData(1, 3, 2, 5)] // one step right: the change in y is the slope
    [InlineData(1, 3, 7, 9)] // six steps right
    [InlineData(4, 9, 1, 3)] // the second point to the left of the first
    [InlineData(1, 3, 4, 3)] // a flat line
    [InlineData(1, 2, 4, 8)] // the slope 2 is a coordinate
    [InlineData(0, 0, 3, 9)] // the slope 3 is how far x grows
    [InlineData(1, 3, 4, 12)] // off the grid
    [InlineData(0, 0, 2, 12)] // a slope of 6, off the grid as well
    [InlineData(-1, 3, 2, 9)]
    public void It_asks_only_whole_slopes_between_points_on_the_grid(int a, int b, int c, int d)
    {
        Assert.False(Slope.Supports(a, b, c, d));
    }

    [Fact]
    public void No_number_the_working_shows_before_its_last_step_is_the_answer()
    {
        // The working shows the four coordinates, how far x grows, and how far y changes.
        for (var a = 0; a <= Slope.MaxCoordinate; a++)
        {
            for (var b = 0; b <= Slope.MaxCoordinate; b++)
            {
                for (var c = 0; c <= Slope.MaxCoordinate; c++)
                {
                    for (var d = 0; d <= Slope.MaxCoordinate; d++)
                    {
                        if (Slope.Supports(a, b, c, d))
                        {
                            Assert.DoesNotContain(Slope.Answer(a, b, c, d), new[] { a, b, c, d, Slope.Run(a, c), Slope.Rise(b, d) });
                        }
                    }
                }
            }
        }
    }

    // Judging (FR-001).

    [Theory]
    [InlineData(1, 3, 4, 9, "2", "slope.correct")]
    [InlineData(1, 3, 4, 9, "6", "slope.rise")]
    [InlineData(1, 3, 4, 9, "3", "slope.run")]
    [InlineData(1, 3, 4, 9, "-2", "slope.sign")]
    [InlineData(2, 9, 5, 3, "-2", "slope.correct")]
    [InlineData(2, 9, 5, 3, "−2", "slope.correct")]
    [InlineData(2, 9, 5, 3, "2", "slope.sign")]
    [InlineData(2, 9, 5, 3, "-6", "slope.rise")]
    [InlineData(2, 9, 5, 3, "6", "slope.generic")] // the fall without its sign
    [InlineData(0, 0, 3, 6, "2", "slope.correct")] // through (0, 0): 6 : 3 is the slope
    [InlineData(1, 4, 4, 10, "4", "slope.point")] // 4 : 1 for the first point
    [InlineData(3, 2, 7, 6, "1", "slope.correct")]
    [InlineData(1, 3, 4, 9, "7", "slope.generic")]
    [InlineData(1, 3, 4, 9, "2 km", "invalid.notAnInteger")]
    public void A_wrong_answer_gets_one_code(int a, int b, int c, int d, string text, string code)
    {
        var result = Judge(Question(a, b, c, d), text);
        Assert.Equal(code, result.Code);
        Assert.Equal(code.EndsWith(".correct", StringComparison.Ordinal), result.Values.ContainsKey("x"));
    }

    [Fact]
    public void The_codes_are_the_registered_ones_and_each_can_be_reached()
    {
        var emitted = Catalog.Validators["slope-answer@1"].Emits.ToList();
        Assert.Equal(FeedbackCodes.SlopeMisconceptions, emitted);
        var given = new HashSet<string>(StringComparer.Ordinal);
        foreach (var id in new[] { "slope-small", "slope-medium", "slope-large" }.Select(n => $"functions.slope.{n}"))
        {
            var definition = Catalog.Definitions[$"{id}@1"];
            var validator = ValidatorRegistry.Default().Get(definition.Validator);
            foreach (var question in QuestionPool.For(definition, GeneratorRegistry.Default()).Questions.Select(q => Resolver.Resolve(new InstanceIdentity(id, 1, q.Seed))))
            {
                var (a, b, c, d) = (question.A, question.B, question.C!.Value, question.D!.Value);
                var points = new[] { (a, b), (c, d) }.Where(p => p.Item1 != 0 && p.Item2 % p.Item1 == 0).Select(p => p.Item2 / p.Item1);
                foreach (var v in new[] { d - b, c - a, -Slope.Answer(a, b, c, d), 99 }.Concat(points))
                {
                    given.Add(validator.Validate(question, validator.Read(v.ToString(System.Globalization.CultureInfo.InvariantCulture))).Code);
                }
            }
        }

        Assert.Subset(given, emitted.ToHashSet());
    }

    // The working (FR-003).

    [Fact]
    public void The_working_steps_from_one_point_to_the_other_and_names_the_slope_last()
    {
        var steps = Steps(Question(1, 3, 4, 9));
        Assert.Equal(["explain.slope.start", "explain.slope.up", "explain.slope.solved"], steps.Select(s => s.Text.Code));
        Assert.Equal([false, false, true], steps.Select(s => s.Reveals));
        Assert.All(steps, s => Assert.Equal((1, 3, 4, 9), (Int(s.Visual["a"]), Int(s.Visual["b"]), Int(s.Visual["c"]), Int(s.Visual["d"]))));
        Assert.False(steps[0].Visual.ContainsKey("run"));
        Assert.Equal((3, 6), (Int(steps[1].Visual["run"]), Int(steps[1].Visual["rise"])));
        Assert.Equal(2, Int(steps[2].Visual["x"]));
        Assert.All(steps.Take(2), s => Assert.DoesNotContain(s.Text.Values.Values.Concat(s.Visual.Values), v => Equals(v, 2)));
    }

    [Fact]
    public void A_falling_line_is_stepped_down()
    {
        var steps = Steps(Question(2, 9, 5, 3));
        Assert.Equal(["explain.slope.start", "explain.slope.down", "explain.slope.solved"], steps.Select(s => s.Text.Code));
        Assert.Equal((3, 6), (Int(steps[1].Text.Values["run"]), Int(steps[1].Text.Values["fall"])));
        Assert.Equal(-6, Int(steps[1].Visual["rise"]));
        Assert.Equal(-2, Int(steps[2].Visual["x"]));
    }

    [Fact]
    public void Questions_the_working_cannot_show_are_refused()
    {
        Assert.Throws<UnsupportedStepsException>(() => Steps(Question(1, 3, 4, 8)));
        Assert.Throws<UnsupportedStepsException>(() => StepModels.ForValues(1, 3, "slope-grid", StepKind.Help, 2, 5, QuestionForms.Slope));
        // It needs both points: three numbers are not a question.
        Assert.Throws<UnsupportedStepsException>(() => StepModels.ForValues(1, 3, "slope-grid", StepKind.Help, 4, null, QuestionForms.Slope));
    }

    // Lessons (FR-005).

    [Theory]
    [InlineData(1, 3, 4, 9, true)] // the visual
    [InlineData(4, 9, 1, 3, false)] // not a question the service asks, and not the same points in order
    [InlineData(1, 3, 3, 7, false)] // the same line, other points
    [InlineData(0, 1, 3, 7, false)]
    public void A_visual_of_the_same_points_shows_the_answer(int a, int b, int c, int d, bool discloses)
    {
        var visual = new LessonVisual(QuestionForms.Slope, new Dictionary<string, int> { ["a"] = 1, ["b"] = 3, ["c"] = 4, ["d"] = 9 });
        Assert.Equal(discloses, LessonDisclosure.For(new LessonFacts([], [visual]), Question(a, b, c, d)).Discloses);
    }

    [Fact]
    public void A_visual_of_another_form_with_the_same_numbers_does_not()
    {
        var visual = new LessonVisual("l-area", new Dictionary<string, int> { ["a"] = 1, ["b"] = 3, ["c"] = 4, ["d"] = 9 });
        Assert.False(LessonDisclosure.For(new LessonFacts([], [visual]), Question(1, 3, 4, 9)).Discloses);
    }

    [Theory]
    [InlineData(new[] { "6 : 3 = 2" }, true)]
    [InlineData(new[] { "6 ÷ 3 = 2" }, true)]
    [InlineData(new[] { "6/3 = 2" }, true)]
    [InlineData(new[] { "\\frac{6}{3} = 2" }, true)]
    [InlineData(new[] { "-6 : -3 = 2" }, true)] // from the second point back
    [InlineData(new[] { "\\frac{-6}{-3} = 2" }, true)]
    [InlineData(new[] { "(-6) : (-3) = 2" }, true)]
    [InlineData(new[] { "(9 - 3) : (4 - 1) = 2" }, true)]
    [InlineData(new[] { "\\frac{9 - 3}{4 - 1} = 2" }, true)]
    [InlineData(new[] { "(3 - 9) : (1 - 4) = 2" }, true)]
    [InlineData(new[] { "6 : 3" }, false)] // without the result
    [InlineData(new[] { "8 : 4 = 2" }, false)] // another line's slope
    [InlineData(new[] { "9 - 3 = 6" }, false)] // the change in y alone
    public void The_slope_written_with_its_result_shows_it(string[] written, bool discloses)
    {
        var facts = new LessonFacts([.. written.Select(w => new LessonExpression(w))], []);
        Assert.Equal(discloses, LessonDisclosure.For(facts, Question(1, 3, 4, 9)).Discloses);
    }

    [Fact]
    public void A_falling_line_written_with_its_result_shows_it()
    {
        var facts = new LessonFacts([new LessonExpression("−6 : 3 = −2")], []);
        Assert.True(LessonDisclosure.For(facts, Question(2, 9, 5, 3)).Discloses);
    }

    [Fact]
    public void The_check_asks_nothing_the_lesson_has_answered()
    {
        foreach (var lang in new[] { "nb", "en" })
        {
            var facts = Catalog.Translation("slope", lang).Facts;
            Assert.Empty(Catalog.Checks["functions.slope.check@1"].Questions
                .Select(q => Resolver.Resolve(new InstanceIdentity(q.Definition, q.Version, Seed.Parse(q.Seed!))))
                .Where(question => LessonDisclosure.For(facts, question).Discloses)
                .Select(question => question.Prompt));
            Assert.True(LessonDisclosure.For(facts, Question(1, 3, 4, 9)).Discloses);
            Assert.True(LessonDisclosure.For(facts, Question(2, 9, 5, 3)).Discloses);
        }
    }

    [Fact]
    public void A_fixed_question_keeps_both_points()
    {
        // The second point of a fixed line reaches its instance and pool, so it can be judged and explained (Codex review).
        using var temp = new TempContent();
        temp.CopyRepositoryContent();
        File.WriteAllText(Path.Combine(temp.Root, "exercises", "functions", "slope-fixed.json"), """
            {
              "$schema": "../../../schemas/exercise-definition.pilot.schema.json",
              "schemaVersion": "0.1-pilot",
              "id": "functions.slope.fixed",
              "version": 1,
              "skill": "functions.slope",
              "source": "fixed",
              "validator": { "name": "slope-answer", "version": 1 },
              "instance": { "prompt": { "a": 1, "b": 3, "c": 4, "d": 9 }, "validation": { "answer": 2 } },
              "representations": { "help": ["slope-grid"], "explanation": ["slope-grid"] },
              "misconceptionCodes": ["slope.rise", "slope.run", "slope.sign", "slope.point", "slope.generic"]
            }
            """);
        var catalog = ContentLoader.Load(temp.Root);
        var definition = catalog.Definitions["functions.slope.fixed@1"];

        var instance = new InstanceResolver(catalog, GeneratorRegistry.Default(), ValidatorRegistry.Default()).Resolve(new InstanceIdentity("functions.slope.fixed", 1, null));
        Assert.Equal((1, 3, 4, 9), (instance.A, instance.B, instance.C, instance.D));
        Assert.Equal(3, StepModels.For(instance, StepModels.RepresentationFor(instance, StepKind.Help)!, StepKind.Help).Count);
        var question = Assert.Single(QuestionPool.For(definition, GeneratorRegistry.Default(), ValidatorRegistry.Default()).Questions);
        Assert.Equal((4, 9), (question.C, question.D));
    }
}
