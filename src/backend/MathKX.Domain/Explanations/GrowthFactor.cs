namespace MathKX.Domain.Explanations;

/// <summary>
/// The growth factor of a change in percent (specs/090 FR-001, FR-002): something goes up or down by <c>a</c> percent, and the
/// question asks for the number to multiply by, 1.25 for 25 percent up and 0.85 for 15 percent down.
/// </summary>
public static class GrowthFactor
{
    public const int Up = 1;
    public const int Down = 2;
    public const int MaxPercent = 99;

    /// <summary>Not 50 percent down, where the change alone, 0.5, is the answer.</summary>
    public static bool Supports(int a, int b) => a is >= 1 and <= MaxPercent && (b == Up || (b == Down && a != 50));

    /// <summary>What there is after the change, in percent of what there was; and so also the growth factor in hundredths.</summary>
    public static int After(int a, int b) => b == Down ? DecimalSum.One - a : DecimalSum.One + a;

    /// <summary>
    /// The code of a wrong answer (specs/090 FR-001), by its value: the change alone, as a decimal or in percent, is <c>part</c>;
    /// the factor of the opposite change <c>direction</c>; the new amount in percent <c>percent</c>; the change added or subtracted
    /// as tenths, 1.4 for 4 percent, or as thousandths, 1.025 for 25, <c>place</c>; and the right digits with the point elsewhere
    /// <c>point</c>.
    /// </summary>
    public static string Slip(int a, int b, decimal value)
    {
        var way = b == Down ? -1 : 1;
        return value == a || value == a / 100m ? "part"
            : value == After(a, b == Down ? Up : Down) / 100m ? "direction"
            : value == After(a, b) ? "percent"
            : (a < 10 && value == 1 + (way * a / 10m)) || value == 1 + (way * a / 1000m) ? "place"
            : DecimalSum.SameDigits(value, After(a, b)) ? "point"
            : "generic";
    }
}
