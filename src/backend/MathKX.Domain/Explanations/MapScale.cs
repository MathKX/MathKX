using System.Globalization;

namespace MathKX.Domain.Explanations;

/// <summary>
/// A length from the scale of a map or a drawing, 1 : <c>b</c> (specs/082 FR-001, FR-002). With <c>c</c> = <see cref="Real"/>,
/// <c>a</c> is the length on paper in centimetres and the question asks for the real one; with <c>c</c> = <see cref="Paper"/>,
/// <c>a</c> is the real length in metres and the question asks for the one on paper. A real length is written in metres for a
/// drawing, whose <c>b</c> is under 1000, and in kilometres for a map.
/// </summary>
public static class MapScale
{
    public const int Real = 1;
    public const int Paper = 2;
    public const int MaxPaper = 12;
    public const int MaxScale = 500_000;

    /// <summary>Not 100, 1000, or 100 000: 1 cm is then 1 or 10 of the unit, and the answer has the digits of the length given.</summary>
    public static readonly IReadOnlyList<int> Scales = [200, 500, 20_000, 25_000, 50_000, 200_000, 500_000];

    /// <summary>
    /// The lengths on paper. With 2, 4, 5, or 10 cm, some slips give each other's number, or the answer with its point elsewhere.
    /// </summary>
    private static readonly int[] Lengths = [3, 6, 7, 8, 9, 11, 12];

    public static bool Supports(int a, int b, int c) =>
        a > 0 && Scales.Contains(b) && (c == Real ? Lengths.Contains(a) : c == Paper && 100L * a % b == 0 && Lengths.Contains(PaperLength(a, b, c)));

    /// <summary>Whether the scale is a drawing's and not a map's.</summary>
    public static bool IsPlan(int b) => b < 1000;

    public static string RealUnit(int b) => IsPlan(b) ? "m" : "km";

    /// <summary>How long 1 cm on paper is in reality, in hundredths of <see cref="RealUnit"/>.</summary>
    public static int PerCentimetre(int b) => IsPlan(b) ? b : b / 1000;

    /// <summary>The length the question gives, <c>a</c>, for so many centimetres on paper.</summary>
    public static int Given(int paper, int b, int c) => c == Paper ? paper * (b / 100) : paper;

    /// <summary>The length on paper in centimetres.</summary>
    public static int PaperLength(int a, int b, int c) => c == Paper ? (int)(100L * a / b) : a;

    /// <summary>The length asked for, in hundredths of its unit.</summary>
    public static int Answer(int a, int b, int c) => PaperLength(a, b, c) * (c == Paper ? DecimalSum.One : PerCentimetre(b));

    /// <summary>A whole number with a no-break space between its thousands, as 50 000: the same in every language (SI).</summary>
    public static string Spaced(int n) => n.ToString("#,0", CultureInfo.InvariantCulture).Replace(',', '\u00a0');

    /// <summary>
    /// The code of a wrong answer (specs/082 FR-001), by its value. For the real length: the right one in centimetres or metres
    /// <c>unit</c>; the length on paper divided by what 1 cm is <c>divided</c>, and the two added <c>added</c>. For the length on
    /// paper: the real one, in any of the units, <c>real</c>; and times what 1 cm is <c>multiplied</c>. For both: what 1 cm is
    /// <c>one</c>; and the right digits with the point elsewhere <c>point</c>.
    /// </summary>
    public static string Slip(int a, int b, int c, decimal value)
    {
        var each = PerCentimetre(b) / 100m;
        var paper = PaperLength(a, b, c);
        var real = paper * each;
        var smaller = value == paper * (decimal)b || (!IsPlan(b) && value == real * 1000);
        return (c == Real
                ? smaller ? "unit" : value == paper / each ? "divided" : value == paper + each ? "added" : null
                : smaller || value == real ? "real" : value == real * each ? "multiplied" : null)
            ?? (value == each ? "one" : DecimalSum.SameDigits(value, Answer(a, b, c)) ? "point" : "generic");
    }
}
