namespace MathKX.Domain.Explanations;

/// <summary>
/// A circle's diameter or radius from its circumference (specs/078 FR-001, FR-002): the circumference is <c>a</c> hundredths of a
/// centimetre, and the question asks for the diameter when <c>b</c> is <see cref="CircleCircumference.Diameter"/> and for the
/// radius when it is <see cref="CircleCircumference.Radius"/>. The question gives π as 3.14, and every answer is whole.
/// </summary>
public static class CircleMeasure
{
    public const int MinDiameter = 3;
    public const int MaxDiameter = 30;

    /// <summary>The circumference of a circle with a whole diameter from 3 to 30 cm, or, for its radius, an even one from 6.</summary>
    public static bool Supports(int a, int b) =>
        a % CircleCircumference.Pi == 0 && Across(a) is var d && d is >= MinDiameter and <= MaxDiameter
        && (b == CircleCircumference.Diameter || (b == CircleCircumference.Radius && d >= 2 * MinDiameter && d % 2 == 0));

    /// <summary>The diameter in centimetres.</summary>
    public static int Across(int a) => a / CircleCircumference.Pi;

    /// <summary>The diameter or the radius, whichever is asked for, in centimetres.</summary>
    public static int Answer(int a, int b) => b == CircleCircumference.Radius ? Across(a) / 2 : Across(a);

    /// <summary>
    /// The code of a wrong answer (specs/078 FR-001), by its value: the radius for the diameter or the other way round is
    /// <c>other</c>; the circumference times 3.14, or half of that for a radius, <c>multiplied</c>; divided by 3, rounded or cut
    /// off after one decimal or more, <c>three</c>; less 3.14, <c>subtracted</c>; the right digits with the point elsewhere <c>point</c>; and an answer
    /// found with a π from 3.1 to 3.15, <c>near</c>.
    /// </summary>
    public static string Slip(int a, int b, decimal value)
    {
        const decimal Pi = CircleCircumference.Pi / 100m;
        var around = a / 100m;
        var share = b == CircleCircumference.Radius ? 2 : 1;
        decimal answer = Answer(a, b);
        return value == (share == 2 ? answer * 2 : answer / 2) ? "other"
            : value == around * Pi || value == around * Pi / share ? "multiplied"
            : Shortened(value, around / 3) || Shortened(value, around / 3 / share) ? "three"
            : value == around - Pi || value == (around - Pi) / share ? "subtracted"
            : DecimalSum.SameDigits(value, Answer(a, b) * DecimalSum.One) ? "point"
            : value * 3.15m >= Pi * answer && value * 3.1m <= Pi * answer ? "near"
            : "generic";
    }

    /// <summary>Whether a value is a longer number rounded, or cut off, after one decimal or more.</summary>
    private static bool Shortened(decimal value, decimal exact) =>
        Enumerable.Range(1, 10).Any(places => value == Math.Round(exact, places, MidpointRounding.AwayFromZero) || value == Math.Round(exact, places, MidpointRounding.ToZero));
}
