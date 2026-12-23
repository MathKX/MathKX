namespace MathKX.Domain.Explanations;

/// <summary>
/// The speed from a distance and a time (specs/081 FR-001, FR-002): a car drives <c>a</c> km in <c>b</c> half hours, and the
/// question asks for its average speed in km/h. The drives are those of <see cref="TravelTime"/>, so the speed is in fives of
/// km/h, and the time a whole number of hours or half an hour more.
/// </summary>
public static class TravelSpeed
{
    /// <summary>What may follow the speed, in either language.</summary>
    public static readonly IReadOnlyList<string> Units = ["km/t", "km/h"];

    public static bool Supports(int a, int b) =>
        b is >= TravelTime.MinHalves and <= TravelTime.MaxHalves && a is > 0 and <= TravelTime.MaxSpeed * TravelTime.MaxHalves / 2
        && 2 * a % b == 0 && TravelTime.Supports(a, Answer(a, b));

    /// <summary>The speed in km/h.</summary>
    public static int Answer(int a, int b) => 2 * a / b;

    /// <summary>The time in hours, as 2.5.</summary>
    public static string Hours(int b) => DecimalText.OfHundredths(b * DecimalSum.One / 2);

    /// <summary>
    /// The code of a wrong answer (specs/081 FR-001), by its value. When there is half an hour: the kilometres of half an hour
    /// <c>half</c>; the distance divided by the whole hours below or above <c>rounded</c>; and divided by 30 minutes written after
    /// the point, 2.3 for 2.5, <c>minutes</c>. In every question: the distance times, less, or divided into the hours
    /// <c>multiplied</c>, <c>subtracted</c>, and <c>swapped</c>; and the right digits with the point elsewhere <c>point</c>.
    /// A quotient that does not come out may be rounded or cut off.
    /// </summary>
    public static string Slip(int a, int b, decimal value)
    {
        var (far, hours) = ((decimal)a, b / 2m);
        var whole = b / 2;
        var half = b % 2 != 0;
        return half && value == far / b ? "half"
            : half && (DecimalSum.IsShort(value, far / whole, 0) || DecimalSum.IsShort(value, far / (whole + 1), 0)) ? "rounded"
            : half && DecimalSum.IsShort(value, far / (whole + 0.3m), 0) ? "minutes"
            : value == far * hours ? "multiplied"
            : value == far - hours ? "subtracted"
            : DecimalSum.IsShort(value, hours / far, 2) ? "swapped"
            : DecimalSum.SameDigits(value, Answer(a, b) * DecimalSum.One) ? "point"
            : "generic";
    }
}
