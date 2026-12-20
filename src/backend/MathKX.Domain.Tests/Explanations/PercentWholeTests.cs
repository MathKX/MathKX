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
/// The whole from a part and its percent (specs/046): the generator, how a question is written, judging an answer, the
/// strip in the working, and when a lesson shows the answer. A question says that <c>b</c> % of the pupils, <c>a</c>
/// pupils, cycle to school, and asks how many pupils there are in all.
/// </summary>
public sealed class PercentWholeTests
{
    private static readonly ContentCatalog Catalog = ContentLoader.Load(RepositoryContent.Root);
    private static readonly InstanceResolver Resolver = new(Catalog, GeneratorRegistry.Default(), ValidatorRegistry.Default());

    private static Instance Question(int a, int b) => new(
        new InstanceIdentity("numbers.test", 1, null),
        "numbers.whole-from-percent",
        a,
        b,
        new RepresentationRoles(["percent-whole-bar"], ["percent-whole-bar"]),
        null,
        new NamedVersion("percent-whole-answer", 1),
        QuestionForms.PercentWhole);

    private static ValidationResult Judge(Instance question, string text)
    {
        var validator = ValidatorRegistry.Default().Get(question.Validator);
        return validator.Validate(question, validator.Read(text));
    }

    private static IReadOnlyList<StepModel> Steps(Instance question) => StepModels.For(question, "percent-whole-bar", StepKind.Help);

    private static int Int(object value) => Convert.ToInt32(value, System.Globalization.CultureInfo.InvariantCulture);

    // The generator (FR-001, FR-002, FR-006).

    [Theory]
    [InlineData("numbers.whole-from-percent.whole-from-percent-small", 44)]
    [InlineData("numbers.whole-from-percent.whole-from-percent-medium", 314)]
    [InlineData("numbers.whole-from-percent.whole-from-percent-large", 936)]
    public void Each_family_has_its_pool(string id, int size)
    {
        Assert.Equal(size, QuestionPool.For(Catalog.Definitions[$"{id}@1"], GeneratorRegistry.Default()).Questions.Count);
    }

    [Fact]
    public void The_generator_gives_a_part_and_a_percent()
    {
        var small = SignedGenerator.PercentWhole().EnumerateOperands(Catalog.Definitions["numbers.whole-from-percent.whole-from-percent-small@1"]);
        Assert.Equal([new Operands(2, 10), new Operands(3, 10)], small.Take(2));
        Assert.All(small, q => Assert.True(PercentWhole.Supports(q.A, q.B)));
    }

    [Theory]
    [InlineData(12, 30, 3, 10, 4, 40)]
    [InlineData(7, 25, 1, 4, 7, 28)]
    [InlineData(21, 35, 7, 20, 3, 60)]
    [InlineData(90, 75, 3, 4, 30, 120)]
    public void All_the_pupils_are_all_the_parts(int a, int b, int p, int q, int each, int x)
    {
        Assert.Equal((p, q, each), (PercentWhole.Top(b), PercentWhole.Bottom(b), PercentWhole.Each(a, b)));
        Assert.Equal(x, PercentWhole.Answer(a, b));
        Assert.Equal($"percent-whole({a}, {b})", Question(a, b).Prompt);
    }

    [Theory]
    [InlineData(5, 30)] // no whole number of pupils
    [InlineData(12, 3)] // 3 % has 100 parts
    [InlineData(300, 50)] // more than 400 pupils
    [InlineData(1, 10)] // one pupil
    [InlineData(10, 100)] // not a part
    [InlineData(25, 25)] // 100 pupils, and the working writes 100 %
    [InlineData(2, 40)] // 5 pupils, as many as the parts
    [InlineData(3, 60)]
    [InlineData(1073741824, 4)] // a · 100 would overflow (PR 128 review)
    [InlineData(401, 1)]
    public void It_asks_only_whole_numbers_the_working_does_not_show_early(int a, int b)
    {
        Assert.False(PercentWhole.Supports(a, b));
    }

    // Judging (FR-001).

    [Theory]
    [InlineData(21, 35, "60", "whole.correct")]
    [InlineData(21, 35, "60 elever", "whole.correct")]
    [InlineData(21, 35, "21", "whole.given")]
    [InlineData(21, 35, "3", "whole.one")]
    [InlineData(21, 35, "39", "whole.rest")]
    [InlineData(21, 35, "61", "whole.generic")]
    [InlineData(40, 20, "8", "whole.percentOf")]
    [InlineData(40, 20, "40", "whole.given")] // one part is the pupils themselves
    [InlineData(90, 75, "30", "whole.one")] // also the others, named as one part
    [InlineData(21, 35, "60 %", "invalid.notAnInteger")]
    public void A_wrong_answer_gets_one_code(int a, int b, string text, string code)
    {
        var result = Judge(Question(a, b), text);
        Assert.Equal(code, result.Code);
        Assert.Equal(code.EndsWith(".correct", StringComparison.Ordinal), result.Values.ContainsKey("x"));
    }

    [Fact]
    public void The_codes_are_the_registered_ones_and_each_can_be_reached()
    {
        var emitted = Catalog.Validators["percent-whole-answer@1"].Emits.ToList();
        Assert.Equal(FeedbackCodes.PercentWholeMisconceptions, emitted);
        var given = new HashSet<string>(StringComparer.Ordinal);
        foreach (var id in new[] { "whole-from-percent-small", "whole-from-percent-medium", "whole-from-percent-large" }.Select(n => $"numbers.whole-from-percent.{n}"))
        {
            var definition = Catalog.Definitions[$"{id}@1"];
            var validator = ValidatorRegistry.Default().Get(definition.Validator);
            foreach (var question in QuestionPool.For(definition, GeneratorRegistry.Default()).Questions.Take(300).Select(q => Resolver.Resolve(new InstanceIdentity(id, 1, q.Seed))))
            {
                var (a, b) = (question.A, question.B);
                foreach (var v in new[] { a, PercentWhole.Each(a, b), PercentWhole.Answer(a, b) - a, a * b / 100, -1 })
                {
                    given.Add(validator.Validate(question, validator.Read(v.ToString(System.Globalization.CultureInfo.InvariantCulture))).Code);
                }
            }
        }

        Assert.Subset(given, emitted.ToHashSet());
    }

    // The working (FR-003).

    [Theory]
    [InlineData(12, 30, "explain.percentWhole.parts")]
    [InlineData(7, 25, "explain.percentWhole.partsOne")]
    [InlineData(21, 35, "explain.percentWhole.parts")]
    public void The_working_finds_one_part_and_names_all_the_pupils_last(int a, int b, string cut)
    {
        var steps = Steps(Question(a, b));
        var x = PercentWhole.Answer(a, b);
        Assert.Equal(["explain.percentWhole.start", cut, "explain.percentWhole.solved"], steps.Select(s => s.Text.Code));
        Assert.Equal([false, false, true], steps.Select(s => s.Reveals));
        Assert.All(steps, s => Assert.Equal((a, b), (Int(s.Visual["part"]), Int(s.Visual["percent"]))));
        Assert.False(steps[0].Visual.ContainsKey("bottom"));
        Assert.Equal((PercentWhole.Top(b), PercentWhole.Bottom(b), PercentWhole.Each(a, b)), (Int(steps[1].Visual["top"]), Int(steps[1].Visual["bottom"]), Int(steps[1].Visual["each"])));
        Assert.False(steps[1].Visual.ContainsKey("x"));
        Assert.Equal(x, Int(steps[2].Visual["x"]));
    }

    [Fact]
    public void No_question_shows_its_answer_before_the_last_step()
    {
        foreach (var id in new[] { "whole-from-percent-small", "whole-from-percent-medium", "whole-from-percent-large" }.Select(n => $"numbers.whole-from-percent.{n}@1"))
        {
            foreach (var (a, b) in SignedGenerator.PercentWhole().EnumerateOperands(Catalog.Definitions[id]).Select(q => (q.A, q.B)))
            {
                var x = PercentWhole.Answer(a, b);
                Assert.All(Steps(Question(a, b)).Take(2), s => Assert.DoesNotContain(s.Text.Values.Values.Concat(s.Visual.Values), v => Equals(v, x)));
            }
        }
    }

    [Fact]
    public void Questions_the_working_cannot_show_are_refused()
    {
        Assert.Throws<UnsupportedStepsException>(() => Steps(Question(5, 30)));
        Assert.Throws<UnsupportedStepsException>(() => StepModels.ForValues(25, 25, "percent-whole-bar", StepKind.Help, null, null, QuestionForms.PercentWhole));
        // It reads a and b only, so a third number would be ignored.
        Assert.Throws<UnsupportedStepsException>(() => StepModels.ForValues(12, 30, "percent-whole-bar", StepKind.Help, 3, null, QuestionForms.PercentWhole));
    }

    // Lessons (FR-005).

    [Theory]
    [InlineData(12, 30, true)] // the visual
    [InlineData(30, 30, false)] // the same percent, another question
    [InlineData(12, 40, false)]
    public void A_visual_of_the_same_question_shows_the_answer(int a, int b, bool discloses)
    {
        var visual = new LessonVisual(QuestionForms.PercentWhole, new Dictionary<string, int> { ["a"] = 12, ["b"] = 30 });
        Assert.Equal(discloses, LessonDisclosure.For(new LessonFacts([], [visual]), Question(a, b)).Discloses);
    }

    [Fact]
    public void A_find_the_percent_visual_of_the_same_numbers_does_not()
    {
        var visual = new LessonVisual(QuestionForms.FindPercent, new Dictionary<string, int> { ["a"] = 12, ["b"] = 30 });
        Assert.False(LessonDisclosure.For(new LessonFacts([], [visual]), Question(12, 30)).Discloses);
    }

    [Theory]
    [InlineData(new[] { "12 : 3 = 4", "10 \\cdot 4 = 40" }, true)] // one part, then all the parts
    [InlineData(new[] { "\\frac{12}{3} = 4", "4 \\cdot 10 = 40" }, true)]
    [InlineData(new[] { "12 \\cdot 100 : 30 = 40" }, true)] // the whole calculation
    [InlineData(new[] { "\\frac{12 \\cdot 100}{30} = 40" }, true)]
    [InlineData(new[] { "12 : 30 \\% = 40" }, true)] // divided by the percent itself (PR 128 review)
    [InlineData(new[] { "12 : 30 % = 40" }, true)]
    [InlineData(new[] { "\\frac{12}{30 \\%} = 40" }, true)]
    [InlineData(new[] { "12 : 0,3 = 40" }, true)]
    [InlineData(new[] { "12 : 0.3 = 40" }, true)]
    [InlineData(new[] { "\\frac{12}{30} \\cdot 100 = 40" }, true)]
    [InlineData(new[] { "10 \\cdot 4 = 40" }, false)] // all the parts, with no part found
    [InlineData(new[] { "12 : 3 = 4" }, false)]
    [InlineData(new[] { "40 \\cdot 30 : 100 = 12" }, false)] // the check of the answer
    public void One_part_and_then_all_the_parts_written_out_show_it(string[] written, bool discloses)
    {
        var facts = new LessonFacts([.. written.Select(w => new LessonExpression(w))], []);
        Assert.Equal(discloses, LessonDisclosure.For(facts, Question(12, 30)).Discloses);
    }

    [Fact]
    public void When_the_pupils_are_one_part_all_the_parts_alone_show_it()
    {
        var facts = new LessonFacts([new LessonExpression("4 \\cdot 7 = 28")], []);
        Assert.True(LessonDisclosure.For(facts, Question(7, 25)).Discloses);
    }

    [Fact]
    public void The_check_asks_nothing_the_lesson_has_answered()
    {
        foreach (var lang in new[] { "nb", "en" })
        {
            var facts = Catalog.Translation("whole-from-percent", lang).Facts;
            Assert.Empty(Catalog.Checks["numbers.whole-from-percent.check@1"].Questions
                .Select(q => Resolver.Resolve(new InstanceIdentity(q.Definition, q.Version, Seed.Parse(q.Seed!))))
                .Where(question => LessonDisclosure.For(facts, question).Discloses)
                .Select(question => question.Prompt));
            Assert.True(LessonDisclosure.For(facts, Question(12, 30)).Discloses);
            Assert.True(LessonDisclosure.For(facts, Question(7, 25)).Discloses);
        }
    }
}
