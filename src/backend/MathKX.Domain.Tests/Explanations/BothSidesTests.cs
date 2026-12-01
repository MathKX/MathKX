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

/// <summary>ax + c = dx + b (specs/012): the explorer, the generator and its pool, the validator, the steps, and disclosure.</summary>
public sealed class BothSidesTests
{
    private const string Definition = "algebra.both-sides.within-20@1";
    private static readonly ContentCatalog Catalog = ContentLoader.Load(RepositoryContent.Root);
    private static readonly BothSidesAnswerValidator Validator = new();

    private static Instance Equation(int a, int c, int d, int b) => new(
        new InstanceIdentity("algebra.both-sides.within-20", 1, null),
        "algebra.both-sides-equations",
        a,
        b,
        new RepresentationRoles(["balance-both-sides"], ["balance-both-sides"]),
        new NamedVersion("both-sides", 1),
        new NamedVersion("both-sides-answer", 1),
        QuestionForms.BothSides,
        c,
        d);

    private static Instance TwoStep(int a, int c, int b) => new(
        new InstanceIdentity("algebra.two-step.within-20", 1, null),
        "algebra.two-step-equations",
        a,
        b,
        new RepresentationRoles([], []),
        null,
        new NamedVersion("two-step-answer", 1),
        QuestionForms.TwoStep,
        c);

    private static Instance Product(int a, int b) => new(
        new InstanceIdentity("algebra.one-step.times", 1, null),
        "algebra.one-step-equations",
        a,
        b,
        new RepresentationRoles([], []),
        null,
        new NamedVersion("factor-answer", 1),
        QuestionForms.UnknownFactor);

    private static IEnumerable<LessonFacts> Lesson => Catalog.Translations.Where(t => t.Key.LessonId == "both-sides-equations").Select(t => t.Value.Facts);

    [Fact]
    public void The_explorer_offers_every_way_to_take_boxes_and_weights_off_then_shares_then_keeps_one_part_of_each_side()
    {
        Assert.Equal(
            [
                new BothSidesState(3, 1, 2, 8, 0, 8, false, false),
                new BothSidesState(3, 1, 1, 7, 0, 7, false, false),
                new BothSidesState(3, 1, 0, 6, 0, 6, false, false),
                new BothSidesState(2, 0, 2, 8, 0, 8, false, false),
                new BothSidesState(2, 0, 1, 7, 0, 7, false, false),
                new BothSidesState(2, 0, 0, 6, 0, 6, false, false),
                new BothSidesState(2, 0, 0, 6, 1, 4, false, false),
                new BothSidesState(2, 0, 0, 6, 2, 2, false, false),
                new BothSidesState(2, 0, 0, 6, 3, 0, false, false),
                new BothSidesState(2, 0, 0, 6, 3, 0, true, true),
            ],
            BothSidesExplorer.States(3, 2, 1, 8));
        Assert.Equal(11, BothSidesExplorer.Sides(3, 2, 1, 8)); // 3 · 3 + 2 = 3 + 8
    }

    [Theory]
    [InlineData(3, 2, 1, 8, true)]
    [InlineData(4, 1, 2, 9, true)]
    [InlineData(5, 5, 2, 20, true)] // three groups of 5
    [InlineData(3, 2, 1, 7, false)] // no whole-number solution
    [InlineData(3, 2, 2, 8, false)] // one box left: nothing to share
    [InlineData(6, 2, 2, 10, false)] // four groups are more than the pan draws
    [InlineData(3, 2, 0, 8, false)] // no box on the right: a two-step equation
    [InlineData(5, 2, 3, 8, false)] // three boxes on the right
    [InlineData(3, 6, 1, 10, false)] // more loose weights than the pan draws
    [InlineData(3, 2, 1, 2, false)] // x = 0
    [InlineData(3, 1, 1, 13, false)] // x = 6
    public void Supports_two_or_three_groups_and_whole_solutions_from_1_to_5(int a, int c, int d, int b, bool supported)
    {
        Assert.Equal(supported, BothSidesExplorer.Supports(a, c, d, b));
        if (!supported)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => BothSidesExplorer.States(a, c, d, b));
        }
    }

    [Fact]
    public void The_definition_has_100_questions_groups_then_d_then_c_then_x_each_with_c_and_d()
    {
        var definition = Catalog.Definitions[Definition];
        var pool = new BothSidesGenerator().EnumerateOperands(definition);
        Assert.Equal(100, pool.Count); // 2 groups × 2 boxes on the right × 5 addends × 5 unknowns, and b is at most 3 · 5 + 5 = 20
        Assert.Equal(new Operands(3, 3, 1, 1), pool[0]); // 3x + 1 = x + 3
        Assert.Equal(new Operands(3, 5, 1, 1), pool[1]);
        Assert.Equal(new Operands(5, 20, 5, 2), pool[^1]); // 5x + 5 = 2x + 20
        Assert.All(pool, q => Assert.True(BothSidesExplorer.Supports(q.A, q.C!.Value, q.D!.Value, q.B) && q.B <= 20));
        Assert.Equal(pool.Count, pool.Distinct().Count());

        // The pool's questions keep c and d, and each has its own smallest seed.
        var questions = QuestionPool.For(definition, GeneratorRegistry.Default()).Questions;
        Assert.Equal(pool, questions.Select(q => new Operands(q.A, q.B, q.C, q.D)));
        Assert.All(questions, q => Assert.NotNull(q.Seed));
        Assert.Equal(questions.Count, questions.Select(q => q.Seed).Distinct().Count());
    }

    [Fact]
    public void A_seed_resolves_to_the_same_question_with_c_and_d_and_one_box_is_written_x()
    {
        var resolver = new InstanceResolver(Catalog, GeneratorRegistry.Default(), ValidatorRegistry.Default());
        var identity = new InstanceIdentity("algebra.both-sides.within-20", 1, new Seed(9));
        var first = resolver.Resolve(identity);
        var again = resolver.Resolve(identity);
        Assert.Equal((first.A, first.B, first.C, first.D), (again.A, again.B, again.C, again.D));
        Assert.NotNull(first.C);
        Assert.NotNull(first.D);
        Assert.Equal(QuestionForms.BothSides, first.Form);
        Assert.Equal(new BothSidesGenerator().GenerateOperands(Catalog.Definitions[Definition], new Seed(9)), new Operands(first.A, first.B, first.C, first.D));

        Assert.Equal("3x + 2 = x + 8", Equation(3, 2, 1, 8).Prompt);
        Assert.Equal("4x + 1 = 2x + 9", Equation(4, 1, 2, 9).Prompt);
    }

    [Theory]
    [InlineData(4, 1, 2, 9, "4", FeedbackCodes.BothSidesCorrect)]
    [InlineData(4, 1, 2, 9, "8", FeedbackCodes.BothSidesNotShared)] // b − c
    [InlineData(4, 1, 2, 9, "2", FeedbackCodes.BothSidesIgnoredRight)] // (b − c) / a: as if 4x + 1 = 9
    [InlineData(3, 2, 1, 10, "2", FeedbackCodes.BothSidesAddedBoxes)] // (b − c) / (a + d): as if 4x + 2 = 10
    [InlineData(4, 1, 2, 9, "5", FeedbackCodes.BothSidesAddedWeights)] // (b + c) / (a − d), before off by one
    [InlineData(4, 1, 2, 9, "3", FeedbackCodes.BothSidesOffByOne)]
    [InlineData(4, 1, 2, 9, "11", FeedbackCodes.BothSidesGeneric)]
    [InlineData(4, 1, 2, 9, "2147483647", FeedbackCodes.BothSidesGeneric)]
    [InlineData(4, 1, 2, 9, "-2147483648", FeedbackCodes.BothSidesGeneric)]
    [InlineData(2147483646, 1, 2147483644, 7, "-1", FeedbackCodes.BothSidesGeneric)] // a + d widened before it can wrap (PR 66 review)
    public void The_validator_chooses_one_code_in_precedence_order(int a, int c, int d, int b, string text, string code)
    {
        var result = Validator.Validate(Equation(a, c, d, b), ResponseArtifact.ReadInteger(text));
        Assert.Equal(code, result.Code);
        Assert.Equal(code == FeedbackCodes.BothSidesCorrect, result.Values.ContainsKey("x"));
        // Only the question's numbers and the answer, so a replay fills the same feedback from what it recorded.
        Assert.Equal(code == FeedbackCodes.BothSidesCorrect ? ["a", "b", "c", "d", "v", "x"] : ["a", "b", "c", "d", "v"], result.Values.Keys.Order(StringComparer.Ordinal));
        Assert.Equal((c, d), ((int)result.Values["c"], (int)result.Values["d"]));
    }

    [Fact]
    public void The_validator_agrees_with_its_registry_entry_and_never_rounds()
    {
        var entry = Catalog.Validators["both-sides-answer@1"];
        Assert.Equal(QuestionForms.BothSides, entry.Form);
        Assert.Equal(FeedbackCodes.BothSidesMisconceptions.Order(StringComparer.Ordinal), entry.Emits.Order(StringComparer.Ordinal));
        Assert.Equal(3, Validator.ExpectedAnswer(Equation(3, 2, 1, 8)));
        Assert.Throws<InvalidOperationException>(() => Validator.ExpectedAnswer(Equation(3, 2, 1, 7)));
        Assert.Throws<InvalidOperationException>(() => Validator.ExpectedAnswer(Equation(3, 2, 3, 8)));
        Assert.Throws<InvalidOperationException>(() => Validator.ExpectedAnswer(Equation(3, 2, 1, 2)));
        Assert.Throws<InvalidOperationException>(() => Validator.ExpectedAnswer(Equation(3, 2, 1, 8) with { D = null }));
        Assert.Throws<InvalidOperationException>(() => Validator.ExpectedAnswer(Equation(3, 2, 1, 8) with { C = null }));
    }

    [Fact]
    public void The_balance_steps_take_the_boxes_then_the_weights_off_then_share_one_round_then_show_x_last()
    {
        var steps = StepModels.ForValues(4, 9, "balance-both-sides", StepKind.Help, 1, 2);
        Assert.Equal(["explain.bothSides.show", "explain.bothSides.takeBoxes", "explain.bothSides.takeAway", "explain.bothSides.share", "explain.bothSides.solved"], steps.Select(s => s.Text.Code));
        Assert.Equal([false, false, false, false, true], steps.Select(s => s.Reveals));
        Assert.Equal((4, 2, 1), ((int)steps[0].Visual["leftBoxes"], (int)steps[0].Visual["rightBoxes"], (int)steps[0].Visual["left"]));
        Assert.Equal((2, 0, 1, 9), ((int)steps[1].Visual["leftBoxes"], (int)steps[1].Visual["rightBoxes"], (int)steps[1].Visual["left"], (int)steps[1].Visual["right"]));
        Assert.Equal((0, 8), ((int)steps[2].Visual["left"], (int)steps[2].Visual["right"]));
        Assert.Equal((1, 6), ((int)steps[3].Visual["each"], (int)steps[3].Visual["loose"]));
        Assert.Equal(4, steps[4].Visual["x"]);
        Assert.All(steps, s => Assert.Equal(2, s.Visual["boxes"]));
        Assert.Equal(17, steps[4].Text.Values["sides"]);
        Assert.All(steps.Take(4), s => Assert.False(s.Visual.ContainsKey("x") || s.Text.Values.ContainsKey("x") || s.Text.Values.ContainsKey("sides")));
        Assert.All(steps, s => Assert.Contains(s.Text.Code, StepModels.TextCodes));

        // Without c and d, there is nothing to step through; and the other balances never read d.
        Assert.Throws<UnsupportedStepsException>(() => StepModels.ForValues(4, 9, "balance-both-sides", StepKind.Help, 1));
        Assert.Throws<UnsupportedStepsException>(() => StepModels.ForValues(4, 9, "balance-both-sides", StepKind.Help, null, 2));
        Assert.Throws<UnsupportedStepsException>(() => StepModels.ForValues(4, 9, "balance-two-step", StepKind.Help, 1, 2));
        Assert.Throws<UnsupportedStepsException>(() => StepModels.ForValues(4, 9, "balance", StepKind.Help, null, 2));
        Assert.Equal(steps.Select(s => s.Text.Code), StepModels.For(Equation(4, 1, 2, 9), "balance-both-sides", StepKind.Explanation).Select(s => s.Text.Code));
    }

    [Fact]
    public void One_box_on_the_right_has_its_own_texts()
    {
        var steps = StepModels.ForValues(3, 8, "balance-both-sides", StepKind.Help, 2, 1);
        Assert.Equal(["explain.bothSides.showOne", "explain.bothSides.takeBoxesOne", "explain.bothSides.takeAway", "explain.bothSides.share", "explain.bothSides.solved"], steps.Select(s => s.Text.Code));
        Assert.All(steps, s => Assert.Contains(s.Text.Code, StepModels.TextCodes));
    }

    [Fact]
    public void When_one_round_would_share_every_weight_the_fourth_step_only_marks_the_groups()
    {
        // 4x + 1 = 2x + 3: one weight to each group would already show x = 1, as in spec 011.
        var steps = StepModels.ForValues(4, 3, "balance-both-sides", StepKind.Help, 1, 2);
        Assert.Equal(["explain.bothSides.show", "explain.bothSides.takeBoxes", "explain.bothSides.takeAway", "explain.bothSides.makeGroups", "explain.bothSides.solved"], steps.Select(s => s.Text.Code));
        Assert.Equal((0, 2, true), ((int)steps[3].Visual["each"], (int)steps[3].Visual["loose"], (bool)steps[3].Visual["groups"]));
        Assert.Equal([false, false, false, false, true], steps.Select(s => s.Reveals));
    }

    [Fact]
    public void The_both_sides_balance_draws_only_both_sides_questions_and_other_help_fails_the_load()
    {
        Assert.Equal([QuestionForms.BothSides], Catalog.Representations["balance-both-sides"].Forms);

        using var temp = new TempContent();
        temp.CopyRepositoryContent();
        var path = Path.Combine(temp.Root, "exercises", "algebra", "both-sides.json");
        var text = File.ReadAllText(path);
        // The two-step balance would read 3x + 2 = x + 8 as 3x + 2 = 8 and give x = 2.
        var help = text.IndexOf("\"balance-both-sides\"", StringComparison.Ordinal);
        File.WriteAllText(path, text[..help] + "\"balance-two-step\"" + text[(help + "\"balance-both-sides\"".Length)..]);

        var error = Assert.Throws<ContentLoadException>(() => ContentLoader.Load(temp.Root));

        Assert.Equal("exercises/algebra/both-sides.json", error.Path);
        Assert.Contains("representation balance-two-step draws two-step questions, but validator both-sides-answer@1 judges both-sides questions", error.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(3, 2, 1, 8, true)] // the explorer
    [InlineData(3, 1, 1, 7, true)] // the explorer on the way, after one weight off both pans
    [InlineData(4, 1, 2, 9, true)] // the worked example, through its halfway 2x + 1 = 9 and 2x = 8
    [InlineData(3, 4, 1, 10, false)] // "Try it yourself", without its answer
    [InlineData(5, 2, 2, 14, false)]
    [InlineData(4, 3, 2, 13, false)]
    [InlineData(4, 2, 2, 8, false)] // the explorer's 2x + 2 = 8 with more boxes than it has on the right
    [InlineData(3, 1, 1, 9, false)] // the explorer's a and d with another b − c
    public void The_lesson_discloses_its_explorer_and_its_worked_example(int a, int c, int d, int b, bool discloses)
    {
        Assert.Equal(discloses, LessonDisclosure.For(Lesson, Equation(a, c, d, b)).Discloses);
    }

    [Fact]
    public void The_explorer_also_discloses_the_two_step_and_one_step_equations_it_shows_on_the_way()
    {
        // 3x + 2 = x + 8 with the box off both pans is 2x + 2 = 8, then 2x + 1 = 7, then 2x = 6.
        Assert.Equal(new DisclosureDecision(true, DisclosureSource.Visual), LessonDisclosure.For(Lesson, TwoStep(2, 2, 8)));
        Assert.Equal(new DisclosureDecision(true, DisclosureSource.Visual), LessonDisclosure.For(Lesson, TwoStep(2, 1, 7)));
        Assert.Equal(new DisclosureDecision(true, DisclosureSource.Visual), LessonDisclosure.For(Lesson, Product(2, 6)));
        Assert.False(LessonDisclosure.For(Lesson, TwoStep(2, 3, 9)).Discloses); // more loose weights than the explorer has
        Assert.False(LessonDisclosure.For(Lesson, TwoStep(3, 2, 8)).Discloses);

        // The worked example's halfways are solved in its text.
        Assert.Equal(new DisclosureDecision(true, DisclosureSource.Expression), LessonDisclosure.For(Lesson, TwoStep(2, 1, 9)));
        Assert.Equal(new DisclosureDecision(true, DisclosureSource.Expression), LessonDisclosure.For(Lesson, Product(2, 8)));
    }

    [Fact]
    public void A_solution_counts_for_the_both_sides_equation_it_follows_through_its_own_halfways()
    {
        LessonFacts Facts(params string[] expressions) => new(expressions.Select(e => new LessonExpression(e)).ToList(), []);
        var question = Equation(3, 2, 1, 8);
        Assert.True(LessonDisclosure.For(Facts("3x + 2 = x + 8", "x = 3"), question).Discloses);
        Assert.True(LessonDisclosure.For(Facts("3x + 2 = 1x + 8", "x = 3"), question).Discloses);
        Assert.True(LessonDisclosure.For(Facts("3x + 2 = x + 8", "2x + 2 = 8", "2x = 6", "x = 3"), question).Discloses);
        Assert.False(LessonDisclosure.For(Facts("3x + 2 = x + 8", "2x + 2 = 10", "x = 3"), question).Discloses); // another equation
        Assert.False(LessonDisclosure.For(Facts("3x + 2 = x + 8", "2x = 8", "x = 3"), question).Discloses);
        Assert.False(LessonDisclosure.For(Facts("3x + 2 = x + 8", "x + 2 = 5", "x = 3"), question).Discloses);
        Assert.False(LessonDisclosure.For(Facts("3x + 2 = x + 8", "x = 4"), question).Discloses);
        Assert.False(LessonDisclosure.For(Facts("3x + 2 = 2x + 8", "x = 3"), question).Discloses); // two boxes on the right

        // One box at a time, then the weights: the solution answers the equation the working began with and each one
        // it passed through (PR 66 review).
        string[] working = ["5x + 2 = 2x + 14", "4x + 2 = x + 14", "3x + 2 = 14", "3x = 12", "x = 4"];
        Assert.True(LessonDisclosure.For(Facts(working), Equation(5, 2, 2, 14)).Discloses);
        Assert.True(LessonDisclosure.For(Facts(working), Equation(4, 2, 1, 14)).Discloses);
        Assert.True(LessonDisclosure.For(Facts("3x + 2 = x + 8", "3x + 1 = x + 7", "2x + 1 = 7", "x = 3"), question).Discloses); // a weight first
        Assert.True(LessonDisclosure.For(Facts("3x + 2 = x + 8", "3x + 1 = x + 7", "x = 3"), Equation(3, 1, 1, 7)).Discloses);
        Assert.False(LessonDisclosure.For(Facts("3x + 2 = x + 8", "4x + 2 = 2x + 8", "x = 3"), question).Discloses); // a box added, so another equation
        Assert.False(LessonDisclosure.For(Facts("3x + 2 = x + 8", "3x + 1 = x + 9", "x = 4"), question).Discloses);

        // Each step is measured against the one before it: a worked example that adds a box and a weight to each pan
        // begins another working, even when the first equation had more of both (PR 66 review).
        var practice = Equation(3, 1, 1, 7);
        Assert.False(LessonDisclosure.For(Facts("3x + 1 = x + 7", "4x + 2 = 2x + 8", "2x + 2 = 8", "x = 3"), practice).Discloses);
        Assert.False(LessonDisclosure.For(Facts("4x + 3 = 2x + 9", "3x + 1 = x + 7", "4x + 2 = 2x + 8", "2x + 2 = 8", "x = 3"), practice).Discloses);
        // With the loose weights off the left, the explorer writes 3x = x + 6; written that way or as 3x + 0 = x + 6, it
        // has no weights left to take off, so a separate example from 3x + 1 = x + 7 begins another working (PR 66 review).
        foreach (var weightsOff in new[] { "3x = x + 6", "3x + 0 = x + 6" })
        {
            Assert.False(LessonDisclosure.For(Facts("3x + 2 = x + 8", weightsOff, "3x + 1 = x + 7", "2x + 1 = 7", "x = 3"), question).Discloses);
            Assert.True(LessonDisclosure.For(Facts("3x + 2 = x + 8", weightsOff, "2x = 6", "x = 3"), question).Discloses);
        }

        // Boxes back on the right after the two-step equation begin another working, so the earlier one is not answered.
        Assert.False(LessonDisclosure.For(Facts("4x + 3 = 2x + 9", "2x + 1 = 7", "3x + 1 = x + 7", "2x + 1 = 7", "x = 3"), Equation(4, 3, 2, 9)).Discloses);

        // A both-sides equation ends the equations before it.
        Assert.False(LessonDisclosure.For(Facts("2x + 1 = 9", "4x + 1 = 2x + 9", "x = 4"), TwoStep(2, 1, 9)).Discloses);
        Assert.False(LessonDisclosure.For(Facts("2x = 8", "4x + 1 = 2x + 9", "x = 4"), Product(2, 8)).Discloses);
    }

    [Fact]
    public void Only_a_both_sides_task_reads_d_from_its_prompt()
    {
        // A stray d on the fixed 4 + 4 must not reach its instance or pool, as for c (PR 65 review).
        using var temp = new TempContent();
        temp.CopyRepositoryContent();
        temp.Rewrite(Path.Combine("exercises", "numbers", "addition-4-plus-4.json"), text => text.Replace("\"b\": 4", "\"b\": 4,\n      \"d\": 1", StringComparison.Ordinal));
        var catalog = ContentLoader.Load(temp.Root);
        var definition = catalog.Definitions["numbers.addition.four-plus-four@1"];
        Assert.Equal(1, definition.Instance!.Prompt["d"]);

        var instance = new InstanceResolver(catalog, GeneratorRegistry.Default(), ValidatorRegistry.Default()).Resolve(new InstanceIdentity("numbers.addition.four-plus-four", 1, null));
        Assert.Null(instance.D);
        Assert.NotEmpty(StepModels.For(instance, StepModels.RepresentationFor(instance, StepKind.Help)!, StepKind.Help));
        Assert.Null(Assert.Single(QuestionPool.For(definition, GeneratorRegistry.Default(), ValidatorRegistry.Default()).Questions).D);

        // A fixed both-sides task keeps c and d; a two-step task keeps c only.
        var prompt = new Dictionary<string, int> { ["a"] = 3, ["b"] = 8, ["c"] = 2, ["d"] = 1 };
        Assert.Equal((2, 1), (QuestionForms.ThirdNumber(QuestionForms.BothSides, prompt), QuestionForms.FourthNumber(QuestionForms.BothSides, prompt)));
        Assert.Equal(2, QuestionForms.ThirdNumber(QuestionForms.TwoStep, prompt));
        Assert.Null(QuestionForms.FourthNumber(QuestionForms.TwoStep, prompt));
    }

    [Theory]
    [InlineData("{ \"a\": 3, \"b\": 7, \"c\": 2, \"d\": 1 }")] // x = 5/2
    [InlineData("{ \"a\": 3, \"b\": 2, \"c\": 2, \"d\": 1 }")] // x = 0
    [InlineData("{ \"a\": 2, \"b\": 8, \"c\": 2, \"d\": 2 }")] // a − d = 0
    [InlineData("{ \"a\": 3, \"b\": 8, \"c\": 2, \"d\": 0 }")] // no box on the right
    [InlineData("{ \"a\": 3, \"b\": 8, \"c\": 2 }")] // no d
    [InlineData("{ \"a\": 3, \"b\": 8, \"d\": 1 }")] // no c
    [InlineData("{ \"c\": 2, \"b\": 8, \"d\": 1 }")] // no a
    public void A_fixed_both_sides_equation_without_a_whole_number_solution_fails_the_load(string prompt)
    {
        using var temp = new TempContent();
        temp.CopyRepositoryContent();
        File.WriteAllText(Path.Combine(temp.Root, "exercises", "algebra", "fixed-both-sides.json"), $$"""
            {
              "$schema": "../../../schemas/exercise-definition.pilot.schema.json",
              "schemaVersion": "0.1-pilot",
              "id": "algebra.both-sides.fixed",
              "version": 1,
              "skill": "algebra.both-sides-equations",
              "source": "fixed",
              "validator": { "name": "both-sides-answer", "version": 1 },
              "instance": { "prompt": {{prompt}}, "validation": { "answer": 3 } },
              "representations": { "help": [], "explanation": [] },
              "misconceptionCodes": ["both.generic"]
            }
            """);

        var error = Assert.Throws<ContentLoadException>(() => ContentLoader.Load(temp.Root));

        Assert.Equal("exercises/algebra/fixed-both-sides.json", error.Path);
        Assert.Contains("a fixed ax + c = dx + b needs", error.Message, StringComparison.Ordinal);
    }
}
