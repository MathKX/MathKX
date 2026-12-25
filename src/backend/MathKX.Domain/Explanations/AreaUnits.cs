using System.Globalization;

namespace MathKX.Domain.Explanations;

/// <summary>
/// Units of area (specs/106 FR-001, FR-002): the area <c>a</c> in the unit <c>b</c>, written in the unit <c>c</c>. A unit is given by
/// the side of its square in millimetres, as in <see cref="LengthUnits"/>: 1 for mm², 10 for cm², 100 for dm², and 1000 for m². The
/// two are one or two steps apart, and there is a whole number of the larger, never 10, which is also a side of a square in the help.
/// </summary>
public static class AreaUnits
{
    public const int MaxAmount = 20;
    private const int MinAmount = 2;

    /// <summary>How many squares the figure draws along each side, whether each is one of the smaller unit or 100 of them.</summary>
    public const int Drawn = 10;

    public static bool Supports(int a, int b, int c)
    {
        if (b is not (1 or 10 or 100 or 1000) || c is not (1 or 10 or 100 or 1000) || LengthUnits.Factor(b, c) is not (10 or 100))
        {
            return false;
        }

        var squares = Squares(b, c);
        return (b > c || a % squares == 0) && (b > c ? a : a / squares) is >= MinAmount and <= MaxAmount and not 10;
    }

    /// <summary>How many squares of the smaller unit fill one of the larger: 100 or 10 000.</summary>
    public static int Squares(int b, int c) => LengthUnits.Factor(b, c) * LengthUnits.Factor(b, c);

    public static int Answer(int a, int b, int c) => b > c ? a * Squares(b, c) : a / Squares(b, c);

    /// <summary>The number of the larger unit, and that of the smaller, whichever of them is given.</summary>
    public static (int Large, int Small) Both(int a, int b, int c) => b > c ? (a, Answer(a, b, c)) : (Answer(a, b, c), a);

    /// <summary>A number of squares, with a no-break space between its thousands from 10 000.</summary>
    public static string Written(int n) => n < 10_000 ? n.ToString(CultureInfo.InvariantCulture) : MapScale.Spaced(n);

    /// <summary>
    /// The code of a wrong answer (specs/106 FR-001), by its value: the area changed as a <c>length</c> is; the other <c>way</c>, by any
    /// number of zeros; the number unchanged, <c>same</c>; or the right way with too many or too few zeros, <c>factor</c>.
    /// </summary>
    public static string Slip(int a, int b, int c, long value)
    {
        var (down, side) = (b > c, LengthUnits.Factor(b, c));
        return value == a ? "same"
            : down ? value == (long)a * side ? "length" : Zeros(value, a) ? "factor" : Zeros(a, value) ? "way" : "generic"
            : value * side == a ? "length" : Zeros(a, value) ? "factor" : Zeros(value, a) ? "way" : "generic";
    }

    /// <summary>Whether <paramref name="more"/> is the other number with zeros after it.</summary>
    private static bool Zeros(long more, long number)
    {
        if (number <= 0 || more <= number || more % number != 0)
        {
            return false;
        }

        var times = more / number;
        while (times % 10 == 0)
        {
            times /= 10;
        }

        return times == 1;
    }
}
