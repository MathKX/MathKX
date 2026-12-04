using MathKX.Domain.Content;
using MathKX.Domain.Random;

namespace MathKX.Domain.Generators;

/// <summary>
/// <c>missing-part-to-ten@1</c> (specs/014 FR-001): the missing part of a number bond to ten, <c>a + ? = 10</c>.
/// Enumerates the parts <c>a</c> in ascending order within the definition's <c>part</c> bounds, kept within 0 to 10,
/// and draws one index with <see cref="BoundedSampler.NextBelow"/> on a fresh stream seeded with the seed. Returns
/// <c>(a, 10)</c>: the instance carries the part and the whole, never the missing part.
/// </summary>
public sealed class MissingPartGenerator : IGenerator
{
    /// <summary>The whole a number bond to ten makes.</summary>
    public const int Ten = 10;

    public string Name => "missing-part-to-ten";

    public int Version => 1;

    public (int A, int B) Generate(ExerciseDefinition definition, Seed seed)
    {
        var pool = Enumerate(Spec(definition));
        if (pool.Count == 0)
        {
            throw new InvalidOperationException($"{definition.Key} admits no number bond; the content check should have refused it.");
        }

        var index = BoundedSampler.NextBelow(new SplitMix64(seed), (ulong)pool.Count);
        return pool[(int)index];
    }

    public int PoolSize(ExerciseDefinition definition) => Enumerate(Spec(definition)).Count;

    public IReadOnlyList<(int A, int B)> Enumerate(ExerciseDefinition definition) => Enumerate(Spec(definition));

    /// <summary>The canonical enumeration: part of the contract; changing it is a new generator version.</summary>
    public static IReadOnlyList<(int A, int B)> Enumerate(GeneratorSpec spec)
    {
        var part = spec.Parameters["part"];
        var pool = new List<(int, int)>();
        for (var a = Math.Max(part.Min, 0); a <= Math.Min(part.Max, Ten); a++)
        {
            pool.Add((a, Ten));
        }

        return pool;
    }

    private GeneratorSpec Spec(ExerciseDefinition definition)
    {
        if (definition.Generator is null || definition.Generator.Key != ((IGenerator)this).Key)
        {
            throw new ArgumentException($"{definition.Key} does not use {((IGenerator)this).Key}.", nameof(definition));
        }

        if (!definition.Generator.Parameters.ContainsKey("part"))
        {
            throw new ArgumentException($"{definition.Key} must give part bounds.", nameof(definition));
        }

        return definition.Generator;
    }
}
