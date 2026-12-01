using MathKX.Domain.Content;
using MathKX.Domain.Random;
using MathKX.Domain.Validators;

namespace MathKX.Domain.Generators;

/// <summary>One question of a variation's pool: its operands and the smallest seed that generates it (null for a fixed task).
/// <c>C</c> is the third number of a form that has one (specs/011), and <c>D</c> the fourth (specs/012).</summary>
public sealed record PoolQuestion(Seed? Seed, int A, int B, int? C = null, int? D = null);

/// <summary>
/// A variation's pool (specs/005 contracts/pool.md): every question the definition admits, in the generator's
/// canonical order, each with the smallest seed whose draw is that question. The learner app chooses among them to
/// avoid recent questions; a listed seed resolves through the ordinary identity, so avoidance never changes what an
/// identity means (ADR 0004).
/// </summary>
public sealed record QuestionPool(string Definition, IReadOnlyList<PoolQuestion> Questions)
{
    /// <summary>The most seeds tried per definition; covering a pool of n questions takes about n · ln n on average.</summary>
    public const ulong DefaultLimit = 65_536;

    /// <summary>Builds the pool with the default validators; see the overload.</summary>
    public static QuestionPool For(ExerciseDefinition definition, GeneratorRegistry generators, ulong limit = DefaultLimit) =>
        For(definition, generators, ValidatorRegistry.Default(), limit);

    /// <summary>
    /// Builds the pool, trying seeds 0, 1, 2, … until every question has one; throws if the limit is reached first. A
    /// fixed task's question keeps <c>c</c> and <c>d</c> only when its validator's form has them, as the resolver does
    /// (PR 65 review, specs/012).
    /// </summary>
    public static QuestionPool For(ExerciseDefinition definition, GeneratorRegistry generators, ValidatorRegistry validators, ulong limit = DefaultLimit)
    {
        if (definition.IsFixed)
        {
            var prompt = definition.Instance!.Prompt;
            var form = validators.Get(definition.Validator).Form;
            return new QuestionPool(definition.Key, [new PoolQuestion(null, prompt["a"], prompt["b"], QuestionForms.ThirdNumber(form, prompt), QuestionForms.FourthNumber(form, prompt))]);
        }

        var spec = definition.Generator ?? throw new InvalidOperationException($"{definition.Key} has neither a generator nor a fixed instance.");
        if (!generators.TryGet(spec.Key, out var generator))
        {
            throw new InvalidOperationException($"{definition.Key} names generator {spec.Key}, which is not registered.");
        }

        var questions = generator.EnumerateOperands(definition);
        var smallest = new Dictionary<Operands, Seed>();
        for (ulong value = 0; value < limit && smallest.Count < questions.Count; value++)
        {
            var seed = new Seed(value);
            smallest.TryAdd(generator.GenerateOperands(definition, seed), seed);
        }

        if (smallest.Count < questions.Count)
        {
            throw new InvalidOperationException($"{definition.Key}: {questions.Count - smallest.Count} of {questions.Count} questions have no seed below {limit}.");
        }

        return new QuestionPool(definition.Key, questions.Select(q => new PoolQuestion(smallest[q], q.A, q.B, q.C, q.D)).ToList());
    }
}
