using MathKX.Domain.Content;
using MathKX.Domain.Explanations;
using MathKX.Domain.Random;

namespace MathKX.Domain.Generators;

/// <summary>
/// The generators for powers, square roots, and Pythagoras (specs/019 FR-004). Each enumerates by <c>a</c>, then
/// <c>b</c>, both ascending, and draws one index with <see cref="BoundedSampler.NextBelow"/> on a fresh stream seeded with
/// the seed:
/// <list type="bullet">
/// <item><c>power@1</c>: a base <c>a</c> and an exponent <c>b</c>, for a square number or another power;</item>
/// <item><c>square-root@1</c>: the square of a root, and 2, so <c>√a</c> is asked as <c>a^b</c> is;</item>
/// <item><c>right-triangle@1</c>: the short sides <c>a</c> and <c>b</c> of a right triangle whose hypotenuse is whole;</item>
/// <item><c>right-triangle-leg@1</c>: a short side <c>a</c> and the hypotenuse <c>b</c> of one whose other side is whole.</item>
/// </list>
/// </summary>
public sealed class PowerGenerator : IGenerator
{
    private readonly string[] _parameters;
    private readonly Func<IReadOnlyDictionary<string, Bounds>, IEnumerable<Operands>> _questions;

    private PowerGenerator(string name, string[] parameters, Func<IReadOnlyDictionary<string, Bounds>, IEnumerable<Operands>> questions)
    {
        Name = name;
        _parameters = parameters;
        _questions = questions;
    }

    public static PowerGenerator Power() => new("power", ["base", "exponent"], given =>
        from a in Range(given["base"])
        from b in Range(given["exponent"])
        where PowerFigure.PowerSupports(a, b) || PowerFigure.SquareSupports(a, b)
        select new Operands(a, b));

    public static PowerGenerator SquareRoot() => new("square-root", ["root"], given =>
        from root in Range(given["root"])
        where PowerFigure.SquareSupports(root, 2)
        select new Operands(root * root, 2));

    public static PowerGenerator RightTriangle() => new("right-triangle", ["a", "b"], given =>
        from a in Range(given["a"])
        from b in Range(given["b"])
        where Explanations.RightTriangle.Hypotenuse(a, b) is not null
        select new Operands(a, b));

    public static PowerGenerator RightTriangleLeg() => new("right-triangle-leg", ["a", "b"], given =>
        from a in Range(given["a"])
        from b in Range(given["b"])
        where Explanations.RightTriangle.Leg(a, b) is not null
        select new Operands(a, b));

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
