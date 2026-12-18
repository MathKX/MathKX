using MathKX.Domain.Content;
using MathKX.Domain.Explanations;
using MathKX.Domain.Random;

namespace MathKX.Domain.Generators;

/// <summary>
/// The generators for multiplication and division (specs/020 FR-004). Each enumerates by its first parameter, then the
/// second, both ascending, and draws one index with <see cref="BoundedSampler.NextBelow"/> on a fresh stream seeded with
/// the seed:
/// <list type="bullet">
/// <item><c>product@1</c>: the factors <c>a</c> and <c>b</c>, for equal groups or a product;</item>
/// <item><c>quotient@1</c>: a divisor and a whole answer, giving the number divided <c>a</c> and the divisor <c>b</c>.</item>
/// </list>
/// </summary>
public sealed class MultiplicationGenerator : IGenerator
{
    private readonly string[] _parameters;
    private readonly Func<IReadOnlyDictionary<string, Bounds>, IEnumerable<Operands>> _questions;

    private MultiplicationGenerator(string name, string[] parameters, Func<IReadOnlyDictionary<string, Bounds>, IEnumerable<Operands>> questions)
    {
        Name = name;
        _parameters = parameters;
        _questions = questions;
    }

    /// <summary>Every pair of factors within the bounds that fits a grid; the representation narrows equal groups further.</summary>
    public static MultiplicationGenerator Product() => new("product", ["a", "b"], given =>
        from a in Range(given["a"])
        from b in Range(given["b"])
        where Multiplication.TimesSupports(a, b)
        select new Operands(a, b));

    public static MultiplicationGenerator Quotient() => new("quotient", ["divisor", "quotient"], given =>
        from divisor in Range(given["divisor"])
        from quotient in Range(given["quotient"])
        where Multiplication.QuotientSupports(divisor * quotient, divisor)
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

            if (bounds.Min < 1)
            {
                throw new ArgumentException($"{definition.Key}: {name} starts at {bounds.Min}, but it is at least 1.", nameof(definition));
            }
        }

        return _questions(definition.Generator.Parameters).ToList();
    }

    private static IEnumerable<int> Range(Bounds bounds) => Enumerable.Range(bounds.Min, Math.Max(0, bounds.Max - bounds.Min + 1));
}
