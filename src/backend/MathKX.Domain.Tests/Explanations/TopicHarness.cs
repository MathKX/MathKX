using System.Text.Json.Nodes;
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
/// What the tests of one question form share (specs/077): its questions, how they are judged and stepped through, and what a
/// lesson shows of them. One for each test class, so that the content is loaded once.
/// </summary>
internal sealed class TopicHarness(string skill, string lesson, string form, string representation, SignedGenerator generator)
{
    public static readonly ContentCatalog Catalog = ContentLoader.Load(RepositoryContent.Root);
    private static readonly InstanceResolver Resolver = new(Catalog, GeneratorRegistry.Default(), ValidatorRegistry.Default());

    public IAnswerValidator Validator { get; } = ValidatorRegistry.Default().Get(new NamedVersion($"{form}-answer", 1));

    public IReadOnlyList<string> Families { get; } = [.. Catalog.Skills[skill].Ladder!.Select(rung => rung.Definition)];

    public Instance Question(int a, int b, int? c = null, int? d = null) => Asked(form, a, b, c, d);

    /// <summary>A question of any form, as another topic's lesson may be asked about.</summary>
    public Instance Asked(string other, int a, int b, int? c = null, int? d = null) => new(
        new InstanceIdentity("topic.test", 1, null),
        skill,
        a,
        b,
        new RepresentationRoles([representation], [representation]),
        null,
        new NamedVersion($"{form}-answer", 1),
        other,
        c,
        d);

    public ValidationResult Judge(Instance question, string text) => Validator.Validate(question, Validator.Read(text));

    public IReadOnlyList<StepModel> Steps(Instance question) => StepModels.For(question, representation, StepKind.Help);

    /// <summary>Every question a family can ask.</summary>
    public List<Instance> Pool(string family) =>
        generator.EnumerateOperands(Catalog.Definitions[$"{family}@1"]).Select(q => Question(q.A, q.B, q.C, q.D)).ToList();

    public IEnumerable<Instance> Everything => Families.SelectMany(Pool);

    public static bool Written(Instance question, string expression) => LessonDisclosure.For(new LessonFacts([new LessonExpression(expression)], []), question).Discloses;

    public static bool Shown(Instance question, string type, params int[] operands) => LessonDisclosure.For(
        new LessonFacts([], [new LessonVisual(type, operands.Select((n, i) => ("abcd"[i].ToString(), n)).ToDictionary(x => x.Item1, x => x.n))]),
        question).Discloses;

    /// <summary>
    /// The lesson, in both languages: the questions it works through are shown, in its text and those it steps through also in a
    /// visual, and neither its own check nor what it leaves to try is.
    /// </summary>
    public void AssertLesson(Instance[] worked, Instance[] stepped, Instance[] left)
    {
        foreach (var lang in new[] { "nb", "en" })
        {
            var facts = Catalog.Translation(lesson, lang).Facts;
            Assert.Empty(Catalog.Checks[$"{skill}.check@1"].Questions
                .Select(q => Resolver.Resolve(new InstanceIdentity(q.Definition, q.Version, Seed.Parse(q.Seed!))))
                .Where(question => LessonDisclosure.For(facts, question).Discloses)
                .Select(question => question.Prompt));
            Assert.All(worked, q => Assert.Equal(DisclosureSource.Expression, LessonDisclosure.For(facts, q).Where));
            Assert.All(stepped, q => Assert.Equal(DisclosureSource.Visual, LessonDisclosure.For(facts with { Expressions = [] }, q).Where));
            Assert.All(left, q =>
            {
                Assert.NotEmpty(Steps(q)); // it could be asked
                Assert.False(LessonDisclosure.For(facts, q).Discloses);
            });
        }
    }

    /// <summary>No step before the last gives a number that would be judged correct, and the last gives the answer.</summary>
    public void AssertHelpNamesTheAnswerLast()
    {
        Assert.All(Everything, question =>
        {
            var steps = Steps(question);
            Assert.All(steps, s => Assert.Contains(s.Text.Code, StepModels.TextCodes));
            Assert.Equal(steps.Select((_, i) => i == steps.Count - 1), steps.Select(s => s.Reveals));
            Assert.Equal(ValidationStatus.Correct, Judge(question, $"{steps[^1].Visual["x"]}").Status);
            Assert.All(steps.SkipLast(1).SelectMany(s => s.Text.Values.Values.Concat(s.Visual.Values)), value => Assert.NotEqual(ValidationStatus.Correct, Judge(question, $"{value}").Status));
        });
    }

    /// <summary>Every family declares the codes its questions can give, no more and no fewer.</summary>
    public void AssertDeclaredCodes(Func<Instance, IEnumerable<string>> codes) => Assert.All(Families, family =>
        Assert.Equal(Catalog.Definitions[$"{family}@1"].MisconceptionCodes.Order(), Pool(family).SelectMany(codes).ToHashSet().Order()));

    /// <summary>The first family of a lesson's topic, as one fixed question instead.</summary>
    public Instance Fixed(string prompt, string answer)
    {
        var (area, file) = (skill.Split('.')[0], Families[0].Split('.')[^1]);
        using var temp = new TempContent();
        temp.CopyRepositoryContent();
        temp.Rewrite($"exercises/{area}/{file}.json", text =>
        {
            var definition = JsonNode.Parse(text)!.AsObject();
            definition.Remove("generator");
            definition["source"] = "fixed";
            definition["instance"] = JsonNode.Parse($$"""{ "prompt": {{prompt}}, "validation": { "answer": {{answer}} } }""");
            return definition.ToJsonString();
        });
        // The check asks the family by seed, and a fixed question has none.
        temp.Rewrite($"checks/{area}/{lesson}.json", text =>
        {
            var check = JsonNode.Parse(text)!.AsObject();
            foreach (var question in check["questions"]!.AsArray().Where(q => (string?)q!["definition"] == Families[0]))
            {
                question!.AsObject().Remove("seed");
            }

            return check.ToJsonString();
        });
        return new InstanceResolver(ContentLoader.Load(temp.Root), GeneratorRegistry.Default(), ValidatorRegistry.Default()).Resolve(new InstanceIdentity(Families[0], 1, null));
    }
}
