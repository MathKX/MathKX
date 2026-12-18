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
/// Powers, square roots, and Pythagoras (specs/019): the generators, reading and judging an answer, the steps of each
/// figure, the square explorer, and when a lesson shows the answer.
/// </summary>
public sealed class PowerTests
{
    private static readonly ContentCatalog Catalog = ContentLoader.Load(RepositoryContent.Root);
    private static readonly InstanceResolver Resolver = new(Catalog, GeneratorRegistry.Default(), ValidatorRegistry.Default());

    private static readonly Dictionary<string, string> Figures = new()
    {
        [QuestionForms.SquareNumber] = "grid-square",
        [QuestionForms.Power] = "repeated-factors",
        [QuestionForms.SquareRoot] = "grid-square",
        [QuestionForms.Hypotenuse] = "right-triangle",
        [QuestionForms.Leg] = "right-triangle",
    };

    private static Instance Question(string form, int a, int b) => new(
        new InstanceIdentity("numbers.test", 1, null),
        "numbers.powers",
        a,
        b,
        new RepresentationRoles([Figures[form]], [Figures[form]]),
        null,
        new NamedVersion($"{form}-answer", 1),
        form);

    private static ValidationResult Judge(Instance question, string text)
    {
        var validator = ValidatorRegistry.Default().Get(question.Validator);
        return validator.Validate(question, validator.Read(text));
    }

    private static IReadOnlyList<StepModel> Steps(Instance question) => StepModels.For(question, Figures[question.Form], StepKind.Help);

    private static int Int(object value) => Convert.ToInt32(value, System.Globalization.CultureInfo.InvariantCulture);

    // Generators (FR-002, FR-004).

    [Theory]
    [InlineData("numbers.powers.square-numbers", 9)]
    [InlineData("numbers.powers.powers", 17)]
    [InlineData("numbers.square-roots.of-square-numbers", 9)]
    [InlineData("geometry.pythagorean-theorem.hypotenuse", 22)]
    [InlineData("geometry.pythagorean-theorem.leg", 22)]
    public void Every_question_of_a_family_has_an_answer_and_help_that_keeps_it(string id, int size)
    {
        var definition = Catalog.Definitions[$"{id}@1"];
        var pool = QuestionPool.For(definition, GeneratorRegistry.Default()).Questions;
        Assert.Equal(size, pool.Count);
        var validator = ValidatorRegistry.Default().Get(definition.Validator);
        Assert.All(pool, q =>
        {
            var question = Resolver.Resolve(new InstanceIdentity(id, 1, q.Seed));
            var answer = validator.ExpectedAnswer(question);
            Assert.Equal(ValidationStatus.Correct, validator.Validate(question, validator.Read($"{answer}")).Status);
            var steps = Steps(question);
            Assert.True(steps[^1].Reveals);
            Assert.Equal(answer, Int(steps[^1].Visual["x"]));
            Assert.Equal(answer, Int(steps[^1].Text.Values["x"]));
            Assert.All(steps, s => Assert.Contains(s.Text.Code, StepModels.TextCodes));
            Assert.All(steps.Take(steps.Count - 1), s => Assert.False(s.Reveals || s.Visual.ContainsKey("x") || s.Text.Values.ContainsKey("x")));
        });
    }

    [Fact]
    public void A_power_stays_within_a_thousand_and_a_square_root_asks_for_a_whole_root()
    {
        var powers = QuestionPool.For(Catalog.Definitions["numbers.powers.powers@1"], GeneratorRegistry.Default()).Questions;
        Assert.All(powers, q => Assert.InRange(PowerFigure.Value(q.A, q.B), 8, 1000));
        Assert.Contains(powers, q => (q.A, q.B) == (10, 3));
        Assert.DoesNotContain(powers, q => (q.A, q.B) == (4, 5));

        var roots = QuestionPool.For(Catalog.Definitions["numbers.square-roots.of-square-numbers@1"], GeneratorRegistry.Default()).Questions;
        Assert.Equal([4, 9, 16, 25, 36, 49, 64, 81, 100], roots.Select(q => q.A).Order());
        Assert.All(roots, q => Assert.Equal(2, q.B));
    }

    [Fact]
    public void A_triangle_has_whole_sides_of_at_least_three_and_at_most_thirty()
    {
        Assert.Equal(5, RightTriangle.Hypotenuse(3, 4));
        Assert.Equal(25, RightTriangle.Hypotenuse(7, 24));
        Assert.Null(RightTriangle.Hypotenuse(3, 5));
        Assert.Null(RightTriangle.Hypotenuse(24, 32)); // 40 is too long
        Assert.Equal(12, RightTriangle.Leg(5, 13));
        Assert.Null(RightTriangle.Leg(13, 5));
        Assert.Equal(3, RightTriangle.Leg(4, 5));
        Assert.Null(RightTriangle.Leg(5, 6));
        Assert.Null(RightTriangle.WholeRoot(-1));
        Assert.Equal(46340, RightTriangle.WholeRoot(46340L * 46340));
    }

    // Reading (FR-003).

    [Theory]
    [InlineData(QuestionForms.Hypotenuse, "13", 13)]
    [InlineData(QuestionForms.Hypotenuse, "13 cm", 13)]
    [InlineData(QuestionForms.Leg, " 12cm ", 12)]
    [InlineData(QuestionForms.Leg, "12 cm²", null)]
    [InlineData(QuestionForms.Power, "81", 81)]
    [InlineData(QuestionForms.Power, "81 cm", null)]
    [InlineData(QuestionForms.SquareRoot, "7", 7)]
    [InlineData(QuestionForms.SquareNumber, "49", 49)]
    public void A_side_may_have_its_unit_and_a_number_has_none(string form, string text, int? value)
    {
        var read = ValidatorRegistry.Default().Get(new NamedVersion($"{form}-answer", 1)).Read(text);
        Assert.Equal(value, read.Value);
        Assert.Equal(text, read.OriginalText);
    }

    // Judging (FR-001, FR-005).

    [Theory]
    [InlineData(QuestionForms.SquareNumber, 7, 2, "49", "square.correct")]
    [InlineData(QuestionForms.SquareNumber, 7, 2, "14", "square.doubled")]
    [InlineData(QuestionForms.SquareNumber, 7, 2, "9", "square.added")]
    [InlineData(QuestionForms.SquareNumber, 7, 2, "42", "square.row")]
    [InlineData(QuestionForms.SquareNumber, 7, 2, "56", "square.row")]
    [InlineData(QuestionForms.SquareNumber, 7, 2, "48", "square.offByOne")]
    [InlineData(QuestionForms.SquareNumber, 7, 2, "36", "square.generic")]
    [InlineData(QuestionForms.SquareNumber, 2, 2, "4", "square.correct")] // also 2 · 2 and 2 + 2
    [InlineData(QuestionForms.Power, 3, 4, "81", "power.correct")]
    [InlineData(QuestionForms.Power, 3, 4, "12", "power.multiplied")]
    [InlineData(QuestionForms.Power, 3, 4, "7", "power.added")]
    [InlineData(QuestionForms.Power, 3, 4, "64", "power.swapped")]
    [InlineData(QuestionForms.Power, 3, 4, "27", "power.factor")]
    [InlineData(QuestionForms.Power, 3, 4, "243", "power.factor")]
    [InlineData(QuestionForms.Power, 3, 4, "80", "power.offByOne")]
    [InlineData(QuestionForms.Power, 3, 4, "100", "power.generic")]
    [InlineData(QuestionForms.SquareRoot, 36, 2, "6", "root.correct")]
    [InlineData(QuestionForms.SquareRoot, 36, 2, "18", "root.halved")]
    [InlineData(QuestionForms.SquareRoot, 36, 2, "36", "root.same")]
    [InlineData(QuestionForms.SquareRoot, 36, 2, "5", "root.offByOne")]
    [InlineData(QuestionForms.SquareRoot, 36, 2, "9", "root.generic")]
    [InlineData(QuestionForms.SquareRoot, 25, 2, "12", "root.generic")] // 25 has no whole half
    [InlineData(QuestionForms.SquareRoot, 4, 2, "2", "root.correct")] // also half of 4
    [InlineData(QuestionForms.Hypotenuse, 6, 8, "10 cm", "hypotenuse.correct")]
    [InlineData(QuestionForms.Hypotenuse, 6, 8, "100", "hypotenuse.squares")]
    [InlineData(QuestionForms.Hypotenuse, 6, 8, "14", "hypotenuse.added")]
    [InlineData(QuestionForms.Hypotenuse, 9, 12, "21", "hypotenuse.added")]
    [InlineData(QuestionForms.Hypotenuse, 12, 16, "20", "hypotenuse.correct")]
    [InlineData(QuestionForms.Hypotenuse, 5, 12, "13", "hypotenuse.correct")]
    [InlineData(QuestionForms.Hypotenuse, 9, 12, "15", "hypotenuse.correct")]
    [InlineData(QuestionForms.Hypotenuse, 6, 8, "2", "hypotenuse.subtracted")] // reachable (PR 100 review)
    [InlineData(QuestionForms.Hypotenuse, 15, 8, "7", "hypotenuse.subtracted")]
    [InlineData(QuestionForms.Hypotenuse, 6, 8, "11", "hypotenuse.offByOne")]
    [InlineData(QuestionForms.Hypotenuse, 6, 8, "20", "hypotenuse.generic")]
    [InlineData(QuestionForms.Leg, 5, 13, "12", "leg.correct")]
    [InlineData(QuestionForms.Leg, 5, 13, "144", "leg.squares")]
    [InlineData(QuestionForms.Leg, 5, 13, "8", "leg.subtracted")]
    [InlineData(QuestionForms.Leg, 5, 13, "18", "leg.added")]
    [InlineData(QuestionForms.Leg, 6, 10, "16", "leg.added")]
    [InlineData(QuestionForms.Leg, 5, 13, "11", "leg.offByOne")]
    [InlineData(QuestionForms.Leg, 5, 13, "20", "leg.generic")]
    [InlineData(QuestionForms.Power, 3, 4, "2147483647", "power.generic")] // no overflow
    public void Chooses_one_code_in_precedence_order(string form, int a, int b, string text, string code)
    {
        var result = Judge(Question(form, a, b), text);
        Assert.Equal(code, result.Code);
        Assert.Equal(code.EndsWith(".correct", StringComparison.Ordinal) ? ValidationStatus.Correct : ValidationStatus.Incorrect, result.Status);
        Assert.Equal(result.Status == ValidationStatus.Correct, result.Values.ContainsKey("x"));
    }

    [Theory]
    [InlineData(QuestionForms.Hypotenuse, "", FeedbackCodes.InvalidEmpty)]
    [InlineData(QuestionForms.Hypotenuse, "cm", FeedbackCodes.InvalidNotAnInteger)]
    [InlineData(QuestionForms.SquareRoot, "√36", FeedbackCodes.InvalidNotAnInteger)]
    [InlineData(QuestionForms.Power, "3^4", FeedbackCodes.InvalidNotAnInteger)]
    public void Something_that_is_no_whole_number_is_not_judged(string form, string text, string code)
    {
        var result = Judge(Question(form, form == QuestionForms.SquareRoot ? 36 : 6, form == QuestionForms.SquareRoot ? 2 : 8), text);
        Assert.Equal((ValidationStatus.InvalidResponse, code), (result.Status, result.Code));
    }

    [Fact]
    public void The_registry_entries_emit_the_validators_codes()
    {
        (string Form, IReadOnlyList<string> Codes)[] expected =
        [
            (QuestionForms.SquareNumber, FeedbackCodes.SquareMisconceptions),
            (QuestionForms.Power, FeedbackCodes.PowerMisconceptions),
            (QuestionForms.SquareRoot, FeedbackCodes.RootMisconceptions),
            (QuestionForms.Hypotenuse, FeedbackCodes.HypotenuseMisconceptions),
            (QuestionForms.Leg, FeedbackCodes.LegMisconceptions),
        ];
        Assert.All(expected, e =>
        {
            var entry = Catalog.Validators[$"{e.Form}-answer@1"];
            Assert.Equal((e.Form, ResponseArtifact.Integer), (entry.Form, entry.Artifact.Type));
            Assert.Equal(e.Codes, entry.Emits);
        });
    }

    // Every code a validator registers is one some question of its family can give (PR 100 review).
    [Theory]
    [InlineData("numbers.powers.square-numbers")]
    [InlineData("numbers.powers.powers")]
    [InlineData("numbers.square-roots.of-square-numbers")]
    [InlineData("geometry.pythagorean-theorem.hypotenuse")]
    [InlineData("geometry.pythagorean-theorem.leg")]
    public void Every_registered_code_can_be_reached(string id)
    {
        var definition = Catalog.Definitions[$"{id}@1"];
        var validator = ValidatorRegistry.Default().Get(definition.Validator);
        var given = QuestionPool.For(definition, GeneratorRegistry.Default()).Questions
            .Select(q => Resolver.Resolve(new InstanceIdentity(id, 1, q.Seed)))
            .SelectMany(question => Enumerable.Range(0, 1101).Select(v => validator.Validate(question, validator.Read($"{v}")).Code))
            .ToHashSet();
        Assert.Subset(given, Catalog.Validators[$"{definition.Validator.Name}@{definition.Validator.Version}"].Emits.ToHashSet());
    }

    // Figures (FR-006, FR-007).

    [Theory]
    [InlineData(QuestionForms.SquareNumber, 7, 2, "explain.gridSquare.show,explain.gridSquare.rows,explain.gridSquare.solvedSquare")]
    [InlineData(QuestionForms.SquareRoot, 49, 2, "explain.gridSquare.root,explain.gridSquare.count,explain.gridSquare.solvedRoot")]
    [InlineData(QuestionForms.Power, 2, 2, "explain.factors.show,explain.factors.solved")]
    [InlineData(QuestionForms.Power, 3, 4, "explain.factors.show,explain.factors.multiply,explain.factors.multiply,explain.factors.solved")]
    [InlineData(QuestionForms.Hypotenuse, 6, 8, "explain.triangle.showHypotenuse,explain.triangle.squares,explain.triangle.sum,explain.triangle.solvedHypotenuse")]
    [InlineData(QuestionForms.Leg, 5, 13, "explain.triangle.showLeg,explain.triangle.squares,explain.triangle.difference,explain.triangle.solvedLeg")]
    public void The_steps_lead_to_the_answer(string form, int a, int b, string codes)
    {
        Assert.Equal(codes.Split(','), Steps(Question(form, a, b)).Select(s => s.Text.Code));
    }

    [Fact]
    public void A_power_multiplies_one_factor_at_a_time()
    {
        var steps = Steps(Question(QuestionForms.Power, 3, 4));
        Assert.Equal([[3L, 3, 3, 3], [9L, 3, 3], [27L, 3], [81L]], steps.Select(s => (long[])s.Visual["factors"]));
        Assert.Equal((9, 3, 27), (Int(steps[2].Text.Values["p"]), Int(steps[2].Text.Values["a"]), Int(steps[2].Text.Values["q"])));
        Assert.Equal((27, 81), (Int(steps[^1].Text.Values["p"]), Int(steps[^1].Text.Values["x"])));
    }

    [Fact]
    public void A_square_root_is_drawn_as_its_square_and_names_the_side_last()
    {
        var steps = Steps(Question(QuestionForms.SquareRoot, 49, 2));
        Assert.All(steps, s => Assert.Equal((7, 7), (Int(s.Visual["width"]), Int(s.Visual["height"]))));
        Assert.Equal(["none", "rows", "rows"], steps.Select(s => (string)s.Visual["mark"]));
        Assert.All(steps.Take(2), s => Assert.Equal(49, Int(s.Text.Values["a"])));
    }

    [Fact]
    public void A_triangle_puts_a_square_on_each_side_and_marks_the_side_it_asks_for()
    {
        var hypotenuse = Steps(Question(QuestionForms.Hypotenuse, 6, 8));
        Assert.All(hypotenuse, s => Assert.Equal((6, 8, "long"), (Int(s.Visual["across"]), Int(s.Visual["up"]), (string)s.Visual["find"])));
        Assert.All(hypotenuse, s => Assert.False(s.Visual.ContainsKey("long")));
        Assert.Equal(["none", "squares", "all", "all"], hypotenuse.Select(s => (string)s.Visual["mark"]));
        Assert.Equal((36L, 64L), ((long)hypotenuse[1].Visual["acrossSquare"], (long)hypotenuse[1].Visual["upSquare"]));
        Assert.False(hypotenuse[1].Visual.ContainsKey("longSquare"));
        Assert.Equal(100L, (long)hypotenuse[2].Visual["longSquare"]);

        // Drawn to scale, like the square-root grid, so the squares' sizes agree with their areas; named only on the last step.
        var leg = Steps(Question(QuestionForms.Leg, 5, 13));
        Assert.All(leg, s => Assert.Equal((5, 12, 13, "up"), (Int(s.Visual["across"]), Int(s.Visual["up"]), Int(s.Visual["long"]), (string)s.Visual["find"])));
        Assert.Equal((25L, 169L), ((long)leg[1].Visual["acrossSquare"], (long)leg[1].Visual["longSquare"]));
        Assert.False(leg[1].Visual.ContainsKey("upSquare"));
        Assert.Equal(144L, (long)leg[2].Visual["upSquare"]);
        Assert.Equal((25L, 169L, 144L), ((long)leg[2].Text.Values["aa"], (long)leg[2].Text.Values["bb"], (long)leg[2].Text.Values["s"]));
    }

    [Theory]
    [InlineData(QuestionForms.SquareNumber, 11, 2)]
    [InlineData(QuestionForms.SquareNumber, 0, 2)]
    [InlineData(QuestionForms.SquareNumber, 5, 3)]
    [InlineData(QuestionForms.Power, 1, 3)]
    [InlineData(QuestionForms.Power, 2, 7)]
    [InlineData(QuestionForms.Power, 4, 5)] // 1024
    [InlineData(QuestionForms.SquareRoot, 50, 2)]
    [InlineData(QuestionForms.SquareRoot, 121, 2)]
    [InlineData(QuestionForms.SquareRoot, 27, 3)]
    [InlineData(QuestionForms.Hypotenuse, 3, 5)]
    [InlineData(QuestionForms.Hypotenuse, 2, 2)]
    [InlineData(QuestionForms.Leg, 13, 5)]
    [InlineData(QuestionForms.Leg, 5, 6)]
    public void A_figure_refuses_what_it_cannot_draw(string form, int a, int b)
    {
        Assert.Throws<UnsupportedStepsException>(() => Steps(Question(form, a, b)));
    }

    [Fact]
    public void The_explorer_gives_every_square_up_to_ten()
    {
        var states = SquareExplorer.States();
        Assert.Equal(Enumerable.Range(1, 10).Select(s => new SquareState(s, s * s)), states);
        Assert.True(SquareExplorer.Supports(10));
        Assert.False(SquareExplorer.Supports(0));
        Assert.False(SquareExplorer.Supports(11));
    }

    // Disclosure (FR-008).

    [Theory]
    [InlineData("7^2 = 49", QuestionForms.SquareNumber, 7, 2, true)]
    [InlineData("7² = 49", QuestionForms.SquareNumber, 7, 2, true)]
    [InlineData(@"7 \cdot 7 = 49", QuestionForms.SquareNumber, 7, 2, true)]
    [InlineData("7^2", QuestionForms.SquareNumber, 7, 2, false)]
    [InlineData("7^2 = 49", QuestionForms.Power, 7, 3, false)]
    [InlineData(@"10 \cdot 10 \cdot 10 = 1000", QuestionForms.Power, 10, 3, true)]
    [InlineData(@"10^3 = 10 \cdot 10 \cdot 10 = 1000", QuestionForms.Power, 10, 3, true)]
    [InlineData(@"10 \cdot 10 = 100", QuestionForms.Power, 10, 3, false)]
    [InlineData("2^5 = 32", QuestionForms.Power, 2, 5, true)]
    [InlineData("5^2 = 25", QuestionForms.Power, 2, 5, false)]
    [InlineData(@"\sqrt{81} = 9", QuestionForms.SquareRoot, 81, 2, true)]
    [InlineData(@"9 \cdot 9 = 81", QuestionForms.SquareRoot, 81, 2, true)]
    [InlineData(@"\sqrt{81}", QuestionForms.SquareRoot, 81, 2, false)]
    [InlineData(@"\sqrt{81} = 9", QuestionForms.SquareRoot, 64, 2, false)]
    [InlineData(@"\sqrt{100} = 10", QuestionForms.Hypotenuse, 6, 8, true)]
    [InlineData(@"\sqrt{100} = 10", QuestionForms.Hypotenuse, 8, 6, true)]
    [InlineData(@"\sqrt{100} = 10", QuestionForms.Leg, 8, 10, false)] // asks for 6
    [InlineData(@"\sqrt{36} = 6", QuestionForms.Leg, 8, 10, true)]
    [InlineData("36 + 64 = 100", QuestionForms.Hypotenuse, 6, 8, false)]
    [InlineData(@"6^2 = 36;8^2 = 64;36 + 64 = 100;\sqrt{100} = 10", QuestionForms.Leg, 6, 10, true)] // the whole triangle (PR 100 review)
    [InlineData(@"6^2 = 36;8^2 = 64;\sqrt{100} = 10", QuestionForms.Leg, 8, 10, true)]
    [InlineData(@"6^2 = 36;\sqrt{100} = 10", QuestionForms.Leg, 6, 10, false)]
    [InlineData("3^{4} = 81", QuestionForms.Power, 3, 4, true)] // braces as the notation allows (PR 100 review)
    [InlineData("7^{2} = 49", QuestionForms.SquareRoot, 49, 2, true)]
    public void An_expression_shows_the_answer_when_it_writes_the_calculation_and_its_result(string expressions, string form, int a, int b, bool discloses)
    {
        var facts = new LessonFacts([.. expressions.Split(';').Select(e => new LessonExpression(e))], []);
        Assert.Equal(discloses, LessonDisclosure.For(facts, Question(form, a, b)).Discloses);
    }

    [Theory]
    [InlineData("square-number", "a=5,b=2", QuestionForms.SquareNumber, 5, 2, true)]
    [InlineData("square-number", "a=5,b=2", QuestionForms.SquareRoot, 25, 2, true)]
    [InlineData("square-number", "a=5,b=2", QuestionForms.SquareNumber, 6, 2, false)]
    [InlineData("power", "a=2,b=5", QuestionForms.Power, 2, 5, true)]
    [InlineData("power", "a=2,b=5", QuestionForms.Power, 5, 2, false)]
    [InlineData("square-root", "a=49,b=2", QuestionForms.SquareRoot, 49, 2, true)]
    [InlineData("square-root", "a=49,b=2", QuestionForms.SquareNumber, 7, 2, true)]
    [InlineData("square-root", "a=49,b=2", QuestionForms.SquareRoot, 36, 2, false)]
    [InlineData("power", "a=7,b=2", QuestionForms.SquareRoot, 49, 2, true)] // a square as repeated factors (PR 100 review)
    [InlineData("power", "a=7,b=3", QuestionForms.SquareRoot, 49, 2, false)]
    [InlineData("square-explorer", "side=3", QuestionForms.SquareNumber, 9, 2, true)]
    [InlineData("square-explorer", "side=3", QuestionForms.SquareRoot, 100, 2, true)]
    [InlineData("square-explorer", "side=3", QuestionForms.Power, 3, 3, false)]
    [InlineData("hypotenuse", "a=3,b=4", QuestionForms.Hypotenuse, 4, 3, true)]
    [InlineData("hypotenuse", "a=3,b=4", QuestionForms.Leg, 3, 5, true)] // the same triangle
    [InlineData("hypotenuse", "a=3,b=4", QuestionForms.Hypotenuse, 6, 8, false)]
    [InlineData("leg", "a=5,b=13", QuestionForms.Leg, 5, 13, true)]
    [InlineData("leg", "a=5,b=13", QuestionForms.Leg, 12, 13, true)]
    [InlineData("leg", "a=5,b=13", QuestionForms.Hypotenuse, 12, 5, true)]
    [InlineData("leg", "a=5,b=13", QuestionForms.Leg, 6, 10, false)]
    public void A_visual_shows_the_questions_it_can_show(string type, string attributes, string form, int a, int b, bool discloses)
    {
        var values = attributes.Split(',').Select(p => p.Split('=')).ToDictionary(p => p[0], p => int.Parse(p[1], System.Globalization.CultureInfo.InvariantCulture));
        Assert.Equal(discloses, LessonDisclosure.For(new LessonFacts([], [new LessonVisual(type, values)]), Question(form, a, b)).Discloses);
    }

    // The square explorer makes every square up to 10 · 10, as the rectangle explorers make every rectangle (specs/018), so
    // what it alone shows is left out.
    [Theory]
    [InlineData("numbers.powers.check@1", "powers")]
    [InlineData("numbers.square-roots.check@1", "square-roots")]
    [InlineData("geometry.pythagorean-theorem.check@1", "pythagoras")]
    public void A_check_asks_nothing_its_lesson_has_answered(string check, string lesson)
    {
        foreach (var lang in new[] { "nb", "en" })
        {
            var all = Catalog.Translation(lesson, lang).Facts;
            var facts = all with { Visuals = [.. all.Visuals.Where(v => !v.Type.EndsWith("-explorer", StringComparison.Ordinal))] };
            Assert.Empty(Catalog.Checks[check].Questions
                .Select(q => Resolver.Resolve(new InstanceIdentity(q.Definition, q.Version, Seed.Parse(q.Seed!))))
                .Where(question => LessonDisclosure.For(facts, question).Discloses)
                .Select(question => question.Prompt));
        }
    }

    [Fact]
    public void The_lessons_show_their_own_examples_in_both_languages_and_not_what_they_ask()
    {
        foreach (var lang in new[] { "nb", "en" })
        {
            bool Shows(string lesson, string form, int a, int b) =>
                LessonDisclosure.For(Catalog.Translation(lesson, lang).Facts, Question(form, a, b)).Discloses;

            Assert.True(Shows("powers", QuestionForms.SquareNumber, 5, 2));
            Assert.True(Shows("powers", QuestionForms.Power, 2, 5));
            Assert.True(Shows("powers", QuestionForms.Power, 10, 3));
            Assert.False(Shows("powers", QuestionForms.Power, 3, 4));

            Assert.True(Shows("square-roots", QuestionForms.SquareRoot, 64, 2));
            Assert.True(Shows("square-roots", QuestionForms.SquareRoot, 81, 2));

            Assert.True(Shows("pythagoras", QuestionForms.Hypotenuse, 3, 4));
            Assert.True(Shows("pythagoras", QuestionForms.Leg, 5, 13));
            Assert.True(Shows("pythagoras", QuestionForms.Hypotenuse, 6, 8));
            Assert.True(Shows("pythagoras", QuestionForms.Leg, 6, 10)); // the worked 6, 8, 10 gives either leg
            Assert.True(Shows("pythagoras", QuestionForms.Leg, 8, 10));
            Assert.False(Shows("pythagoras", QuestionForms.Hypotenuse, 8, 15));
            Assert.False(Shows("pythagoras", QuestionForms.Leg, 12, 20));
        }
    }
}
