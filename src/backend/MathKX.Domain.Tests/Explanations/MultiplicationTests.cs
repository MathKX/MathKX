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
/// Multiplication and division (specs/020): the generators, reading and judging an answer, the steps of each figure,
/// and when a lesson shows the answer.
/// </summary>
public sealed class MultiplicationTests
{
    private static readonly ContentCatalog Catalog = ContentLoader.Load(RepositoryContent.Root);
    private static readonly InstanceResolver Resolver = new(Catalog, GeneratorRegistry.Default(), ValidatorRegistry.Default());

    private static readonly Dictionary<string, string> Figures = new()
    {
        [QuestionForms.GroupsOf] = "equal-groups",
        [QuestionForms.Times] = "times-array",
        [QuestionForms.Quotient] = "division-array",
    };

    private static Instance Question(string form, int a, int b) => new(
        new InstanceIdentity("numbers.test", 1, null),
        "numbers.multiplication",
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
    [InlineData("numbers.multiplication.equal-groups", 16)]
    [InlineData("numbers.multiplication.small-times", 40)]
    [InlineData("numbers.multiplication-tables.times-tables", 81)]
    [InlineData("numbers.division.divide-small", 40)]
    [InlineData("numbers.division.divide", 81)]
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
            Assert.All(steps.Take(steps.Count - 1), s => Assert.False(s.Reveals || s.Visual.ContainsKey("x") || s.Visual.ContainsKey("totals") || s.Text.Values.ContainsKey("x")));
        });
    }

    [Fact]
    public void A_division_has_a_whole_answer_and_lists_by_divisor_then_answer()
    {
        var divisions = QuestionPool.For(Catalog.Definitions["numbers.division.divide-small@1"], GeneratorRegistry.Default()).Questions;
        Assert.All(divisions, q => Assert.True(q.A % q.B == 0 && q.A / q.B is >= 1 and <= 10 && q.B is >= 2 and <= 5));
        var generator = MultiplicationGenerator.Quotient();
        Assert.Equal([(2, 2), (4, 2), (6, 2)], generator.Enumerate(Catalog.Definitions["numbers.division.divide-small@1"]).Take(3));
        Assert.True(Multiplication.QuotientSupports(56, 8));
        Assert.False(Multiplication.QuotientSupports(13, 4));
        Assert.False(Multiplication.QuotientSupports(110, 10)); // an answer of 11 does not fit the grid
        Assert.False(Multiplication.QuotientSupports(7, 1));
        Assert.False(Multiplication.GroupsSupports(6, 2));
        Assert.Equal([3, 6, 9, 12], Multiplication.Totals(4, 3));
    }

    // Reading (FR-003).

    [Theory]
    [InlineData(QuestionForms.Times, "56", 56)]
    [InlineData(QuestionForms.Times, " 56 ", 56)]
    [InlineData(QuestionForms.Times, "56 cm", null)]
    [InlineData(QuestionForms.Quotient, "7", 7)]
    [InlineData(QuestionForms.GroupsOf, "12", 12)]
    public void An_answer_is_a_whole_number_with_no_unit(string form, string text, int? value)
    {
        var read = ValidatorRegistry.Default().Get(new NamedVersion($"{form}-answer", 1)).Read(text);
        Assert.Equal(value, read.Value);
        Assert.Equal(text, read.OriginalText);
    }

    // Judging (FR-001, FR-005).

    [Theory]
    [InlineData(QuestionForms.GroupsOf, 4, 3, "12", "groups.correct")]
    [InlineData(QuestionForms.GroupsOf, 4, 3, "7", "groups.added")]
    [InlineData(QuestionForms.GroupsOf, 4, 3, "4", "groups.count")]
    [InlineData(QuestionForms.GroupsOf, 4, 3, "3", "groups.size")]
    [InlineData(QuestionForms.GroupsOf, 4, 3, "9", "groups.extra")]
    [InlineData(QuestionForms.GroupsOf, 4, 3, "15", "groups.extra")]
    [InlineData(QuestionForms.GroupsOf, 4, 3, "11", "groups.offByOne")]
    [InlineData(QuestionForms.GroupsOf, 4, 3, "20", "groups.generic")]
    [InlineData(QuestionForms.GroupsOf, 2, 2, "4", "groups.correct")] // also 2 + 2
    [InlineData(QuestionForms.Times, 7, 8, "56", "times.correct")]
    [InlineData(QuestionForms.Times, 7, 8, "15", "times.added")]
    [InlineData(QuestionForms.Times, 7, 8, "48", "times.row")]
    [InlineData(QuestionForms.Times, 7, 8, "49", "times.row")]
    [InlineData(QuestionForms.Times, 7, 8, "63", "times.row")]
    [InlineData(QuestionForms.Times, 7, 8, "57", "times.offByOne")]
    [InlineData(QuestionForms.Times, 7, 8, "54", "times.generic")]
    [InlineData(QuestionForms.Times, 1, 7, "8", "times.added")]
    [InlineData(QuestionForms.Times, 1, 7, "14", "times.row")] // one row of 7 too many
    [InlineData(QuestionForms.Quotient, 12, 3, "4", "quotient.correct")]
    [InlineData(QuestionForms.Quotient, 12, 3, "36", "quotient.multiplied")]
    [InlineData(QuestionForms.Quotient, 12, 3, "9", "quotient.subtracted")]
    [InlineData(QuestionForms.Quotient, 12, 3, "3", "quotient.divisor")]
    [InlineData(QuestionForms.Quotient, 12, 3, "5", "quotient.offByOne")]
    [InlineData(QuestionForms.Quotient, 12, 3, "6", "quotient.generic")]
    [InlineData(QuestionForms.Quotient, 16, 4, "4", "quotient.correct")] // also the divisor
    public void A_wrong_answer_gets_one_code(string form, int a, int b, string text, string code)
    {
        var result = Judge(Question(form, a, b), text);
        Assert.Equal(code, result.Code);
        Assert.Equal(code.EndsWith(".correct", StringComparison.Ordinal), result.Values.ContainsKey("x"));
    }

    [Fact]
    public void An_unreadable_answer_is_not_judged()
    {
        Assert.Equal(FeedbackCodes.InvalidEmpty, Judge(Question(QuestionForms.Times, 7, 8), " ").Code);
        Assert.Equal(FeedbackCodes.InvalidNotAnInteger, Judge(Question(QuestionForms.Quotient, 12, 3), "fire").Code);
    }

    [Fact]
    public void The_codes_are_the_registered_ones()
    {
        Assert.Equal(FeedbackCodes.GroupsMisconceptions, Catalog.Validators["groups-of-answer@1"].Emits);
        Assert.Equal(FeedbackCodes.TimesMisconceptions, Catalog.Validators["times-answer@1"].Emits);
        Assert.Equal(FeedbackCodes.QuotientMisconceptions, Catalog.Validators["quotient-answer@1"].Emits);
    }

    [Theory]
    [InlineData("numbers.multiplication.equal-groups")]
    [InlineData("numbers.multiplication.small-times")]
    [InlineData("numbers.multiplication-tables.times-tables")]
    [InlineData("numbers.division.divide-small")]
    [InlineData("numbers.division.divide")]
    public void Every_registered_code_can_be_reached(string id)
    {
        var definition = Catalog.Definitions[$"{id}@1"];
        var validator = ValidatorRegistry.Default().Get(definition.Validator);
        var given = QuestionPool.For(definition, GeneratorRegistry.Default()).Questions
            .Select(q => Resolver.Resolve(new InstanceIdentity(id, 1, q.Seed)))
            .SelectMany(question => Enumerable.Range(0, 201).Select(v => validator.Validate(question, validator.Read($"{v}")).Code))
            .ToHashSet();
        Assert.Subset(given, Catalog.Validators[$"{definition.Validator.Name}@{definition.Validator.Version}"].Emits.ToHashSet());
    }

    // Figures (FR-006).

    [Theory]
    [InlineData(QuestionForms.GroupsOf, 4, 3, "explain.equalGroups.show,explain.equalGroups.count,explain.equalGroups.solved")]
    [InlineData(QuestionForms.Times, 7, 8, "explain.times.show,explain.times.rows,explain.times.solved")]
    [InlineData(QuestionForms.Quotient, 12, 3, "explain.quotient.show,explain.quotient.count,explain.quotient.solved")]
    public void The_steps_lead_to_the_answer(string form, int a, int b, string codes)
    {
        Assert.Equal(codes.Split(','), Steps(Question(form, a, b)).Select(s => s.Text.Code));
    }

    [Fact]
    public void A_product_is_rows_of_squares_and_a_division_rows_of_the_divisor()
    {
        var times = Steps(Question(QuestionForms.Times, 7, 8));
        Assert.Equal((8, 7), (Int(times[0].Visual["width"]), Int(times[0].Visual["height"])));
        Assert.Equal(["none", "rows", "rows"], times.Select(s => (string)s.Visual["mark"]));
        Assert.Equal([8, 16, 24, 32, 40, 48, 56], (int[])times[^1].Visual["totals"]);

        var division = Steps(Question(QuestionForms.Quotient, 12, 3));
        Assert.Equal((3, 4), (Int(division[0].Visual["width"]), Int(division[0].Visual["height"])));
        Assert.Equal([3, 6, 9, 12], (int[])division[^1].Visual["totals"]);

        var groups = Steps(Question(QuestionForms.GroupsOf, 4, 3));
        Assert.Equal((4, 3), (Int(groups[0].Visual["groups"]), Int(groups[0].Visual["size"])));
        Assert.Equal(["none", "groups", "groups"], groups.Select(s => (string)s.Visual["mark"]));
    }

    [Fact]
    public void A_figure_it_does_not_draw_is_refused()
    {
        Assert.Throws<UnsupportedStepsException>(() => Steps(Question(QuestionForms.GroupsOf, 6, 3)));
        Assert.Throws<UnsupportedStepsException>(() => Steps(Question(QuestionForms.Times, 11, 3)));
        Assert.Throws<UnsupportedStepsException>(() => Steps(Question(QuestionForms.Quotient, 13, 3)));
    }

    // Lessons (FR-008).

    [Theory]
    [InlineData("4 · 3 = 12", QuestionForms.Times, 4, 3, true)]
    [InlineData("3 \\cdot 4 = 12", QuestionForms.Times, 4, 3, true)]
    [InlineData("4 × 3 = 12", QuestionForms.GroupsOf, 3, 4, true)]
    [InlineData("3 + 3 + 3 + 3 = 12", QuestionForms.Times, 4, 3, true)]
    [InlineData("4 + 4 + 4 = 12", QuestionForms.Times, 4, 3, true)]
    [InlineData("4 · 3", QuestionForms.Times, 4, 3, false)]
    [InlineData("4 · 5 = 20", QuestionForms.Times, 4, 3, false)]
    [InlineData("9 · 4 = 40 - 4 = 36", QuestionForms.Times, 9, 4, true)]
    [InlineData("12 : 3 = 4", QuestionForms.Quotient, 12, 3, true)]
    [InlineData("12 ÷ 3 = 4", QuestionForms.Quotient, 12, 3, true)]
    [InlineData("4 · 3 = 12", QuestionForms.Quotient, 12, 3, true)]
    [InlineData("3 · 4 = 12", QuestionForms.Quotient, 12, 4, true)]
    [InlineData("12 : 3", QuestionForms.Quotient, 12, 3, false)]
    [InlineData("12 : 4 = 3", QuestionForms.Quotient, 12, 3, false)]
    [InlineData("56 = 7 · 8", QuestionForms.Times, 7, 8, true)] // the result first (PR 101 review)
    [InlineData("4 = 12 : 3", QuestionForms.Quotient, 12, 3, true)]
    [InlineData("12 = 4 · 3", QuestionForms.Quotient, 12, 3, true)]
    [InlineData("48 = 7 · 8", QuestionForms.Times, 7, 8, false)]
    public void A_calculation_shows_the_questions_it_answers(string expression, string form, int a, int b, bool discloses)
    {
        var facts = new LessonFacts([new LessonExpression(expression)], []);
        Assert.Equal(discloses, LessonDisclosure.For(facts, Question(form, a, b)).Discloses);
    }

    [Theory]
    [InlineData("groups-of", "a=4,b=3", QuestionForms.Times, 3, 4, true)]
    [InlineData("times", "a=6,b=7", QuestionForms.Times, 7, 6, true)]
    [InlineData("times", "a=6,b=7", QuestionForms.Quotient, 42, 7, true)]
    [InlineData("times", "a=6,b=7", QuestionForms.Quotient, 42, 6, true)]
    [InlineData("times", "a=6,b=7", QuestionForms.Times, 6, 8, false)]
    [InlineData("quotient", "a=12,b=3", QuestionForms.Quotient, 12, 3, true)]
    [InlineData("quotient", "a=12,b=3", QuestionForms.Quotient, 12, 4, false)]
    [InlineData("quotient", "a=12,b=3", QuestionForms.Times, 4, 3, true)]
    [InlineData("times-explorer", "width=3,height=4", QuestionForms.Times, 10, 10, true)]
    [InlineData("times-explorer", "width=3,height=4", QuestionForms.Quotient, 56, 8, true)]
    public void A_visual_shows_the_questions_it_can_show(string type, string attributes, string form, int a, int b, bool discloses)
    {
        var values = attributes.Split(',').Select(p => p.Split('=')).ToDictionary(p => p[0], p => int.Parse(p[1], System.Globalization.CultureInfo.InvariantCulture));
        Assert.Equal(discloses, LessonDisclosure.For(new LessonFacts([], [new LessonVisual(type, values)]), Question(form, a, b)).Discloses);
    }

    // The times explorer makes every product up to 10 · 10, as the rectangle explorers make every rectangle (specs/018), so
    // what it alone shows is left out.
    [Theory]
    [InlineData("numbers.multiplication.check@1", "multiplication")]
    [InlineData("numbers.multiplication-tables.check@1", "multiplication-tables")]
    [InlineData("numbers.division.check@1", "division")]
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

            Assert.True(Shows("multiplication", QuestionForms.GroupsOf, 4, 3));
            Assert.True(Shows("multiplication", QuestionForms.Times, 4, 5));
            Assert.True(Shows("multiplication", QuestionForms.Times, 2, 6));

            Assert.True(Shows("multiplication-tables", QuestionForms.Times, 7, 6));
            Assert.True(Shows("multiplication-tables", QuestionForms.Times, 9, 4));
            Assert.True(Shows("multiplication-tables", QuestionForms.Times, 8, 3));
            Assert.False(Shows("multiplication-tables", QuestionForms.Times, 4, 8)); // "try it" asks, without the answer

            Assert.True(Shows("division", QuestionForms.Quotient, 12, 3));
            Assert.True(Shows("division", QuestionForms.Quotient, 42, 6));
            Assert.True(Shows("division", QuestionForms.Quotient, 56, 8));
            Assert.False(Shows("division", QuestionForms.Quotient, 35, 5));
        }
    }
}
