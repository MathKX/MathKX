namespace MathKX.Domain.Explanations;

/// <summary>
/// The volume of a cylinder (specs/079 FR-001, FR-002): its bottom is <c>a</c> cm across when <c>c</c> is
/// <see cref="CircleCircumference.Diameter"/>, or has a radius of <c>a</c> cm when it is <see cref="CircleCircumference.Radius"/>,
/// and it is <c>b</c> cm high. The question gives π as 3.14, so the volume is a whole number of hundredths.
/// </summary>
public static class Cylinder
{
    public const int MinRadius = 3;
    public const int MaxRadius = 9;
    public const int MinHeight = 2;
    public const int MaxHeight = 20;

    /// <summary>
    /// A whole radius from 3 to 9 cm and a height from 2 to 20 cm. A height that is the radius, half of it, or 10 cm is left out,
    /// as 3.14 · r · h, the area of the curved side, or the volume's own digits are then those of the bottom's area.
    /// </summary>
    public static bool Supports(int a, int b, int c) =>
        (c == CircleCircumference.Radius || (c == CircleCircumference.Diameter && a % 2 == 0))
        && Radius(a, c) is >= MinRadius and <= MaxRadius and var r
        && b is >= MinHeight and <= MaxHeight and not 10 && b != r && 2 * b != r;

    /// <summary>The radius of the bottom in centimetres.</summary>
    public static int Radius(int a, int c) => c == CircleCircumference.Radius ? a : a / 2;

    /// <summary>The volume in hundredths of a cubic centimetre.</summary>
    public static int Answer(int a, int b, int c) => CircleCircumference.Pi * Radius(a, c) * Radius(a, c) * b;

    /// <summary>
    /// The code of a wrong answer (specs/079 FR-001), by its value: the area of the curved side is <c>side</c>; 3.14 times the
    /// radius once and the height, <c>once</c>; the diameter used as the radius, <c>diameter</c>; the area of the bottom,
    /// <c>base</c>; the volume without 3.14, <c>pi</c>, and with 3, <c>three</c>; the height added to the bottom, <c>added</c>; the
    /// right digits with the point elsewhere <c>point</c>; and an answer rounded to a whole number, or found with a π from 3.1 to
    /// 3.15, <c>near</c>.
    /// </summary>
    public static string Slip(int a, int b, int c, decimal value)
    {
        const int Pi = CircleCircumference.Pi;
        long r = Radius(a, c);
        var cubes = r * r * b;
        var answer = Answer(a, b, c);
        bool Is(long hundredths) => value * 100 == hundredths;
        return Is(2 * Pi * r * b) ? "side"
            : Is(Pi * r * b) ? "once"
            : Is(4 * Pi * cubes) ? "diameter"
            : Is(Pi * r * r) ? "base"
            : Is(100 * cubes) ? "pi"
            : Is(300 * cubes) ? "three"
            : Is((Pi * r * r) + (100 * b)) ? "added"
            : DecimalSum.SameDigits(value, answer) ? "point"
            : (value >= 3.1m * cubes && value <= 3.15m * cubes) || Is((answer + 50) / 100 * 100) ? "near"
            : "generic";
    }
}
