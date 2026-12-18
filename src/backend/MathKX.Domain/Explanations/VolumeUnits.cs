namespace MathKX.Domain.Explanations;

/// <summary>
/// Units of volume (specs/030 FR-001, FR-002): the volume <c>a</c> in the unit <c>b</c>, written in the unit <c>c</c>. A
/// unit is given as its volume in millilitres: ml 1, cl 10, dl 100, and l 1000. The ladder is the length ladder from mm to
/// m under other names, so the rules are those of <see cref="LengthUnits"/>: two units 10, 100, or 1000 apart, a whole
/// volume in each, and from <see cref="MinAmount"/> to <see cref="MaxAmount"/> of the larger.
/// </summary>
public static class VolumeUnits
{
    public const int MaxAmount = LengthUnits.MaxAmount;

    /// <summary>At least 2 of the larger unit: 1 l in dl is the fact the ladder states, so it is never asked.</summary>
    public const int MinAmount = LengthUnits.MinAmount;

    /// <summary>The ladder of units, from the top: l, dl, cl, ml.</summary>
    public static readonly IReadOnlyList<int> Ladder = [1000, 100, 10, 1];

    /// <summary>The unit of the generator's exponents, 0 to 3: 10 to that power in millilitres.</summary>
    public static int Unit(int exponent) => exponent is >= 0 and <= 3 ? LengthUnits.Unit(exponent) : 0;

    public static bool IsUnit(int unit) => unit is 1 or 10 or 100 or 1000;

    /// <summary>The unit's symbol, the same in every language the platform speaks.</summary>
    public static string Symbol(int unit) => unit switch
    {
        1 => "ml",
        10 => "cl",
        100 => "dl",
        1000 => "l",
        _ => throw new ArgumentOutOfRangeException(nameof(unit), unit, "not a unit of volume"),
    };

    public static int Factor(int b, int c) => LengthUnits.Factor(b, c);

    public static bool Supports(int a, int b, int c) => IsUnit(b) && IsUnit(c) && LengthUnits.Supports(a, b, c);

    public static int Answer(int a, int b, int c) => LengthUnits.Answer(a, b, c);

    /// <summary>The code of a wrong answer (specs/030 FR-004), as for lengths: the number unchanged, the wrong way, or another factor.</summary>
    public static string Slip(int a, int b, int c, long v) => LengthUnits.Slip(a, b, c, v);
}
