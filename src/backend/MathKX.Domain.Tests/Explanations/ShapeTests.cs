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
/// Area and perimeter (specs/018): the generators, reading and judging an answer, the steps of each figure, the explorers,
/// and when a lesson shows the answer.
/// </summary>
public sealed class ShapeTests
{
    private static readonly ContentCatalog Catalog = ContentLoader.Load(RepositoryContent.Root);
    private static readonly InstanceResolver Resolver = new(Catalog, GeneratorRegistry.Default(), ValidatorRegistry.Default());

    private static readonly Dictionary<string, string> Figures = new()
    {
        [QuestionForms.GridPerimeter] = "grid-rectangle",
        [QuestionForms.GridArea] = "grid-rectangle",
        [QuestionForms.SidePerimeter] = "side-rectangle",
        [QuestionForms.SideArea] = "side-rectangle",
        [QuestionForms.LArea] = "grid-l-shape",
        [QuestionForms.LPerimeter] = "grid-l-shape",
    };

    private static Instance Question(string form, int a, int b, int? c = null, int? d = null) => new(
        new InstanceIdentity("geometry.test", 1, null),
        "geometry.area",
        a,
        b,
        new RepresentationRoles([Figures[form]], [Figures[form]]),
        null,
        new NamedVersion($"{form}-answer", 1),
        form,
        c,
        d);

    private static ValidationResult Judge(Instance question, string text)
    {
        var validator = ValidatorRegistry.Default().Get(question.Validator);
        return validator.Validate(question, validator.Read(text));
    }

    private static IReadOnlyList<StepModel> Steps(Instance question) => StepModels.For(question, Figures[question.Form], StepKind.Help);

    // Generators (FR-002, FR-004).

    [Theory]
    [InlineData("geometry.perimeter.count-around", 40)]
    [InlineData("geometry.perimeter.from-sides", 209)]
    [InlineData("geometry.area.count-squares", 40)]
    [InlineData("geometry.area.from-sides", 81)]
    [InlineData("geometry.area-perimeter.l-area", 312)]
    [InlineData("geometry.area-perimeter.l-perimeter", 312)]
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
            Assert.Equal(answer, Convert.ToInt32(steps[^1].Visual["x"], System.Globalization.CultureInfo.InvariantCulture));
            Assert.Equal(answer, Convert.ToInt32(steps[^1].Text.Values["x"], System.Globalization.CultureInfo.InvariantCulture));
            Assert.All(steps, s => Assert.Contains(s.Text.Code, StepModels.TextCodes));
            Assert.All(steps.Take(steps.Count - 1), s => Assert.False(s.Reveals || s.Visual.ContainsKey("x") || s.Text.Values.ContainsKey("x")));
        });
    }

    [Fact]
    public void Lists_by_width_then_height_then_the_cut()
    {
        static IReadOnlyList<Operands> Pool(ShapeGenerator generator, params (string Name, int Min, int Max)[] bounds) =>
            generator.EnumerateOperands(Catalog.Definitions["geometry.area.count-squares@1"] with
            {
                Generator = new GeneratorSpec(generator.Name, 1, bounds.ToDictionary(p => p.Name, p => new Bounds(p.Min, p.Max)), null),
            });

        Assert.Equal([new(1, 2), new(1, 3), new(2, 2), new(2, 3)], Pool(ShapeGenerator.Rectangle(), ("width", 1, 2), ("height", 2, 3)));
        Assert.Equal([new(3, 3, 1, 1), new(3, 3, 1, 2), new(3, 3, 2, 1), new(3, 3, 2, 2)], Pool(ShapeGenerator.LShape(), ("width", 3, 3), ("height", 3, 3), ("cutWidth", 1, 3), ("cutHeight", 1, 3)));
        Assert.Empty(Pool(ShapeGenerator.LShape(), ("width", 2, 2), ("height", 3, 3), ("cutWidth", 1, 1), ("cutHeight", 1, 1)));
        Assert.Throws<ArgumentException>(() => Pool(ShapeGenerator.LShape(), ("width", 3, 3), ("height", 3, 3), ("cutWidth", 1, 1)));
    }

    [Theory]
    [InlineData("geometry.perimeter.count-around", 3, 4, 5, null, null, "2 · (4 + 5)")]
    [InlineData("geometry.perimeter.from-sides", 8, 13, 5, null, null, "2 · (13 + 5)")]
    [InlineData("geometry.area.count-squares", 9, 7, 5, null, null, "7 · 5")]
    [InlineData("geometry.area.from-sides", 1, 5, 7, null, null, "5 · 7")]
    [InlineData("geometry.area-perimeter.l-area", 2, 7, 5, 2, 1, "7 · 5 − 2 · 1")]
    [InlineData("geometry.area-perimeter.l-perimeter", 6, 7, 5, 4, 3, "2 · (7 + 5)")]
    public void Golden_seeds_give_the_pinned_questions(string id, ulong seed, int a, int b, int? c, int? d, string prompt)
    {
        var question = Resolver.Resolve(new InstanceIdentity(id, 1, new Seed(seed)));
        Assert.Equal((a, b, c, d, prompt), (question.A, question.B, question.C, question.D, question.Prompt));
    }

    // Reading (FR-003).

    [Theory]
    [InlineData(QuestionForms.SidePerimeter, "26", 26)]
    [InlineData(QuestionForms.SidePerimeter, "26 cm", 26)]
    [InlineData(QuestionForms.SidePerimeter, " 26cm ", 26)]
    [InlineData(QuestionForms.SidePerimeter, "26 cm²", null)]
    [InlineData(QuestionForms.SidePerimeter, "26 m", null)]
    [InlineData(QuestionForms.SidePerimeter, "cm", null)]
    [InlineData(QuestionForms.SideArea, "40", 40)]
    [InlineData(QuestionForms.SideArea, "40 cm²", 40)]
    [InlineData(QuestionForms.SideArea, "40cm2", 40)]
    [InlineData(QuestionForms.SideArea, "40 cm^2", 40)]
    [InlineData(QuestionForms.SideArea, "40 cm", null)]
    [InlineData(QuestionForms.SideArea, "40 cm² cm²", null)]
    [InlineData(QuestionForms.GridArea, "40 cm²", null)] // squares, not cm²
    [InlineData(QuestionForms.GridPerimeter, "26 cm", null)]
    public void An_answer_in_cm_may_have_its_unit(string form, string text, int? value)
    {
        var read = ValidatorRegistry.Default().Get(new NamedVersion($"{form}-answer", 1)).Read(text);
        Assert.Equal(value, read.Value);
        Assert.Equal(text, read.OriginalText);
    }

    // Judging (FR-001, FR-005).

    [Theory]
    [InlineData(QuestionForms.GridPerimeter, 5, 3, null, null, "16", "around.correct")]
    [InlineData(QuestionForms.GridPerimeter, 5, 3, null, null, "15", "around.area")]
    [InlineData(QuestionForms.GridPerimeter, 5, 3, null, null, "8", "around.half")]
    [InlineData(QuestionForms.GridPerimeter, 5, 3, null, null, "12", "around.squares")]
    [InlineData(QuestionForms.GridPerimeter, 5, 3, null, null, "17", "around.offByOne")]
    [InlineData(QuestionForms.GridPerimeter, 5, 3, null, null, "20", "around.generic")]
    [InlineData(QuestionForms.GridPerimeter, 4, 4, null, null, "16", "around.correct")] // also the area
    [InlineData(QuestionForms.SidePerimeter, 9, 4, null, null, "26", "perimeter.correct")]
    [InlineData(QuestionForms.SidePerimeter, 9, 4, null, null, "36", "perimeter.area")]
    [InlineData(QuestionForms.SidePerimeter, 9, 4, null, null, "13", "perimeter.half")]
    [InlineData(QuestionForms.SidePerimeter, 9, 4, null, null, "17", "perimeter.threeSides")]
    [InlineData(QuestionForms.SidePerimeter, 9, 4, null, null, "22 cm", "perimeter.threeSides")]
    [InlineData(QuestionForms.SidePerimeter, 9, 4, null, null, "25", "perimeter.offByOne")]
    [InlineData(QuestionForms.SidePerimeter, 9, 4, null, null, "30", "perimeter.generic")]
    [InlineData(QuestionForms.GridArea, 6, 4, null, null, "24", "squares.correct")]
    [InlineData(QuestionForms.GridArea, 6, 4, null, null, "20", "squares.perimeter")]
    [InlineData(QuestionForms.GridArea, 6, 4, null, null, "10", "squares.added")]
    [InlineData(QuestionForms.GridArea, 6, 4, null, null, "16", "squares.edge")]
    [InlineData(QuestionForms.GridArea, 6, 4, null, null, "18", "squares.row")]
    [InlineData(QuestionForms.GridArea, 6, 4, null, null, "28", "squares.row")]
    [InlineData(QuestionForms.GridArea, 6, 4, null, null, "25", "squares.offByOne")]
    [InlineData(QuestionForms.GridArea, 6, 4, null, null, "12", "squares.generic")]
    [InlineData(QuestionForms.SideArea, 8, 3, null, null, "24 cm²", "area.correct")]
    [InlineData(QuestionForms.SideArea, 8, 3, null, null, "22", "area.perimeter")]
    [InlineData(QuestionForms.SideArea, 8, 3, null, null, "11", "area.added")]
    [InlineData(QuestionForms.SideArea, 8, 3, null, null, "16", "area.row")]
    [InlineData(QuestionForms.SideArea, 8, 3, null, null, "27", "area.row")]
    [InlineData(QuestionForms.SideArea, 8, 3, null, null, "23", "area.offByOne")]
    [InlineData(QuestionForms.SideArea, 8, 3, null, null, "30", "area.generic")]
    [InlineData(QuestionForms.LArea, 8, 5, 3, 2, "34", "split.correct")]
    [InlineData(QuestionForms.LArea, 8, 5, 3, 2, "40", "split.whole")]
    [InlineData(QuestionForms.LArea, 8, 5, 3, 2, "6", "split.cut")]
    [InlineData(QuestionForms.LArea, 8, 5, 3, 2, "46", "split.added")]
    [InlineData(QuestionForms.LArea, 8, 5, 3, 2, "24", "split.onePart")] // the bottom part
    [InlineData(QuestionForms.LArea, 8, 5, 3, 2, "10", "split.onePart")] // the top part
    [InlineData(QuestionForms.LArea, 8, 5, 3, 2, "25", "split.onePart")] // the left part of the upright cut
    [InlineData(QuestionForms.LArea, 8, 5, 3, 2, "9", "split.onePart")] // the right part
    [InlineData(QuestionForms.LArea, 8, 5, 3, 2, "26", "split.perimeter")]
    [InlineData(QuestionForms.LArea, 8, 5, 3, 2, "35", "split.offByOne")]
    [InlineData(QuestionForms.LArea, 8, 5, 3, 2, "30", "split.generic")]
    [InlineData(QuestionForms.LPerimeter, 8, 5, 3, 2, "26", "outline.correct")]
    [InlineData(QuestionForms.LPerimeter, 8, 5, 3, 2, "34", "outline.area")]
    [InlineData(QuestionForms.LPerimeter, 8, 5, 3, 2, "40", "outline.area")]
    [InlineData(QuestionForms.LPerimeter, 8, 5, 3, 2, "23", "outline.missed")]
    [InlineData(QuestionForms.LPerimeter, 8, 5, 3, 2, "24", "outline.missed")]
    [InlineData(QuestionForms.LPerimeter, 8, 5, 3, 2, "21", "outline.missed")]
    [InlineData(QuestionForms.LPerimeter, 8, 5, 3, 2, "27", "outline.offByOne")]
    [InlineData(QuestionForms.LPerimeter, 8, 5, 3, 2, "30", "outline.generic")]
    [InlineData(QuestionForms.GridPerimeter, 1, 5, null, null, "8", "around.generic")] // every square is on the edge (PR 99 review)
    [InlineData(QuestionForms.GridArea, 1, 5, null, null, "8", "squares.generic")]
    [InlineData(QuestionForms.GridArea, 3, 5, null, null, "12", "squares.edge")]
    [InlineData(QuestionForms.LPerimeter, 4, 3, 2, 1, "12", "outline.missed")] // also 4 · 3 (PR 99 review)
    [InlineData(QuestionForms.LPerimeter, 4, 3, 2, 1, "10", "outline.area")]
    [InlineData(QuestionForms.GridArea, 6, 4, null, null, "2147483647", "squares.generic")] // no overflow
    [InlineData(QuestionForms.LArea, 8, 5, 3, 2, "-2147483648", "split.generic")]
    public void Chooses_one_code_in_precedence_order(string form, int a, int b, int? c, int? d, string text, string code)
    {
        var result = Judge(Question(form, a, b, c, d), text);
        Assert.Equal(code, result.Code);
        Assert.Equal(code.EndsWith(".correct", StringComparison.Ordinal) ? ValidationStatus.Correct : ValidationStatus.Incorrect, result.Status);
        Assert.Equal(result.Status == ValidationStatus.Correct, result.Values.ContainsKey("x"));
        Assert.Equal(c is not null, result.Values.ContainsKey("c") && result.Values.ContainsKey("d"));
    }

    [Theory]
    [InlineData(QuestionForms.SideArea, "", FeedbackCodes.InvalidEmpty)]
    [InlineData(QuestionForms.SideArea, "cm²", FeedbackCodes.InvalidNotAnInteger)]
    [InlineData(QuestionForms.GridPerimeter, "16 ruter", FeedbackCodes.InvalidNotAnInteger)]
    public void Something_that_is_no_whole_number_is_not_judged(string form, string text, string code)
    {
        Assert.Equal((ValidationStatus.InvalidResponse, code), (Judge(Question(form, 8, 3), text).Status, Judge(Question(form, 8, 3), text).Code));
    }

    [Fact]
    public void The_registry_entries_emit_the_validators_codes()
    {
        (string Form, IReadOnlyList<string> Codes)[] expected =
        [
            (QuestionForms.GridPerimeter, FeedbackCodes.AroundMisconceptions),
            (QuestionForms.SidePerimeter, FeedbackCodes.PerimeterMisconceptions),
            (QuestionForms.GridArea, FeedbackCodes.SquaresMisconceptions),
            (QuestionForms.SideArea, FeedbackCodes.AreaMisconceptions),
            (QuestionForms.LArea, FeedbackCodes.SplitMisconceptions),
            (QuestionForms.LPerimeter, FeedbackCodes.OutlineMisconceptions),
        ];
        Assert.All(expected, e =>
        {
            var entry = Catalog.Validators[$"{e.Form}-answer@1"];
            Assert.Equal((e.Form, ResponseArtifact.Integer), (entry.Form, entry.Artifact.Type));
            Assert.Equal(e.Codes, entry.Emits);
        });
    }

    // Figures (FR-006, FR-007).

    [Theory]
    [InlineData(QuestionForms.GridPerimeter, null, null, "explain.gridRectangle.around,explain.gridRectangle.sides,explain.gridRectangle.solvedPerimeter")]
    [InlineData(QuestionForms.GridArea, null, null, "explain.gridRectangle.cover,explain.gridRectangle.rows,explain.gridRectangle.solvedArea")]
    [InlineData(QuestionForms.SidePerimeter, null, null, "explain.sideRectangle.show,explain.sideRectangle.opposite,explain.sideRectangle.solvedPerimeter")]
    [InlineData(QuestionForms.SideArea, null, null, "explain.sideRectangle.show,explain.sideRectangle.squares,explain.sideRectangle.solvedArea")]
    [InlineData(QuestionForms.LArea, 3, 2, "explain.lShape.showArea,explain.lShape.split,explain.lShape.parts,explain.lShape.solvedArea")]
    [InlineData(QuestionForms.LPerimeter, 3, 2, "explain.lShape.showPerimeter,explain.lShape.sides,explain.lShape.solvedPerimeter")]
    public void The_steps_lead_to_the_answer(string form, int? c, int? d, string codes)
    {
        Assert.Equal(codes.Split(','), Steps(Question(form, 8, 5, c, d)).Select(s => s.Text.Code));
    }

    [Fact]
    public void An_l_shape_is_cut_into_a_bottom_and_a_top_rectangle_and_has_six_sides()
    {
        var parts = Steps(Question(QuestionForms.LArea, 8, 5, 3, 2))[2];
        Assert.Equal((24L, 10L), ((long)parts.Visual["bottom"], (long)parts.Visual["top"]));
        Assert.Equal((8, 3, 5, 2), ((int)parts.Text.Values["bottomWidth"], (int)parts.Text.Values["bottomHeight"], (int)parts.Text.Values["topWidth"], (int)parts.Text.Values["topHeight"]));

        var sides = Steps(Question(QuestionForms.LPerimeter, 8, 5, 3, 2))[1];
        Assert.Equal([8, 3, 3, 2, 5, 5], (int[])sides.Visual["sides"]);
        Assert.Equal(26, LShapeFigure.Sides(8, 5, 3, 2).Sum());
    }

    [Theory]
    [InlineData(QuestionForms.GridPerimeter, 11, 3, null, null)]
    [InlineData(QuestionForms.GridArea, 0, 3, null, null)]
    [InlineData(QuestionForms.SidePerimeter, 21, 3, null, null)]
    [InlineData(QuestionForms.SideArea, 4, -1, null, null)]
    [InlineData(QuestionForms.LArea, 8, 5, 8, 2)]
    [InlineData(QuestionForms.LArea, 8, 5, 3, 5)]
    [InlineData(QuestionForms.LArea, 2, 5, 1, 2)]
    [InlineData(QuestionForms.LPerimeter, 11, 5, 3, 2)]
    [InlineData(QuestionForms.LPerimeter, 8, 5, null, null)]
    public void A_figure_refuses_what_it_cannot_draw(string form, int a, int b, int? c, int? d)
    {
        Assert.Throws<UnsupportedStepsException>(() => Steps(Question(form, a, b, c, d)));
    }

    [Fact]
    public void The_explorers_give_every_rectangle_on_the_grid()
    {
        var states = RectangleExplorer.States();
        Assert.Equal(100, states.Count);
        Assert.Contains(new RectangleState(6, 4, 20, 24), states);
        Assert.Contains(new RectangleState(10, 1, 22, 10), states);
        Assert.True(RectangleExplorer.Supports(10, 10));
        Assert.False(RectangleExplorer.Supports(11, 1));
    }

    // Disclosure (FR-008).

    [Theory]
    [InlineData("6 + 3 + 6 + 3 = 18", QuestionForms.GridPerimeter, 6, 3, null, null, true)]
    [InlineData("3 + 6 + 3 + 6 = 18", QuestionForms.SidePerimeter, 6, 3, null, null, true)]
    [InlineData("6 + 6 + 3 + 3 = 18", QuestionForms.SidePerimeter, 6, 3, null, null, true)]
    [InlineData(@"2 \cdot (6 + 3) = 18", QuestionForms.SidePerimeter, 6, 3, null, null, true)]
    [InlineData(@"2 \cdot 6 + 2 \cdot 3 = 18", QuestionForms.SidePerimeter, 6, 3, null, null, true)]
    [InlineData("6 + 3 + 6 + 3", QuestionForms.SidePerimeter, 6, 3, null, null, false)]
    [InlineData("6 + 3 = 9", QuestionForms.SidePerimeter, 6, 3, null, null, false)]
    [InlineData("8 + 5 + 8 + 5 = 26", QuestionForms.LPerimeter, 8, 5, 3, 2, true)] // the rectangle around it
    [InlineData("8 + 5 + 8 + 5 = 26", QuestionForms.SidePerimeter, 8, 4, null, null, false)]
    [InlineData(@"5 \cdot 3 = 15", QuestionForms.GridArea, 5, 3, null, null, true)]
    [InlineData("3 × 5 = 15", QuestionForms.SideArea, 5, 3, null, null, true)]
    [InlineData(@"5 \cdot 3", QuestionForms.SideArea, 5, 3, null, null, false)]
    [InlineData(@"5 \cdot 3 = 15", QuestionForms.GridPerimeter, 5, 3, null, null, false)]
    [InlineData(@"8 \cdot 5 - 3 \cdot 2 = 40 - 6 = 34", QuestionForms.LArea, 8, 5, 3, 2, true)]
    [InlineData(@"8 \cdot 5 − 3 \cdot 2 = 34", QuestionForms.LArea, 8, 5, 3, 2, true)]
    [InlineData(@"8 \cdot 3 + 5 \cdot 2 = 24 + 10 = 34", QuestionForms.LArea, 8, 5, 3, 2, true)]
    [InlineData(@"5 \cdot 5 + 3 \cdot 3 = 34", QuestionForms.LArea, 8, 5, 3, 2, true)] // the upright cut
    [InlineData(@"8 \cdot 5 = 40", QuestionForms.LArea, 8, 5, 3, 2, false)]
    [InlineData(@"8 \cdot 5 - 3 \cdot 2 = 34", QuestionForms.LArea, 8, 5, 2, 3, true)] // the same cut, turned
    [InlineData(@"8 \cdot 5 - 3 \cdot 2 = 34", QuestionForms.LArea, 8, 5, 1, 2, false)]
    public void An_expression_shows_the_answer_when_it_writes_the_calculation_and_its_result(string expressions, string form, int a, int b, int? c, int? d, bool discloses)
    {
        var facts = new LessonFacts([.. expressions.Split(';').Select(e => new LessonExpression(e))], []);
        Assert.Equal(discloses, LessonDisclosure.For(facts, Question(form, a, b, c, d)).Discloses);
    }

    [Theory]
    [InlineData("grid-perimeter", "a=6,b=3", QuestionForms.GridPerimeter, 6, 3, null, null, true)]
    [InlineData("grid-perimeter", "a=6,b=3", QuestionForms.SidePerimeter, 3, 6, null, null, true)] // either way round
    [InlineData("grid-perimeter", "a=6,b=3", QuestionForms.GridArea, 6, 3, null, null, false)]
    [InlineData("side-area", "a=8,b=3", QuestionForms.GridArea, 8, 3, null, null, true)]
    [InlineData("side-area", "a=8,b=3", QuestionForms.SideArea, 8, 4, null, null, false)]
    [InlineData("l-area", "a=8,b=5,c=3,d=2", QuestionForms.LArea, 8, 5, 3, 2, true)]
    [InlineData("l-area", "a=8,b=5,c=3,d=2", QuestionForms.LArea, 8, 5, 3, 1, false)]
    [InlineData("l-area", "a=8,b=5,c=3,d=2", QuestionForms.GridArea, 8, 3, null, null, true)] // a part it is cut into
    [InlineData("l-area", "a=8,b=5,c=3,d=2", QuestionForms.SideArea, 2, 5, null, null, true)]
    [InlineData("l-area", "a=8,b=5,c=3,d=2", QuestionForms.GridArea, 8, 5, null, null, false)]
    [InlineData("l-perimeter", "a=8,b=5,c=3,d=2", QuestionForms.LPerimeter, 8, 5, 3, 2, true)]
    [InlineData("l-perimeter", "a=8,b=5,c=3,d=2", QuestionForms.LPerimeter, 8, 5, 1, 1, true)] // the same rectangle around it
    [InlineData("l-perimeter", "a=8,b=5,c=3,d=2", QuestionForms.GridPerimeter, 8, 5, null, null, true)]
    [InlineData("l-perimeter", "a=8,b=5,c=3,d=2", QuestionForms.LArea, 8, 5, 3, 2, false)]
    [InlineData("perimeter-explorer", "width=4,height=3", QuestionForms.GridPerimeter, 10, 7, null, null, true)]
    [InlineData("perimeter-explorer", "width=4,height=3", QuestionForms.SidePerimeter, 13, 5, null, null, false)] // off the grid
    [InlineData("perimeter-explorer", "width=4,height=3", QuestionForms.GridArea, 4, 3, null, null, false)]
    [InlineData("area-explorer", "width=4,height=3", QuestionForms.SideArea, 9, 9, null, null, true)]
    [InlineData("area-explorer", "width=4,height=3", QuestionForms.LArea, 8, 5, 3, 2, false)]
    public void A_visual_shows_the_questions_it_can_show(string type, string attributes, string form, int a, int b, int? c, int? d, bool discloses)
    {
        var values = attributes.Split(',').Select(p => p.Split('=')).ToDictionary(p => p[0], p => int.Parse(p[1], System.Globalization.CultureInfo.InvariantCulture));
        Assert.Equal(discloses, LessonDisclosure.For(new LessonFacts([], [new LessonVisual(type, values)]), Question(form, a, b, c, d)).Discloses);
    }

    // The explorers make every rectangle on the grid, as the percent explorer makes every grid (specs/017), so what they
    // alone show is left out.
    [Theory]
    [InlineData("geometry.perimeter.check@1", "perimeter")]
    [InlineData("geometry.area.check@1", "area")]
    [InlineData("geometry.area-perimeter.check@1", "area-and-perimeter")]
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
            bool Shows(string lesson, string form, int a, int b, int? c = null, int? d = null) =>
                LessonDisclosure.For(Catalog.Translation(lesson, lang).Facts, Question(form, a, b, c, d)).Discloses;

            Assert.True(Shows("perimeter", QuestionForms.GridPerimeter, 6, 3));
            Assert.True(Shows("perimeter", QuestionForms.SidePerimeter, 9, 4));
            Assert.False(Shows("perimeter", QuestionForms.SidePerimeter, 13, 5));
            Assert.False(Shows("perimeter", QuestionForms.GridArea, 6, 3));

            Assert.True(Shows("area", QuestionForms.GridArea, 5, 3));
            Assert.True(Shows("area", QuestionForms.SideArea, 8, 3));
            Assert.False(Shows("area", QuestionForms.SidePerimeter, 13, 5));

            Assert.True(Shows("area-and-perimeter", QuestionForms.LArea, 8, 5, 3, 2));
            Assert.True(Shows("area-and-perimeter", QuestionForms.LPerimeter, 8, 5, 3, 2));
            Assert.False(Shows("area-and-perimeter", QuestionForms.LArea, 7, 5, 2, 1));
            Assert.False(Shows("area-and-perimeter", QuestionForms.LPerimeter, 7, 5, 4, 3));
        }
    }
}
