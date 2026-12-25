using System.Globalization;

namespace MathKX.Domain.Explanations;

/// <summary>
/// Where the line <c>y = ax + b</c> crosses the x-axis (specs/104 FR-001, FR-002): the x where y is 0. The slope is never 1 or -1, so
/// that there is something to divide by, and the answer is a whole number other than 0, 1, and -1, and not as large as the slope.
/// </summary>
public static class LineZero
{
    public const int MinSlope = 2;
    public const int MaxSlope = 6;
    public const int MaxConstant = 40;
    private const int MinAnswer = 2;
    private const int MaxAnswer = 9;

    public static bool Supports(int a, int b) =>
        a is >= -MaxSlope and <= MaxSlope && Math.Abs(a) >= MinSlope && b is >= -MaxConstant and <= MaxConstant && b % a == 0
        && Math.Abs(b / a) is >= MinAnswer and <= MaxAnswer and var size && size != Math.Abs(a);

    public static int Answer(int a, int b) => -b / a;

    /// <summary>The term with x, as <c>2x</c> or <c>−2x</c>: the same in every language.</summary>
    public static string Term(int a) => string.Create(CultureInfo.InvariantCulture, $"{(a < 0 ? "−" : string.Empty)}{Math.Abs(a)}x");

    /// <summary>What y is, as <c>2x − 6</c>, with no line breaks in it.</summary>
    public static string Written(int a, int b) => string.Create(CultureInfo.InvariantCulture, $"{Term(a)}\u00a0{(b < 0 ? '−' : '+')}\u00a0{Math.Abs(b)}");

    /// <summary>
    /// The code of a wrong answer (specs/104 FR-001), by its value: the answer with the other <c>sign</c>; where the line crosses the
    /// y-axis, <c>intercept</c>; what ax is, <c>undivided</c>; the <c>slope</c>; or the slope subtracted instead of divided by, <c>minus</c>.
    /// </summary>
    public static string Slip(int a, int b, long value) =>
        value == -Answer(a, b) ? "sign"
        : value == b ? "intercept"
        : value == -b ? "undivided"
        : value == a ? "slope"
        : value == -b - a ? "minus"
        : "generic";
}
