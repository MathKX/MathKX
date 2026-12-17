using MathKX.Domain.Content;
using MathKX.Domain.Random;

namespace MathKX.Domain.Generators;

/// <summary>
/// <c>integer-sum@1</c> and <c>integer-difference@1</c> (specs/015 FR-001): <c>a + b</c> and <c>a − b</c> where either
/// number may be negative. Enumerates <c>a</c> ascending within <c>first</c>, then <c>b</c> ascending within
/// <c>second</c>, without <c>b = 0</c>, and keeps the pairs whose result lies within <c>result</c>. Draws one index with
/// <see cref="BoundedSampler.NextBelow"/> on a fresh stream seeded with the seed. The instance never carries the result.
/// </summary>
public sealed class IntegerPairGenerator : IGenerator
{
    private readonly bool _difference;

    private IntegerPairGenerator(string name, bool difference)
    {
        Name = name;
        _difference = difference;
    }

    public static IntegerPairGenerator Sum() => new("integer-sum", difference: false);

    public static IntegerPairGenerator Difference() => new("integer-difference", difference: true);

    public string Name { get; }

    public int Version => 1;

    public (int A, int B) Generate(ExerciseDefinition definition, Seed seed)
    {
        var pool = Enumerate(definition);
        if (pool.Count == 0)
        {
            throw new InvalidOperationException($"{definition.Key} admits no question; the content check should have refused it.");
        }

        var index = BoundedSampler.NextBelow(new SplitMix64(seed), (ulong)pool.Count);
        return pool[(int)index];
    }

    public int PoolSize(ExerciseDefinition definition) => Enumerate(definition).Count;

    /// <summary>The canonical enumeration: part of the contract; changing it is a new generator version.</summary>
    public IReadOnlyList<(int A, int B)> Enumerate(ExerciseDefinition definition)
    {
        var parameters = Spec(definition).Parameters;
        var (first, second, result) = (parameters["first"], parameters["second"], parameters["result"]);
        var pool = new List<(int, int)>();
        for (var a = first.Min; a <= first.Max; a++)
        {
            for (var b = second.Min; b <= second.Max; b++)
            {
                var value = _difference ? a - b : a + b;
                if (b != 0 && value >= result.Min && value <= result.Max)
                {
                    pool.Add((a, b));
                }
            }
        }

        return pool;
    }

    private GeneratorSpec Spec(ExerciseDefinition definition)
    {
        var key = ((IGenerator)this).Key;
        if (definition.Generator is null || definition.Generator.Key != key)
        {
            throw new ArgumentException($"{definition.Key} does not use {key}.", nameof(definition));
        }

        foreach (var name in new[] { "first", "second", "result" })
        {
            if (!definition.Generator.Parameters.ContainsKey(name))
            {
                throw new ArgumentException($"{definition.Key} must give {name} bounds.", nameof(definition));
            }
        }

        return definition.Generator;
    }
}
