namespace MathKX.Domain.Explanations;

/// <summary>
/// A speed in another unit (specs/103 FR-001, FR-002): <c>a</c> metres per second in kilometres per hour, 3.6 times as many, or
/// <c>a</c> kilometres per hour in metres per second. Only speeds with an answer of at most one decimal are asked.
/// </summary>
public static class SpeedUnit
{
    public const int ToKilometres = 1;
    public const int ToMetres = 2;
    public const int MaxKilometres = 144;
    public const int Seconds = 3600;
    private const int MaxMetres = 50;
    private const int Kilometre = 1000;

    /// <summary>How many kilometres per hour one metre per second is.</summary>
    public const decimal Factor = 3.6m;

    public static bool Supports(int a, int b) => (b == ToKilometres && a is >= 2 and <= MaxMetres) || (b == ToMetres && a is >= 9 and <= MaxKilometres && a % 9 == 0);

    /// <summary>How many metres it is in an hour.</summary>
    public static int Metres(int a, int b) => a * (b == ToMetres ? Kilometre : Seconds);

    /// <summary>The speed asked for, in hundredths.</summary>
    public static int Answer(int a, int b) => b == ToMetres ? a * Kilometre / (Seconds / DecimalSum.One) : a * Seconds / (Kilometre / DecimalSum.One);

    /// <summary>The speed in metres per second and in kilometres per hour, whichever of them is given.</summary>
    public static (decimal Metres, decimal Kilometres) Both(int a, int b) => b == ToMetres ? (Answer(a, b) / 100m, a) : (a, Answer(a, b) / 100m);

    /// <summary>
    /// The code of a wrong answer (specs/103 FR-001), by its value: the speed changed the other way, also rounded to one, two, or three
    /// decimals, <c>way</c>; the metres in an hour, <c>metres</c>, or in a minute, <c>minute</c>; the number given,
    /// <c>same</c>; 3 or 4 for 3.6, <c>about</c>, also rounded; and the right digits in other places, <c>point</c>.
    /// </summary>
    public static string Slip(int a, int b, decimal value)
    {
        bool Near(decimal exact) => Enumerable.Range(1, 3).Any(places => value == Math.Round(exact, places, MidpointRounding.AwayFromZero));
        decimal By(decimal factor) => b == ToMetres ? a / factor : a * factor;
        return Near(b == ToMetres ? a * Factor : a / Factor) ? "way"
            : value == Metres(a, b) ? "metres"
            : value == Metres(a, b) / 60m ? "minute"
            : value == a ? "same"
            : Near(By(3)) || Near(By(4)) ? "about"
            : DecimalSum.SameDigits(value, Answer(a, b)) ? "point"
            : "generic";
    }
}
