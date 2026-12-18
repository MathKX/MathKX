namespace MathKX.Domain.Explanations;

/// <summary>
/// Units of mass (specs/031 FR-001, FR-002): the mass <c>a</c> in the unit <c>b</c>, written in the unit <c>c</c>. A unit
/// is given as its mass in grams: g 1, hg 100, kg 1000, and t 1 000 000. These are the length ladder's mm, dm, m, and km
/// under other names, without the step of 10 between mm and dm, so the rules are those of <see cref="LengthUnits"/>: two
/// units 10, 100, or 1000 apart, a whole mass in each, and from <see cref="MinAmount"/> to <see cref="MaxAmount"/> of the
/// larger. A tonne goes to kilograms only.
/// </summary>
public static class MassUnits
{
    public const int MaxAmount = LengthUnits.MaxAmount;

    /// <summary>At least 2 of the larger unit: 1 kg in hg is the fact the ladder states, so it is never asked.</summary>
    public const int MinAmount = LengthUnits.MinAmount;

    /// <summary>The ladder of units, from the top: t, kg, hg, g.</summary>
    public static readonly IReadOnlyList<int> Ladder = [1_000_000, 1000, 100, 1];

    /// <summary>The unit of the generator's exponents 0, 2, 3, and 6: 10 to that power in grams.</summary>
    public static int Unit(int exponent) => exponent is 0 or 2 or 3 or 6 ? LengthUnits.Unit(exponent) : 0;

    public static bool IsUnit(int unit) => unit is 1 or 100 or 1000 or 1_000_000;

    /// <summary>The unit's symbol, the same in every language the platform speaks.</summary>
    public static string Symbol(int unit) => unit switch
    {
        1 => "g",
        100 => "hg",
        1000 => "kg",
        1_000_000 => "t",
        _ => throw new ArgumentOutOfRangeException(nameof(unit), unit, "not a unit of mass"),
    };

    public static int Factor(int b, int c) => LengthUnits.Factor(b, c);

    public static bool Supports(int a, int b, int c) => IsUnit(b) && IsUnit(c) && LengthUnits.Supports(a, b, c);

    public static int Answer(int a, int b, int c) => LengthUnits.Answer(a, b, c);

    /// <summary>The code of a wrong answer (specs/031 FR-004), as for lengths: the number unchanged, the wrong way, or another factor.</summary>
    public static string Slip(int a, int b, int c, long v) => LengthUnits.Slip(a, b, c, v);
}
