namespace MathKX.Domain.Explanations;

/// <summary>
/// The circumference of a circle (specs/076 FR-001, FR-002): <c>a</c> whole centimetres, which are its diameter when <c>b</c> is
/// <see cref="Diameter"/> and its radius when <c>b</c> is <see cref="Radius"/>, so the diameter is <c>a · b</c>. The question gives
/// π as 3.14, so the answer is exactly 3.14 times the diameter, a whole number of hundredths.
/// </summary>
public static class CircleCircumference
{
    public const int Diameter = 1;
    public const int Radius = 2;

    /// <summary>π as the question gives it, in hundredths.</summary>
    public const int Pi = 314;

    public const int MinLength = 3;
    public const int MaxDiameter = 30;
    public const int MaxRadius = 15;

    /// <summary>
    /// A diameter from 3 to 30 cm or a radius from 3 to 15 cm. A diameter of 4 cm is left out, as the area then has as many
    /// square centimetres as the circumference has centimetres, and one of 8 cm, as twice the circumference then does.
    /// </summary>
    public static bool Supports(int a, int b) => b switch
    {
        Diameter => a is >= MinLength and <= MaxDiameter and not (4 or 8),
        Radius => a is >= MinLength and <= MaxRadius,
        _ => false,
    };

    /// <summary>The diameter in centimetres.</summary>
    public static int Across(int a, int b) => a * b;

    /// <summary>The circumference in hundredths of a centimetre.</summary>
    public static int Answer(int a, int b) => Pi * Across(a, b);

    /// <summary>
    /// The code of a wrong answer (specs/076 FR-001), by its value: 3.14 times the radius is <c>radius</c>; times a diameter that
    /// was doubled, <c>doubled</c>; the area <c>area</c>; 3 times the diameter <c>three</c>; the length plus 3.14 <c>added</c>; the
    /// right digits with the point elsewhere <c>point</c>; and an answer rounded to a whole number, or found with a π from 3.1
    /// to 3.15, <c>near</c>.
    /// </summary>
    public static string Slip(int a, int b, decimal value)
    {
        var d = Across(a, b);
        var answer = Answer(a, b);
        bool Is(long top, long bottom) => value * bottom == top;
        return Is((long)Pi * d, 200) ? "radius"
            : b == Diameter && Is(2L * Pi * d, 100) ? "doubled"
            : Is((long)Pi * d * d, 400) ? "area"
            : Is(3 * d, 1) ? "three"
            : Is((d * 100) + Pi, 100) || Is((a * 100) + Pi, 100) ? "added"
            : DecimalSum.SameDigits(value, answer) ? "point"
            : (value >= 3.1m * d && value <= 3.15m * d) || Is((answer + 50) / 100, 1) ? "near"
            : "generic";
    }
}
