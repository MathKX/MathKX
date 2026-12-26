using MathKX.Domain.Content;
using MathKX.Domain.Random;
using MathKX.Domain.Validators;

namespace MathKX.Domain.Generators;

/// <summary>A registered, versioned generator. The implementation must match its registry entry.</summary>
public interface IGenerator
{
    string Name { get; }

    int Version { get; }

    string Key => $"{Name}@{Version}";

    /// <summary>The operands for this definition and seed. Deterministic; consumes a fresh stream seeded with the seed.</summary>
    (int A, int B) Generate(ExerciseDefinition definition, Seed seed);

    /// <summary>How many distinct instances the definition's bounds admit.</summary>
    int PoolSize(ExerciseDefinition definition);

    /// <summary>Every instance the definition's bounds admit, in the generator's canonical order (specs/005 pools).</summary>
    IReadOnlyList<(int A, int B)> Enumerate(ExerciseDefinition definition);

    /// <summary>
    /// The operands with the third number, for forms that have one (specs/011 FR-001). Practice and pools use these;
    /// a two-number generator need not override them.
    /// </summary>
    Operands GenerateOperands(ExerciseDefinition definition, Seed seed)
    {
        var (a, b) = Generate(definition, seed);
        return new Operands(a, b);
    }

    /// <summary>Every instance with its third number, in the canonical order of <see cref="Enumerate"/>.</summary>
    IReadOnlyList<Operands> EnumerateOperands(ExerciseDefinition definition) => Enumerate(definition).Select(q => new Operands(q.A, q.B)).ToList();
}

/// <summary>Generators by <c>name@version</c>. A new version is a new registration; definitions pin the one they use.</summary>
public sealed class GeneratorRegistry
{
    private readonly Dictionary<string, IGenerator> _generators = new(StringComparer.Ordinal);

    public static GeneratorRegistry Default()
    {
        var registry = new GeneratorRegistry();
        registry.Register(new AdditionPairGenerator());
        registry.Register(new UnknownAddendGenerator());
        registry.Register(new UnknownFactorGenerator());
        registry.Register(new TwoStepGenerator());
        registry.Register(new BothSidesGenerator());
        registry.Register(new MissingPartGenerator());
        registry.Register(IntegerPairGenerator.Sum());
        registry.Register(IntegerPairGenerator.Difference());
        registry.Register(FractionGenerator.Part());
        registry.Register(FractionGenerator.Equal());
        registry.Register(FractionGenerator.Sum());
        registry.Register(FractionGenerator.Difference());
        registry.Register(FractionGenerator.UnlikeSum());
        registry.Register(FractionGenerator.UnlikeDifference());
        registry.Register(FractionGenerator.Product());
        registry.Register(FractionGenerator.Quotient());
        registry.Register(FractionGenerator.Of());
        registry.Register(FractionGenerator.HundredGrid());
        registry.Register(FractionGenerator.Percent());
        registry.Register(FractionGenerator.PercentOf());
        registry.Register(ShapeGenerator.Rectangle());
        registry.Register(ShapeGenerator.LShape());
        registry.Register(PowerGenerator.Power());
        registry.Register(PowerGenerator.SquareRoot());
        registry.Register(PowerGenerator.RightTriangle());
        registry.Register(PowerGenerator.RightTriangleLeg());
        registry.Register(MultiplicationGenerator.Product());
        registry.Register(MultiplicationGenerator.Quotient());
        registry.Register(SignedGenerator.Product());
        registry.Register(SignedGenerator.Quotient());
        registry.Register(SignedGenerator.Equation());
        registry.Register(SignedGenerator.Order(QuestionForms.PlusTimes));
        registry.Register(SignedGenerator.Order(QuestionForms.MinusTimes));
        registry.Register(SignedGenerator.Order(QuestionForms.BracketsTimes));
        registry.Register(SignedGenerator.Common(QuestionForms.CommonFactor));
        registry.Register(SignedGenerator.Common(QuestionForms.CommonMultiple));
        registry.Register(SignedGenerator.Round());
        registry.Register(SignedGenerator.PlaceValue());
        registry.Register(SignedGenerator.DecimalSum());
        registry.Register(SignedGenerator.DecimalDifference());
        registry.Register(SignedGenerator.DecimalProduct());
        registry.Register(SignedGenerator.DecimalQuotient());
        registry.Register(SignedGenerator.DecimalShift());
        registry.Register(SignedGenerator.PlaceQuotient());
        registry.Register(SignedGenerator.DecimalRound());
        registry.Register(SignedGenerator.FractionDecimal());
        registry.Register(SignedGenerator.DecimalFraction());
        registry.Register(SignedGenerator.MixedFraction());
        registry.Register(SignedGenerator.FractionMixed());
        registry.Register(SignedGenerator.SimplifyFraction());
        registry.Register(SignedGenerator.FractionTimes());
        registry.Register(SignedGenerator.FractionShare());
        registry.Register(SignedGenerator.WholeByFraction());
        registry.Register(SignedGenerator.LengthUnit());
        registry.Register(SignedGenerator.TimeUnit());
        registry.Register(SignedGenerator.VolumeUnit());
        registry.Register(SignedGenerator.MassUnit());
        registry.Register(SignedGenerator.MissingAngle());
        registry.Register(SignedGenerator.Mean());
        registry.Register(SignedGenerator.CuboidVolume());
        registry.Register(SignedGenerator.CuboidSurface());
        registry.Register(SignedGenerator.TriangleArea());
        registry.Register(SignedGenerator.ParallelogramArea());
        registry.Register(SignedGenerator.TrapezoidArea());
        registry.Register(SignedGenerator.CircleCircumference());
        registry.Register(SignedGenerator.PyramidVolume());
        registry.Register(SignedGenerator.AreaUnit());
        registry.Register(SignedGenerator.LineZero());
        registry.Register(SignedGenerator.SpeedUnit());
        registry.Register(SignedGenerator.PolygonAngles());
        registry.Register(SignedGenerator.ExpectedCount());
        registry.Register(SignedGenerator.LongProduct());
        registry.Register(SignedGenerator.SimilarTriangles());
        registry.Register(SignedGenerator.TwoDigitQuotient());
        registry.Register(SignedGenerator.DivisionRemainder());
        registry.Register(SignedGenerator.TwoDigitProduct());
        registry.Register(SignedGenerator.TwoDigitDifference());
        registry.Register(SignedGenerator.TwoDigitSum());
        registry.Register(SignedGenerator.TakeAway());
        registry.Register(SignedGenerator.EquationPair());
        registry.Register(SignedGenerator.RepeatedGrowth());
        registry.Register(SignedGenerator.GrowthFactor());
        registry.Register(SignedGenerator.FactorOut());
        registry.Register(SignedGenerator.ExpandBrackets());
        registry.Register(SignedGenerator.LikeTerms());
        registry.Register(SignedGenerator.StandardForm());
        registry.Register(SignedGenerator.PowerRule());
        registry.Register(SignedGenerator.Combinations());
        registry.Register(SignedGenerator.SimpleInterest());
        registry.Register(SignedGenerator.MapScale());
        registry.Register(SignedGenerator.TravelSpeed());
        registry.Register(SignedGenerator.TravelTime());
        registry.Register(SignedGenerator.CylinderVolume());
        registry.Register(SignedGenerator.CircleDiameter());
        registry.Register(SignedGenerator.CircleArea());
        registry.Register(SignedGenerator.Substitution());
        registry.Register(SignedGenerator.UnitRate());
        registry.Register(SignedGenerator.RatioShare());
        registry.Register(SignedGenerator.Discount());
        registry.Register(SignedGenerator.Markup());
        registry.Register(SignedGenerator.Distance());
        registry.Register(SignedGenerator.Slope());
        registry.Register(SignedGenerator.Intercept());
        registry.Register(SignedGenerator.DataRange());
        registry.Register(SignedGenerator.NumberSequence());
        registry.Register(SignedGenerator.Median());
        registry.Register(SignedGenerator.FindPercent());
        registry.Register(SignedGenerator.Probability());
        registry.Register(SignedGenerator.PercentWhole());
        registry.Register(SignedGenerator.CutPercent());
        registry.Register(SignedGenerator.RisePercent());
        registry.Register(SignedGenerator.PerimeterSide());
        registry.Register(SignedGenerator.AreaSide());
        registry.Register(SignedGenerator.BoxHeight());
        registry.Register(SignedGenerator.MeanMissing());
        return registry;
    }

    public void Register(IGenerator generator)
    {
        _generators[generator.Key] = generator;
    }

    public bool TryGet(string key, out IGenerator generator) => _generators.TryGetValue(key, out generator!);

    public IReadOnlyCollection<string> Keys => _generators.Keys;
}
