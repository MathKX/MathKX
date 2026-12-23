using System.Globalization;
using MathKX.Content;
using MathKX.Domain.Explanations;
using MathKX.Domain.Generators;
using MathKX.Domain.Instances;
using MathKX.Domain.Results;
using MathKX.Domain.Validators;

namespace MathKX.Domain.Tests.Explanations;

/// <summary>
/// In how many ways one thing of each kind can be chosen (specs/084): the generator, judging an answer, the grid in the working,
/// and when a lesson shows the answer. With two kinds of things, <c>c</c> is 1.
/// </summary>
public sealed class CombinationsTests
{
    private static readonly TopicHarness Topic = new("statistics.counting-combinations", "counting-combinations", QuestionForms.Combinations, "choice-grid", SignedGenerator.Combinations());

    private static Instance Question(int a, int b, int c = Combinations.NoThird) => Topic.Question(a, b, c);

    // The generator (FR-001, FR-002).

    [Theory]
    [InlineData(0, 15, true)]
    [InlineData(1, 28, true)]
    [InlineData(2, 36, false)]
    public void Each_family_has_its_questions(int family, int size, bool two)
    {
        var questions = Topic.Pool(Topic.Families[family]);
        Assert.Equal((size, size), (questions.Count, questions.Select(q => q.Prompt).Distinct().Count()));
        Assert.All(questions, q => Assert.Equal((true, two), (Combinations.Supports(q.A, q.B, q.C!.Value), q.C == Combinations.NoThird)));
    }

    [Theory]
    [InlineData(4, 3, 1, true)]
    [InlineData(2, 3, 1, true)]
    [InlineData(9, 9, 1, true)]
    [InlineData(4, 3, 2, true)]
    [InlineData(6, 6, 4, true)]
    [InlineData(2, 2, 1, false)] // adding gives the answer too
    [InlineData(1, 5, 1, false)]
    [InlineData(10, 5, 1, false)]
    [InlineData(5, 10, 1, false)]
    [InlineData(4, 3, 0, false)]
    [InlineData(4, 3, 5, false)]
    [InlineData(7, 3, 2, false)]
    [InlineData(3, 7, 2, false)]
    [InlineData(2, 2, 4, false)] // 2 · 2 is also the number of hats
    [InlineData(3, 2, 2, false)] // 2 · 2 + 3 is what adding gives
    [InlineData(-4, -3, 1, false)]
    [InlineData(int.MaxValue, int.MaxValue, 1, false)]
    [InlineData(int.MinValue, 3, 2, false)]
    public void Only_numbers_whose_slips_differ_are_asked(int a, int b, int c, bool supported) => Assert.Equal(supported, Combinations.Supports(a, b, c));

    [Fact]
    public void The_prompt_gives_the_number_of_each_kind() =>
        Assert.Equal(("ways(4 sweaters, 3 trousers)", "ways(4 sweaters, 3 trousers, 2 hats)"), (Question(4, 3).Prompt, Question(4, 3, 2).Prompt));

    // Judging (FR-001).

    [Theory]
    [InlineData(4, 3, 1, "12", "combo.correct")]
    [InlineData(4, 3, 1, "7", "combo.added")]
    [InlineData(4, 3, 1, "4", "combo.one")]
    [InlineData(4, 3, 1, "3", "combo.one")]
    [InlineData(4, 3, 1, "24", "combo.twice")]
    [InlineData(4, 3, 1, "11", "combo.generic")]
    [InlineData(4, 3, 1, "13", "combo.generic")] // 4 · 3 + 1 is no slip with two kinds
    [InlineData(4, 3, 1, "-12", "combo.generic")]
    [InlineData(4, 3, 1, "12,5", "invalid.notAnInteger")]
    [InlineData(4, 3, 2, "24", "combo.correct")]
    [InlineData(4, 3, 2, "9", "combo.added")]
    [InlineData(4, 3, 2, "2", "combo.one")]
    [InlineData(4, 3, 2, "12", "combo.pair")]
    [InlineData(4, 3, 2, "8", "combo.pair")]
    [InlineData(4, 3, 2, "6", "combo.pair")]
    [InlineData(4, 3, 2, "14", "combo.partly")]
    [InlineData(4, 3, 2, "11", "combo.partly")]
    [InlineData(4, 3, 2, "10", "combo.partly")]
    [InlineData(4, 3, 2, "48", "combo.twice")]
    [InlineData(4, 3, 2, "23", "combo.generic")]
    public void An_answer_is_named(int a, int b, int c, string text, string code)
    {
        var result = Topic.Judge(Question(a, b, c), text);
        Assert.Equal(code, result.Code);
        Assert.Equal(code == "combo.correct", result.Values.ContainsKey("x"));
    }

    private static IEnumerable<(int Value, string Code)> Slips(Instance q)
    {
        var (a, b, c) = (q.A, q.B, q.C!.Value);
        (int, string)[] shared = [(a, "one"), (b, "one"), (2 * a * b * c, "twice"), (-1, "generic")];
        return c == 1
            ? [.. shared, (a + b, "added")]
            : [.. shared, (c, "one"), (a + b + c, "added"), (a * b, "pair"), (a * c, "pair"), (b * c, "pair"), ((a * b) + c, "partly"), ((a * c) + b, "partly"), ((b * c) + a, "partly")];
    }

    [Fact]
    public void Every_slip_gets_its_own_code_in_every_question()
    {
        Assert.All(Topic.Everything, q => Assert.All(Slips(q), slip => Assert.Equal((q.Prompt, slip.Value, $"combo.{slip.Code}"), (q.Prompt, slip.Value, Topic.Judge(q, slip.Value.ToString(CultureInfo.InvariantCulture)).Code))));
        Topic.AssertDeclaredCodes(q => Slips(q).Select(slip => $"combo.{slip.Code}"));
        Assert.Equal(FeedbackCodes.CombinationsMisconceptions, TopicHarness.Catalog.Validators["combinations-answer@1"].Emits);
    }

    // The working (FR-003).

    [Fact]
    public void Two_kinds_go_by_way_of_one_sweater()
    {
        var steps = Topic.Steps(Question(4, 3));
        Assert.Equal(["explain.combo.startTwo", "explain.combo.eachTwo", "explain.combo.solvedTwo"], steps.Select(s => s.Text.Code));
        Assert.All(steps, s => Assert.Equal((4, 3, false), ((int)s.Visual["first"], (int)s.Visual["second"], s.Visual.ContainsKey("third"))));
        Assert.Equal((3, 12), ((int)steps[1].Visual["each"], (int)steps[2].Visual["x"]));
    }

    [Fact]
    public void Three_kinds_go_by_way_of_the_first_two()
    {
        var steps = Topic.Steps(Question(4, 3, 2));
        Assert.Equal(["explain.combo.startThree", "explain.combo.pairThree", "explain.combo.solvedThree"], steps.Select(s => s.Text.Code));
        Assert.False(steps[0].Visual.ContainsKey("pair"));
        Assert.Equal((12, 2, 24), ((int)steps[1].Visual["pair"], (int)steps[2].Visual["third"], (int)steps[2].Visual["x"]));
    }

    [Fact]
    public void Every_question_has_help_whose_last_step_alone_is_right() => Topic.AssertHelpNamesTheAnswerLast();

    [Fact]
    public void Numbers_the_working_does_not_take_are_refused() => Assert.Throws<UnsupportedStepsException>(() => Topic.Steps(Question(2, 2)));

    // Lessons (FR-004).

    [Theory]
    [InlineData(QuestionForms.Combinations, 4, 3, 1, true)]
    [InlineData(QuestionForms.Combinations, 3, 4, 1, true)]
    [InlineData(QuestionForms.Combinations, 4, 3, 2, true)] // by way of 4 · 3
    [InlineData(QuestionForms.Combinations, 4, 2, 3, false)]
    [InlineData(QuestionForms.Combinations, 5, 3, 1, false)]
    [InlineData("times", 4, 3, 0, true)]
    [InlineData("quotient", 12, 3, 0, true)]
    [InlineData("times", 4, 4, 0, false)]
    public void A_visual_of_the_same_multiplication_shows_two_kinds(string type, int a, int b, int c, bool discloses) =>
        Assert.Equal(discloses, c == 0 ? TopicHarness.Shown(Question(4, 3), type, a, b) : TopicHarness.Shown(Question(4, 3), type, a, b, c));

    [Theory]
    [InlineData(QuestionForms.Combinations, 4, 3, 2, true)]
    [InlineData(QuestionForms.Combinations, 3, 4, 2, true)]
    [InlineData(QuestionForms.CuboidVolume, 4, 3, 2, true)]
    [InlineData(QuestionForms.Combinations, 4, 3, 1, false)]
    [InlineData(QuestionForms.Combinations, 5, 4, 2, false)]
    public void A_visual_of_the_same_three_numbers_shows_three_kinds(string type, int a, int b, int c, bool discloses) =>
        Assert.Equal(discloses, TopicHarness.Shown(Question(4, 3, 2), type, a, b, c));

    [Fact]
    public void Its_visual_shows_a_box_and_the_calculations_in_it()
    {
        Assert.True(TopicHarness.Shown(Topic.Asked(QuestionForms.CuboidVolume, 4, 3, 2), QuestionForms.Combinations, 4, 3, 2));
        Assert.False(TopicHarness.Shown(Topic.Asked(QuestionForms.CuboidVolume, 4, 3, 2), QuestionForms.Combinations, 4, 3, 1));
        Assert.True(TopicHarness.Shown(Topic.Asked(QuestionForms.Quotient, 24, 2), QuestionForms.Combinations, 4, 3, 2));
        Assert.True(TopicHarness.Shown(Topic.Asked(QuestionForms.Quotient, 12, 4), QuestionForms.Combinations, 4, 3, 2));
        Assert.False(TopicHarness.Shown(Topic.Asked(QuestionForms.Quotient, 24, 3), QuestionForms.Combinations, 4, 3, 2));
    }

    // PR 167 review: the working of a box writes its bottom layer, and that times the height.
    [Theory]
    [InlineData(4, 3, 2, 6, 2, 2, true)] // 12 · 2
    [InlineData(4, 3, 2, 2, 2, 6, true)] // 4 · 6, as 4 · (3 · 2)
    [InlineData(3, 3, 4, 6, 3, 2, false)] // 18 · 2 multiplies none of 3, 3, and 4 by the other two
    [InlineData(6, 2, 1, 6, 2, 2, true)]
    [InlineData(6, 3, 1, 6, 2, 2, false)]
    public void A_box_shows_the_multiplications_in_its_working(int a, int b, int c, int length, int width, int height, bool discloses) =>
        Assert.Equal(discloses, TopicHarness.Shown(Question(a, b, c), QuestionForms.CuboidVolume, length, width, height));

    [Theory]
    [InlineData("4 \\cdot 3 \\cdot 2 = 24", true)]
    [InlineData("2 \\cdot (3 \\cdot 4) = 24", true)]
    [InlineData("12 \\cdot 2 = 24", true)]
    [InlineData("3 \\cdot 8 = 24", true)]
    [InlineData("24 : 2 = 12", true)]
    [InlineData("4 \\cdot 3 \\cdot 2", false)]
    [InlineData("4 \\cdot 3 = 12", false)]
    [InlineData("4 + 3 + 2 = 9", false)]
    [InlineData("4 \\cdot 3 \\cdot 3 = 36", false)]
    public void Three_numbers_multiplied_show_three_kinds(string written, bool discloses) => Assert.Equal(discloses, TopicHarness.Written(Question(4, 3, 2), written));

    [Theory]
    [InlineData("4 \\cdot 3 = 12", true)]
    [InlineData("3 \\cdot 4 = 12", true)]
    [InlineData("4 \\times 3 = 12", true)] // PR 167 review
    [InlineData("12 : 4 = 3", true)]
    [InlineData("4 + 3 = 7", false)]
    public void Two_numbers_multiplied_show_two_kinds(string written, bool discloses) => Assert.Equal(discloses, TopicHarness.Written(Question(4, 3), written));

    [Fact]
    public void The_check_asks_nothing_the_lesson_has_answered() => Topic.AssertLesson(
        worked: [Question(4, 3), Question(4, 3, 2)],
        stepped: [Question(4, 3), Question(4, 3, 2)],
        left: [Question(5, 2), Question(6, 7), Question(3, 3, 4)]);

    // The loader (FR-002).

    [Fact]
    public void A_fixed_question_loads_if_the_working_takes_it()
    {
        var question = Topic.Fixed("""{ "a": 4, "b": 3, "c": 2 }""", "24");
        Assert.Equal(("ways(4 sweaters, 3 trousers, 2 hats)", 24), (question.Prompt, (int)Topic.Steps(question)[^1].Visual["x"]));
        Assert.Contains("a fixed question on the number of combinations needs", Assert.Throws<ContentLoadException>(() => Topic.Fixed("""{ "a": 2, "b": 2, "c": 1 }""", "4")).Message, StringComparison.Ordinal);
    }
}
