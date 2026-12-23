namespace MathKX.Domain.Explanations;

/// <summary>
/// The area of a circle (specs/077 FR-001, FR-002): <c>a</c> whole centimetres, which are its diameter when <c>b</c> is
/// <see cref="CircleCircumference.Diameter"/> and its radius when <c>b</c> is <see cref="CircleCircumference.Radius"/>. The
/// question gives π as 3.14, so the answer is exactly 3.14 times the radius times the radius, a whole number of hundredths.
/// </summary>
public static class CircleArea
{
    public const int MinRadius = 3;
    public const int MaxRadius = 19;
    public const int MaxDiameter = 30;

    /// <summary>
    /// A radius from 3 to 19 cm, or an even diameter from 6 to 30 cm. A radius of 10 cm is left out, as 3.14 · 10 and
    /// 3.14 · 10 · 10 have the same digits, so a slip could not be told from another.
    /// </summary>
    public static bool Supports(int a, int b) => b switch
    {
        CircleCircumference.Diameter => a is >= 2 * MinRadius and <= MaxDiameter && a % 2 == 0 && a != 20,
        CircleCircumference.Radius => a is >= MinRadius and <= MaxRadius and not 10,
        _ => false,
    };

    /// <summary>The radius in centimetres.</summary>
    public static int Radius(int a, int b) => b == CircleCircumference.Radius ? a : a / 2;

    /// <summary>The area in hundredths of a square centimetre.</summary>
    public static int Answer(int a, int b) => CircleCircumference.Pi * Radius(a, b) * Radius(a, b);

    /// <summary>
    /// The code of a wrong answer (specs/077 FR-001), by its value: 3.14 times twice the radius is <c>circumference</c>; times the
    /// radius once, <c>once</c>; times the diameter times the diameter, <c>diameter</c>; the radius times itself alone <c>pi</c>,
    /// and 3 times that <c>three</c>; the right digits with the point elsewhere <c>point</c>; and an answer rounded to a whole
    /// number, or found with a π from 3.1 to 3.15, <c>near</c>.
    /// </summary>
    public static string Slip(int a, int b, decimal value)
    {
        const int Pi = CircleCircumference.Pi;
        long r = Radius(a, b);
        var square = r * r;
        var answer = Answer(a, b);
        bool Is(long hundredths) => value * 100 == hundredths;
        return Is(2 * Pi * r) ? "circumference"
            : Is(Pi * r) ? "once"
            : Is(4 * Pi * square) ? "diameter"
            : Is(100 * square) ? "pi"
            : Is(300 * square) ? "three"
            : DecimalSum.SameDigits(value, answer) ? "point"
            : (value >= 3.1m * square && value <= 3.15m * square) || Is((answer + 50) / 100 * 100) ? "near"
            : "generic";
    }
}
