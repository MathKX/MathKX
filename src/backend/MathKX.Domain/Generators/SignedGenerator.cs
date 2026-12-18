using MathKX.Domain.Content;
using MathKX.Domain.Explanations;
using MathKX.Domain.Random;

namespace MathKX.Domain.Generators;

/// <summary>
/// The generators for products and quotients with negative numbers (specs/021 FR-001). Each enumerates by its first
/// parameter, then the second, both ascending, keeps only the questions <see cref="SignedArithmetic"/> supports, and draws
/// one index with <see cref="BoundedSampler.NextBelow"/> on a fresh stream seeded with the seed:
/// <list type="bullet">
/// <item><c>signed-product@1</c>: the factors <c>first</c> and <c>second</c>, giving <c>a · b</c>;</item>
/// <item><c>signed-quotient@1</c>: a divisor and a whole answer, giving the number divided <c>a</c> and the divisor <c>b</c>.</item>
/// </list>
/// </summary>
public sealed class SignedGenerator : IGenerator
{
    private readonly string[] _parameters;
    private readonly Func<IReadOnlyDictionary<string, Bounds>, IEnumerable<Operands>> _questions;

    private SignedGenerator(string name, string[] parameters, Func<IReadOnlyDictionary<string, Bounds>, IEnumerable<Operands>> questions)
    {
        Name = name;
        _parameters = parameters;
        _questions = questions;
    }

    public static SignedGenerator Product() => new("signed-product", ["first", "second"], given =>
        from a in Range(given["first"])
        from b in Range(given["second"])
        where SignedArithmetic.ProductSupports(a, b)
        select new Operands(a, b));

    public static SignedGenerator Quotient() => new("signed-quotient", ["divisor", "quotient"], given =>
        from divisor in Range(given["divisor"])
        from quotient in Range(given["quotient"])
        where SignedArithmetic.QuotientSupports(divisor * quotient, divisor)
        select new Operands(divisor * quotient, divisor));

    public string Name { get; }

    public int Version => 1;

    public (int A, int B) Generate(ExerciseDefinition definition, Seed seed)
    {
        var drawn = GenerateOperands(definition, seed);
        return (drawn.A, drawn.B);
    }

    public Operands GenerateOperands(ExerciseDefinition definition, Seed seed)
    {
        var pool = EnumerateOperands(definition);
        if (pool.Count == 0)
        {
            throw new InvalidOperationException($"{definition.Key} admits no question; the content check should have refused it.");
        }

        return pool[(int)BoundedSampler.NextBelow(new SplitMix64(seed), (ulong)pool.Count)];
    }

    public int PoolSize(ExerciseDefinition definition) => EnumerateOperands(definition).Count;

    public IReadOnlyList<(int A, int B)> Enumerate(ExerciseDefinition definition) => EnumerateOperands(definition).Select(q => (q.A, q.B)).ToList();

    /// <summary>The canonical enumeration: part of the contract; changing it is a new generator version.</summary>
    public IReadOnlyList<Operands> EnumerateOperands(ExerciseDefinition definition)
    {
        var key = ((IGenerator)this).Key;
        if (definition.Generator is null || definition.Generator.Key != key)
        {
            throw new ArgumentException($"{definition.Key} does not use {key}.", nameof(definition));
        }

        foreach (var name in _parameters)
        {
            if (!definition.Generator.Parameters.TryGetValue(name, out var bounds))
            {
                throw new ArgumentException($"{definition.Key} must give {name} bounds.", nameof(definition));
            }

            if (bounds.Min < -SignedArithmetic.Max || bounds.Max > SignedArithmetic.Max)
            {
                throw new ArgumentException($"{definition.Key}: {name} runs {bounds.Min} to {bounds.Max}, beyond −10 to 10.", nameof(definition));
            }
        }

        return _questions(definition.Generator.Parameters).ToList();
    }

    private static IEnumerable<int> Range(Bounds bounds) => Enumerable.Range(bounds.Min, Math.Max(0, bounds.Max - bounds.Min + 1));
}
