using MathKX.Domain.Content;
using MathKX.Domain.Explanations;
using MathKX.Domain.Random;

namespace MathKX.Domain.Generators;

/// <summary>
/// The fraction generators (specs/016 FR-003) and those for a part of a whole (specs/017 FR-004). Each enumerates by
/// denominator and then by the other numbers, all ascending, and draws one index with <see cref="BoundedSampler.NextBelow"/> on a fresh stream seeded with the seed:
/// <list type="bullet">
/// <item><c>fraction-part@1</c>: <c>a</c> of <c>b</c> equal parts, at least one and never all, for a bar or a number line;</item>
/// <item><c>equal-fraction@1</c>: <c>a/b = ?/c</c>, where one denominator is a multiple of the other and the answer is whole;</item>
/// <item><c>fraction-sum@1</c>: <c>a/c + b/c</c>, at most one whole;</item>
/// <item><c>fraction-difference@1</c>: <c>a/c − b/c</c>, from at most one whole and with something left;</item>
/// <item><c>unlike-fraction-sum@1</c> and <c>unlike-fraction-difference@1</c>: <c>a/b ± c/d</c> with <c>b ≠ d</c>, by
/// <c>b</c>, then <c>d</c>, then <c>a</c> and <c>c</c> (specs/022);</item>
/// <item><c>fraction-of@1</c>, <c>hundred-grid@1</c>, <c>fraction-percent@1</c>, and <c>percent-of@1</c>: described at each.</item>
/// </list>
/// </summary>
public sealed class FractionGenerator : IGenerator
{
    private readonly string[] _parameters;
    private readonly Func<IReadOnlyDictionary<string, Bounds>, IEnumerable<Operands>> _questions;

    private FractionGenerator(string name, string[] parameters, Func<IReadOnlyDictionary<string, Bounds>, IEnumerable<Operands>> questions)
    {
        Name = name;
        _parameters = parameters;
        _questions = questions;
    }

    public static FractionGenerator Part() => new("fraction-part", ["coloured", "parts"], given =>
        from b in Range(given["parts"])
        from a in Range(given["coloured"])
        where a >= 1 && a < b
        select new Operands(a, b));

    public static FractionGenerator Equal() => new("equal-fraction", ["from", "to"], given =>
        from b in Range(given["from"])
        from c in Range(given["to"])
        where b != c && (b % c == 0 || c % b == 0)
        from a in Enumerable.Range(1, b - 1)
        where a * c % b == 0
        select new Operands(a, b, c));

    public static FractionGenerator Sum() => new("fraction-sum", ["parts"], given =>
        from c in Range(given["parts"])
        from a in Enumerable.Range(1, c - 1)
        from b in Enumerable.Range(1, c - a)
        select new Operands(a, b, c));

    public static FractionGenerator Difference() => new("fraction-difference", ["parts"], given =>
        from c in Range(given["parts"])
        from a in Enumerable.Range(2, c - 1)
        from b in Enumerable.Range(1, a - 1)
        select new Operands(a, b, c));

    /// <summary><c>a/b + c/d</c>, both proper, with a common denominator a bar can show and a sum of at most one whole (specs/022).</summary>
    public static FractionGenerator UnlikeSum() => Unlike("unlike-fraction-sum", difference: false);

    /// <summary><c>a/b − c/d</c>, the same way, with something left (specs/022).</summary>
    public static FractionGenerator UnlikeDifference() => Unlike("unlike-fraction-difference", difference: true);

    private static FractionGenerator Unlike(string name, bool difference) => new(name, ["first", "second"], given =>
        from b in Range(given["first"])
        from d in Range(given["second"])
        from a in Enumerable.Range(1, Math.Max(b - 1, 0))
        from c in Enumerable.Range(1, Math.Max(d - 1, 0))
        where UnlikeFractions.Supports(a, b, c, d, difference)
        select new Operands(a, b, c, d));

    /// <summary>
    /// <c>a/b · c/d</c>, both proper and in lowest terms (specs/059): by the first denominator and numerator, then the
    /// second's, all ascending.
    /// </summary>
    public static FractionGenerator Product() => new("fraction-product", ["firstTop", "first", "secondTop", "second"], given =>
        from b in Range(given["first"])
        from a in Range(given["firstTop"])
        from d in Range(given["second"])
        from c in Range(given["secondTop"])
        where FractionProduct.Supports(a, b, c, d)
        select new Operands(a, b, c, d));

    /// <summary>
    /// <c>a/b : c/d</c>, both proper and in lowest terms (specs/060): by the first denominator and numerator, then the
    /// second's, all ascending, keeping those whose <see cref="FractionQuotient.Cuts"/> is among the <c>cuts</c>.
    /// </summary>
    public static FractionGenerator Quotient() => new("fraction-quotient", ["first", "second", "cuts"], given =>
        from b in Range(given["first"])
        from a in Enumerable.Range(1, b - 1)
        from d in Range(given["second"])
        from c in Enumerable.Range(1, d - 1)
        where FractionQuotient.Supports(a, b, c, d) && FractionQuotient.Cuts(b, d) >= given["cuts"].Min && FractionQuotient.Cuts(b, d) <= given["cuts"].Max
        select new Operands(a, b, c, d));

    /// <summary><c>a/b</c> of <c>c</c>, where <c>c</c> is <c>b</c> parts of the same size (specs/017).</summary>
    public static FractionGenerator Of() => new("fraction-of", ["coloured", "parts", "each"], given =>
        from b in Range(given["parts"])
        from a in Range(given["coloured"])
        where a >= 1 && a < b
        from each in Range(given["each"])
        select new Operands(a, b, b * each));

    /// <summary><c>a</c> of 100 squares (specs/017).</summary>
    public static FractionGenerator HundredGrid() => new("hundred-grid", ["coloured"], given =>
        from a in Range(given["coloured"])
        where a is >= 1 and < PercentParts.Whole
        select new Operands(a, PercentParts.Whole));

    /// <summary><c>a/b = ? %</c>, where one part is a whole number of percent (specs/017).</summary>
    public static FractionGenerator Percent() => new("fraction-percent", ["coloured", "parts"], given =>
        from b in Range(given["parts"])
        where PercentParts.Supports(b)
        from a in Range(given["coloured"])
        where a >= 1 && a < b
        select new Operands(a, b));

    /// <summary>
    /// <c>a %</c> of <c>b</c> (specs/017). The percentage is drawn as parts of a bar in lowest terms, so that no percentage is
    /// drawn more often because more numbers can be cut that way.
    /// </summary>
    public static FractionGenerator PercentOf() => new("percent-of", ["coloured", "parts", "each"], given =>
        from b in Range(given["parts"])
        where PercentParts.Supports(b)
        from a in Range(given["coloured"])
        where a >= 1 && a < b && PercentParts.Divisor(a, b) == 1
        from each in Range(given["each"])
        select new Operands(a * PercentParts.Whole / b, b * each));

    public string Name { get; }

    public int Version => 1;

    /// <summary>The first two numbers only; practice uses <see cref="GenerateOperands"/>, which carries <c>c</c>.</summary>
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

    /// <summary>The first two numbers only; pools use <see cref="EnumerateOperands"/>, which carries <c>c</c>.</summary>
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

            if (name is not ("coloured" or "firstTop" or "secondTop" or "cuts") && bounds.Min < 2)
            {
                throw new ArgumentException($"{definition.Key}: {name} starts at {bounds.Min}, but it must be at least 2.", nameof(definition));
            }
        }

        return _questions(definition.Generator.Parameters).ToList();
    }

    private static IEnumerable<int> Range(Bounds bounds) => Enumerable.Range(bounds.Min, Math.Max(0, bounds.Max - bounds.Min + 1));
}
