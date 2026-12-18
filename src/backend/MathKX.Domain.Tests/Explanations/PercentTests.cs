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
/// A part of a number, and percent (specs/017): the generators, reading and judging an answer, the steps of each figure,
/// the explorer, and when a lesson shows the answer.
/// </summary>
public sealed class PercentTests
{
    private static readonly ContentCatalog Catalog = ContentLoader.Load(RepositoryContent.Root);
    private static readonly InstanceResolver Resolver = new(Catalog, GeneratorRegistry.Default(), ValidatorRegistry.Default());

    private static readonly Dictionary<string, string> Figures = new()
    {
        [QuestionForms.FractionOf] = "part-bar",
        [QuestionForms.HundredGrid] = "hundred-grid",
        [QuestionForms.FractionPercent] = "percent-bar",
        [QuestionForms.PercentOf] = "percent-bar",
    };

    private static Instance Question(string form, int a, int b, int? c = null) => new(
        new InstanceIdentity("numbers.test", 1, null),
        "numbers.percent",
        a,
        b,
        new RepresentationRoles([Figures[form]], [Figures[form]]),
        null,
        new NamedVersion($"{form}-answer", 1),
        form,
        c);

    private static ValidationResult Judge(Instance question, string text)
    {
        var validator = ValidatorRegistry.Default().Get(question.Validator);
        return validator.Validate(question, validator.Read(text));
    }

    private static IReadOnlyList<StepModel> Steps(Instance question) => StepModels.For(question, Figures[question.Form], StepKind.Help);

    // Generators (FR-004).

    [Theory]
    [InlineData("numbers.fraction-of-a-number.one-part", 35)]
    [InlineData("numbers.fraction-of-a-number.several-parts", 105)]
    [InlineData("numbers.percent.read-a-grid", 99)]
    [InlineData("numbers.percent.fraction-as-percent", 17)]
    [InlineData("numbers.percent-of-a-number.one-part", 44)]
    [InlineData("numbers.percent-of-a-number.several-parts", 63)]
    public void Every_question_of_a_family_has_an_answer_and_help_that_keeps_it(string id, int size)
    {
        var definition = Catalog.Definitions[$"{id}@1"];
        var pool = QuestionPool.For(definition, GeneratorRegistry.Default()).Questions;
        Assert.Equal(size, pool.Count);
        Assert.Equal(size, pool.Select(q => (q.A, q.B, q.C)).Distinct().Count());
        var validator = ValidatorRegistry.Default().Get(definition.Validator);
        Assert.All(pool, q =>
        {
            var question = Resolver.Resolve(new InstanceIdentity(id, 1, q.Seed));
            var answer = validator.ExpectedAnswer(question);
            Assert.Equal(ValidationStatus.Correct, validator.Validate(question, validator.Read($"{answer}")).Status);
            var steps = Steps(question);
            Assert.True(steps[^1].Reveals);
            Assert.Equal(answer, steps[^1].Visual["x"]);
            Assert.Equal(answer, steps[^1].Text.Values["x"]);
            Assert.All(steps, s => Assert.Contains(s.Text.Code, StepModels.TextCodes));
            Assert.All(steps.Take(steps.Count - 1), s =>
            {
                Assert.False(s.Reveals || s.Visual.ContainsKey("x") || s.Text.Values.ContainsKey("x"));

                // One part is the answer when the question asks for one, so it is not written before the last step.
                Assert.False(s.Visual.TryGetValue("each", out var each) && Equals(each, answer));
                Assert.False(question.Form == QuestionForms.FractionPercent && s.Visual.TryGetValue("percent", out var percent) && Equals(percent, answer));
            });
        });
    }

    [Fact]
    public void Lists_by_parts_then_the_parts_asked_for_then_their_size()
    {
        static IReadOnlyList<Operands> Pool(FractionGenerator generator, params (string Name, int Min, int Max)[] bounds) =>
            generator.EnumerateOperands(Catalog.Definitions["numbers.percent.read-a-grid@1"] with
            {
                Generator = new GeneratorSpec(generator.Name, 1, bounds.ToDictionary(p => p.Name, p => new Bounds(p.Min, p.Max)), null),
            });

        Assert.Equal([new(1, 2, 4), new(1, 2, 6), new(1, 3, 6), new(1, 3, 9), new(2, 3, 6), new(2, 3, 9)], Pool(FractionGenerator.Of(), ("coloured", 1, 9), ("parts", 2, 3), ("each", 2, 3)));
        Assert.Equal([new(98, 100), new(99, 100)], Pool(FractionGenerator.HundredGrid(), ("coloured", 98, 120)));
        Assert.Equal([new(1, 2), new(1, 4), new(2, 4), new(3, 4)], Pool(FractionGenerator.Percent(), ("coloured", 1, 9), ("parts", 2, 4)));
        Assert.Equal([new(50, 4), new(25, 8), new(75, 8)], Pool(FractionGenerator.PercentOf(), ("coloured", 1, 9), ("parts", 2, 4), ("each", 2, 2)));
        Assert.Throws<ArgumentException>(() => Pool(FractionGenerator.PercentOf(), ("coloured", 1, 9), ("parts", 2, 4), ("each", 1, 2)));
        Assert.Throws<ArgumentException>(() => Pool(FractionGenerator.Of(), ("coloured", 1, 9), ("parts", 2, 4)));
    }

    [Theory]
    [InlineData("numbers.fraction-of-a-number.one-part", 4, "1/3 · 24")]
    [InlineData("numbers.fraction-of-a-number.several-parts", 10, "2/3 · 9")]
    [InlineData("numbers.percent.fraction-as-percent", 13, "2/5 = ? %")]
    [InlineData("numbers.percent-of-a-number.one-part", 6, "25 % · 12")]
    [InlineData("numbers.percent-of-a-number.several-parts", 14, "75 % · 28")]
    public void Golden_seeds_give_the_pinned_questions(string id, ulong seed, string prompt)
    {
        Assert.Equal(prompt, Resolver.Resolve(new InstanceIdentity(id, 1, new Seed(seed))).Prompt);
    }

    [Fact]
    public void A_grid_never_writes_its_answer_in_the_prompt()
    {
        Assert.Equal(24, Resolver.Resolve(new InstanceIdentity("numbers.percent.read-a-grid", 1, new Seed(6))).A);
        Assert.Equal("? %", Question(QuestionForms.HundredGrid, 24, 100).Prompt);
    }

    // Reading (FR-003).

    [Theory]
    [InlineData("25", 25)]
    [InlineData("25%", 25)]
    [InlineData(" 25 % ", 25)]
    [InlineData("25 %", 25)]
    [InlineData("25 %%", null)]
    [InlineData("% 25", null)]
    [InlineData("%", null)]
    [InlineData("25 prosent", null)]
    [InlineData("0,25", null)]
    [InlineData("", null)]
    public void An_answer_in_percent_may_have_its_sign(string text, int? value)
    {
        var read = ResponseArtifact.ReadPercent(text);
        Assert.Equal((ResponseArtifact.Integer, text, value), (read.Kind, read.OriginalText, read.Value));
    }

    [Theory]
    [InlineData(QuestionForms.HundredGrid, 25, 100, null, "25 %", "grid.correct")]
    [InlineData(QuestionForms.FractionPercent, 1, 4, null, "25%", "convert.correct")]
    [InlineData(QuestionForms.HundredGrid, 25, 100, null, "", FeedbackCodes.InvalidEmpty)]
    [InlineData(QuestionForms.HundredGrid, 25, 100, null, "%", FeedbackCodes.InvalidNotAnInteger)]
    [InlineData(QuestionForms.PercentOf, 25, 80, null, "20 %", FeedbackCodes.InvalidNotAnInteger)] // the answer is a number, not a percentage
    [InlineData(QuestionForms.FractionOf, 1, 4, 12, "3 %", FeedbackCodes.InvalidNotAnInteger)]
    public void Only_a_question_about_percent_reads_the_sign(string form, int a, int b, int? c, string text, string code)
    {
        Assert.Equal(code, Judge(Question(form, a, b, c), text).Code);
    }

    // Judging (FR-001, FR-005).

    [Theory]
    [InlineData(QuestionForms.FractionOf, 3, 4, 12, "9", "share.correct")]
    [InlineData(QuestionForms.FractionOf, 3, 4, 12, "3", "share.onePart")] // also the rest and the numerator
    [InlineData(QuestionForms.FractionOf, 2, 5, 20, "12", "share.rest")]
    [InlineData(QuestionForms.FractionOf, 3, 4, 12, "36", "share.notShared")]
    [InlineData(QuestionForms.FractionOf, 3, 4, 20, "16", "share.subtracted")]
    [InlineData(QuestionForms.FractionOf, 3, 4, 12, "8", "share.subtracted")] // also one less than the answer
    [InlineData(QuestionForms.FractionOf, 3, 4, 12, "10", "share.offByOne")]
    [InlineData(QuestionForms.FractionOf, 3, 4, 12, "4", "share.generic")]
    [InlineData(QuestionForms.FractionOf, 1, 2, 8, "4", "share.correct")] // also the rest
    [InlineData(QuestionForms.FractionOf, 3, 4, 12, "2147483647", "share.generic")] // no overflow
    [InlineData(QuestionForms.FractionOf, 3, 4, 12, "-2147483648", "share.generic")]
    [InlineData(QuestionForms.HundredGrid, 34, 100, null, "34", "grid.correct")]
    [InlineData(QuestionForms.HundredGrid, 34, 100, null, "66", "grid.rest")]
    [InlineData(QuestionForms.HundredGrid, 34, 100, null, "3", "grid.rows")]
    [InlineData(QuestionForms.HundredGrid, 34, 100, null, "35", "grid.offByOne")]
    [InlineData(QuestionForms.HundredGrid, 34, 100, null, "43", "grid.generic")]
    [InlineData(QuestionForms.HundredGrid, 7, 100, null, "0", "grid.generic")] // no full row to count
    [InlineData(QuestionForms.HundredGrid, 50, 100, null, "50", "grid.correct")]
    [InlineData(QuestionForms.FractionPercent, 3, 4, null, "75", "convert.correct")]
    [InlineData(QuestionForms.FractionPercent, 3, 4, null, "25", "convert.onePart")] // also the rest
    [InlineData(QuestionForms.FractionPercent, 2, 5, null, "60", "convert.rest")]
    [InlineData(QuestionForms.FractionPercent, 3, 4, null, "3", "convert.number")]
    [InlineData(QuestionForms.FractionPercent, 3, 4, null, "4", "convert.number")]
    [InlineData(QuestionForms.FractionPercent, 3, 4, null, "30", "convert.tenths")]
    [InlineData(QuestionForms.FractionPercent, 3, 10, null, "30", "convert.correct")] // here they are tenths
    [InlineData(QuestionForms.FractionPercent, 3, 4, null, "34", "convert.generic")]
    [InlineData(QuestionForms.PercentOf, 75, 80, null, "60", "percent.correct")]
    [InlineData(QuestionForms.PercentOf, 75, 80, null, "75", "percent.percentage")]
    [InlineData(QuestionForms.PercentOf, 75, 80, null, "20", "percent.onePart")]
    [InlineData(QuestionForms.PercentOf, 40, 50, null, "30", "percent.rest")]
    [InlineData(QuestionForms.PercentOf, 20, 40, null, "2", "percent.divided")]
    [InlineData(QuestionForms.PercentOf, 20, 45, null, "25", "percent.subtracted")]
    [InlineData(QuestionForms.PercentOf, 25, 80, null, "21", "percent.offByOne")]
    [InlineData(QuestionForms.PercentOf, 25, 80, null, "30", "percent.generic")]
    [InlineData(QuestionForms.PercentOf, 10, 60, null, "6", "percent.correct")] // dividing by 10 is right here
    [InlineData(QuestionForms.PercentOf, 20, 100, null, "20", "percent.correct")] // also the percentage
    public void Chooses_one_code_in_precedence_order(string form, int a, int b, int? c, string text, string code)
    {
        var result = Judge(Question(form, a, b, c), text);
        Assert.Equal(code, result.Code);
        Assert.Equal(code.EndsWith(".correct", StringComparison.Ordinal) ? ValidationStatus.Correct : ValidationStatus.Incorrect, result.Status);
        Assert.Equal(result.Status == ValidationStatus.Correct, result.Values.ContainsKey("x"));
    }

    [Fact]
    public void One_part_of_a_percentage_says_which_percentage_it_is()
    {
        Assert.Equal(25, Judge(Question(QuestionForms.PercentOf, 75, 80), "20").Values["part"]);
        Assert.Equal(20, Judge(Question(QuestionForms.PercentOf, 60, 30), "6").Values["part"]);
    }

    [Fact]
    public void The_registry_entries_emit_the_validators_codes()
    {
        (string Form, IReadOnlyList<string> Codes)[] expected =
        [
            (QuestionForms.FractionOf, FeedbackCodes.ShareMisconceptions),
            (QuestionForms.HundredGrid, FeedbackCodes.GridMisconceptions),
            (QuestionForms.FractionPercent, FeedbackCodes.ConvertMisconceptions),
            (QuestionForms.PercentOf, FeedbackCodes.PercentMisconceptions),
        ];
        Assert.All(expected, e =>
        {
            var entry = Catalog.Validators[$"{e.Form}-answer@1"];
            Assert.Equal((e.Form, ResponseArtifact.Integer), (entry.Form, entry.Artifact.Type));
            Assert.Equal(e.Codes, entry.Emits);
        });
    }

    // Figures (FR-006).

    [Theory]
    [InlineData(QuestionForms.FractionOf, 1, 4, 12, "explain.partBar.show,explain.partBar.divide,explain.partBar.solvedOne")]
    [InlineData(QuestionForms.FractionOf, 3, 4, 12, "explain.partBar.show,explain.partBar.one,explain.partBar.solvedMany")]
    [InlineData(QuestionForms.HundredGrid, 7, 100, null, "explain.hundredGrid.show,explain.hundredGrid.squares,explain.hundredGrid.solved")]
    [InlineData(QuestionForms.HundredGrid, 40, 100, null, "explain.hundredGrid.show,explain.hundredGrid.rows,explain.hundredGrid.solved")]
    [InlineData(QuestionForms.HundredGrid, 34, 100, null, "explain.hundredGrid.show,explain.hundredGrid.rowsAndSquares,explain.hundredGrid.solved")]
    [InlineData(QuestionForms.FractionPercent, 1, 4, null, "explain.toPercent.show,explain.toPercent.divide,explain.toPercent.solvedOne")]
    [InlineData(QuestionForms.FractionPercent, 3, 4, null, "explain.toPercent.show,explain.toPercent.one,explain.toPercent.solvedMany")]
    [InlineData(QuestionForms.PercentOf, 25, 80, null, "explain.percentOf.show,explain.percentOf.parts,explain.percentOf.divide,explain.percentOf.solvedOne")]
    [InlineData(QuestionForms.PercentOf, 75, 80, null, "explain.percentOf.show,explain.percentOf.parts,explain.percentOf.one,explain.percentOf.solvedMany")]
    public void The_steps_lead_to_the_answer(string form, int a, int b, int? c, string codes)
    {
        Assert.Equal(codes.Split(','), Steps(Question(form, a, b, c)).Select(s => s.Text.Code));
    }

    [Fact]
    public void A_percentage_is_drawn_with_the_fewest_parts()
    {
        var parts = Steps(Question(QuestionForms.PercentOf, 60, 30))[1];
        Assert.Equal((3, 5, 20), ((int)parts.Visual["coloured"], (int)parts.Visual["parts"], (int)parts.Visual["percent"]));
    }

    [Fact]
    public void A_grid_never_says_how_much_is_coloured_before_the_last_step()
    {
        Assert.All(Steps(Question(QuestionForms.HundredGrid, 34, 100)).Take(2), s => Assert.Empty(s.Text.Values));
    }

    [Theory]
    [InlineData(QuestionForms.FractionOf, 4, 4, 12)]
    [InlineData(QuestionForms.FractionOf, 1, 4, 13)]
    [InlineData(QuestionForms.FractionOf, 1, 4, 4)]
    [InlineData(QuestionForms.FractionOf, 1, 13, 26)]
    [InlineData(QuestionForms.FractionOf, 1, 4, null)]
    [InlineData(QuestionForms.HundredGrid, 0, 100, null)]
    [InlineData(QuestionForms.HundredGrid, 100, 100, null)]
    [InlineData(QuestionForms.HundredGrid, 5, 10, null)]
    [InlineData(QuestionForms.FractionPercent, 1, 3, null)]
    [InlineData(QuestionForms.FractionPercent, 4, 4, null)]
    [InlineData(QuestionForms.PercentOf, 15, 80, null)]
    [InlineData(QuestionForms.PercentOf, 0, 80, null)]
    [InlineData(QuestionForms.PercentOf, 100, 80, null)]
    [InlineData(QuestionForms.PercentOf, 25, 30, null)]
    [InlineData(QuestionForms.PercentOf, 25, 400, null)]
    public void A_figure_refuses_what_it_cannot_draw(string form, int a, int b, int? c)
    {
        Assert.Throws<UnsupportedStepsException>(() => Steps(Question(form, a, b, c)));
    }

    [Fact]
    public void The_explorer_gives_every_ten_percent()
    {
        Assert.Equal([0, 4, 8, 12, 16, 20, 24, 28, 32, 36, 40], PercentBarExplorer.States(40).Select(s => s.Value));
        Assert.Equal([0, 10, 20, 30, 40, 50, 60, 70, 80, 90, 100], PercentBarExplorer.States(40).Select(s => s.Percent));
        Assert.Throws<ArgumentOutOfRangeException>(() => PercentBarExplorer.States(45));
        Assert.Throws<ArgumentOutOfRangeException>(() => PercentBarExplorer.States(10));
    }

    // Disclosure (FR-008, FR-009).

    [Theory]
    [InlineData("12 : 4 = 3", QuestionForms.FractionOf, 1, 4, 12, true)]
    [InlineData("12 ÷ 4 = 3", QuestionForms.FractionOf, 1, 4, 12, true)]
    [InlineData("12 : 4", QuestionForms.FractionOf, 1, 4, 12, false)]
    [InlineData("12 : 4 = 3", QuestionForms.FractionOf, 3, 4, 12, false)] // one part only
    [InlineData(@"12 : 4 = 3; 3 \cdot 3 = 9", QuestionForms.FractionOf, 3, 4, 12, true)]
    [InlineData(@"20 : 5 = 4; 4 \cdot 2 = 8", QuestionForms.FractionOf, 2, 5, 20, true)]
    [InlineData(@"\frac{3}{4} \cdot 12 = 9", QuestionForms.FractionOf, 3, 4, 12, true)]
    [InlineData("80 : 4 = 20", QuestionForms.PercentOf, 25, 80, null, true)]
    [InlineData("25 % · 80 = 20", QuestionForms.PercentOf, 25, 80, null, true)]
    [InlineData("25 % · 80 = 20", QuestionForms.PercentOf, 20, 80, null, false)]
    [InlineData("80 : 4 = 20", QuestionForms.PercentOf, 75, 80, null, false)]
    [InlineData(@"30 : 10 = 3; 6 \cdot 3 = 18", QuestionForms.PercentOf, 60, 30, null, true)] // six tenths, not three fifths (PR 98 review)
    [InlineData(@"30 : 10 = 3; 6 \cdot 3 = 18", QuestionForms.FractionOf, 3, 5, 30, true)]
    [InlineData(@"100 % : 10 = 10 %; 5 \cdot 10 % = 50 %", QuestionForms.FractionPercent, 1, 2, null, true)]
    [InlineData(@"\frac{3}{4} = 75 %", QuestionForms.FractionPercent, 3, 4, null, true)]
    [InlineData(@"75 % = \frac{3}{4}", QuestionForms.FractionPercent, 3, 4, null, true)]
    [InlineData(@"\frac{3}{4} = \frac{75}{100}", QuestionForms.FractionPercent, 3, 4, null, true)]
    [InlineData(@"\frac{3}{4} = ? %", QuestionForms.FractionPercent, 3, 4, null, false)]
    [InlineData("100 % : 4 = 25 %", QuestionForms.FractionPercent, 1, 4, null, true)]
    [InlineData("100 % : 4 = 25 %", QuestionForms.FractionPercent, 3, 4, null, false)]
    [InlineData(@"100 % : 4 = 25 %; 3 \cdot 25 % = 75 %", QuestionForms.FractionPercent, 3, 4, null, true)]
    [InlineData(@"25 % = \frac{25}{100}", QuestionForms.HundredGrid, 25, 100, null, false)] // an example, not this picture
    public void An_expression_shows_the_answer_when_it_writes_the_calculation_and_its_result(string expressions, string form, int a, int b, int? c, bool discloses)
    {
        var facts = new LessonFacts([.. expressions.Split(';').Select(e => new LessonExpression(e))], []);
        Assert.Equal(discloses, LessonDisclosure.For(facts, Question(form, a, b, c)).Discloses);
    }

    [Theory]
    [InlineData("fraction-of", "a=3,b=4,c=12", QuestionForms.FractionOf, 3, 4, 12, true)]
    [InlineData("fraction-of", "a=3,b=4,c=12", QuestionForms.FractionOf, 1, 4, 12, true)] // one part, named on the way (PR 98 review)
    [InlineData("fraction-of", "a=3,b=4,c=12", QuestionForms.FractionOf, 6, 8, 12, true)]
    [InlineData("fraction-of", "a=3,b=4,c=12", QuestionForms.FractionOf, 1, 2, 12, false)]
    [InlineData("percent-of", "a=75,b=80", QuestionForms.PercentOf, 75, 80, null, true)]
    [InlineData("percent-of", "a=75,b=80", QuestionForms.FractionOf, 3, 4, 80, true)] // the same parts of the same number
    [InlineData("percent-of", "a=75,b=80", QuestionForms.PercentOf, 25, 80, null, true)] // one part, named on the way
    [InlineData("percent-of", "a=75,b=80", QuestionForms.FractionPercent, 1, 4, null, true)]
    [InlineData("percent-of", "a=75,b=80", QuestionForms.PercentOf, 50, 80, null, false)]
    [InlineData("percent-bar-explorer", "whole=40", QuestionForms.PercentOf, 30, 40, null, true)]
    [InlineData("percent-bar-explorer", "whole=40", QuestionForms.PercentOf, 25, 40, null, false)] // between two stops
    [InlineData("percent-bar-explorer", "whole=40", QuestionForms.PercentOf, 30, 50, null, false)]
    [InlineData("fraction-percent", "a=3,b=4", QuestionForms.FractionPercent, 3, 4, null, true)]
    [InlineData("fraction-percent", "a=3,b=4", QuestionForms.FractionPercent, 1, 4, null, true)] // one part, named on the way
    [InlineData("fraction-percent", "a=3,b=4", QuestionForms.FractionPercent, 2, 4, null, false)]
    [InlineData("percent-bar-explorer", "whole=40", QuestionForms.FractionPercent, 3, 10, null, true)]
    [InlineData("percent-explorer", "coloured=25", QuestionForms.HundredGrid, 62, 100, null, true)]
    [InlineData("percent-explorer", "coloured=25", QuestionForms.FractionPercent, 1, 4, null, false)]
    public void A_visual_shows_the_questions_it_can_show(string type, string attributes, string form, int a, int b, int? c, bool discloses)
    {
        var values = attributes.Split(',').Select(p => p.Split('=')).ToDictionary(p => p[0], p => int.Parse(p[1], System.Globalization.CultureInfo.InvariantCulture));
        Assert.Equal(discloses, LessonDisclosure.For(new LessonFacts([], [new LessonVisual(type, values)]), Question(form, a, b, c)).Discloses);
    }

    // The percent explorer makes every grid, as the fraction explorer makes every picture (specs/016), so a grid is left out.
    [Theory]
    [InlineData("numbers.fraction-of-a-number.check@1", "fraction-of-a-number")]
    [InlineData("numbers.percent.check@1", "percent")]
    [InlineData("numbers.percent-of-a-number.check@1", "percent-of-a-number")]
    public void A_check_asks_nothing_its_lesson_has_answered(string check, string lesson)
    {
        foreach (var lang in new[] { "nb", "en" })
        {
            var facts = Catalog.Translation(lesson, lang).Facts;
            Assert.Empty(Catalog.Checks[check].Questions
                .Select(q => Resolver.Resolve(new InstanceIdentity(q.Definition, q.Version, Seed.Parse(q.Seed!))))
                .Where(question => question.Form != QuestionForms.HundredGrid && LessonDisclosure.For(facts, question).Discloses)
                .Select(question => question.Prompt));
        }
    }

    [Fact]
    public void The_lessons_show_their_own_examples_in_both_languages_and_not_what_they_ask()
    {
        foreach (var lang in new[] { "nb", "en" })
        {
            bool Shows(string lesson, string form, int a, int b, int? c = null) => LessonDisclosure.For(Catalog.Translation(lesson, lang).Facts, Question(form, a, b, c)).Discloses;

            Assert.True(Shows("fraction-of-a-number", QuestionForms.FractionOf, 1, 4, 12));
            Assert.True(Shows("fraction-of-a-number", QuestionForms.FractionOf, 2, 5, 20));
            Assert.All(new[] { (1, 3, 15), (3, 4, 20), (5, 6, 18) }, q => Assert.False(Shows("fraction-of-a-number", QuestionForms.FractionOf, q.Item1, q.Item2, q.Item3)));

            Assert.True(Shows("percent", QuestionForms.FractionPercent, 3, 4));
            Assert.True(Shows("percent", QuestionForms.FractionPercent, 1, 10));
            Assert.All(new[] { (4, 5), (3, 10), (2, 4) }, q => Assert.False(Shows("percent", QuestionForms.FractionPercent, q.Item1, q.Item2)));

            Assert.True(Shows("percent-of-a-number", QuestionForms.PercentOf, 25, 60));
            Assert.True(Shows("percent-of-a-number", QuestionForms.PercentOf, 60, 30));
            Assert.True(Shows("percent-of-a-number", QuestionForms.PercentOf, 20, 40));
            Assert.All(new[] { (50, 18), (20, 35), (75, 24) }, q => Assert.False(Shows("percent-of-a-number", QuestionForms.PercentOf, q.Item1, q.Item2)));
        }
    }
}
