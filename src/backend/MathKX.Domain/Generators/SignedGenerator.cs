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
/// <item><c>signed-quotient@1</c>: a divisor and a whole answer, giving the number divided <c>a</c> and the divisor <c>b</c>;</item>
/// <item><c>signed-equation@1</c>: the factor <c>a</c>, the addend <c>c</c>, and the unknown <c>x</c>, giving <c>ax + c = b</c>
/// with <c>b = ax + c</c> (specs/023).</item>
/// </list>
/// </summary>
public sealed class SignedGenerator : IGenerator
{
    private readonly (string Name, int Limit)[] _parameters;
    private readonly Func<IReadOnlyDictionary<string, Bounds>, IEnumerable<Operands>> _questions;

    private SignedGenerator(string name, (string Name, int Limit)[] parameters, Func<IReadOnlyDictionary<string, Bounds>, IEnumerable<Operands>> questions)
    {
        Name = name;
        _parameters = parameters;
        _questions = questions;
    }

    public static SignedGenerator Product() => new("signed-product", [("first", SignedArithmetic.Max), ("second", SignedArithmetic.Max)], given =>
        from a in Range(given["first"])
        from b in Range(given["second"])
        where SignedArithmetic.ProductSupports(a, b)
        select new Operands(a, b));

    public static SignedGenerator Quotient() => new("signed-quotient", [("divisor", SignedArithmetic.Max), ("quotient", SignedArithmetic.Max)], given =>
        from divisor in Range(given["divisor"])
        from quotient in Range(given["quotient"])
        where SignedArithmetic.QuotientSupports(divisor * quotient, divisor)
        select new Operands(divisor * quotient, divisor));

    public static SignedGenerator Equation() => new(
        "signed-equation",
        [("factor", SignedEquation.MaxFactor), ("addend", SignedEquation.MaxAddend), ("unknown", SignedEquation.MaxUnknown)],
        given =>
            from a in Range(given["factor"])
            from c in Range(given["addend"])
            from x in Range(given["unknown"])
            where SignedEquation.Supports(a, c, (a * x) + c) && SignedEquation.Solve(a, c, (a * x) + c) == x
            select new Operands(a, (a * x) + c, c));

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

        foreach (var (name, limit) in _parameters)
        {
            if (!definition.Generator.Parameters.TryGetValue(name, out var bounds))
            {
                throw new ArgumentException($"{definition.Key} must give {name} bounds.", nameof(definition));
            }

            if (bounds.Min < -limit || bounds.Max > limit)
            {
                throw new ArgumentException($"{definition.Key}: {name} runs {bounds.Min} to {bounds.Max}, beyond −{limit} to {limit}.", nameof(definition));
            }
        }

        return _questions(definition.Generator.Parameters).ToList();
    }

    private static IEnumerable<int> Range(Bounds bounds) => Enumerable.Range(bounds.Min, Math.Max(0, bounds.Max - bounds.Min + 1));
}
