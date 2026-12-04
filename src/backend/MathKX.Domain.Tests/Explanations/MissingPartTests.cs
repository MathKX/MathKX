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
/// The missing part that makes ten, <c>a + ? = 10</c> (specs/014): the generator <c>missing-part-to-ten@1</c>, the
/// validator <c>missing-part-answer@1</c>, the ten-frame steps, and when a lesson shows the answer.
/// </summary>
public sealed class MissingPartTests
{
    private static readonly ContentCatalog Catalog = ContentLoader.Load(RepositoryContent.Root);
    private static readonly MissingPartGenerator Generator = new();
    private static readonly MissingPartAnswerValidator Validator = new();
    private const string Key = "numbers.number-bonds.missing-part@1";

    private static Instance Bond(int a, int b = 10) => new(
        new InstanceIdentity("numbers.number-bonds.missing-part", 1, null),
        "numbers.number-bonds-to-ten",
        a,
        b,
        new RepresentationRoles(["ten-frame"], ["ten-frame"]),
        new NamedVersion("missing-part-to-ten", 1),
        new NamedVersion("missing-part-answer", 1),
        QuestionForms.MissingPart);

    private static ValidationResult Judge(int a, string text) => Validator.Validate(Bond(a), ResponseArtifact.ReadInteger(text));

    // Generator (FR-001, FR-004).

    [Fact]
    public void Enumerates_the_parts_ascending_with_ten_as_the_whole()
    {
        var spec = new GeneratorSpec("missing-part-to-ten", 1, new Dictionary<string, Bounds> { ["part"] = new(2, 4) }, null);
        Assert.Equal([(2, 10), (3, 10), (4, 10)], MissingPartGenerator.Enumerate(spec));
    }

    [Fact]
    public void Keeps_the_parts_within_zero_to_ten()
    {
        var spec = new GeneratorSpec("missing-part-to-ten", 1, new Dictionary<string, Bounds> { ["part"] = new(-3, 14) }, null);
        Assert.Equal(Enumerable.Range(0, 11).Select(a => (a, 10)), MissingPartGenerator.Enumerate(spec));
    }

    [Fact]
    public void The_definition_asks_all_eleven_number_bonds()
    {
        var pool = Generator.Enumerate(Catalog.Definitions[Key]);
        Assert.Equal(Enumerable.Range(0, 11).Select(a => (a, 10)), pool);
    }

    [Theory]
    [InlineData(15, 7)]
    [InlineData(3, 4)]
    [InlineData(1, 9)]
    [InlineData(7, 2)]
    [InlineData(10, 0)]
    [InlineData(4, 10)]
    public void Golden_seeds_give_the_pinned_parts(ulong seed, int part)
    {
        var definition = Catalog.Definitions[Key];
        Assert.Equal((part, 10), Generator.Generate(definition, new Seed(seed)));
    }

    [Fact]
    public void Is_deterministic_and_draws_every_part()
    {
        var definition = Catalog.Definitions[Key];
        var drawn = new HashSet<int>();
        for (ulong value = 0; value < 500; value++)
        {
            var (a, b) = Generator.Generate(definition, new Seed(value));
            Assert.Equal((a, b), Generator.Generate(definition, new Seed(value)));
            Assert.Equal(10, b);
            drawn.Add(a);
        }

        Assert.Equal(Enumerable.Range(0, 11), drawn.Order());
    }

    [Fact]
    public void The_instance_is_written_with_a_question_mark()
    {
        Assert.Equal("7 + ? = 10", Bond(7).Prompt);
        Assert.Equal(QuestionForms.MissingPart, Validator.Form);
    }

    // Validator (FR-001).

    [Theory]
    [InlineData(7, "3", FeedbackCodes.BondCorrect)]
    [InlineData(7, "10", FeedbackCodes.BondTotal)]
    [InlineData(7, "17", FeedbackCodes.BondAdded)]
    [InlineData(7, "7", FeedbackCodes.BondPart)]
    [InlineData(7, "2", FeedbackCodes.BondOffByOne)]
    [InlineData(7, "4", FeedbackCodes.BondOffByOne)]
    [InlineData(7, "6", FeedbackCodes.BondGeneric)]
    [InlineData(5, "5", FeedbackCodes.BondCorrect)] // a = 10 − a: the correct answer wins over "the part"
    [InlineData(0, "10", FeedbackCodes.BondCorrect)] // 0 + ? = 10: the whole is the answer
    [InlineData(10, "0", FeedbackCodes.BondCorrect)] // 10 + ? = 10: nothing is missing
    [InlineData(10, "10", FeedbackCodes.BondTotal)] // the whole comes before the part
    [InlineData(9, "10", FeedbackCodes.BondTotal)] // also the given part plus one: "the whole" comes first
    [InlineData(7, "2147483647", FeedbackCodes.BondGeneric)] // no overflow
    [InlineData(7, "-2147483648", FeedbackCodes.BondGeneric)]
    public void Chooses_one_code_in_precedence_order(int a, string text, string code)
    {
        Assert.Equal(code, Judge(a, text).Code);
    }

    [Fact]
    public void Only_a_correct_result_carries_the_missing_part()
    {
        var correct = Judge(7, "3");
        Assert.Equal(ValidationStatus.Correct, correct.Status);
        Assert.Equal(3, correct.Values["x"]);
        Assert.Equal(new NamedVersion("missing-part-answer", 1), correct.Validator);

        var wrong = Judge(7, "10");
        Assert.Equal(ValidationStatus.Incorrect, wrong.Status);
        Assert.False(wrong.Values.ContainsKey("x"));
        Assert.Equal(10, wrong.Values["v"]);
    }

    [Theory]
    [InlineData("", FeedbackCodes.InvalidEmpty)]
    [InlineData("tre", FeedbackCodes.InvalidNotAnInteger)]
    public void Unreadable_input_is_guidance(string text, string code)
    {
        var result = Judge(7, text);
        Assert.Equal(ValidationStatus.InvalidResponse, result.Status);
        Assert.Equal(code, result.Code);
    }

    [Fact]
    public void The_registry_entry_emits_the_validators_codes_and_the_definition_lists_them()
    {
        var entry = Catalog.Validators["missing-part-answer@1"];
        Assert.Equal(QuestionForms.MissingPart, entry.Form);
        Assert.Equal(FeedbackCodes.BondMisconceptions.Order(StringComparer.Ordinal), entry.Emits.Order(StringComparer.Ordinal));
        Assert.Equal(FeedbackCodes.BondMisconceptions.Order(StringComparer.Ordinal), Catalog.Definitions[Key].MisconceptionCodes.Order(StringComparer.Ordinal));
    }

    // Ten-frame steps (FR-002).

    [Theory]
    [InlineData(StepKind.Help)]
    [InlineData(StepKind.Explanation)]
    public void The_frame_shows_the_part_then_fills_the_rest_and_only_the_last_step_names_it(StepKind kind)
    {
        var steps = StepModels.For(Bond(7), "ten-frame", kind);

        Assert.Equal(["explain.tenFrame.show", "explain.tenFrame.fill", "explain.tenFrame.solved"], steps.Select(s => s.Text.Code));
        Assert.Equal([false, false, true], steps.Select(s => s.Reveals));
        Assert.All(steps, s => Assert.Equal(3, s.Count));
        Assert.Equal(["a", "a", "a", "a", "a", "a", "a", "empty", "empty", "empty"], (string[])steps[0].Visual["frame"]);
        Assert.Equal(["a", "a", "a", "a", "a", "a", "a", "b", "b", "b"], (string[])steps[1].Visual["frame"]);
        Assert.Equal(["a", "a", "a", "a", "a", "a", "a", "b", "b", "b"], (string[])steps[2].Visual["frame"]);

        // Only the last step carries the missing part, in its visual or its text.
        foreach (var step in steps.Take(2))
        {
            Assert.False(step.Visual.ContainsKey("x"));
            Assert.False(step.Text.Values.ContainsKey("x"));
        }

        Assert.Equal(3, steps[2].Visual["x"]);
        Assert.Equal(3, steps[2].Text.Values["x"]);
    }

    [Fact]
    public void A_full_frame_has_no_filling_step()
    {
        var steps = StepModels.For(Bond(10), "ten-frame", StepKind.Help);
        Assert.Equal(["explain.tenFrame.show", "explain.tenFrame.solved"], steps.Select(s => s.Text.Code));
        Assert.Equal(Enumerable.Repeat("a", 10), (string[])steps[0].Visual["frame"]);
        Assert.Equal(0, steps[1].Visual["x"]);
    }

    [Fact]
    public void An_empty_frame_fills_all_ten()
    {
        var steps = StepModels.For(Bond(0), "ten-frame", StepKind.Help);
        Assert.Equal(Enumerable.Repeat("empty", 10), (string[])steps[0].Visual["frame"]);
        Assert.Equal(Enumerable.Repeat("b", 10), (string[])steps[1].Visual["frame"]);
        Assert.Equal(10, steps[2].Visual["x"]);
    }

    [Theory]
    [InlineData(3, 8)]
    [InlineData(11, 10)]
    [InlineData(-1, 10)]
    public void The_ten_frame_draws_only_a_part_of_ten(int a, int b)
    {
        Assert.Throws<UnsupportedStepsException>(() => StepModels.ForValues(a, b, "ten-frame", StepKind.Help));
    }

    // Disclosure (FR-003).

    [Fact]
    public void The_number_bonds_lesson_shows_every_missing_part_in_both_languages()
    {
        // Its table writes every bond and its ten-frame explorer shows any number's partner.
        foreach (var lang in new[] { "nb", "en" })
        {
            var facts = Catalog.Translation("number-bonds-to-ten", lang).Facts;
            for (var a = 0; a <= 10; a++)
            {
                Assert.True(LessonDisclosure.For(facts, Bond(a)).Discloses, $"{lang}: {a} + ? = 10");
            }
        }
    }

    [Fact]
    public void A_ten_frame_explorer_shows_every_missing_part_of_ten()
    {
        var facts = new LessonFacts([], [new LessonVisual("ten-frame-explorer", new Dictionary<string, int> { ["start"] = 3 })]);
        Assert.Equal(new DisclosureDecision(true, DisclosureSource.Visual), LessonDisclosure.For(facts, Bond(8)));
    }

    [Theory]
    [InlineData("3 + 7 = 10", 3, true)]
    [InlineData("3 + 7 = 10", 7, true)]
    [InlineData("3 + 7 = 10", 4, false)]
    [InlineData("8 + 5 = 13", 8, false)]
    [InlineData("x + 3 = 10", 3, false)]
    public void An_expression_shows_the_missing_part_when_it_shows_the_bond(string expression, int a, bool discloses)
    {
        var facts = new LessonFacts([new LessonExpression(expression)], []);
        Assert.Equal(discloses, LessonDisclosure.For(facts, Bond(a)).Discloses);
    }

    [Fact]
    public void A_worked_make_ten_visual_shows_the_bond_it_fills()
    {
        // make-ten for 8 + 5 says on its way that 8 needs 2 to make 10 (explain.makeTen.need), so it shows the bond of 8
        // and 2 in either order, though its b is 5 (PR 69 review). No ten-frame explorer is present to mask the result.
        var facts = new LessonFacts([], [new LessonVisual("make-ten", new Dictionary<string, int> { ["a"] = 8, ["b"] = 5 })]);
        Assert.Equal(new DisclosureDecision(true, DisclosureSource.Visual), LessonDisclosure.For(facts, Bond(8)));
        Assert.True(LessonDisclosure.For(facts, Bond(2)).Discloses);
        Assert.False(LessonDisclosure.For(facts, Bond(5)).Discloses);
        Assert.False(LessonDisclosure.For(facts, Bond(7)).Discloses);
    }
}
