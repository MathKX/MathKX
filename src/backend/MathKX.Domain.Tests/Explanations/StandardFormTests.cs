using System.Globalization;
using MathKX.Content;
using MathKX.Domain.Explanations;
using MathKX.Domain.Generators;
using MathKX.Domain.Instances;
using MathKX.Domain.Results;
using MathKX.Domain.Validators;

namespace MathKX.Domain.Tests.Explanations;

/// <summary>
/// Numbers in standard form (specs/086): the generator, judging an answer, the ladder of tens in the working, whole numbers typed
/// with spaces, and when a lesson shows the answer. The first number is in tenths; the third is 1 to write out and 2 to find the exponent.
/// </summary>
public sealed class StandardFormTests
{
    private static readonly TopicHarness Topic = new("numbers.standard-form", "standard-form", QuestionForms.StandardForm, "tens-ladder", SignedGenerator.StandardForm());

    private static Instance Question(int a, int b, int c) => Topic.Question(a, b, c);

    // The generator (FR-001, FR-002).

    [Theory]
    [InlineData(0, 356, 1, false)]
    [InlineData(1, 528, 2, false)]
    [InlineData(2, 267, 2, true)]
    public void Each_family_has_its_questions(int family, int size, int find, bool small)
    {
        var questions = Topic.Pool(Topic.Families[family]);
        Assert.Equal((size, size), (questions.Count, questions.Select(q => q.Prompt).Distinct().Count()));
        Assert.All(questions, q => Assert.Equal((true, find, small), (StandardForm.Supports(q.A, q.B, q.C!.Value), q.C.Value, q.B < 0)));
    }

    [Theory]
    [InlineData(45, 3, 1, true)]
    [InlineData(30, 6, 1, true)]
    [InlineData(99, 8, 2, true)]
    [InlineData(11, -5, 2, true)]
    [InlineData(30, 3, 1, true)]
    [InlineData(30, 3, 2, false)] // the exponent is the number in front
    [InlineData(80, 8, 2, false)]
    [InlineData(30, -3, 2, true)]
    [InlineData(45, 2, 1, false)]
    [InlineData(45, 7, 1, false)]
    [InlineData(45, -3, 1, false)]
    [InlineData(45, 2, 2, false)]
    [InlineData(45, 9, 2, false)]
    [InlineData(45, 0, 2, false)]
    [InlineData(45, -2, 2, false)]
    [InlineData(45, -6, 2, false)]
    [InlineData(10, 4, 2, false)]
    [InlineData(100, 4, 2, false)]
    [InlineData(45, 3, 0, false)]
    [InlineData(45, 3, 3, false)]
    [InlineData(int.MaxValue, int.MaxValue, int.MaxValue, false)]
    [InlineData(int.MinValue, int.MinValue, int.MinValue, false)]
    public void Only_numbers_in_standard_form_are_asked(int a, int b, int c, bool supported) => Assert.Equal(supported, StandardForm.Supports(a, b, c));

    [Fact]
    public void The_prompt_writes_the_number_one_way() =>
        Assert.Equal(("4.5 · 10^3", "3 · 10^4", "3200000 = 3.2 · 10^n", "0.000072 = 7.2 · 10^n"), (Question(45, 3, 1).Prompt, Question(30, 4, 1).Prompt, Question(32, 6, 2).Prompt, Question(72, -5, 2).Prompt));

    // Judging (FR-001).

    [Theory]
    [InlineData(45, 3, 1, "4500", "stdform.correct")]
    [InlineData(45, 3, 1, "4 500", "stdform.correct")] // as the help writes it (FR-007)
    [InlineData(45, 3, 1, "45000", "stdform.added")]
    [InlineData(45, 3, 1, "450", "stdform.place")]
    [InlineData(45, 3, 1, "45", "stdform.place")]
    [InlineData(45, 3, 1, "450000", "stdform.place")]
    [InlineData(45, 3, 1, "135", "stdform.times")]
    [InlineData(45, 3, 1, "1000", "stdform.power")]
    [InlineData(45, 3, 1, "4000", "stdform.generic")]
    [InlineData(45, 3, 1, "0", "stdform.generic")]
    [InlineData(45, 3, 1, "-4500", "stdform.generic")]
    [InlineData(30, 4, 1, "30000", "stdform.correct")]
    [InlineData(30, 4, 1, "300000", "stdform.place")] // no decimal mark to forget
    [InlineData(30, 4, 1, "3", "stdform.place")]
    [InlineData(30, 4, 1, "120", "stdform.times")]
    [InlineData(30, 4, 1, "12", "stdform.times")] // PR 169 review
    [InlineData(45, 4, 1, "18", "stdform.times")]
    [InlineData(45, 4, 1, "180", "stdform.times")]
    [InlineData(32, 6, 2, "6", "stdform.correct")]
    [InlineData(32, 6, 2, "5", "stdform.zeros")]
    [InlineData(32, 6, 2, "7", "stdform.digits")]
    [InlineData(32, 6, 2, "-6", "stdform.sign")]
    [InlineData(32, 6, 2, "-5", "stdform.generic")]
    [InlineData(32, 6, 2, "3200000", "stdform.generic")]
    [InlineData(30, 6, 2, "5", "stdform.generic")] // it has 6 zeros
    [InlineData(30, 6, 2, "7", "stdform.digits")]
    [InlineData(72, -4, 2, "-4", "stdform.correct")]
    [InlineData(72, -4, 2, "−4", "stdform.correct")]
    [InlineData(72, -4, 2, "4", "stdform.sign")]
    [InlineData(72, -4, 2, "3", "stdform.zeros")]
    [InlineData(72, -4, 2, "-3", "stdform.zeros")]
    [InlineData(72, -4, 2, "5", "stdform.decimals")]
    [InlineData(72, -4, 2, "-5", "stdform.decimals")]
    [InlineData(70, -4, 2, "-5", "stdform.generic")] // 0.0007 has 4 decimals
    [InlineData(72, -4, 2, "10^-4", "invalid.notAnInteger")]
    public void An_answer_is_named(int a, int b, int c, string text, string code)
    {
        var result = Topic.Judge(Question(a, b, c), text);
        Assert.Equal(code, result.Code);
        Assert.Equal(code == "stdform.correct", result.Values.ContainsKey("x"));
    }

    private static IEnumerable<(long Value, string Code)> Slips(Instance q)
    {
        var (whole, count) = (q.A % 10 == 0, Math.Abs(q.B));
        if (q.C == StandardForm.WriteOut)
        {
            var power = (long)Math.Pow(10, q.B - 1);
            return [(q.A * power * 10, whole ? "place" : "added"), (q.A * power / 10, "place"), (q.A * power * 100, "place"), (q.A * q.B, "times"), (power * 10, "power"), (0, "generic")];
        }

        IEnumerable<(long, string)> slips = [(-q.B, "sign"), (20, "generic")];
        return q.B > 0
            ? [.. slips, (count - 1, whole ? "generic" : "zeros"), (count + 1, "digits")]
            : [.. slips, (count - 1, "zeros"), (1 - count, "zeros"), (count + 1, whole ? "generic" : "decimals"), (-count - 1, whole ? "generic" : "decimals")];
    }

    [Fact]
    public void Every_slip_gets_its_own_code_in_every_question()
    {
        Assert.All(Topic.Everything, q => Assert.All(Slips(q), slip => Assert.Equal((q.Prompt, slip.Value, $"stdform.{slip.Code}"), (q.Prompt, slip.Value, Topic.Judge(q, slip.Value.ToString(CultureInfo.InvariantCulture)).Code))));
        Topic.AssertDeclaredCodes(q => Slips(q).Select(slip => $"stdform.{slip.Code}"));
        Assert.Equal(FeedbackCodes.StandardFormMisconceptions, TopicHarness.Catalog.Validators["standard-form-answer@1"].Emits);
    }

    // Whole numbers with a space between the thousands, in every topic (FR-007).

    [Theory]
    [InlineData("450000", 450000)]
    [InlineData("450 000", 450000)]
    [InlineData("4 500", 4500)]
    [InlineData("3\u00a0200\u00a0000", 3200000)]
    [InlineData("3\u202f200\u202f000", 3200000)]
    [InlineData(" −1 250 ", -1250)]
    [InlineData("45 00", null)]
    [InlineData("4 5", null)]
    [InlineData("4  500", null)]
    [InlineData("1234 567", null)]
    [InlineData("4 500 ,", null)]
    [InlineData("- 4 500", null)]
    [InlineData("9 999 999 999", null)] // too large to be read
    public void A_whole_number_may_have_spaces_between_its_thousands(string text, int? value) => Assert.Equal(value, ResponseArtifact.ReadInteger(text).Value);

    [Theory]
    [InlineData("2 400", "2400")]
    [InlineData("12 400,5", "12400.5")]
    [InlineData("−1\u00a0250", "-1250")]
    [InlineData("2 40", null)]
    [InlineData("2,400 5", null)]
    [InlineData("2 4 00", null)]
    public void So_may_a_decimal(string text, string? value) =>
        Assert.Equal(value, ResponseArtifact.ReadDecimal(text).Number?.ToString(CultureInfo.InvariantCulture));

    [Fact]
    public void Spaces_are_read_before_a_unit_too()
    {
        Assert.Equal(2400m, ResponseArtifact.ReadDecimal("2 400 kr", ["kr"]).Number);
        Assert.Equal(1250, ResponseArtifact.ReadMeasure("1 250 cm", ["cm"]).Value);
    }

    [Theory]
    [InlineData("4 500", true, true)]
    [InlineData("4500", false, false)]
    [InlineData("45 00", false, false)]
    [InlineData("2 400,5", false, true)]
    public void A_number_read_by_its_spaces_is_known(string text, bool integer, bool dec) =>
        Assert.Equal((integer, dec, false), (ResponseArtifact.ReadInteger(text).IsReadByItsSpaces, ResponseArtifact.ReadDecimal(text).IsReadByItsSpaces, ResponseArtifact.ReadMixed("2 345/400").IsReadByItsSpaces));

    // The working (FR-003).

    private static string Numbers(IReadOnlyDictionary<string, object> visual) => string.Join(" | ", (string[])visual["numbers"]);

    [Fact]
    public void A_number_is_written_out_by_way_of_tens()
    {
        var steps = Topic.Steps(Question(45, 4, 1));
        Assert.Equal(["explain.standardForm.writeStart", "explain.standardForm.writeTimes", "explain.standardForm.writeSolved"], steps.Select(s => s.Text.Code));
        Assert.Equal(["4.5", "4.5 | 45 | 450 | 4\u00a0500", "4.5 | 45 | 450 | 4\u00a0500 | 45\u00a0000"], steps.Select(s => Numbers(s.Visual)));
        Assert.All(steps, s => Assert.Equal(("4.5", 0, 4), ((string)s.Visual["first"], (int)s.Visual["down"], (int)s.Visual["power"])));
        Assert.Equal([false, false, true], steps.Select(s => s.Visual.ContainsKey("number")));
        Assert.Equal(45000, (int)steps[2].Visual["x"]);
    }

    [Theory]
    [InlineData(32, 5, "find", "3.2 | 32 | 320 | 3\u00a0200 | 32\u00a0000 | 320\u00a0000", 0)]
    [InlineData(72, -4, "small", "7.2 | 0.72 | 0.072 | 0.0072 | 0.00072", 1)]
    [InlineData(60, -3, "small", "6 | 0.6 | 0.06 | 0.006", 1)]
    public void An_exponent_is_found_by_counting_the_tens(int a, int b, string way, string numbers, int down)
    {
        var steps = Topic.Steps(Question(a, b, 2));
        Assert.Equal([$"explain.standardForm.{way}Start", $"explain.standardForm.{way}Times", $"explain.standardForm.{way}Solved"], steps.Select(s => s.Text.Code));
        Assert.Equal([numbers.Split(" | ")[0], numbers, numbers], steps.Select(s => Numbers(s.Visual)));
        Assert.All(steps, s => Assert.Equal((numbers.Split(" | ")[^1], down), ((string)s.Visual["number"], (int)s.Visual["down"])));
        Assert.Equal([false, false, true], steps.Select(s => s.Visual.ContainsKey("counted")));
        Assert.Equal([false, false, true], steps.Select(s => s.Visual.ContainsKey("power")));
        Assert.Equal(b, (int)steps[2].Visual["x"]);
    }

    [Fact]
    public void Every_question_has_help_whose_last_step_alone_is_right() => Topic.AssertHelpNamesTheAnswerLast();

    [Fact]
    public void Numbers_the_working_does_not_take_are_refused() => Assert.Throws<UnsupportedStepsException>(() => Topic.Steps(Question(30, 3, 2)));

    // Lessons (FR-004).

    [Theory]
    [InlineData(45, 3, 1, true)]
    [InlineData(45, 3, 2, true)] // the exponent found shows the number too
    [InlineData(45, 4, 1, true)] // its ladder passes 4500 (PR 169 review)
    [InlineData(45, 8, 2, true)]
    [InlineData(45, -3, 2, false)]
    [InlineData(45, -5, 2, false)]
    [InlineData(54, 3, 1, false)]
    [InlineData(45, 3, 3, false)] // a visual that cannot be shown
    public void A_visual_of_the_same_number_shows_the_answer(int a, int b, int c, bool discloses)
    {
        Assert.Equal(discloses, TopicHarness.Shown(Question(45, 3, 1), QuestionForms.StandardForm, a, b, c));
        Assert.Equal(discloses, TopicHarness.Shown(Question(45, 3, 2), QuestionForms.StandardForm, a, b, c));
    }

    [Theory]
    [InlineData("4,5 \\cdot 10^3 = 4500", true)]
    [InlineData("4.5 \\times 10^{3} = 4 500", true)]
    [InlineData("4500 = 4,5 \\cdot 10^3", true)]
    [InlineData("10^3 \\cdot 4,5 = 4500", true)]
    [InlineData("4,5 · 10³ = 4500", true)]
    [InlineData("4,5 \\cdot 10 \\cdot 10 \\cdot 10 = 4500", true)]
    [InlineData("4,5 \\cdot 1000 = 4500", true)]
    [InlineData("(4,5)(10^3) = 4500", true)]
    [InlineData("4,5 \\cdot 10^3 = 45 \\cdot 10^2 = 4500", true)]
    [InlineData("4,5 \\cdot 10^3", false)]
    [InlineData("4,5 \\cdot 10^3 = 45 \\cdot 10^2", false)]
    [InlineData("45 \\cdot 10^2 = 4500", false)]
    [InlineData("4,5 \\cdot 10^4 = 45 000", false)]
    [InlineData("4,5 \\cdot 10^{999} = 4500", false)]
    [InlineData("10^3 = 1000", false)]
    public void The_number_written_both_ways_shows_the_answer(string written, bool discloses)
    {
        Assert.Equal(discloses, TopicHarness.Written(Question(45, 3, 1), written));
        Assert.Equal(discloses, TopicHarness.Written(Question(45, 3, 2), written));
    }

    [Theory]
    [InlineData("0,00072 = 7,2 \\cdot 10^{-4}", true)]
    [InlineData("7,2 · 10⁻⁴ = 0,00072", true)]
    [InlineData("7,2 \\cdot 10^{−4} = 0.00072", true)]
    [InlineData("7,2 : 10 : 10 : 10 : 10 = 0,00072", true)]
    [InlineData("7,2 : 10 000 = 0,00072", true)]
    [InlineData("\\frac{7,2}{10^4} = 0,00072", true)]
    [InlineData("0,00072 = 7,2 \\cdot 10^4", false)]
    [InlineData("0,0072 = 7,2 \\cdot 10^{-3}", false)]
    public void So_does_a_small_number(string written, bool discloses) => Assert.Equal(discloses, TopicHarness.Written(Question(72, -4, 2), written));

    [Theory]
    [InlineData(-3, false)]
    [InlineData(-4, true)]
    [InlineData(-5, true)]
    [InlineData(4, false)]
    public void A_ladder_shows_the_small_numbers_it_passes(int exponent, bool discloses) => Assert.Equal(discloses, TopicHarness.Shown(Question(72, -4, 2), QuestionForms.StandardForm, 72, exponent, 2));

    [Fact]
    public void The_first_line_of_the_ladder_shows_a_decimal_times_or_over_10()
    {
        var times = new TopicHarness("numbers.decimals-times-ten", "decimals-times-ten", QuestionForms.DecimalShift, "place-shift", SignedGenerator.StandardForm());
        var over = new TopicHarness("numbers.dividing-by-ten", "dividing-by-ten", QuestionForms.PlaceQuotient, "place-shift", SignedGenerator.StandardForm());
        Assert.True(TopicHarness.Shown(times.Question(450, 1000), QuestionForms.StandardForm, 45, 3, 1));
        Assert.False(TopicHarness.Shown(times.Question(450, 10000), QuestionForms.StandardForm, 45, 3, 1));
        Assert.False(TopicHarness.Shown(times.Question(450, 1000), QuestionForms.StandardForm, 45, -3, 2));
        Assert.True(TopicHarness.Shown(over.Question(720, 1000), QuestionForms.StandardForm, 72, -4, 2));
        Assert.False(TopicHarness.Shown(over.Question(720, 1000), QuestionForms.StandardForm, 72, 4, 1));
    }

    [Fact]
    public void The_check_asks_nothing_the_lesson_has_answered() => Topic.AssertLesson(
        worked: [Question(45, 3, 1), Question(32, 6, 2), Question(72, -4, 2)],
        stepped: [Question(45, 3, 1), Question(32, 6, 2), Question(72, -4, 2)],
        left: [Question(61, 4, 1), Question(87, 8, 2), Question(53, -3, 2)]);

    // The loader (FR-002).

    [Fact]
    public void A_fixed_question_loads_if_the_working_takes_it()
    {
        var question = Topic.Fixed("""{ "a": 72, "b": -4, "c": 2 }""", "-4");
        Assert.Equal(("0.00072 = 7.2 · 10^n", -4), (question.Prompt, (int)Topic.Steps(question)[^1].Visual["x"]));
        Assert.Contains("a fixed question on a number in standard form needs", Assert.Throws<ContentLoadException>(() => Topic.Fixed("""{ "a": 30, "b": 3, "c": 2 }""", "3")).Message, StringComparison.Ordinal);
    }
}
