namespace MathKX.Domain.Explanations;

/// <summary>
/// The time from a distance and a speed (specs/080 FR-001, FR-002): a car is to drive <c>a</c> km at <c>b</c> km/h, and the question
/// asks for the hours. The speed is in fives of km/h, and the time a whole number of hours or half an hour more.
/// </summary>
public static class TravelTime
{
    /// <summary>From 25 km/h: at 20 km/h, 40 km less 20 km and the right digits, 2, with the point elsewhere are both 20.</summary>
    public const int MinSpeed = 25;
    public const int MaxSpeed = 120;

    /// <summary>The shortest and the longest time, in half hours. From 2 hours on, so that every text can say "hours".</summary>
    public const int MinHalves = 4;
    public const int MaxHalves = 12;

    /// <summary>What may follow the hours, in either language, longest first.</summary>
    public static readonly IReadOnlyList<string> Units = ["timer", "hours", "time", "hour", "t", "h"];

    public static bool Supports(int a, int b) =>
        b is >= MinSpeed and <= MaxSpeed && b % 5 == 0 && a is > 0 and <= MaxSpeed * MaxHalves / 2
        && 2 * a % b == 0 && 2 * a / b is >= MinHalves and <= MaxHalves;

    /// <summary>The time in hundredths of an hour.</summary>
    public static int Answer(int a, int b) => DecimalSum.One * a / b;

    /// <summary>
    /// The code of a wrong answer (specs/080 FR-001), by its value: half an hour written as 30 minutes after the point, 2.3 for 2.5,
    /// is <c>minutes</c>; the half hour left out or made a whole one <c>rounded</c>; the distance times, less, or divided into the
    /// speed <c>multiplied</c>, <c>subtracted</c>, and <c>swapped</c>, the last to two decimals or more; and the right digits with the
    /// point elsewhere <c>point</c>.
    /// </summary>
    public static string Slip(int a, int b, decimal value)
    {
        var whole = a / b;
        var half = a % b != 0;
        return half && value == whole + 0.3m ? "minutes"
            : half && (value == whole || value == whole + 1) ? "rounded"
            : value == a * b ? "multiplied"
            : value == a - b ? "subtracted"
            : DecimalSum.IsShort(value, (decimal)b / a, 2) ? "swapped"
            : DecimalSum.SameDigits(value, Answer(a, b)) ? "point"
            : "generic";
    }
}
