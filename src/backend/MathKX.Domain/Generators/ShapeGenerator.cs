using MathKX.Domain.Content;
using MathKX.Domain.Explanations;
using MathKX.Domain.Random;

namespace MathKX.Domain.Generators;

/// <summary>
/// The generators for area and perimeter (specs/018 FR-004). Each enumerates by width, then height, then the cut's width
/// and height, all ascending, and draws one index with <see cref="BoundedSampler.NextBelow"/> on a fresh stream seeded with
/// the seed:
/// <list type="bullet">
/// <item><c>rectangle@1</c>: a rectangle <c>a</c> wide and <c>b</c> high, for its perimeter or its area, on a grid or with its sides in cm;</item>
/// <item><c>l-shape@1</c>: a rectangle <c>a</c> by <c>b</c> with a rectangle <c>c</c> by <c>d</c> cut from its top right corner.</item>
/// </list>
/// </summary>
public sealed class ShapeGenerator : IGenerator
{
    private readonly string[] _parameters;
    private readonly Func<IReadOnlyDictionary<string, Bounds>, IEnumerable<Operands>> _questions;

    private ShapeGenerator(string name, string[] parameters, Func<IReadOnlyDictionary<string, Bounds>, IEnumerable<Operands>> questions)
    {
        Name = name;
        _parameters = parameters;
        _questions = questions;
    }

    public static ShapeGenerator Rectangle() => new("rectangle", ["width", "height"], given =>
        from a in Range(given["width"])
        from b in Range(given["height"])
        select new Operands(a, b));

    public static ShapeGenerator LShape() => new("l-shape", ["width", "height", "cutWidth", "cutHeight"], given =>
        from a in Range(given["width"])
        from b in Range(given["height"])
        from c in Range(given["cutWidth"])
        from d in Range(given["cutHeight"])
        where LShapeFigure.Supports(a, b, c, d)
        select new Operands(a, b, c, d));

    public string Name { get; }

    public int Version => 1;

    /// <summary>The first two numbers only; practice uses <see cref="GenerateOperands"/>, which carries <c>c</c> and <c>d</c>.</summary>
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

    /// <summary>The first two numbers only; pools use <see cref="EnumerateOperands"/>, which carries <c>c</c> and <c>d</c>.</summary>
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
                throw new ArgumentException($"{definition.Key}: {name} starts at {bounds.Min}, but a side is at least 1.", nameof(definition));
            }
        }

        return _questions(definition.Generator.Parameters).ToList();
    }

    private static IEnumerable<int> Range(Bounds bounds) => Enumerable.Range(bounds.Min, Math.Max(0, bounds.Max - bounds.Min + 1));
}
